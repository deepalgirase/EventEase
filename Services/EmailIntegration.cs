using System;
using System.Threading.Tasks;
using EventEase.Models;
using EventEase.Services;

namespace EventEase.Extensions
{
    public static class EmailIntegration
    {
        private static readonly EmailService _emailService = new EmailService();
        private static readonly AdminUserService _userService = new AdminUserService();
        private static readonly EventService _eventService = new EventService();
        private static readonly BookingService _bookingService = new BookingService();

        // Call this after successful booking
        public static async Task SendBookingConfirmation(int bookingId, int userId, int eventId,
            string seatNumbers, decimal amount)
        {
            try
            {
                // Get user details
                var users = await _userService.GetAllUsersWithStatsAsync();
                var user = users?.Find(u => u.UserId == userId);

                if (user == null)
                {
                    System.Diagnostics.Debug.WriteLine($"User not found: {userId}");
                    return;
                }

                // Get event details
                var evt = await _eventService.GetEventByIdAsync(eventId);

                if (evt == null)
                {
                    System.Diagnostics.Debug.WriteLine($"Event not found: {eventId}");
                    return;
                }

                // Generate QR Code with booking info
                string qrContent = $"EVENTEASE|{bookingId}|{eventId}|{userId}|{DateTime.Now:yyyyMMddHHmmss}";
                byte[] qrCode = QRCodeHelper.GenerateQRCode(qrContent);

                // Send email
                await _emailService.SendBookingConfirmationAsync(
                    toEmail: user.Email,
                    toName: user.FullName,
                    eventName: evt.EventName,
                    eventDate: evt.EventDate,
                    eventTime: evt.EventTime,
                    venue: evt.Venue,
                    seatNumbers: seatNumbers,
                    bookingId: bookingId,
                    paymentStatus: "Success",
                    qrCodeImage: qrCode
                );

                System.Diagnostics.Debug.WriteLine($"Confirmation email sent to {user.Email}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending booking confirmation: {ex.Message}");
            }
        }

        // Call this when payment fails
        public static async Task SendPaymentFailure(int userId, int eventId,
            string transactionRef, string reason)
        {
            try
            {
                // Get user details
                var users = await _userService.GetAllUsersWithStatsAsync();
                var user = users?.Find(u => u.UserId == userId);

                if (user == null) return;

                // Get event details
                var evt = await _eventService.GetEventByIdAsync(eventId);

                if (evt == null) return;

                await _emailService.SendPaymentFailureAsync(
                    toEmail: user.Email,
                    toName: user.FullName,
                    eventName: evt.EventName,
                    transactionRef: transactionRef,
                    reason: reason,
                    eventId: eventId
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending payment failure: {ex.Message}");
            }
        }

        // Call this when booking is cancelled
        public static async Task SendCancellationConfirmation(int bookingId, int userId,
            string refundStatus, string refundTimeline)
        {
            try
            {
                // Get user details
                var users = await _userService.GetAllUsersWithStatsAsync();
                var user = users?.Find(u => u.UserId == userId);

                if (user == null) return;

                // Get booking details
                var booking = await _bookingService.GetBookingByIdAsync(bookingId);

                if (booking == null) return;

                // Get event details
                var evt = await _eventService.GetEventByIdAsync(booking.EventId);

                if (evt == null) return;

                await _emailService.SendCancellationConfirmationAsync(
                    toEmail: user.Email,
                    toName: user.FullName,
                    eventName: evt.EventName,
                    bookingId: bookingId,
                    refundStatus: refundStatus,
                    refundTimeline: refundTimeline
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending cancellation: {ex.Message}");
            }
        }

        // Call this after user registration
        public static async Task SendWelcomeEmail(int userId)
        {
            try
            {
                var users = await _userService.GetAllUsersWithStatsAsync();
                var user = users?.Find(u => u.UserId == userId);

                if (user == null) return;

                await _emailService.SendWelcomeEmailAsync(
                    toEmail: user.Email,
                    toName: user.FullName
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending welcome email: {ex.Message}");
            }
        }
    }
}