using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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

    public MainWindow() {
        InitializeComponent();
        UpdateKeyStatus();
        LoadPersonas();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e) {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        SplashLogo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(650)));
        SplashScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, new DoubleAnimation(0.72, 1.03, TimeSpan.FromMilliseconds(850)) { EasingFunction = ease });
        SplashScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, new DoubleAnimation(0.72, 1.03, TimeSpan.FromMilliseconds(850)) { EasingFunction = ease });
        SplashSub.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(700)) { BeginTime = TimeSpan.FromMilliseconds(300) });
        await Task.Delay(1450);
        SplashOverlay.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(500)));
        MainContentGrid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(500)));
        await Task.Delay(520);
        SplashOverlay.Visibility = Visibility.Collapsed;
    }

    private void UpdateKeyStatus() =>
        LblKeyStatus.Text = _settings.HasApiKey() ? "Durum: API Anahtarı Şifreli Kayıtlı" : "Durum: API Anahtarı Girilmedi";

    private void LoadPersonas(int? selectId = null) {
        var list = _repo.GetAllPersonas();
        LstPersonas.ItemsSource = list;
        if (list.Count > 0)
            LstPersonas.SelectedItem = selectId.HasValue ? list.FirstOrDefault(x => x.Id == selectId.Value) ?? list[0] : list[0];
    }

    private void LstPersonas_SelectionChanged(object sender, SelectionChangedEventArgs e) {
        if (LstPersonas.SelectedItem is not Persona p) return;
        _active = p;
        LblActiveHeader.Text = $"{p.Name} ({p.RoleTitle})";
        RefreshChatAndMemory();
    }

    private void RefreshChatAndMemory() {
        if (_active == null) return;
        ChatList.ItemsSource = _repo.GetMessages(_active.Id);
        LstMemories.ItemsSource = _repo.GetMemories(_active.Id);
        ChatScroll.ScrollToEnd();
    }

    private void BtnSaveKey_Click(object sender, RoutedEventArgs e) {
        _settings.SaveApiKey(PwdApiKey.Password);
        PwdApiKey.Clear();
        UpdateKeyStatus();
        MessageBox.Show("API anahtarı Windows DPAPI ile şifrelenerek kaydedildi.", "Alter Ego");
    }

    private void BtnAddPersona_Click(object sender, RoutedEventArgs e) {
        if (string.IsNullOrWhiteSpace(TxtNewName.Text)) return;
        int id = _repo.AddPersona(new Persona {
            Name = TxtNewName.Text.Trim(), RoleTitle = TxtNewRole.Text.Trim(),
            Tone = TxtNewTone.Text.Trim(), SystemPrompt = TxtNewPrompt.Text.Trim()
        });
        LoadPersonas(id);
    }

    private void BtnDeletePersona_Click(object sender, RoutedEventArgs e) {
        if (_active == null || LstPersonas.Items.Count <= 1) return;
        _repo.DeletePersona(_active.Id);
        LoadPersonas();
    }

    private void BtnAddMemory_Click(object sender, RoutedEventArgs e) {
        if (_active == null || string.IsNullOrWhiteSpace(TxtNewMemory.Text)) return;
        _repo.AddMemoryFact(_active.Id, TxtNewMemory.Text);
        TxtNewMemory.Clear();
        RefreshChatAndMemory();
    }

    private void BtnDeleteMemory_Click(object sender, RoutedEventArgs e) {
        if (LstMemories.SelectedItem is not MemoryFact m) return;
        _repo.DeleteMemory(m.Id);
        RefreshChatAndMemory();
    }

    private void BtnClearChat_Click(object sender, RoutedEventArgs e) {
        if (_active == null) return;
        _repo.ClearMessages(_active.Id);
        RefreshChatAndMemory();
    }

    private void TxtMessage_KeyDown(object sender, KeyEventArgs e) {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None) { e.Handled = true; BtnSend_Click(sender, e); }
    }

    private async void BtnSend_Click(object sender, RoutedEventArgs e) {
        if (_active == null || string.IsNullOrWhiteSpace(TxtMessage.Text)) return;
        string prompt = TxtMessage.Text.Trim();
        TxtMessage.Clear();
        BtnSend.IsEnabled = false;
        try {
            var history = _repo.GetMessages(_active.Id);
            var mems = _repo.GetMemories(_active.Id);
            _repo.AddMessage(new ChatMessage { PersonaId = _active.Id, Sender = "user", Content = prompt });
            RefreshChatAndMemory();
            string reply = await _ai.SendMessageAsync(_settings.LoadApiKey() ?? "", _active, mems, history, prompt);
            _repo.AddMessage(new ChatMessage { PersonaId = _active.Id, Sender = "assistant", Content = reply });
            RefreshChatAndMemory();
        } catch (Exception ex) {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Warning);
        } finally { BtnSend.IsEnabled = true; }
    }
}
