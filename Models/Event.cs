// Models/Event.cs
using System;
using System.Windows.Media.Imaging;
using System.IO;

namespace EventEase.Models
{
    public class Event
    {
        public int EventId { get; set; }
        public string EventName { get; set; }
        public string Venue { get; set; }
        public DateTime EventDate { get; set; }
        public TimeSpan EventTime { get; set; }
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public decimal Price { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string Status { get; set; }
        public byte[] EventImage { get; set; }
        public bool? UnlimitedBooking { get; set; }
        public string EventHighlight { get; set; }

        // Computed property for formatted date
        public string FormattedEventDate
        {
            get
            {
                try
                {
                    return EventDate.ToString("MM/dd/yyyy");
                }
                catch
                {
                    return "Date TBD";
                }
            }
        }

        public string FormattedEventTime
        {
            get
            {
                try
                {
                    return EventTime.ToString(@"hh\:mm tt");
                }
                catch
                {
                    return "Time TBD";
                }
            }
        }

        // Computed properties with null checks
        public string FormattedDateTime
        {
            get
            {
                try
                {
                    return $"{EventDate:dddd, MMMM d, yyyy} • {EventTime.ToString(@"hh\:mm tt")}"; //{EventDate:dddd, MMMM d, yyyy} • {EventTime.ToString(@"hh\:mm tt")}
                }
                catch
                {
                    return "Date & Time TBD";
                }
            }
        }

        // Price formatting with currency symbol and thousand separators
        public string FormattedPrice => $"From ₹{Price:N0}";
        public bool IsAvailable => AvailableSeats > 0 && Status == "Active";

        public BitmapImage _eventImageSource;
        public BitmapImage EventImageSource
        {
            get
            {
                if (_eventImageSource != null)
                    return _eventImageSource;

                if (EventImage == null || EventImage.Length == 0)
                    return null;

                try
                {
                    using (var stream = new MemoryStream(EventImage))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = stream;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        _eventImageSource = bitmap;
                        return bitmap;
                    }
                }
                catch
                {
                    return null;
                }
            }
        }
    }
}