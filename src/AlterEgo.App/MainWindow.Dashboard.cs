using System.Windows;
using AlterEgo.Views;

namespace AlterEgo;

public partial class MainWindow
{
    private void OpenDashboard(
        object sender, RoutedEventArgs e)
    {
        new DashboardWindow
        {
            Owner = this
        }.ShowDialog();
    }

    private void OpenCustomization(
        object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (Selected is not {} character)
            {
                MessageBox.Show("Once bir karakter secin.");
                return;
            }

            new CustomizationWindow(character)
            {
                Owner = this
            }.ShowDialog();
        });
    }

    private void OpenDiscover(
        object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Yerel karakter paketlerini kutuphanedeki ice aktarma secenegiyle kesfedebilirsiniz.\n\nCevrimici topluluk bu surumde etkin degildir.",
            "ALTER EGO - Discover",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
}