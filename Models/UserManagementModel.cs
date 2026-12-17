using System;

namespace EventEase.Models
{
    public class UserManagementModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int TotalBookings { get; set; }
        public decimal TotalSpent { get; set; }
        public string FormattedTotalSpent => $"₹{TotalSpent:N0}";
        public string Status { get; set; }
        public DateTime LastBookingDate { get; set; }
        public string LastBookingDisplay => LastBookingDate == DateTime.MinValue ? "Never" : LastBookingDate.ToString("MMM dd, yyyy");
    }
}