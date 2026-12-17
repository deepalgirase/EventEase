namespace EventEase.Models
{
    public class PriceTierModel
    {
        public int TierId { get; set; }
        public string TierName { get; set; }
        public decimal Price { get; set; }
        public string ColorCode { get; set; }
        public int AvailableSeats { get; set; }
        public int TotalSeats { get; set; }

        // Computed properties
        public string PriceText => $"₹{Price:N0}";
        public string AvailableSeatsText => $"{AvailableSeats} seats available";
    }
}