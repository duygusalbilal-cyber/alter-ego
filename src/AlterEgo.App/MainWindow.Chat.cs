using System.Windows;
using AlterEgo.Views;

namespace AlterEgo;

public partial class MainWindow
{
    private void OpenChat(object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (Selected is not {} character)
            {
                MessageBox.Show("Once bir karakter secin.");
                return;
            }

            new ChatWindow(repo, character)
            {
                Owner = this
            }.ShowDialog();
        });
    }

    private void OpenSettings(object sender, RoutedEventArgs e)
    {
        new SettingsWindow
        {
            Owner = this
        }.ShowDialog();
    }
}