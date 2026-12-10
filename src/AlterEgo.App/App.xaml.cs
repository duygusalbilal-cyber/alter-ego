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
        } catch (Exception ex) {
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ALTER-EGO-ERROR.txt"), ex.ToString()); MessageBox.Show(ex.ToString(), "ALTER EGO - HATA");
            Shutdown(1);
        }
    }
}