using System.Globalization;

namespace AppCafeteria.Converters;

public class AvailabilityColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isAvailable)
        {
            return isAvailable ? Color.FromArgb("#934B19") : Color.FromArgb("#BA1A1A");
        }
        return Color.FromArgb("#934B19");
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}