using System;
using System.Collections.Generic;

namespace EventEase.Models
{
    public class Booking
    {
        public int BookingId { get; set; }
        public int UserId { get; set; }
        public int EventId { get; set; }
        public int TicketsBooked { get; set; }
        public int? PaymentId { get; set; }
        public string Status { get; set; }
        public DateTime? BookingTime { get; set; }

        // Navigation properties
        public List<BookingSeat> BookingSeats { get; set; }
        public Payment Payment { get; set; }
    }

    public class BookingSeat
    {
        public int BookingSeatId { get; set; }
        public int BookingId { get; set; }
        public string SeatId { get; set; } 
        public string SeatCode { get; set; } // SeatId like "A1", "B2", etc.
    }

    public class Payment
    {
        public int PaymentId { get; set; }
        public int BookingId { get; set; }
        public string Mode { get; set; }
        public decimal Amount { get; set; }
        public string Status { get; set; }
        public DateTime? PaymentDate { get; set; }
        public string RazorpayPaymentId { get; set; }
        public string RazorpayOrderId { get; set; }
        public string RazorpaySignature { get; set; }
    }
}