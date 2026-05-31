using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using H.NotifyIcon;

namespace Multimon.Tray;

/// <summary>
/// Provides the tray icon. Loads the bundled Multimon.ico; if that ever fails, falls back to
/// a generated "M" badge so the app still shows a tray icon.
/// </summary>
internal static class TrayIconFactory
{
    public static ImageSource CreateMonitorIcon()
    {
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri("pack://application:,,,/Multimon.ico");
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch
        {
            return new GeneratedIconSource
            {
                Text = "M",
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromRgb(0x3D, 0x9B, 0xE9)),
                CornerRadius = new CornerRadius(6),
                FontWeight = FontWeights.Bold,
                FontSize = 22,
            };
        }
    }
}
