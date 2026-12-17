using System;
using System.Collections.Generic;

namespace EventEase.Models
{
    public class RevenueReportModel
    {
        public DateTime Date { get; set; }
        public string FormattedDate => Date.ToString("yyyy-MM-dd");
        public int BookingsCount { get; set; }
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
        public string FormattedRevenue => $"₹{Revenue:N0}";
    }

    public class EventPerformanceModel
    {
        public string EventName { get; set; }
        public string Category { get; set; }
        public DateTime EventDate { get; set; }
        public int TotalSeats { get; set; }
        public int BookedSeats { get; set; }
        public int AvailableSeats => TotalSeats - BookedSeats;
        public double OccupancyRate => TotalSeats > 0 ? (BookedSeats * 100.0 / TotalSeats) : 0;
        public decimal Revenue { get; set; }
        public string FormattedRevenue => $"₹{Revenue:N0}";
    }

    public class CustomerAnalyticsModel
    {
        public string CustomerName { get; set; }
        public string Email { get; set; }
        public int TotalBookings { get; set; }
        public decimal TotalSpent { get; set; }
        public string FormattedTotalSpent => $"₹{TotalSpent:N0}";
        public DateTime FirstBooking { get; set; }
        public DateTime LastBooking { get; set; }
        public string FavoriteCategory { get; set; }
    }
}