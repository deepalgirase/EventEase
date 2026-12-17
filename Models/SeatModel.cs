namespace EventEase.Models
{
    public class SeatModel
    {
        public string SeatId { get; set; }
        public string RowLetter { get; set; }
        public string SeatNumber { get; set; }
        public string TierName { get; set; }
        public bool IsOccupied { get; set; }
        public bool IsSelected { get; set; }
        public decimal Price { get; set; } // Add price field
    }

    public class SelectedSeatModel
    {
        public string SeatId { get; set; }
        public string SeatDisplay { get; set; }
        public string TierName { get; set; }
        public decimal Price { get; set; }
        public string PriceText => $"₹{Price:N0}";
    }
}