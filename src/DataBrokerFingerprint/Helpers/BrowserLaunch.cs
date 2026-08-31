using System.Diagnostics;
using System.Windows;

namespace DataBrokerFingerprint.Helpers;

internal static class BrowserLaunch
{
    public static bool TryOpen(Uri? uri)
    {
        if (uri is null)
            return false;

        if (uri.Scheme is not "http" and not "https")
            return false;

        Process.Start(new ProcessStartInfo
        {
            FileName = uri.AbsoluteUri,
            UseShellExecute = true
        });
        return true;
    }

    public static bool TryOpen(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && TryOpen(uri);
    }

    public static bool TryOpenOrCopyMailto(Uri? uri)
    {
        if (uri is null)
            return false;

        if (uri.Scheme is "http" or "https")
            return TryOpen(uri);

        if (uri.Scheme == "mailto")
        {
            var address = uri.AbsoluteUri["mailto:".Length..];
            if (address.Length > 0)
                Clipboard.SetText(Uri.UnescapeDataString(address));
            return true;
        }

        return false;
    }
}
