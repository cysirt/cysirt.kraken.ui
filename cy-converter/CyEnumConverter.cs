using System.Globalization;
using System.Windows.Data;

namespace cysirt.kraken.ui
{
    /// <summary>
    /// True if an enum has the value named by the parameter, e.g. for the radio buttons of the navigation.
    /// </summary>
    internal sealed class CyEnumConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value != null && string.Equals(value.ToString(), parameter as string, StringComparison.Ordinal);

        // Only the checked radio button sets the value
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is true && parameter is string name ? Enum.Parse(targetType, name) : Binding.DoNothing;
    }
}
