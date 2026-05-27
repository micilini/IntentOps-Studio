using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace IntentOps.App.Converters;

public sealed class ConfidenceToBrushConverter : IValueConverter
{
    private const double GoodThreshold = 0.75;
    private const double WarningThreshold = 0.45;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        double confidence = value switch
        {
            double number => number,
            float number => number,
            int number => number / 100d,
            _ => 0d
        };

        string key = confidence >= GoodThreshold
            ? "IO.Brush.Success"
            : confidence >= WarningThreshold
                ? "IO.Brush.Warning"
                : "IO.Brush.Danger";

        return Application.Current?.TryFindResource(key) as Brush ?? Brushes.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
