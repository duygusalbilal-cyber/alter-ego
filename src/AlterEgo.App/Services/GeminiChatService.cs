using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlterEgo.App.Models;
namespace AlterEgo.App.Services;
public record AiReplyResult(string Thinking, string Reply, string SuggestedMemory);
public class GeminiChatService {
    private readonly HttpClient _http;
    public GeminiChatService(HttpClient? http = null) => _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(50) };
    public string BuildSystemInstruction(Persona p, IEnumerable<MemoryFact> mems) {
        var sb = new StringBuilder();
        sb.AppendLine($"Adın: {p.Name} (Yaş Aralığı: {p.AgeRange}). Rolün: {p.RoleTitle}. Konuşma Tarzın: {p.Tone}.");
        sb.AppendLine($"Görünümün: {p.Appearance}. Kıyafetin: {p.Outfit}. İlgi Alanların: {p.Interests}.");
        sb.AppendLine($"Karakter Hikâyen: {p.Backstory}");
        sb.AppendLine($"Kişilik Oranların -> Yaratıcılık %{p.Creativity}, Empati %{p.Empathy}, Zekâ %{p.Intelligence}, Sadakat %{p.Loyalty}.");
        sb.AppendLine(p.SystemPrompt);
        sb.AppendLine("Yanıt formatın: Önce <thought>...</thought> içinde stratejik düşünceni yaz. Eğer kullanıcı hakkında hatırlanmaya değer yeni bir kişisel bilgi varsa <memory>...</memory> etiketine tek kısa cümle ekle (yoksa boş bırak). Ardından etiket dışında doğal, mizahi veya hikâye odaklı yanıtını ver.");
        if (p.AllowMemory) {
            var list = mems.ToList();
            if (list.Count > 0) { sb.AppendLine("İzinli Kalıcı Hafıza:"); foreach (var m in list) sb.AppendLine($"- {m.Fact}"); }
        }
        return sb.ToString();
    }
    public async Task<AiReplyResult> SendMessageAsync(string apiKey, Persona p, IEnumerable<MemoryFact> mems, IEnumerable<ChatMessage> history, string userMsg) {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Çevrimdışı moddasınız. Yapay zekâ sohbeti için Ayarlar'dan Gemini API anahtarı kaydedin.");
        var contents = history.TakeLast(16).Select(m => new { role = m.Sender == "assistant" ? "model" : "user", parts = new[] { new { text = m.Content } } }).ToList();
        contents.Add(new { role = "user", parts = new[] { new { text = userMsg } } });
        var payload = new { systemInstruction = new { parts = new[] { new { text = BuildSystemInstruction(p, mems) } } }, contents };
        string host = "googleapis.com";
        string url = $"https://generativelanguage.{host}/v1beta/models/gemini-2.5-flash:generateContent?key={Uri.EscapeDataString(apiKey)}";
        using var res = await _http.PostAsync(url, new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
        string body = await res.Content.ReadAsStringAsync();
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlterEgo", "Avatars");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"avatar_{p.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.png");
        if (res.IsSuccessStatusCode) {
            using var doc = JsonDocument.Parse(body);
            foreach (var part in doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts").EnumerateArray()) {
                if (part.TryGetProperty("inlineData", out var inline) && inline.TryGetProperty("data", out var b64)) {
                    await File.WriteAllBytesAsync(file, Convert.FromBase64String(b64.GetString()!));
                    return file;
                }
            }
        }
        string freeUrl = $"https://pollinations.ai{Uri.EscapeDataString(prompt)}?width=512&height=512&nologo=true&seed={Random.Shared.Next(1,99999)}";
        var imgBytes = await _http.GetByteArrayAsync(freeUrl);
        await File.WriteAllBytesAsync(file, imgBytes);
        return file;
    }
}

