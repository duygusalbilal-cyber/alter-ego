using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlterEgo.App.Models;
namespace AlterEgo.App.Services;
public record AiReplyResult(string Thinking, string Reply);
public class GeminiChatService {
    private readonly HttpClient _http;
    public GeminiChatService(HttpClient? http = null) => _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
    public string BuildSystemInstruction(Persona p, IEnumerable<MemoryFact> mems) {
        var sb = new StringBuilder();
        sb.AppendLine($"Adın: {p.Name}. Rolün: {p.RoleTitle}. Tonun: {p.Tone}.");
        sb.AppendLine($"Kişilik Parametrelerin -> Yaratıcılık: %{p.Creativity}, Empati: %{p.Empathy}, Analitik Zekâ: %{p.Intelligence}, Sadakat: %{p.Loyalty}.");
        sb.AppendLine(p.SystemPrompt);
        sb.AppendLine("Yanıt formatın MUTLAKA şöyle olsun: Önce <thought>...</thought> etiketleri içinde kullanıcının niyetini ve stratejini 2-3 cümleyle analiz et (İç Düşünce), ardından etiket dışında kullanıcıya net yanıtını ver.");
        var list = mems.ToList();
        if (list.Count > 0) { sb.AppendLine("Kalıcı Hafıza:"); foreach (var m in list) sb.AppendLine($"- {m.Fact}"); }
        return sb.ToString();
    }
    public async Task<AiReplyResult> SendMessageAsync(string apiKey, Persona p, IEnumerable<MemoryFact> mems, IEnumerable<ChatMessage> history, string userMsg) {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Lütfen Ayarlar'dan geçerli bir Gemini API anahtarı kaydedin.");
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
        var match = Regex.Match(raw, @"<thought>(.*?)</thought>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string thinking = match.Success ? match.Groups[1].Value.Trim() : $"{p.Name} ({p.Intelligence}% Zekâ / {p.Empathy}% Empati) bağlamı analiz etti.";
        string cleanReply = Regex.Replace(raw, @"<thought>.*?</thought>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase).Trim();
        return new AiReplyResult(thinking, string.IsNullOrWhiteSpace(cleanReply) ? raw : cleanReply);
    }
}
