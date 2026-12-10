using System.Windows;
using AlterEgo.Views;

namespace AlterEgo;

public partial class MainWindow
{
    private void OpenMemory(
        object sender, RoutedEventArgs e)
    {
        Run(() =>
        {
            if (Selected is not {} character)
            {
                MessageBox.Show("Once bir karakter secin.");
                return;
            }

            new MemoryWindow(character)
            {
                Owner = this
            }.ShowDialog();
        });
    }
}