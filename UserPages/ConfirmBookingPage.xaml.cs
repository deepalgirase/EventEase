using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EventEase.Helpers;
using EventEase.Models;
using EventEase.Services;
using EventEase.UserPages;
using QRCoder;
using Bitmap = System.Drawing.Bitmap;
using BitmapImage = System.Windows.Media.Imaging.BitmapImage;
using Border = System.Windows.Controls.Border;
using Color = System.Windows.Media.Color;
using Image = System.Windows.Controls.Image;

namespace EventEase
{
    public partial class ConfirmBookingPage : Window
    {
        private int _bookingId;
        private int _eventId;
        private Booking _booking;
        private Event _event;
        private List<string> _bookedSeats;
        private readonly BookingService _bookingService;
        private readonly EventService _eventService;

        public ConfirmBookingPage(int bookingId)
        {
            InitializeComponent();
            _bookingId = bookingId;
            _bookingService = new BookingService();
            _eventService = new EventService();

            Loaded += async (s, e) =>
            {
                await LoadBookingDetails();
                LoadUserSession();
                GenerateQRCode();

                // Send confirmation email after booking is loaded
                await SendConfirmationEmail();
            };
        }

        // Load booking details from database
        private async System.Threading.Tasks.Task LoadBookingDetails()
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;

                _booking = await _bookingService.GetBookingByIdAsync(_bookingId);

                if (_booking != null)
                {
                    _eventId = _booking.EventId;
                    _event = await _eventService.GetEventByIdAsync(_eventId);
                    _bookedSeats = await _bookingService.GetBookingSeatsAsync(_bookingId);

                    DisplayBookingInfo();
                }
                else
                {
                    MessageBox.Show($"Booking details not found for ID: {_bookingId}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading booking details: {ex.Message}");
                MessageBox.Show($"Error loading booking details: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        // Load user session and display email in header
        private void LoadUserSession()
        {
            try
            {
                var userSession = SessionManager.GetCurrentUserSession();
                if (userSession != null)
                {
                    lblEmail.Text = userSession.Email;
                }
                else
                {
                    lblEmail.Text = "Guest";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading session: {ex.Message}");
                lblEmail.Text = "Guest";
            }
        }

        // Display booking information in the UI
        private void DisplayBookingInfo()
        {
            try
            {
                // Display Booking ID
                string formattedBookingId = $"BX{_bookingId}";
                txtBookingId.Text = formattedBookingId;

                // Display Event Details
                if (_event != null)
                {
                    txtEventName.Text = _event.EventName;
                    txtCategory.Text = _event.Category ?? "General";

                    try
                    {
                        txtDate.Text = $" {_event.EventDate:dddd, MMMM d, yyyy}";

                        // Fix time formatting
                        DateTime time = DateTime.Today.Add(_event.EventTime);
                        txtTime.Text = $" {time:hh:mm tt}";
                    }
                    catch
                    {
                        txtDate.Text = " Date not available";
                        txtTime.Text = " Time not available";
                    }

                    txtVenue.Text = $" {_event.Venue}";
                }

                // Display Seats
                if (_bookedSeats != null && _bookedSeats.Count > 0)
                {
                    SeatsPanel.Children.Clear();

                    foreach (var seat in _bookedSeats)
                    {
                        Border seatBadge = new Border
                        {
                            Background = new SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#E5E7EB")),
                            CornerRadius = new CornerRadius(10),
                            Padding = new Thickness(12, 6, 12, 6),
                            Margin = new Thickness(0, 0, 8, 8)
                        };

                        TextBlock seatText = new TextBlock
                        {
                            Text = $"Seat {seat}",
                            FontWeight = FontWeights.SemiBold,
                            HorizontalAlignment = HorizontalAlignment.Center
                        };

                        seatBadge.Child = seatText;
                        SeatsPanel.Children.Add(seatBadge);
                    }
                }

                // Display Total Amount
                if (_booking != null && _booking.Payment != null)
                {
                    txtTotalAmount.Text = $"₹{_booking.Payment.Amount:N0}";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error displaying booking info: {ex.Message}");
            }
        }

        /// <summary>
        /// Generate QR Code for booking entry
        /// When scanned, it will show "Entry Successful" message
        /// </summary>
        private void GenerateQRCode()
        {
            try
            {
                // Create QR code content with booking information
                // Format: BOOKING|EVENT|SEATS|TIMESTAMP
                string seatsList = _bookedSeats != null ? string.Join(",", _bookedSeats) : "";

                string qrContent = $"EVENTEASE-BOOKING|{_bookingId}|{_event?.EventName}|{seatsList}|{DateTime.Now:yyyyMMddHHmmss}";

                // Create QR code generator
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                {
                    // Generate QR code data
                    QRCodeData qrCodeData = qrGenerator.CreateQrCode(qrContent, QRCodeGenerator.ECCLevel.Q);

                    // Create QR code as Bitmap
                    using (QRCode qrCode = new QRCode(qrCodeData))
                    {
                        // Generate QR code image (20 pixels per module)
                        using (Bitmap qrBitmap = qrCode.GetGraphic(20))
                        {
                            // Convert Bitmap to BitmapImage for WPF
                            BitmapImage bitmapImage = ConvertBitmapToBitmapImage(qrBitmap);

                            // Find the Border that contains the QR code placeholder
                            // Look for the border with height 200 (QR code container)
                            var qrBorder = FindQRCodeContainer();

                            if (qrBorder != null)
                            {
                                // Clear existing content
                                qrBorder.Child = null;

                                // Create Image control and set source
                                Image qrImage = new Image
                                {
                                    Source = bitmapImage,
                                    Stretch = Stretch.Uniform,
                                    Margin = new Thickness(10)
                                };

                                // Set the image as the border's child
                                qrBorder.Child = qrImage;
                            }
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine("QR Code generated successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error generating QR code: {ex.Message}");
            }
        }

        /// <summary>
        /// Find the QR code container border in the visual tree
        /// </summary>
        private Border FindQRCodeContainer()
        {
            // Look for the right column stack panel
            var rightColumn = FindVisualChild<StackPanel>(this, sp => sp.Name == "RightColumn");
            if (rightColumn == null) return null;

            // Look for the QR Code card border
            foreach (var child in rightColumn.Children)
            {
                if (child is Border border)
                {
                    // Check if this border contains QR code content
                    if (border.Child is StackPanel stack)
                    {
                        foreach (var stackChild in stack.Children)
                        {
                            if (stackChild is TextBlock text && text.Text == "📱 Entry QR Code")
                            {
                                // Found QR Code card, now find the inner border for QR image
                                foreach (var innerChild in stack.Children)
                                {
                                    if (innerChild is Border innerBorder && innerBorder.Height == 200)
                                    {
                                        return innerBorder;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            return null;
        }

        // added recently
        // Helper method to format seat badges
        private string GetSeatBadges(string seatNumbers)
        {
            try
            {
                if (string.IsNullOrEmpty(seatNumbers))
                    return "No seats assigned";

                // Handle different possible formats
                string[] seats;
                if (seatNumbers.Contains(','))
                {
                    seats = seatNumbers.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                }
                else if (seatNumbers.Contains(' '))
                {
                    seats = seatNumbers.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                }
                else
                {
                    seats = new[] { seatNumbers };
                }

                string badges = "";
                foreach (var seat in seats)
                {
                    string trimmedSeat = seat.Trim();
                    if (!string.IsNullOrEmpty(trimmedSeat))
                    {
                        badges += $"<span class='seat-badge'>{trimmedSeat}</span> ";
                    }
                }

                return string.IsNullOrEmpty(badges) ? "No seats assigned" : badges;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetSeatBadges: {ex.Message}");
                return seatNumbers ?? "Seats information unavailable";
            }
        }


        /// <summary>
        /// Convert System.Drawing.Bitmap to WPF BitmapImage
        /// </summary>
        private BitmapImage ConvertBitmapToBitmapImage(Bitmap bitmap)
        {
            using (MemoryStream memory = new MemoryStream())
            {
                // Save bitmap to memory stream as PNG
                bitmap.Save(memory, ImageFormat.Png);
                memory.Position = 0;

                // Create BitmapImage from memory stream
                BitmapImage bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memory;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                bitmapImage.Freeze(); // Allow cross-thread access

                return bitmapImage;
            }
        }

        /// <summary>
        /// Helper method to find a child of a specific type in the visual tree
        /// </summary>
        private T FindVisualChild<T>(DependencyObject parent, Func<T, bool> predicate = null) where T : DependencyObject
        {
            if (parent == null) return null;

            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild && (predicate == null || predicate(typedChild)))
                    return typedChild;

                var childOfChild = FindVisualChild(child, predicate);
                if (childOfChild != null)
                    return childOfChild;
            }
            return null;
        }

        // Navigation Handlers
        private void btnEvents_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                UserHome home = new UserHome();
                home.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error navigating to Home: {ex.Message}");
            }
        }

        private void btnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                MyBookings myBookings = new MyBookings();
                myBookings.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error navigating to MyBookings: {ex.Message}");
            }
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SessionManager.ClearCurrentSession();
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error during logout: {ex.Message}");
                MessageBox.Show("Error during logout", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Download Handlers
        private void DownloadPDF_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Create a print dialog
                PrintDialog printDialog = new PrintDialog();

                if (printDialog.ShowDialog() == true)
                {
                    // Print the current window
                    printDialog.PrintVisual(this, "Booking Confirmation");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error printing: {ex.Message}", "Print Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PrintTicket_Click(object sender, RoutedEventArgs e)
        {
            DownloadPDF_Click(sender, e);
        }

        //private async void EmailTicket_Click(object sender, RoutedEventArgs e)
        //{
        //    try
        //    {
        //        Mouse.OverrideCursor = Cursors.Wait;

        //        string seats = _bookedSeats != null ? string.Join(", ", _bookedSeats) : "";

        //        // Format the time properly
        //        string formattedTime = "";
        //        if (_event?.EventTime != null)
        //        {
        //            DateTime time = DateTime.Today.Add(_event.EventTime);
        //            formattedTime = time.ToString("h:mm tt");
        //        }

        //        // Send email via SMTP
        //        var emailService = new EmailService();

        //        // Generate QR code for 
        //        string qrContent = $"EVENTEASE|{_bookingId}|{_eventId}|{SessionManager.GetCurrentUserSession()?.UserID}|{DateTime.Now:yyyyMMddHHmmss}";
        //        byte[] qrCode = null;

        //        try
        //        {
        //            using (var qrGenerator = new QRCoder.QRCodeGenerator())
        //            {
        //                var qrCodeData = qrGenerator.CreateQrCode(qrContent, QRCoder.QRCodeGenerator.ECCLevel.Q);
        //                using (var qrCode2 = new QRCoder.QRCode(qrCodeData))
        //                {
        //                    using (var qrBitmap = qrCode2.GetGraphic(20))
        //                    {
        //                        using (var stream = new System.IO.MemoryStream())
        //                        {
        //                            qrBitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
        //                            qrCode = stream.ToArray();
        //                        }
        //                    }
        //                }
        //            }
        //        }
        //        catch (Exception qrEx)
        //        {
        //            System.Diagnostics.Debug.WriteLine($"QR Code generation failed: {qrEx.Message}");
        //        }

        //        bool emailSent = await emailService.SendBookingConfirmationAsync(
        //            toEmail: lblEmail.Text,
        //            toName: SessionManager.GetCurrentUserSession()?.FullName ?? "Valued Customer",
        //            eventName: _event?.EventName ?? "Event",
        //            eventDate: _event?.EventDate ?? DateTime.Now,
        //            eventTime: _event?.EventTime ?? TimeSpan.Zero,
        //            venue: _event?.Venue ?? "Venue",
        //            seatNumbers: seats,
        //            bookingId: _bookingId,
        //            paymentStatus: "Success",
        //            qrCodeImage: qrCode
        //        );

        //        if (emailSent)
        //        {
        //            MessageBox.Show("Email sent successfully! Please check your inbox.", "Success",
        //                MessageBoxButton.OK, MessageBoxImage.Information);
        //        }
        //        else
        //        {
        //            // Fallback to mailto if SMTP fails
        //            string emailBody = $@"Booking Confirmation - EventEase
        //                Booking ID: BX{_bookingId}
        //                Event: {_event?.EventName}
        //                Date: {_event?.EventDate:dddd, MMMM d, yyyy}
        //                Time: {formattedTime}
        //                Venue: {_event?.Venue}
        //                Seats: {seats}
        //                Total Amount: ₹{_booking?.Payment?.Amount:N0}

        //                Thank you for booking with EventEase!";

        //            string mailto = $"mailto:?subject=Booking Confirmation - BX{_bookingId}&body={Uri.EscapeDataString(emailBody)}";
        //            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        //            {
        //                FileName = mailto,
        //                UseShellExecute = true
        //            });
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show($"Error sending email: {ex.Message}", "Email Error",
        //            MessageBoxButton.OK, MessageBoxImage.Error);
        //    }
        //    finally
        //    {
        //        Mouse.OverrideCursor = null;
        //    }
        //}


        private async void EmailTicket_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;

                string seats = _bookedSeats != null ? string.Join(", ", _bookedSeats) : "";
                System.Diagnostics.Debug.WriteLine($"Seats string being sent: '{seats}'");

                // Format the time properly
                string formattedTime = "";
                if (_event?.EventTime != null)
                {
                    DateTime time = DateTime.Today.Add(_event.EventTime);
                    formattedTime = time.ToString("h:mm tt");
                }

                // Send email via SMTP
                var emailService = new EmailService();

                // Generate QR code
                string qrContent = $"EVENTEASE|{_bookingId}|{_eventId}|{SessionManager.GetCurrentUserSession()?.UserID}|{DateTime.Now:yyyyMMddHHmmss}";
                byte[] qrCode = null;

                try
                {
                    using (var qrGenerator = new QRCoder.QRCodeGenerator())
                    {
                        var qrCodeData = qrGenerator.CreateQrCode(qrContent, QRCoder.QRCodeGenerator.ECCLevel.Q);
                        using (var qrCode2 = new QRCoder.QRCode(qrCodeData))
                        {
                            using (var qrBitmap = qrCode2.GetGraphic(20))
                            {
                                using (var stream = new System.IO.MemoryStream())
                                {
                                    qrBitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                                    qrCode = stream.ToArray();
                                }
                            }
                        }
                    }
                    System.Diagnostics.Debug.WriteLine("QR Code generated successfully");
                }
                catch (Exception qrEx)
                {
                    System.Diagnostics.Debug.WriteLine($"QR Code generation failed: {qrEx.Message}");
                }

                bool emailSent = false;

                try
                {
                    emailSent = await emailService.SendBookingConfirmationAsync(
                        toEmail: lblEmail.Text,
                        toName: SessionManager.GetCurrentUserSession()?.FullName ?? "Valued Customer",
                        eventName: _event?.EventName ?? "Event",
                        eventDate: _event?.EventDate ?? DateTime.Now,
                        eventTime: _event?.EventTime ?? TimeSpan.Zero,
                        venue: _event?.Venue ?? "Venue",
                        seatNumbers: seats,
                        bookingId: _bookingId,
                        paymentStatus: "Success",
                        qrCodeImage: qrCode
                    );
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Exception in SendBookingConfirmationAsync: {ex}");
                    MessageBox.Show($"Error sending email: {ex.Message}", "Email Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (emailSent)
                {
                    MessageBox.Show("Email sent successfully! Please check your inbox.", "Success",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Fallback to mailto
                    string emailBody = $@"Booking Confirmation - EventEase
                        Booking ID: BX{_bookingId}
                        Event: {_event?.EventName}
                        Date: {_event?.EventDate:dddd, MMMM d, yyyy}
                        Time: {formattedTime}
                        Venue: {_event?.Venue}
                        Seats: {seats}
                        Total Amount: ₹{_booking?.Payment?.Amount:N0}

                        Thank you for booking with EventEase!";

                    string mailto = $"mailto:?subject=Booking Confirmation - BX{_bookingId}&body={Uri.EscapeDataString(emailBody)}";
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = mailto,
                        UseShellExecute = true
                    });

                    MessageBox.Show("Could not send email automatically. Your default email client has been opened.",
                        "Email Client Opened", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in EmailTicket_Click: {ex.Message}");
                MessageBox.Show($"Error sending email: {ex.Message}", "Email Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }


        // Add this new method to send email
        private async System.Threading.Tasks.Task SendConfirmationEmail()
        {
            try
            {
                if (_booking != null && _event != null && _bookedSeats != null)
                {
                    var userSession = SessionManager.GetCurrentUserSession();
                    if (userSession != null)
                    {
                        await EmailHelper.SendBookingConfirmationEmail(
                            _bookingId,
                            userSession.UserID,
                            _eventId,
                            _bookedSeats,
                            _booking.Payment?.Amount ?? 0
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error sending confirmation email: {ex.Message}");
                // Don't show error to user - email failure shouldn't disrupt the booking experience
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SessionManager.UpdateLastActivity();
        }
    }
}