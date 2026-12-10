using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using AlterEgo.Data;
using AlterEgo.Models;
using AlterEgo.Services;

namespace AlterEgo.Views;

public partial class ChatWindow : Window
{
    private readonly CharacterRepository repo;
    private readonly Character character;
    private readonly IAiProvider provider = new OpenAiProvider();
    private CancellationTokenSource? pending;
    private string? sessionId;

    public ChatWindow(CharacterRepository repository, Character item)
    {
        repo = repository;
        character = item;

        InitializeComponent();

        CharacterName.Text = item.Name;
        ReloadSessions();

        Closed += (_, _) => pending?.Cancel();
    }

    private void ReloadSessions(string? select = null)
    {
        var list = repo.Conversations(character.Id);
        Sessions.ItemsSource = list;
        Sessions.SelectedItem = list.FirstOrDefault(
            x => x.Id == select) ?? list.FirstOrDefault();
    }

    private void ReloadMessages()
    {
        var list = sessionId == null
            ? new System.Collections.Generic.List<ChatMessage>()
            : repo.Messages(sessionId);

        Messages.ItemsSource = list;

        if (list.Count > 0)
            Messages.ScrollIntoView(list[^1]);
    }

    private void SessionChanged(
        object sender, SelectionChangedEventArgs e)
    {
        sessionId = (Sessions.SelectedItem as Conversation)?.Id;
        ReloadMessages();
    }

    private void NewChat(object sender, RoutedEventArgs e)
    {
        if (pending != null) return;

        try
        {
            var id = repo.NewConversation(
                character.Id, "Sohbet " + DateTime.Now.ToString("g"));

            ReloadSessions(id);
        }
        catch
        {
            Status.Text = "Sohbet olusturulamadi.";
        }
    }

    private void DeleteChat(object sender, RoutedEventArgs e)
    {
        if (pending != null || sessionId == null) return;

        if (MessageBox.Show(
            "Sohbet gecmisi silinsin mi?", "Onay",
            MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            return;

        try
        {
            repo.DeleteConversation(sessionId);
            ReloadSessions();
        }
        catch
        {
            Status.Text = "Sohbet silinemedi.";
        }
    }

    private async void Send(object sender, RoutedEventArgs e)
    {
        if (pending != null) return;

        var text = Input.Text.Trim();

        if (string.IsNullOrWhiteSpace(text)) return;

        if (text.Length > 16000)
        {
            Status.Text = "Mesaj cok uzun.";
            return;
        }

        string key;
        try { key = AlterEgo.Security.ApiKeyStore.Load(); }
        catch { Status.Text = "API anahtari okunamadi."; return; }

        if (string.IsNullOrWhiteSpace(key))
        {
            Status.Text = "API anahtari ayarlanmamis.";
            return;
        }

        var service = key.StartsWith("gsk_", StringComparison.Ordinal)
            ? "Groq" : "OpenAI";

        if (MessageBox.Show(
            $"Mesajlar ve onayli hafiza {service} servisine gonderilsin mi?",
            "AI baglantisi", MessageBoxButton.YesNo)
            != MessageBoxResult.Yes)
            return;

        pending = new CancellationTokenSource();
        SendButton.IsEnabled = false;
        Sessions.IsEnabled = false;
        Busy.Visibility = Visibility.Visible;

        try
        {
            if (sessionId == null)
                ReloadSessions(repo.NewConversation(
                    character.Id, "Yeni sohbet"));

            string id = sessionId!;

            repo.AddMessage(id, "user", text);
            Input.Clear();
            ReloadMessages();

            Status.Text = character.Name + " yaziyor...";

            var reply = await provider.ReplyAsync(
                character,
                repo.Messages(id),
                repo.Memories(character.Id),
                pending.Token);

            repo.AddMessage(id, "assistant", reply);
            ReloadMessages();

            Status.Text = "Yanit alindi.";
        }
        catch (OperationCanceledException)
        {
            Status.Text = "Istek iptal edildi veya zaman asimina ugradi.";
        }
        catch (HttpRequestException)
        {
            Status.Text = "Internet veya AI baglantisi kurulamadi.";
        }
        catch (InvalidOperationException ex)
        {
            Status.Text = ex.Message;
        }
        catch
        {
            Status.Text = "Sohbet tamamlanamadi.";
        }
        finally
        {
            pending.Dispose();
            pending = null;
            SendButton.IsEnabled = true;
            Sessions.IsEnabled = true;
            Busy.Visibility = Visibility.Collapsed;
        }
    }

    private void Cancel(object sender, RoutedEventArgs e)
        => pending?.Cancel();

    private void CopyMessage(object sender, RoutedEventArgs e)
    {
        if (Messages.SelectedItem is ChatMessage message)
        {
            try { Clipboard.SetText(message.Content); }
            catch { Status.Text = "Mesaj kopyalanamadi."; }
        }
    }
}