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
        if (!res.IsSuccessStatusCode) throw new Exception($"API Hatası ({(int)res.StatusCode}): {body}");
        using var doc = JsonDocument.Parse(body);
        string raw = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "";
        var tMatch = Regex.Match(raw, @"<thought>(.*?)</thought>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var mMatch = Regex.Match(raw, @"<memory>(.*?)</memory>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string thinking = tMatch.Success ? tMatch.Groups[1].Value.Trim() : $"{p.Name} ({p.Tone}) bağlamı analiz etti.";
        string suggestedMem = mMatch.Success ? mMatch.Groups[1].Value.Trim() : "";
        string clean = Regex.Replace(raw, @"<(thought|memory)>.*?</\1>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase).Trim();
        return new AiReplyResult(thinking, string.IsNullOrWhiteSpace(clean) ? raw : clean, suggestedMem);
    }
    public async Task<string> GenerateAvatarImageAsync(string apiKey, Persona p) {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("AI görsel üretimi için Ayarlar'dan API anahtarı girin.");
        string prompt = $"High quality anime cyberpunk character portrait, {p.Name}, age {p.AgeRange}, {p.Appearance}, wearing {p.Outfit}, dark purple and electric blue neon lighting, centered framing, 1:1 square avatar";
        var payload = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };
        string host = "googleapis.com";
        string url = $"https://generativelanguage.{host}/v1beta/models/gemini-2.5-flash-image:generateContent?key={Uri.EscapeDataString(apiKey)}";
        using var res = await _http.PostAsync(url, new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
        string body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) throw new Exception($"Görsel Üretim Hatası ({(int)res.StatusCode}): {body}");
        using var doc = JsonDocument.Parse(body);
        foreach (var part in doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts").EnumerateArray()) {
            if (part.TryGetProperty("inlineData", out var inline) && inline.TryGetProperty("data", out var b64)) {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlterEgo", "Avatars");
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, $"avatar_{p.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.png");
                await File.WriteAllBytesAsync(file, Convert.FromBase64String(b64.GetString()!));
                return file;
            }
        }
        throw new Exception("Model görsel verisi döndürmedi.");
    }
}
