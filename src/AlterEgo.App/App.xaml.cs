using System.Windows;

namespace AlterEgo.App;
public partial class App : Application {
    protected override void OnStartup(StartupEventArgs e) {
        this.DispatcherUnhandledException += (s, args) => {
            MessageBox.Show($"Uygulama Hatası:\n{args.Exception.Message}\n\nDetay:\n{args.Exception.InnerException?.Message}", "Alter Ego Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (s, args) => {
            if (args.ExceptionObject is Exception ex)
                MessageBox.Show($"Kritik Hata:\n{ex.Message}", "Alter Ego Kritik Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        };
        base.OnStartup(e);
    }
}
