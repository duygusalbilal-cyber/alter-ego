using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using AlterEgo.App.Data;
using AlterEgo.App.Models;
using AlterEgo.App.Services;
using Microsoft.Win32;

namespace AlterEgo.App;
public partial class MainWindow : Window {
    private readonly AlterEgoRepository _repo = new();
    private readonly SecureSettingsService _settings = new();
    private readonly GeminiChatService _ai = new();
    private Persona? _active;
    private string _lastReply = "";

    public MainWindow() {
        InitializeComponent();
        UpdateKeyStatus();
        LoadPersonas();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        SplashLogo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(650)));
        SplashScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.72, 1.03, TimeSpan.FromMilliseconds(850)) { EasingFunction = ease });
        SplashScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.72, 1.03, TimeSpan.FromMilliseconds(850)) { EasingFunction = ease });
        SplashSub.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(700)) { BeginTime = TimeSpan.FromMilliseconds(300) });
        await Task.Delay(1450);
        SplashOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500)));
        MainContentGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(500)));
        await Task.Delay(520);
        SplashOverlay.Visibility = Visibility.Collapsed;
    }

    private void SwitchView(UIElement target) {
        ViewChat.Visibility = ViewStudio.Visibility = ViewGallery.Visibility = ViewSettings.Visibility = Visibility.Collapsed;
        target.Visibility = Visibility.Visible;
    }
    private void NavChat_Click(object s, RoutedEventArgs e) => SwitchView(ViewChat);
    private void NavStudio_Click(object s, RoutedEventArgs e) => SwitchView(ViewStudio);
    private void NavGallery_Click(object s, RoutedEventArgs e) => SwitchView(ViewGallery);
    private void NavSettings_Click(object s, RoutedEventArgs e) => SwitchView(ViewSettings);

    private void UpdateKeyStatus() =>
        LblKeyStatus.Text = _settings.HasApiKey() ? "Durum: API Anahtarı Şifreli Kayıtlı (Çevrimiçi AI Aktif)" : "Durum: Çevrimdışı Mod (API Anahtarı Girilmedi)";

    private void LoadPersonas(int? selectId = null) {
        var list = _repo.GetAllPersonas();
        CmbQuickPersona.ItemsSource = list;
        LstGallery.ItemsSource = list;
        if (list.Count > 0)
            CmbQuickPersona.SelectedItem = selectId.HasValue ? list.FirstOrDefault(x => x.Id == selectId.Value) ?? list[0] : list[0];
    }

    private void CmbQuickPersona_SelectionChanged(object s, SelectionChangedEventArgs e) { if (CmbQuickPersona.SelectedItem is Persona p) ApplyPersona(p); }
    private void LstGallery_SelectionChanged(object s, SelectionChangedEventArgs e) { if (LstGallery.SelectedItem is Persona p) { CmbQuickPersona.SelectedItem = p; SwitchView(ViewChat); } }

    private void ApplyPersona(Persona p) {
        _active = p;
        LblStageName.Text = p.Name.ToUpperInvariant();
        LblStageRole.Text = $"{p.RoleTitle} ({p.AgeRange})";
        LblStageStats.Text = $"Yaratıcılık %{p.Creativity} • Empati %{p.Empathy} • Zekâ %{p.Intelligence}";
        TxtBioSummary.Text = $"Tarz: {p.Tone}\nİlgi: {p.Interests}\nHikâye: {p.Backstory}";
        ChkAllowMemory.IsChecked = p.AllowMemory;
        try {
            var uri = (!string.IsNullOrWhiteSpace(p.AvatarImagePath) && File.Exists(p.AvatarImagePath))
                ? new Uri(p.AvatarImagePath) : new Uri("pack://application:,,,/Assets/icon.png");
            ImgCharacterPortrait.Source = new BitmapImage(uri);
        } catch { }
        TxtEditName.Text = p.Name; TxtEditAge.Text = p.AgeRange; TxtEditRole.Text = p.RoleTitle; TxtEditTone.Text = p.Tone;
        TxtEditInterests.Text = p.Interests; TxtEditAppearance.Text = p.Appearance; TxtEditOutfit.Text = p.Outfit;
        TxtEditBackstory.Text = p.Backstory; TxtEditPrompt.Text = p.SystemPrompt;
        SlCre.Value = p.Creativity; SlEmp.Value = p.Empathy; SlInt.Value = p.Intelligence; SlLoy.Value = p.Loyalty;
        RefreshChatAndMemory();
    }

    private void Slider_Changed(object s, RoutedPropertyChangedEventArgs<double> e) {
        if (LblSlCre == null || LblSlEmp == null || LblSlInt == null || LblSlLoy == null) return;
        LblSlCre.Text = $"Yaratıcılık: %{(int)SlCre.Value}";
        LblSlEmp.Text = $"Empati: %{(int)SlEmp.Value}";
        LblSlInt.Text = $"Analitik Zekâ: %{(int)SlInt.Value}";
        LblSlLoy.Text = $"Sadakat: %{(int)SlLoy.Value}";
    }

    private Persona ReadStudioForm(int id = 0) => new() {
        Id = id, Name = TxtEditName.Text.Trim(), AgeRange = TxtEditAge.Text.Trim(), RoleTitle = TxtEditRole.Text.Trim(),
        Tone = TxtEditTone.Text.Trim(), Interests = TxtEditInterests.Text.Trim(), Appearance = TxtEditAppearance.Text.Trim(),
        Outfit = TxtEditOutfit.Text.Trim(), Backstory = TxtEditBackstory.Text.Trim(), SystemPrompt = TxtEditPrompt.Text.Trim(),
        Creativity = (int)SlCre.Value, Empathy = (int)SlEmp.Value, Intelligence = (int)SlInt.Value, Loyalty = (int)SlLoy.Value,
        AllowMemory = _active?.AllowMemory ?? true, AvatarImagePath = _active?.AvatarImagePath ?? ""
    };
    private void BtnSaveStudio_Click(object s, RoutedEventArgs e) { if (_active == null) return; var u = ReadStudioForm(_active.Id); _repo.UpdatePersona(u); LoadPersonas(u.Id); SwitchView(ViewChat); }
    private void BtnCreateNewStudio_Click(object s, RoutedEventArgs e) { var c = ReadStudioForm(); if (string.IsNullOrWhiteSpace(c.Name)) return; int id = _repo.AddPersona(c); LoadPersonas(id); SwitchView(ViewChat); }
    private void BtnDeleteStudio_Click(object s, RoutedEventArgs e) { if (_active == null || CmbQuickPersona.Items.Count <= 1) return; _repo.DeletePersona(_active.Id); LoadPersonas(); SwitchView(ViewChat); }
    private void ChkAllowMemory_Changed(object s, RoutedEventArgs e) { if (_active == null) return; _active.AllowMemory = ChkAllowMemory.IsChecked == true; _repo.UpdatePersona(_active); }

    private void BtnPickAvatar_Click(object s, RoutedEventArgs e) {
        if (_active == null) return;
        var dlg = new OpenFileDialog { Filter = "Resim Dosyaları|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
        if (dlg.ShowDialog() == true) { _active.AvatarImagePath = dlg.FileName; _repo.UpdatePersona(_active); ApplyPersona(_active); }
    }

    private async void BtnGenerateAvatar_Click(object s, RoutedEventArgs e) {
        if (_active == null) return;
        BtnGenAvatar.IsEnabled = false;
        try {
            string path = await _ai.GenerateAvatarImageAsync(_settings.LoadApiKey() ?? "", _active);
            _active.AvatarImagePath = path; _repo.UpdatePersona(_active); ApplyPersona(_active);
        } catch (Exception ex) { MessageBox.Show(ex.Message, "AI Görsel Üretimi", MessageBoxButton.OK, MessageBoxImage.Information); }
        finally { BtnGenAvatar.IsEnabled = true; }
    }

    private void BtnExportPersona_Click(object s, RoutedEventArgs e) {
        if (_active == null) return;
        var dlg = new SaveFileDialog { FileName = $"{_active.Name}_AlterEgo.json", Filter = "JSON Dosyası|*.json" };
        if (dlg.ShowDialog() == true) { File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(_active, new JsonSerializerOptions { WriteIndented = true })); MessageBox.Show("Karakter topluluk paylaşımı için dışa aktarıldı!", "Alter Ego"); }
    }

    private void BtnImportPersona_Click(object s, RoutedEventArgs e) {
        var dlg = new OpenFileDialog { Filter = "JSON Dosyası|*.json" };
        if (dlg.ShowDialog() == true) {
            var p = JsonSerializer.Deserialize<Persona>(File.ReadAllText(dlg.FileName));
            if (p != null) { p.Id = 0; p.AvatarImagePath = ""; int id = _repo.AddPersona(p); LoadPersonas(id); SwitchView(ViewChat); }
        }
    }

    private void RefreshChatAndMemory() {
        if (_active == null) return;
        var msgs = _repo.GetMessages(_active.Id);
        ChatList.ItemsSource = msgs; LstMemories.ItemsSource = _repo.GetMemories(_active.Id);
        var lastAi = msgs.LastOrDefault(m => m.Sender == "assistant");
        if (lastAi != null) { _lastReply = lastAi.Content; if (!string.IsNullOrWhiteSpace(lastAi.InnerMonologue)) TxtInnerMonologue.Text = lastAi.InnerMonologue; }
        ChatScroll.ScrollToEnd();
    }

    private void BtnSaveKey_Click(object s, RoutedEventArgs e) { var b = _settings.LoadBundle(); if (!string.IsNullOrWhiteSpace(PwdApiKey.Password)) b.GeminiKey = PwdApiKey.Password.Trim(); if (!string.IsNullOrWhiteSpace(PwdGroqKey.Password)) b.GroqKey = PwdGroqKey.Password.Trim(); if (!string.IsNullOrWhiteSpace(PwdOrKey.Password)) b.OpenRouterKey = PwdOrKey.Password.Trim(); _settings.SaveBundle(b); PwdApiKey.Clear(); PwdGroqKey.Clear(); PwdOrKey.Clear(); UpdateKeyStatus(); MessageBox.Show("Anahtarlar kaydedildi."); }
    private void BtnAddMemory_Click(object s, RoutedEventArgs e) { if (_active == null || string.IsNullOrWhiteSpace(TxtNewMemory.Text)) return; _repo.AddMemoryFact(_active.Id, TxtNewMemory.Text); TxtNewMemory.Clear(); RefreshChatAndMemory(); }
    private void BtnDeleteMemory_Click(object s, RoutedEventArgs e) { if (LstMemories.SelectedItem is MemoryFact m) { _repo.DeleteMemory(m.Id); RefreshChatAndMemory(); } }
    private void BtnClearChat_Click(object s, RoutedEventArgs e) { if (_active == null) return; _repo.ClearMessages(_active.Id); RefreshChatAndMemory(); }
    private void BtnSpeakLast_Click(object s, RoutedEventArgs e) { if (string.IsNullOrWhiteSpace(_lastReply)) return; string clean = _lastReply.Replace("\"", " ").Replace("'", " ").Replace("\r", " ").Replace("\n", " "); Process.Start(new ProcessStartInfo("powershell", $"-NoProfile -Command \"Add-Type -AssemblyName System.Speech; (New-Object System.Speech.Synthesis.SpeechSynthesizer).Speak('{clean}')\"") { CreateNoWindow = true, UseShellExecute = false }); }
    private void TxtMessage_KeyDown(object s, KeyEventArgs e) { if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) { e.Handled = true; BtnSend_Click(s, e); } }

    private void BtnScenarioMission_Click(object s, RoutedEventArgs e) { TxtMessage.Text = "Siberpunk evreninde interaktif bir görev başlat, ilk seçimi bana bırak."; BtnSend_Click(s, e); } private void BtnScenarioStory_Click(object s, RoutedEventArgs e) { TxtMessage.Text = "Kendi evreninden sürükleyici kısa bir hikâye anlat."; BtnSend_Click(s, e); } private void BtnScenarioIdea_Click(object s, RoutedEventArgs e) { TxtMessage.Text = "Bugün uygulayabileceğim yaratıcı bir proje fikri öner."; BtnSend_Click(s, e); } private async void BtnMic_Click(object s, RoutedEventArgs e) { BtnMic.IsEnabled = false; BtnMic.Content = "⏳"; try { string cmd = "Add-Type -AssemblyName System.Speech; $r = New-Object System.Speech.Recognition.SpeechRecognitionEngine; $r.SetInputToDefaultAudioDevice(); $r.LoadGrammar((New-Object System.Speech.Recognition.DictationGrammar)); $res = $r.Recognize([TimeSpan]::FromSeconds(6)); if ($res) { $res.Text }"; string heard = await Task.Run(() => { using var p = Process.Start(new ProcessStartInfo("powershell", "-NoProfile -Command \"" + cmd + "\"") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true })!; return p.StandardOutput.ReadToEnd().Trim(); }); if (!string.IsNullOrWhiteSpace(heard)) { TxtMessage.Text = heard; BtnSend_Click(s, e); } else MessageBox.Show("Ses algılanamadı."); } catch { MessageBox.Show("Ses tanıma başlatılamadı."); } finally { BtnMic.Content = "🎙️"; BtnMic.IsEnabled = true; } } private void UpdateMoodVisual(string mood) { LblMood.Text = $"Ruh Hali: {mood} ✨"; string hex = mood.Contains("Heyecan") ? "#EC4899" : mood.Contains("Mutlu") ? "#22C55E" : mood.Contains("Gizem") ? "#A855F7" : "#38BDF8"; AvatarCardBorder.BorderBrush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!; } private async void BtnSend_Click(object s, RoutedEventArgs e) {
        if (_active == null || string.IsNullOrWhiteSpace(TxtMessage.Text)) return;
        string prompt = TxtMessage.Text.Trim(); TxtMessage.Clear(); BtnSend.IsEnabled = false; TxtInnerMonologue.Text = "⏳ NOVA bulut zekâsına bağlanıyor...";
        try {
            var history = _repo.GetMessages(_active.Id); var mems = _repo.GetMemories(_active.Id);
            _repo.AddMessage(new ChatMessage { PersonaId = _active.Id, Sender = "user", Content = prompt }); RefreshChatAndMemory();
            var res = await _ai.SendMessageAsync(_settings.LoadBundle(), _active, mems, history, prompt);
            TxtInnerMonologue.Text = res.Thinking; UpdateMoodVisual(res.Mood);
            if (_active.AllowMemory && !string.IsNullOrWhiteSpace(res.SuggestedMemory)) _repo.AddMemoryFact(_active.Id, res.SuggestedMemory);
            _repo.AddMessage(new ChatMessage { PersonaId = _active.Id, Sender = "assistant", Content = res.Reply, InnerMonologue = res.Thinking });
            RefreshChatAndMemory(); if (ChkAutoSpeak.IsChecked == true) BtnSpeakLast_Click(s, e); } catch (Exception ex) { MessageBox.Show(ex.Message, "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information); }
        finally { BtnSend.IsEnabled = true; }
    }
}



