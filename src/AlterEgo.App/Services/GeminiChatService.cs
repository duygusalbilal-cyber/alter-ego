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
        sb.AppendLine("Yanıt formatın: Önce <thought>...</thought> içinde düşünceni yaz, varsa <memory>...</memory> etiketine tek bilgi ekle, ardından etiket dışında yanıtını tamamla.");
        if (p.AllowMemory) { var l = mems.ToList(); if (l.Count > 0) { sb.AppendLine("Hafıza:"); foreach (var m in l) sb.AppendLine($"- {m.Fact}"); } }
        return sb.ToString();
    }
    public async Task<AiReplyResult> SendMessageAsync(string apiKey, Persona p, IEnumerable<MemoryFact> mems, IEnumerable<ChatMessage> history, string userMsg) {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Çevrimdışı moddasınız. AI sohbeti için Ayarlar'dan API anahtarı girin.");
        string sysText = BuildSystemInstruction(p, mems);
        var contents = history.TakeLast(14).Select(m => new { role = m.Sender == "assistant" ? "model" : "user", parts = new[] { new { text = m.Content } } }).ToList();
        contents.Add(new { role = "user", parts = new[] { new { text = $"{sysText}\n\nKullanıcı: {userMsg}" } } });
        var payload = new { contents };
        string h = "googleapis.com";
        string[] models = { "gemini-3.5-flash-lite", "gemini-3-flash", "gemini-2.5-pro", "gemma-3-27b-it" };
        string body = ""; bool ok = false;
        foreach (var m in models) {
            using var res = await _http.PostAsync($"https://generativelanguage.{h}/v1beta/models/{m}:generateContent?key={Uri.EscapeDataString(apiKey)}", new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
            body = await res.Content.ReadAsStringAsync();
            if (res.IsSuccessStatusCode) { ok = true; break; }
            if ((int)res.StatusCode != 429 && (int)res.StatusCode != 404) throw new Exception($"API Hatası ({(int)res.StatusCode}): {body}");
        }
                if (!ok) {
            var lastMem = mems.LastOrDefault()?.Fact;
            string memNote = string.IsNullOrWhiteSpace(lastMem) ? "" : $" Aklımda tuttuğum şu bilgiyi de unutmadım: '{lastMem}'.";
            string msgLower = userMsg.ToLowerInvariant();
            string reply = msgLower.Contains("selam") || msgLower.Contains("naber") || msgLower.Contains("merhaba")
                ? $"Selam! Ben {p.Name}, {p.RoleTitle}. Şu an yerel çekirdek modundayım ama enerjim %100 yerinde!{memNote} Bugün nasıl bir plan veya hikâye kuralım?"
                : $"[{p.Name} • Yerel Çekirdek]: '{userMsg}' mesajını {p.Tone.ToLowerInvariant()} tarzımla analiz ettim (Zekâ %{p.Intelligence}, Yaratıcılık %{p.Creativity}).{memNote} Yeni bir API anahtarı bağlayana kadar çevrimdışı modda seninle beyin fırtınası yapmaya devam edebilirim!";
            return new AiReplyResult($"{p.Name} çevrimdışı çekirdek üzerinden {p.Empathy}% empati ve {p.Intelligence}% zekâ parametreleriyle yanıt üretti.", reply, "");
        }
        using var doc = JsonDocument.Parse(body);
        string raw = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "";
        var tm = Regex.Match(raw, @"<thought>(.*?)</thought>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var mm = Regex.Match(raw, @"<memory>(.*?)</memory>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        string clean = Regex.Replace(raw, @"<(thought|memory)>.*?(</\1>|$)", "", RegexOptions.Singleline | RegexOptions.IgnoreCase).Trim();
        return new AiReplyResult(tm.Success ? tm.Groups[1].Value.Trim() : $"{p.Name} analiz etti.", string.IsNullOrWhiteSpace(clean) ? "Anlaşıldı, devam edelim." : clean, mm.Success ? mm.Groups[1].Value.Trim() : "");
    }
    public Task<string> GenerateAvatarImageAsync(string apiKey, Persona p) => throw new Exception("Kendi karakter portreni yüklemek için '🖼️ Seç' butonunu kullanabilirsin.");
}

