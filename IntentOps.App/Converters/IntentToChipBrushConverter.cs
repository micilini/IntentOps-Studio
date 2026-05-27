using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace IntentOps.App.Converters;

public sealed class IntentToChipBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return Application.Current?.TryFindResource("IO.Brush.PanelStrong") as Brush ?? Brushes.Transparent;
        }

        string normalized = text.Trim().ToLowerInvariant();

        if (normalized.Contains("unknown", StringComparison.Ordinal) || normalized.Contains("fallback", StringComparison.Ordinal))
        {
            return Application.Current?.TryFindResource("IO.Brush.Warning") as Brush ?? Brushes.Transparent;
        }

        if (normalized.Contains("error", StringComparison.Ordinal) || normalized.Contains("danger", StringComparison.Ordinal) || normalized.Contains("critical", StringComparison.Ordinal))
        {
            return Application.Current?.TryFindResource("IO.Brush.Danger") as Brush ?? Brushes.Transparent;
        }

        return Application.Current?.TryFindResource("IO.Brush.Primary") as Brush ?? Brushes.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
