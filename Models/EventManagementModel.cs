using System;

namespace EventEase.Models
{
    public class EventManagementModel
    {
        public int EventId { get; set; }
        public string EventName { get; set; }
        public string Category { get; set; }
        public DateTime EventDate { get; set; }
        public string FormattedEventDate => EventDate.ToString("MMM dd, yyyy • hh:mm tt");
        public string Venue { get; set; }
        public decimal MinPrice { get; set; }
        public decimal MaxPrice { get; set; }
        public string PriceRange => $"₹{MinPrice:N0} - ₹{MaxPrice:N0}";
        public string Status { get; set; }
        public bool CanCancel => (EventDate - DateTime.Now).TotalHours > 48; // More than 2 days
    }
}