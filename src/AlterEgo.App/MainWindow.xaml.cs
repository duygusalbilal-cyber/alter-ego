using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AlterEgo.App.Data;
using AlterEgo.App.Models;
using AlterEgo.App.Services;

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
        LblKeyStatus.Text = _settings.HasApiKey() ? "Durum: API Anahtarı Şifreli Kayıtlı" : "Durum: API Anahtarı Girilmedi";

    private static Brush ToBrush(string hex, string fallback) {
        try { return (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!; }
        catch { return (SolidColorBrush)new BrushConverter().ConvertFromString(fallback)!; }
    }

    private void LoadPersonas(int? selectId = null) {
        var list = _repo.GetAllPersonas();
        CmbQuickPersona.ItemsSource = list;
        LstGallery.ItemsSource = list;
        if (list.Count > 0)
            CmbQuickPersona.SelectedItem = selectId.HasValue ? list.FirstOrDefault(x => x.Id == selectId.Value) ?? list[0] : list[0];
    }

    private void CmbQuickPersona_SelectionChanged(object s, SelectionChangedEventArgs e) {
        if (CmbQuickPersona.SelectedItem is Persona p) ApplyPersona(p);
    }
    private void LstGallery_SelectionChanged(object s, SelectionChangedEventArgs e) {
        if (LstGallery.SelectedItem is Persona p) { CmbQuickPersona.SelectedItem = p; SwitchView(ViewChat); }
    }

    private void ApplyPersona(Persona p) {
        _active = p;
        LblStageName.Text = p.Name.ToUpperInvariant();
        LblStageRole.Text = p.RoleTitle;
        LblStageStats.Text = $"Yaratıcılık %{p.Creativity} • Empati %{p.Empathy} • Zekâ %{p.Intelligence}";
        AvatarCardBorder.BorderBrush = ToBrush(p.AuraColor, "#38BDF8");
        try {
            if (!string.IsNullOrWhiteSpace(p.AvatarImagePath) && System.IO.File.Exists(p.AvatarImagePath))
                ImgCharacterPortrait.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(p.AvatarImagePath));
            else
                ImgCharacterPortrait.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Assets/icon.png"));
        } catch { }

        TxtEditName.Text = p.Name; TxtEditRole.Text = p.RoleTitle; TxtEditTone.Text = p.Tone;
        TxtEditPrompt.Text = p.SystemPrompt;
        SlCre.Value = p.Creativity; SlEmp.Value = p.Empathy; SlInt.Value = p.Intelligence; SlLoy.Value = p.Loyalty;
        TxtHairHex.Text = p.HairColor; TxtEyeHex.Text = p.EyeColor; TxtOutfitHex.Text = p.OutfitColor; TxtAuraHex.Text = p.AuraColor;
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
        Id = id, Name = TxtEditName.Text.Trim(), RoleTitle = TxtEditRole.Text.Trim(), Tone = TxtEditTone.Text.Trim(),
        SystemPrompt = TxtEditPrompt.Text.Trim(), Creativity = (int)SlCre.Value, Empathy = (int)SlEmp.Value,
        Intelligence = (int)SlInt.Value, Loyalty = (int)SlLoy.Value, HairColor = TxtHairHex.Text.Trim(),
        EyeColor = TxtEyeHex.Text.Trim(), OutfitColor = TxtOutfitHex.Text.Trim(), AuraColor = TxtAuraHex.Text.Trim(), AvatarImagePath = _active?.AvatarImagePath ?? ""
    };

    private void BtnSaveStudio_Click(object s, RoutedEventArgs e) {
        if (_active == null) return;
        var updated = ReadStudioForm(_active.Id);
        _repo.UpdatePersona(updated);
        LoadPersonas(updated.Id);
        SwitchView(ViewChat);
    }

    private void BtnCreateNewStudio_Click(object s, RoutedEventArgs e) {
        var created = ReadStudioForm();
        if (string.IsNullOrWhiteSpace(created.Name)) return;
        int id = _repo.AddPersona(created);
        LoadPersonas(id);
        SwitchView(ViewChat);
    }

    private void BtnDeleteStudio_Click(object s, RoutedEventArgs e) {
        if (_active == null || CmbQuickPersona.Items.Count <= 1) return;
        _repo.DeletePersona(_active.Id);
        LoadPersonas();
        SwitchView(ViewChat);
    }

    private void RefreshChatAndMemory() {
        if (_active == null) return;
        var msgs = _repo.GetMessages(_active.Id);
        ChatList.ItemsSource = msgs;
        LstMemories.ItemsSource = _repo.GetMemories(_active.Id);
        var lastAi = msgs.LastOrDefault(m => m.Sender == "assistant");
        if (lastAi != null) {
            _lastReply = lastAi.Content;
            if (!string.IsNullOrWhiteSpace(lastAi.InnerMonologue)) TxtInnerMonologue.Text = lastAi.InnerMonologue;
        }
        ChatScroll.ScrollToEnd();
    }

    private void BtnPickAvatar_Click(object s, RoutedEventArgs e) {
        if (_active == null) return;
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Resim Dosyaları|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
        if (dlg.ShowDialog() == true) {
            _active.AvatarImagePath = dlg.FileName;
            _repo.UpdatePersona(_active);
            ApplyPersona(_active);
        }
    }

    private void BtnSaveKey_Click(object s, RoutedEventArgs e) {
        _settings.SaveApiKey(PwdApiKey.Password);
        PwdApiKey.Clear();
        UpdateKeyStatus();
        MessageBox.Show("API anahtarı Windows DPAPI ile şifrelendi.", "Alter Ego");
    }

    private void BtnAddMemory_Click(object s, RoutedEventArgs e) {
        if (_active == null || string.IsNullOrWhiteSpace(TxtNewMemory.Text)) return;
        _repo.AddMemoryFact(_active.Id, TxtNewMemory.Text);
        TxtNewMemory.Clear();
        RefreshChatAndMemory();
    }

    private void BtnDeleteMemory_Click(object s, RoutedEventArgs e) {
        if (LstMemories.SelectedItem is MemoryFact m) { _repo.DeleteMemory(m.Id); RefreshChatAndMemory(); }
    }

    private void BtnClearChat_Click(object s, RoutedEventArgs e) {
        if (_active == null) return;
        _repo.ClearMessages(_active.Id);
        RefreshChatAndMemory();
    }

    private void BtnSpeakLast_Click(object s, RoutedEventArgs e) {
        if (string.IsNullOrWhiteSpace(_lastReply)) return;
        string clean = _lastReply.Replace("\"", " ").Replace("'", " ").Replace("\r", " ").Replace("\n", " ");
        Process.Start(new ProcessStartInfo("powershell", $"-NoProfile -Command \"Add-Type -AssemblyName System.Speech; (New-Object System.Speech.Synthesis.SpeechSynthesizer).Speak('{clean}')\"") { CreateNoWindow = true, UseShellExecute = false });
    }

    private void TxtMessage_KeyDown(object s, KeyEventArgs e) {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) { e.Handled = true; BtnSend_Click(s, e); }
    }

    private async void BtnSend_Click(object s, RoutedEventArgs e) {
        if (_active == null || string.IsNullOrWhiteSpace(TxtMessage.Text)) return;
        string prompt = TxtMessage.Text.Trim();
        TxtMessage.Clear();
        BtnSend.IsEnabled = false;
        try {
            var history = _repo.GetMessages(_active.Id);
            var mems = _repo.GetMemories(_active.Id);
            _repo.AddMessage(new ChatMessage { PersonaId = _active.Id, Sender = "user", Content = prompt });
            RefreshChatAndMemory();
            var res = await _ai.SendMessageAsync(_settings.LoadApiKey() ?? "", _active, mems, history, prompt);
            TxtInnerMonologue.Text = res.Thinking;
            _repo.AddMessage(new ChatMessage { PersonaId = _active.Id, Sender = "assistant", Content = res.Reply, InnerMonologue = res.Thinking });
            RefreshChatAndMemory();
        } catch (Exception ex) {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
        } finally { BtnSend.IsEnabled = true; }
    }
}


