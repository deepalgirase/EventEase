using System;

namespace EventEase.Models
{
    public class BookingManagementModel
    {
        public int BookingId { get; set; }
        public string BookingDisplayId => $"BKG{BookingId:D5}";
        public string CustomerName { get; set; }
        public string EventName { get; set; }
        public int SeatsBooked { get; set; }
        public decimal TotalAmount { get; set; }
        public string FormattedAmount => $"₹{TotalAmount:N0}";
        public string Status { get; set; }
        public DateTime BookingDate { get; set; }
        public string FormattedBookingDate => BookingDate.ToString("yyyy-MM-dd HH:mm");
        public string StatusColor => Status == "Confirmed" ? "#10B981" : "#EF4444";
    }
}