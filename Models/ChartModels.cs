using System;

namespace EventEase.Models
{
    public class CategoryRevenueModel
    {
        public string Category { get; set; }
        public decimal Revenue { get; set; }
        public double RevenuePercentage { get; set; }
        public string Color { get; set; }
    }

    public class DailyRevenueModel
    {
        public DateTime Date { get; set; }
        public string FormattedDate => Date.ToString("MMM dd");
        public decimal Revenue { get; set; }
        public int Bookings { get; set; }
    }
}