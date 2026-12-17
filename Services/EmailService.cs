using System;
using System.IO;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MimeKit;
using EventEase.Models;

namespace EventEase.Services
{
    public class EmailService
    {
        private readonly string _smtpServer;
        private readonly int _smtpPort;
        private readonly string _smtpUsername;
        private readonly string _smtpPassword;
        private readonly string _fromEmail;
        private readonly string _fromName;

        public EmailService()
        {
            _smtpServer = EmailSettings.SmtpServer;
            _smtpPort = EmailSettings.SmtpPort;
            _smtpUsername = EmailSettings.SmtpUsername;
            _smtpPassword = EmailSettings.SmtpPassword;
            _fromEmail = EmailSettings.FromEmail;
            _fromName = EmailSettings.FromName;
        }

        // Send email method
        //private async Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlBody)
        //{
        //    try
        //    {
        //        var message = new MimeMessage();
        //        message.From.Add(new MailboxAddress(_fromName, _fromEmail));
        //        message.To.Add(new MailboxAddress(toName, toEmail));
        //        message.Subject = subject;

        //        var bodyBuilder = new BodyBuilder
        //        {
        //            HtmlBody = htmlBody
        //        };
        //        message.Body = bodyBuilder.ToMessageBody();

        //        using (var client = new SmtpClient())
        //        {
        //            // For debugging
        //            client.ServerCertificateValidationCallback = (s, c, h, e) => true;

        //            await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);

        //            // Log connection success
        //            System.Diagnostics.Debug.WriteLine($"Connected to SMTP server: {_smtpServer}");

        //            await client.AuthenticateAsync(_smtpUsername, _smtpPassword);
        //            System.Diagnostics.Debug.WriteLine($"Authenticated successfully as: {_smtpUsername}");

        //            await client.SendAsync(message);
        //            System.Diagnostics.Debug.WriteLine($"Message sent successfully to {toEmail}");

        //            await client.DisconnectAsync(true);
        //        }

        //        System.Diagnostics.Debug.WriteLine($"Email sent successfully to {toEmail}");
        //        return true;
        //    }
        //    catch (MailKit.Security.AuthenticationException authEx)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"Authentication error: {authEx.Message}");
        //        System.Diagnostics.Debug.WriteLine($"Username: {_smtpUsername}");
        //        System.Diagnostics.Debug.WriteLine($"Server: {_smtpServer}:{_smtpPort}");
        //        return false;
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"Error sending email: {ex.Message}");
        //        System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
        //        return false;
        //    }
        //}


        private async Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            try
            {
                // ADD THIS DEBUGGING
                System.Diagnostics.Debug.WriteLine($"=== EMAIL SENDING ATTEMPT ===");
                System.Diagnostics.Debug.WriteLine($"To: {toEmail}");
                System.Diagnostics.Debug.WriteLine($"Subject: {subject}");
                System.Diagnostics.Debug.WriteLine($"SMTP Server: {_smtpServer}");
                System.Diagnostics.Debug.WriteLine($"SMTP Port: {_smtpPort}");
                System.Diagnostics.Debug.WriteLine($"SMTP Username: {_smtpUsername}");
                System.Diagnostics.Debug.WriteLine($"From: {_fromEmail}");
                System.Diagnostics.Debug.WriteLine($"HTML Body Length: {htmlBody?.Length ?? 0}");

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_fromName, _fromEmail));
                message.To.Add(new MailboxAddress(toName, toEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder
                {
                    HtmlBody = htmlBody
                };
                message.Body = bodyBuilder.ToMessageBody();

                using (var client = new SmtpClient())
                {
                    // For debugging
                    client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                    System.Diagnostics.Debug.WriteLine("Attempting to connect to SMTP server...");
                    await client.ConnectAsync(_smtpServer, _smtpPort, MailKit.Security.SecureSocketOptions.StartTls);
                    System.Diagnostics.Debug.WriteLine($"Connected to SMTP server: {_smtpServer}");

                    System.Diagnostics.Debug.WriteLine("Attempting to authenticate...");
                    await client.AuthenticateAsync(_smtpUsername, _smtpPassword);
                    System.Diagnostics.Debug.WriteLine($"Authenticated successfully as: {_smtpUsername}");

                    System.Diagnostics.Debug.WriteLine("Attempting to send message...");
                    await client.SendAsync(message);
                    System.Diagnostics.Debug.WriteLine($"Message sent successfully to {toEmail}");

                    await client.DisconnectAsync(true);
                }

                System.Diagnostics.Debug.WriteLine($"Email sent successfully to {toEmail}");
                return true;
            }
            catch (MailKit.Security.AuthenticationException authEx)
            {
                System.Diagnostics.Debug.WriteLine($"=== AUTHENTICATION ERROR ===");
                System.Diagnostics.Debug.WriteLine($"Authentication error: {authEx.Message}");
                System.Diagnostics.Debug.WriteLine($"Username: {_smtpUsername}");
                System.Diagnostics.Debug.WriteLine($"Server: {_smtpServer}:{_smtpPort}");
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"=== GENERAL ERROR ===");
                System.Diagnostics.Debug.WriteLine($"Error sending email: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        //// 1️⃣ Booking Confirmation Email
        public async Task<bool> SendBookingConfirmationAsync(string toEmail, string toName,
            string eventName, DateTime eventDate, TimeSpan eventTime, string venue,
            string seatNumbers, int bookingId, string paymentStatus, byte[] qrCodeImage = null)
        {
            try
            {
                string subject = $"🎟️ Booking Confirmed - {eventName}";

                string formattedDate = eventDate.ToString("dddd, MMMM d, yyyy");
                //string formattedTime = eventTime.ToString(@"hh\:mm tt");

                // With this:
                string formattedTime;
                try
                {
                    // Create a DateTime from today + the TimeSpan to format with AM/PM
                    DateTime time = DateTime.Today.Add(eventTime);
                    formattedTime = time.ToString("h:mm tt");
                }
                catch
                {
                    // Fallback to simple TimeSpan formatting if the above fails
                    formattedTime = eventTime.ToString(@"hh\:mm");
                }

                // Format booking ID as a simple string
                string formattedBookingId = $"BKG{bookingId:00000}";

                string qrCodeHtml = "";
                if (qrCodeImage != null && qrCodeImage.Length > 0)
                {
                    string base64Image = Convert.ToBase64String(qrCodeImage);
                    qrCodeHtml = $@"
            <div style='text-align: center; margin: 20px 0;'>
                <h3 style='color: #333;'>Your Entry QR Code</h3>
                <img src='data:image/png;base64,{base64Image}' 
                     style='width: 200px; height: 200px; border: 2px solid #9333EA; border-radius: 10px; padding: 10px;'/>
                <p style='color: #666; font-size: 12px;'>Show this QR code at the venue entrance</p>
            </div>";
                }

                // Get seat badges safely
                string seatBadges = GetSeatBadges(seatNumbers);

                string htmlBody = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset='UTF-8'>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: linear-gradient(135deg, #9333EA 0%, #6B21A8 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                    .booking-details {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .detail-row {{ display: flex; justify-content: space-between; margin: 10px 0; }}
                    .label {{ font-weight: bold; color: #666; }}
                    .value {{ color: #9333EA; font-weight: bold; }}
                    .seat-badge {{ display: inline-block; background: #9333EA; color: white; padding: 5px 10px; border-radius: 5px; margin: 2px; }}
                    .footer {{ text-align: center; margin-top: 30px; color: #666; font-size: 12px; }}
                    .button {{ background: #9333EA; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block; margin: 20px 0; }}
                </style>
            </head>
            <body>
            <div class='container'>
                <div class='header'>
                    <h1>🎟️ Booking Confirmed!</h1>
                    <p>Thank you for choosing EventEase</p>
                </div>
                <div class='content'>
                    <h2>Hello {toName},</h2>
                    <p>Your booking has been confirmed successfully. Get ready for an amazing experience!</p>
            
                    <div class='booking-details'>
                        <h3 style='color: #9333EA; margin-top: 0;'>Event Details</h3>
                        <div class='detail-row'>
                            <span class='label'>Event:</span>
                            <span class='value'>{System.Net.WebUtility.HtmlEncode(eventName)}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='label'>Date:</span>
                            <span class='value'>{formattedDate}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='label'>Time:</span>
                            <span class='value'>{formattedTime}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='label'>Venue:</span>
                            <span class='value'>{System.Net.WebUtility.HtmlEncode(venue)}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='label'>Booking ID:</span>
                            <span class='value'>{formattedBookingId}</span>
                        </div>
                        <div class='detail-row'>
                            <span class='label'>Payment Status:</span>
                            <span class='value' style='color: #10B981;'>{paymentStatus}</span>
                        </div>
                    </div>

                    <div class='booking-details'>
                        <h3 style='color: #9333EA; margin-top: 0;'>Your Seats</h3>
                        <div style='text-align: center;'>
                            {seatBadges}
                        </div>
                    </div>

                    {qrCodeHtml}

                    <div style='text-align: center;'>
                        <a href='{EmailSettings.BaseUrl}/MyBookings' class='button'>View My Bookings</a>
                    </div>

                    <div class='footer'>
                        <p>© 2024 EventEase. All rights reserved.</p>
                        <p>Need help? Contact us at support@eventease.com</p>
                    </div>
                </div>
            </div>
         </body>
        </html>";

                return await SendEmailAsync(toEmail, toName, subject, htmlBody);
            }
            catch (FormatException formatEx)
            {
                System.Diagnostics.Debug.WriteLine($"Format error in SendBookingConfirmationAsync: {formatEx.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {formatEx.StackTrace}");
                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in SendBookingConfirmationAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }


        // Helper method to format seat badges
        private string GetSeatBadges(string seatNumbers)
        {
            if (string.IsNullOrEmpty(seatNumbers))
                return "No seats assigned";

            var seats = seatNumbers.Split(',');
            string badges = "";
            foreach (var seat in seats)
            {
                badges += $"<span class='seat-badge'>{seat.Trim()}</span> ";
            }
            return badges;
        }

        // 2️⃣ Payment Failure Email
        public async Task<bool> SendPaymentFailureAsync(string toEmail, string toName,
            string eventName, string transactionRef, string reason, int eventId)
        {
            string subject = $"❌ Payment Failed - {eventName}";

            string htmlBody = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #DC2626; color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                    .details {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                    .button {{ background: #9333EA; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block; margin: 20px 0; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>❌ Payment Failed</h1>
                    </div>
                    <div class='content'>
                        <h2>Hello {toName},</h2>
                        <p>We couldn't process your payment for <strong>{eventName}</strong>.</p>
                        
                        <div class='details'>
                            <p><strong>Transaction Reference:</strong> {transactionRef}</p>
                            <p><strong>Reason:</strong> {reason}</p>
                        </div>
                        
                        <div style='text-align: center;'>
                            <a href='{EmailSettings.BaseUrl}/Booking?eventId={eventId}' class='button'>Try Booking Again</a>
                        </div>
                        
                        <p>If you continue to face issues, please contact our support team.</p>
                        
                        <div style='margin-top: 30px; text-align: center; color: #666; font-size: 12px;'>
                            <p>© 2024 EventEase. All rights reserved.</p>
                        </div>
                    </div>
                </div>
            </body>
            </html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlBody);
        }

        // 3️⃣ Event Reminder Email (24 hours before)
        public async Task<bool> SendEventReminderAsync(string toEmail, string toName, string eventName, DateTime eventDate, TimeSpan eventTime, string venue, string seatNumbers, int eventId)
        {
                string subject = $"⏰ Reminder: {eventName} Tomorrow!";

                string formattedDate = eventDate.ToString("dddd, MMMM d, yyyy");
                string formattedTime = eventTime.ToString(@"hh\:mm tt");
                
                string htmlBody = $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <style>
                        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                        .header {{ background: linear-gradient(135deg, #F59E0B 0%, #D97706 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                        .details {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                        .map-link {{ background: #f0f0f0; padding: 15px; border-radius: 8px; text-align: center; margin: 20px 0; }}
                        .google-calendar {{ background: #1E3A8A; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px; display: inline-block; }}
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='header'>
                            <h1>⏰ Event Reminder</h1>
                            <p>Your event is tomorrow!</p>
                        </div>
                        <div class='content'>
                            <h2>Hello {toName},</h2>
                            <p>This is a friendly reminder that <strong>{eventName}</strong> is happening tomorrow!</p>
                        
                            <div class='details'>
                                <p><strong>Date:</strong> {formattedDate}</p>
                                <p><strong>Time:</strong> {formattedTime}</p>
                                <p><strong>Venue:</strong> {venue}</p>
                                <p><strong>Your Seats:</strong> {seatNumbers}</p>
                            </div>

                            <div style='text-align: center; margin: 20px 0;'>
                                <a href='{GetGoogleCalendarLink(eventName, eventDate, eventTime, venue)}' 
                                   target='_blank' class='google-calendar'>➕ Add to Google Calendar</a>
                            </div>

                            <p style='font-size: 14px; color: #666;'>Please arrive at least 30 minutes before the event start time.</p>
                        </div>
                    </div>
                </body>
                </html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlBody);
        }
        //====================================================================================================================
        // Helper to create Google Calendar link
        // ===================================================================================================================
        
        private string GetGoogleCalendarLink(string eventName, DateTime eventDate, TimeSpan eventTime, string venue)
        {
            try
            {
                DateTime startTime = eventDate.Date.Add(eventTime);
                DateTime endTime = startTime.AddHours(3); // Assuming 3-hour event

                string start = startTime.ToString("yyyyMMdd'T'HHmmss");
                string end = endTime.ToString("yyyyMMdd'T'HHmmss");

                string encodedEventName = Uri.EscapeDataString(eventName ?? "Event");
                string encodedVenue = Uri.EscapeDataString(venue ?? "Venue");
                string encodedDetails = Uri.EscapeDataString("Event booked via EventEase");

                string url = $"https://www.google.com/calendar/render?action=TEMPLATE&text={encodedEventName}&dates={start}/{end}&details={encodedDetails}&location={encodedVenue}";

                // Return the URL as-is - no need to escape further
                return url;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error creating calendar link: {ex.Message}");
                return "#";
            }
        }

        // 4️⃣ Ticket Cancellation Email
        // 4️⃣ Ticket Cancellation Email
        public async Task<bool> SendCancellationConfirmationAsync(string toEmail, string toName,
            string eventName, int bookingId, string refundStatus, string refundTimeline)
        {
            try
            {
                string subject = $"❌ Booking Cancelled - {eventName}";

                // Format booking ID
                string formattedBookingId = $"BKG{bookingId:00000}";

                string htmlBody = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <style>
                            body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                            .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                            .header {{ background: #6B7280; color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                            .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                            .refund-info {{ background: #FEE2E2; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                        </style>
                    </head>
                    <body>
                        <div class='container'>
                            <div class='header'>
                                <h1>❌ Booking Cancelled</h1>
                            </div>
                            <div class='content'>
                                <h2>Hello {toName},</h2>
                                <p>Your booking for <strong>{eventName}</strong> has been cancelled successfully.</p>
            
                                <p><strong>Booking ID:</strong> {formattedBookingId}</p>
            
                                <div class='refund-info'>
                                    <p><strong>Refund Status:</strong> {refundStatus}</p>
                                    <p><strong>Refund Timeline:</strong> {refundTimeline}</p>
                                </div>
            
                                <p>We hope to see you at future events!</p>
                            </div>
                        </div>
                    </body>
                    </html>";

                return await SendEmailAsync(toEmail, toName, subject, htmlBody);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in SendCancellationConfirmationAsync: {ex.Message}");
                return false;
            }
        }

        // 5️⃣ Event Update Notification
        public async Task<bool> SendEventUpdateAsync(string toEmail, string toName,
            string eventName, string changes, string newDetails)
        {
            string subject = $"📢 Event Update - {eventName}";

            string htmlBody = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: #F59E0B; color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                    .changes {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>📢 Event Update</h1>
                    </div>
                    <div class='content'>
                        <h2>Hello {toName},</h2>
                        <p>There's been an update to <strong>{eventName}</strong>.</p>
                        
                        <div class='changes'>
                            <p><strong>What changed:</strong> {changes}</p>
                            <p><strong>New details:</strong> {newDetails}</p>
                        </div>
                        
                        <p>We apologize for any inconvenience caused.</p>
                        
                        <div style='text-align: center; margin-top: 20px;'>
                            <a href='{EmailSettings.BaseUrl}/EventDetails?eventId={eventName}' style='background: #9333EA; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px;'>View Event</a>
                        </div>
                    </div>
                </div>
            </body>
            </html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlBody);
        }

        // 6️⃣ New Event Announcement
        public async Task<bool> SendNewEventAnnouncementAsync(string toEmail, string toName,
            string eventName, string eventPoster, string earlyBirdPrice, string regularPrice, int eventId)
        {
            string subject = $"🎉 New Event Alert: {eventName}";

            string htmlBody = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: linear-gradient(135deg, #10B981 0%, #059669 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                    .pricing {{ display: flex; justify-content: center; gap: 20px; margin: 20px 0; }}
                    .price-card {{ background: white; padding: 20px; border-radius: 8px; text-align: center; flex: 1; }}
                    .early-bird {{ border: 2px solid #10B981; }}
                    .button {{ background: #9333EA; color: white; padding: 15px 40px; text-decoration: none; border-radius: 5px; display: inline-block; margin: 20px 0; font-size: 18px; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>🎉 New Event Alert!</h1>
                    </div>
                    <div class='content'>
                        <h2>Hello {toName},</h2>
                        <p>We're excited to announce a new event: <strong>{eventName}</strong>!</p>
                        
                        <div style='text-align: center; margin: 20px 0;'>
                            <img src='{eventPoster}' alt='{eventName}' style='max-width: 100%; border-radius: 10px;'/>
                        </div>
                        
                        <div class='pricing'>
                            <div class='price-card early-bird'>
                                <h3 style='color: #10B981;'>Early Bird</h3>
                                <p style='font-size: 24px; font-weight: bold;'>{earlyBirdPrice}</p>
                            </div>
                            <div class='price-card'>
                                <h3 style='color: #666;'>Regular</h3>
                                <p style='font-size: 24px; font-weight: bold;'>{regularPrice}</p>
                            </div>
                        </div>
                        
                        <div style='text-align: center;'>
                            <a href='{EmailSettings.BaseUrl}/EventDetails?eventId={eventId}' class='button'>Book Now</a>
                        </div>
                        
                        <p style='text-align: center;'>Hurry! Early bird tickets are limited.</p>
                    </div>
                </div>
            </body>
            </html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlBody);
        }

        // 7️⃣ Welcome Email
        public async Task<bool> SendWelcomeEmailAsync(string toEmail, string toName)
        {
            string subject = $"👋 Welcome to EventEase, {toName}!";

            string htmlBody = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <style>
                    body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
                    .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
                    .header {{ background: linear-gradient(135deg, #9333EA 0%, #6B21A8 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
                    .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
                    .features {{ display: flex; flex-wrap: wrap; gap: 10px; margin: 20px 0; }}
                    .feature {{ background: white; padding: 15px; border-radius: 8px; flex: 1 1 40%; }}
                    .button {{ background: #9333EA; color: white; padding: 12px 30px; text-decoration: none; border-radius: 5px; display: inline-block; margin: 20px 0; }}
                </style>
            </head>
            <body>
                <div class='container'>
                    <div class='header'>
                        <h1>👋 Welcome to EventEase!</h1>
                    </div>
                    <div class='content'>
                        <h2>Hello {toName},</h2>
                        <p>Thank you for joining EventEase! We're excited to help you discover amazing events.</p>
                        
                        <div class='features'>
                            <div class='feature'>🎟️ Book tickets easily</div>
                            <div class='feature'>📱 Digital tickets</div>
                            <div class='feature'>⏰ Event reminders</div>
                            <div class='feature'>💳 Secure payments</div>
                        </div>
                        
                        <div style='text-align: center;'>
                            <a href='{EmailSettings.BaseUrl}' class='button'>Explore Events</a>
                        </div>
                        
                        <p style='margin-top: 30px;'>Start exploring events near you!</p>
                    </div>
                </div>
            </body>
            </html>";

            return await SendEmailAsync(toEmail, toName, subject, htmlBody);
        }
    }
}