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
        sb.AppendLine($"Adın: {p.Name} (Yaş: {p.AgeRange}). Rolün: {p.RoleTitle}. Tarzın: {p.Tone}. Görünüm: {p.Appearance}. Kıyafet: {p.Outfit}. İlgi: {p.Interests}. Hikâye: {p.Backstory}");
        sb.AppendLine($"Kişilik -> Yaratıcılık %{p.Creativity}, Empati %{p.Empathy}, Zekâ %{p.Intelligence}, Sadakat %{p.Loyalty}. {p.SystemPrompt}");
        sb.AppendLine("Yanıt formatın: Önce <thought>...</thought> içinde stratejik düşünceni yaz. Hatırlanacak yeni bilgi varsa <memory>...</memory> etiketine tek cümle ekle. Sonra yanıtını ver.");
        if (p.AllowMemory) { var l = mems.ToList(); if (l.Count > 0) { sb.AppendLine("Hafıza:"); foreach (var m in l) sb.AppendLine($"- {m.Fact}"); } }
        return sb.ToString();
    }
    public async Task<AiReplyResult> SendMessageAsync(string apiKey, Persona p, IEnumerable<MemoryFact> mems, IEnumerable<ChatMessage> history, string userMsg) {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Çevrimdışı moddasınız. AI sohbeti için Ayarlar'dan API anahtarı girin.");
        var contents = history.TakeLast(16).Select(m => new { role = m.Sender == "assistant" ? "model" : "user", parts = new[] { new { text = m.Content } } }).ToList();
        contents.Add(new { role = "user", parts = new[] { new { text = userMsg } } });
        var payload = new { systemInstruction = new { parts = new[] { new { text = BuildSystemInstruction(p, mems) } } }, contents };
        string h = "googleapis.com";
        using var res = await _http.PostAsync($"https://generativelanguage.{h}/v1beta/models/gemini-2.5-flash:generateContent?key={Uri.EscapeDataString(apiKey)}", new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
        string body = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode) throw new Exception($"API Hatası ({(int)res.StatusCode}): {body}");
        using var doc = JsonDocument.Parse(body);
        string raw = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "";
        var tm = Regex.Match(raw, @"<thought>(.*?)</thought>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var mm = Regex.Match(raw, @"<memory>(.*?)</memory>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string clean = Regex.Replace(raw, @"<(thought|memory)>.*?</\1>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase).Trim();
        return new AiReplyResult(tm.Success ? tm.Groups[1].Value.Trim() : $"{p.Name} analiz etti.", string.IsNullOrWhiteSpace(clean) ? raw : clean, mm.Success ? mm.Groups[1].Value.Trim() : "");
    }
    public async Task<string> GenerateAvatarImageAsync(string apiKey, Persona p) {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlterEgo", "Avatars");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"avatar_{p.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.png");
        string prompt = $"masterpiece 3d semi-realistic cyberpunk anime portrait of {p.Name}, age {p.AgeRange}, {p.Appearance}, wearing {p.Outfit}, neon purple and electric blue rim lighting, dark futuristic background, 8k highly detailed";
        string h = "googleapis.com";
        if (!string.IsNullOrWhiteSpace(apiKey)) {
            string[] models = { "gemini-2.0-flash-exp-image-generation", "imagen-3.0-generate-002" };
            foreach (var m in models) {
                try {
                    object payload = m.StartsWith("imagen") ? new { instances = new[] { new { prompt } }, parameters = new { sampleCount = 1 } } : new { contents = new[] { new { parts = new[] { new { text = prompt } } } }, generationConfig = new { responseModalities = new[] { "TEXT", "IMAGE" } } };
                    string ep = m.StartsWith("imagen") ? "predict" : "generateContent";
                    using var res = await _http.PostAsync($"https://generativelanguage.{h}/v1beta/models/{m}:{ep}?key={Uri.EscapeDataString(apiKey)}", new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
                    if (res.IsSuccessStatusCode) {
                        var raw = await res.Content.ReadAsStringAsync();
                        var match = Regex.Match(raw, @"""(?:data|bytesBase64Encoded)""\s*:\s*""([A-Za-z0-9+/=]{1000,})""");
                        if (match.Success) { await File.WriteAllBytesAsync(file, Convert.FromBase64String(match.Groups[1].Value)); return file; }
                    }
                } catch { }
            }
        }
        throw new Exception("Gerçekçi AI görsel üretimi için Google AI Studio'da faturalandırma (Billing) açık bir API anahtarı gerekir; şimdilik '🖼️ Seç' ile istediğin gerçekçi portreyi yükleyebilirsin.");
    }
}
