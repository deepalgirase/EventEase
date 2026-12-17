using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using System.Windows.Media;
using EventEase.Models;
using EventEase.Services;
using EventEase.UserPages;

namespace EventEase
{
    public partial class PaymentPage : Window
    {
        private readonly int _eventId;
        private Event _event;
        private readonly List<SelectedSeatModel> _selectedSeats;
        private readonly decimal _totalAmount;
        private readonly EventService _eventService;
        private readonly BookingService _bookingService;

        // Constructor receives event ID, selected seats, and total amount from previous page
        public PaymentPage(int eventId, List<SelectedSeatModel> selectedSeats, decimal totalAmount)
        {
            InitializeComponent();
            _eventId = eventId;
            _selectedSeats = selectedSeats;
            _totalAmount = totalAmount;
            _eventService = new EventService();
            _bookingService = new BookingService();

            Loaded += async (s, e) =>
            {
                await LoadEventDetails();
                LoadUserSession();
                DisplayOrderSummary();
            };
        }
        // Load event details and display on UI
        private async System.Threading.Tasks.Task LoadEventDetails()
        {
            try
            {
                _event = await _eventService.GetEventByIdAsync(_eventId);
                if (_event != null)
                {
                    txtEventName.Text = _event.EventName;
                    txtVenue.Text = _event.Venue;

                    try
                    {
                        string formattedDate = _event.EventDate.ToString("dddd, MMMM d, yyyy");
                        string formattedTime = _event.EventTime.ToString(@"hh\:mm");
                        txtEventDateTime.Text = $"{formattedDate} • {formattedTime}";
                    }
                    catch
                    {
                        txtEventDateTime.Text = "Date not available";
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading event: {ex.Message}");
                MessageBox.Show($"Error loading event details: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DisplayOrderSummary()
        {
            try
            {
                // Display selected seats
                SelectedSeatsPanel.Children.Clear();
                foreach (var seat in _selectedSeats)
                {
                    Border seatBadge = new Border
                    {
                        Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EEF2FF")),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(8, 4, 8, 4),
                        Margin = new Thickness(0, 0, 8, 8)
                    };

                    TextBlock seatText = new TextBlock
                    {
                        Text = seat.SeatDisplay,
                        Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB")),
                        FontWeight = FontWeights.SemiBold
                    };

                    seatBadge.Child = seatText;
                    SelectedSeatsPanel.Children.Add(seatBadge);
                }

                // Update price breakdown
                int seatCount = _selectedSeats.Count;
                txtTicketsLabel.Text = $"Tickets ({seatCount})";

                decimal subtotal = _selectedSeats.Sum(s => s.Price);
                decimal serviceFee = subtotal * 0.05m; // 5% service fee
                decimal total = subtotal + serviceFee;

                txtSubtotal.Text = $"₹{subtotal:N0}";
                txtServiceFee.Text = $"₹{serviceFee:N0}";
                txtTotal.Text = $"₹{total:N0}";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error displaying order summary: {ex.Message}");
            }
        }
        // Load user session and display email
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
        // Simulated payment processing for demo purposes
        private void btnPayWithRazorpay_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                btnPayWithRazorpay.IsEnabled = false;
                btnPayWithRazorpay.Content = "Processing...";

                // SIMULATED PAYMENT FOR DEMO
                string simulatedPaymentId = "pay_" + Guid.NewGuid().ToString("N").Substring(0, 20);
                string simulatedOrderId = "order_" + Guid.NewGuid().ToString("N").Substring(0, 16);

                // Save booking to database with simulated payment details
                SaveBookingToDatabase(simulatedPaymentId, simulatedOrderId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing payment: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                btnPayWithRazorpay.IsEnabled = true;
                btnPayWithRazorpay.Content = "Pay with Razorpay";
            }
        }

        //  save booking to data base 

        private async void SaveBookingToDatabase(string paymentId, string orderId)
        {
            try
            {
                var userSession = SessionManager.GetCurrentUserSession();
                if (userSession == null)
                {
                    MessageBox.Show("Session expired. Please login again.", "Session Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    this.Close();
                    return;
                }

                int userId = userSession.UserID;

                // Calculate total with service fee
                decimal subtotal = _selectedSeats.Sum(s => s.Price);
                decimal totalWithFee = subtotal * 1.05m; // Including 5% service fee

                // Save to database using the updated BookingService
                int bookingId = await _bookingService.BookSeatsAsync(
                    _eventId,
                    userId,
                    _selectedSeats,
                    totalWithFee,
                    paymentId,
                    orderId,
                    "Razorpay (Test)"
                );

                // In SaveBookingToDatabase method, after successful booking:

                if (bookingId > 0)
                {
                    // Show success message
                    MessageBox.Show(
                        $"✅ BOOKING CONFIRMED!\n\n" +
                        $"Booking ID: {bookingId}\n" +
                        $"Payment ID: {paymentId}\n\n" +
                        $"Event: {txtEventName.Text}\n" +
                        $"Seats: {string.Join(", ", _selectedSeats.Select(s => s.SeatDisplay))}\n" +
                        $"Total: {txtTotal.Text}",
                        "Booking Successful",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    // Navigate to confirmation page with the actual booking ID from database
                    ConfirmBookingPage confirmPage = new ConfirmBookingPage(bookingId);
                    confirmPage.Show();
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Failed to save booking. Please try again or contact support.",
                        "Booking Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnPayWithRazorpay.IsEnabled = true;
                    btnPayWithRazorpay.Content = "Pay with Razorpay";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving booking: {ex.Message}");

                // Show more detailed error for debugging
                MessageBox.Show($"An error occurred while saving your booking.\n\nError: {ex.Message}\n\n" +
                                $"Payment was processed but booking could not be saved.\n" +
                                $"Please save this Payment ID: {paymentId} and contact support.",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);

                btnPayWithRazorpay.IsEnabled = true;
                btnPayWithRazorpay.Content = "Pay with Razorpay";
            }
        }

        // WebBrowser event handlers (kept for future integration)
        private void webBrowser_LoadCompleted(object sender, NavigationEventArgs e)
        {
            // For future real Razorpay integration
        }

        // Navigation Handlers
        private void btnEvents_Click(object sender, RoutedEventArgs e)
        {
            UserHome userHome = new UserHome();
            userHome.Show();
            this.Close();
        }

        private void btnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsUserLoggedIn())
            {
                MessageBox.Show("Please login to view your bookings.", "Login Required",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            
            MyBookings myBookings = new MyBookings();
            myBookings.Show();
            this.Close();
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("Are you sure you want to logout?", "Logout",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                SessionManager.ClearCurrentSession();
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
        }

        private void BackToSeats_Click(object sender, MouseButtonEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to go back? Your seat selection will not be preserved.",
                "Go Back",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                BookingWindow bookingWindow = new BookingWindow(_eventId);
                bookingWindow.Show();
                this.Close();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SessionManager.UpdateLastActivity();
        }
    }
}