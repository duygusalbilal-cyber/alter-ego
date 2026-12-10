using System.Windows;
using AlterEgo.Data;
using AlterEgo.Views;
namespace AlterEgo;
public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var splash = new SplashWindow();
        try {
            splash.Show();
            AppPaths.Initialize();
            await Task.Delay(2200);
            MainWindow = new MainWindow();
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            MainWindow.Show();
            splash.Close();
        } catch (Exception) {
            MessageBox.Show("Uygulama başlatılamadı.", "ALTER EGO");
            Shutdown(1);
        }
    }
}