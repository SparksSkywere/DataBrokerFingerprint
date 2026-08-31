using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using DataBrokerFingerprint.Core.Models;

namespace DataBrokerFingerprint.Converters;

public sealed class ConfidenceBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Confirmed = Freeze(0x0D, 0x94, 0x88);
    private static readonly SolidColorBrush Likely = Freeze(0x4F, 0x46, 0xE5);
    private static readonly SolidColorBrush Possible = Freeze(0xD9, 0x77, 0x06);
    private static readonly SolidColorBrush Informational = Freeze(0x6B, 0x72, 0x80);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var name = value switch
        {
            FindingConfidence c => c.ToString(),
            _ => value?.ToString() ?? ""
        };

        return name switch
        {
            nameof(FindingConfidence.Confirmed) => Confirmed,
            nameof(FindingConfidence.Likely) => Likely,
            nameof(FindingConfidence.Possible) => Possible,
            _ => Informational
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
