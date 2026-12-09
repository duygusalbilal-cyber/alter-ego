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
    public Task<string> GenerateAvatarImageAsync(string apiKey, Persona p) {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AlterEgo", "Avatars");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, $"avatar_{p.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}.png");
        using var bmp = new System.Drawing.Bitmap(512, 512);
        using var g = System.Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int seed = Math.Abs($"{p.Name}{p.RoleTitle}{Random.Shared.Next(1,9999)}".GetHashCode());
        var c1 = System.Drawing.Color.FromArgb(255, 18 + (seed % 40), 8, 45 + (seed % 60));
        var c2 = System.Drawing.Color.FromArgb(255, 88 + (seed % 90), 28, 160 + (seed % 80));
        using var bg = new System.Drawing.Drawing2D.LinearGradientBrush(new System.Drawing.Rectangle(0,0,512,512), c1, c2, 45f);
        g.FillRectangle(bg, 0, 0, 512, 512);
        using var penNeon = new System.Drawing.Pen(System.Drawing.Color.FromArgb(220, 56, 189, 248), 4);
        using var penPurple = new System.Drawing.Pen(System.Drawing.Color.FromArgb(220, 192, 132, 252), 3);
        g.DrawEllipse(penNeon, 96, 56, 320, 320);
        g.DrawEllipse(penPurple, 126, 86, 260, 260);
        using var fTitle = new System.Drawing.Font("Segoe UI", 28, System.Drawing.FontStyle.Bold);
        using var fSub = new System.Drawing.Font("Segoe UI", 13, System.Drawing.FontStyle.Regular);
        var sf = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center };
        g.DrawString(p.Name.ToUpperInvariant(), fTitle, System.Drawing.Brushes.White, 256, 395, sf);
        g.DrawString($"{p.RoleTitle} • {p.AgeRange}", fSub, System.Drawing.Brushes.Cyan, 256, 445, sf);
        bmp.Save(file, System.Drawing.Imaging.ImageFormat.Png);
        return Task.FromResult(file);
    }
}
