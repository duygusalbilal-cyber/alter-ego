using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace AlterEgo.Views;
public partial class SplashWindow : Window
{
    public SplashWindow() {
        InitializeComponent();
        Loaded += (_, _) => {
            var duration = TimeSpan.FromMilliseconds(1100);
            Logo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, new Duration(duration)));
            if (Logo.RenderTransform is ScaleTransform scale) {
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(.85, 1, new Duration(duration)));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(.85, 1, new Duration(duration)));
            }
        };
    }
}