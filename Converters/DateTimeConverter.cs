using System;
using System.Globalization;
using System.Windows.Data;

namespace EventEase.Converters
{
    public class DateTimeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DateTime dateTime)
            {
                try
                {
                    return dateTime.ToString("MM/dd/yyyy");
                }
                catch
                {
                    return "Date TBD";
                }
            }
            return "Invalid Date";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class TimeSpanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is TimeSpan timeSpan)
            {
                try
                {
                    return timeSpan.ToString(@"hh\:mm tt");
                }
                catch
                {
                    return "Time TBD";
                }
            }
            return "Invalid Time";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}