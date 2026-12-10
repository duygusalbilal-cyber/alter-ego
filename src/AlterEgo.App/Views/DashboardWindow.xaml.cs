using System;
using System.Linq;
using AlterEgo.Data;
using System.Windows;
using AlterEgo.Services;

namespace AlterEgo.Views;

public partial class DashboardWindow : Window
{
    public DashboardWindow()
    {
        InitializeComponent();

        string[] ideas =
        {
            "Gelecekten gelen bir karakter tasarla.",
            "Karakterine unutulmaz bir gecmis yaz.",
            "Fantastik bir evrende yeni bir hikaye baslat.",
            "Karakterinin konusma tarzini gelistir.",
            "Bir bilim kurgu karakteri olustur.",
            "Karakterinin ilgi alanlarini zenginlestir.",
            "Mevcut karakterine yeni bir hedef belirle."
        };

        DailyIdea.Text =
            ideas[DateTime.Now.DayOfYear % ideas.Length];

        Reload();
    }

    private void Reload()
    {
        try
        {
            var stats = DashboardService.Load();
            var repo = new CharacterRepository();
            RecentCharacters.ItemsSource = repo.List().Take(5).ToList();
            FavoriteCharacters.ItemsSource = repo.List(favorites:true);

            CharacterCount.Text = stats.Characters.ToString();
            FavoriteCount.Text = stats.Favorites.ToString();
            ConversationCount.Text = stats.Conversations.ToString();
            MessageCount.Text = stats.Messages.ToString();
            MemoryCount.Text = stats.Memories.ToString();
            TodayCount.Text = stats.TodayMessages.ToString();

            Status.Text = "Yerel veritabani guncellendi.";
        }
        catch
        {
            CharacterCount.Text = "-";
            FavoriteCount.Text = "-";
            ConversationCount.Text = "-";
            MessageCount.Text = "-";
            MemoryCount.Text = "-";
            TodayCount.Text = "-";

            Status.Text =
                "Istatistikler okunamadi. Veritabani kontrol edilmeli.";
        }
    }

    private void Refresh(object sender, RoutedEventArgs e)
        => Reload();
}