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
        int seed = Math.Abs($"{p.Name}{p.RoleTitle}{Random.Shared.Next(1,9999)}".GetHashCode());
        var dv = new System.Windows.Media.DrawingVisual();
        using (var dc = dv.RenderOpen()) {
            var c1 = System.Windows.Media.Color.FromRgb((byte)(20 + seed % 45), 10, (byte)(50 + seed % 70));
            var c2 = System.Windows.Media.Color.FromRgb((byte)(110 + seed % 90), 30, (byte)(180 + seed % 70));
            dc.DrawRectangle(new System.Windows.Media.LinearGradientBrush(c1, c2, 45), null, new System.Windows.Rect(0, 0, 512, 512));
            dc.DrawEllipse(null, new System.Windows.Media.Pen(System.Windows.Media.Brushes.DeepSkyBlue, 4), new System.Windows.Point(256, 215), 145, 145);
            dc.DrawEllipse(null, new System.Windows.Media.Pen(System.Windows.Media.Brushes.MediumOrchid, 3), new System.Windows.Point(256, 215), 115, 115);
            var ft = new System.Windows.Media.FormattedText(p.Name.ToUpperInvariant(), System.Globalization.CultureInfo.CurrentCulture, System.Windows.FlowDirection.LeftToRight, new System.Windows.Media.Typeface("Segoe UI Bold"), 34, System.Windows.Media.Brushes.White, 1.25);
            dc.DrawText(ft, new System.Windows.Point(256 - ft.Width / 2, 395));
        }
        var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(512, 512, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        rtb.Render(dv);
        var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(rtb));
        using (var fs = File.Create(file)) enc.Save(fs);
        return Task.FromResult(file);
    }
}
