using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// Visible for true, a text or a number above zero; the parameter can contain "Invert" and "Hidden" (instead of collapsed).
    /// </summary>
    internal sealed class CyVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var visible = value switch
            {
                bool flag => flag,
                string text => text.Length > 0,
                int number => number > 0,
                _ => value != null
            };

            var options = parameter as string ?? string.Empty;

            if (options.Contains("Invert", StringComparison.Ordinal))
            {
                visible = !visible;
            }

            return visible ? Visibility.Visible : options.Contains("Hidden", StringComparison.Ordinal) ? Visibility.Hidden : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
