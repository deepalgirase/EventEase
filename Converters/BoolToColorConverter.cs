using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace EventEase.Converters
{
    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue && boolValue)
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444")); // Red when can cancel
            }
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")); // Gray when cannot cancel
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}