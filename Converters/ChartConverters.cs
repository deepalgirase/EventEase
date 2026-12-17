using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace EventEase.Converters
{
    public class RevenueToHeightConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is decimal revenue && parameter is string maxHeightStr)
            {
                if (double.TryParse(maxHeightStr, out double maxHeight))
                {
                    // You might want to calculate this dynamically based on your data
                    double maxRevenue = 50000; // Adjust this based on your actual data

                    if (revenue > 0)
                    {
                        double height = (double)revenue / maxRevenue * maxHeight;
                        return Math.Min(height, maxHeight);
                    }
                }
            }
            return 5; // Minimum height
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class GrowthToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double growth)
            {
                if (growth > 0)
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981")); // Green
                else if (growth < 0)
                    return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444")); // Red
            }
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6B7280")); // Gray
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}