using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DataBrokerFingerprint.Helpers;

internal static class AppIcon
{
    private static ImageSource? _cached;
    private static bool _resolved;

    public static ImageSource? GetImageSource()
    {
        if (_resolved)
            return _cached;

        _resolved = true;

        try
        {
            var uri = new Uri("pack://application:,,,/Assets/app.ico", UriKind.Absolute);
            var frame = BitmapFrame.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            frame.Freeze();
            _cached = frame;
            return _cached;
        }
        catch
        {
            // pack resource may be absent
        }

        foreach (var path in new[]
                 {
                     Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico"),
                     Path.Combine(AppContext.BaseDirectory, "app.ico")
                 })
        {
            if (!File.Exists(path))
                continue;

            try
            {
                var frame = BitmapFrame.Create(
                    new Uri(path, UriKind.Absolute),
                    BitmapCreateOptions.None,
                    BitmapCacheOption.OnLoad);
                frame.Freeze();
                _cached = frame;
                return _cached;
            }
            catch
            {
                // try next
            }
        }

        return null;
    }

    public static void ApplyTo(Window window)
    {
        var icon = GetImageSource();
        if (icon is not null)
            window.Icon = icon;
    }
}
