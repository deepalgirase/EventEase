using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using EventEase.Models;
using EventEase.Services;
using QRCoder;
using System.IO;
using System.Drawing.Imaging;

namespace EventEase.Helpers
{
    public static class EmailHelper
    {
        private static readonly EmailService _emailService = new EmailService();

        // Call this method after successful booking
        public static async Task SendBookingConfirmationEmail(int bookingId, int userId, int eventId,
            List<string> bookedSeats, decimal amount)
        {
            try
            {
                // Get services
                var userService = new AdminUserService();
                var eventService = new EventService();
                var bookingService = new BookingService();

                // Get user details
                var users = await userService.GetAllUsersWithStatsAsync();
                var user = users?.Find(u => u.UserId == userId);

                if (user == null)
                {
                    System.Diagnostics.Debug.WriteLine($"User not found: {userId}");
                    return;
                }

                // Get event details
                var evt = await eventService.GetEventByIdAsync(eventId);

                if (evt == null)
                {
                    System.Diagnostics.Debug.WriteLine($"Event not found: {eventId}");
                    return;
                }

                // Generate QR Code with booking info
                string qrContent = $"EVENTEASE|{bookingId}|{eventId}|{userId}|{DateTime.Now:yyyyMMddHHmmss}";
                byte[] qrCode = null;

                try
                {
                    using (var qrGenerator = new QRCodeGenerator())
                    {
                        var qrCodeData = qrGenerator.CreateQrCode(qrContent, QRCodeGenerator.ECCLevel.Q);
                        using (var qrCode2 = new QRCode(qrCodeData))
                        {
                            using (var qrBitmap = qrCode2.GetGraphic(20))
                            {
                                using (var stream = new MemoryStream())
                                {
                                    qrBitmap.Save(stream, ImageFormat.Png);
                                    qrCode = stream.ToArray();
                                }
                            }
                        }
                    }
                }
                catch (Exception qrEx)
                {
                    System.Diagnostics.Debug.WriteLine($"QR Code generation failed: {qrEx.Message}");
                }

                // Format seat numbers
                string seatNumbers = bookedSeats != null ? string.Join(", ", bookedSeats) : "";

                // Send email
                bool emailSent = await _emailService.SendBookingConfirmationAsync(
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

                if (emailSent)
                {
                    System.Diagnostics.Debug.WriteLine($"Confirmation email sent successfully to {user.Email}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to send email to {user.Email}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending booking confirmation: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }
    }
}