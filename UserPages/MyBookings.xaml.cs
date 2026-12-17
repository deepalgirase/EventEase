using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EventEase.Models;
using EventEase.Services;

namespace EventEase.UserPages
{
    public partial class MyBookings : Window
    {
        private readonly BookingService _bookingService;
        private readonly EventService _eventService;
        private List<UserBookingViewModel> _allBookings;
        private List<UserBookingViewModel> _upcomingBookings;
        private List<UserBookingViewModel> _pastBookings;
        private List<UserBookingViewModel> _cancelledBookings;
        private string _currentFilter = "Upcoming";

        public class UserBookingViewModel
        {
            public int BookingId { get; set; }
            public int EventId { get; set; }
            public string EventName { get; set; }
            public string Venue { get; set; }
            public DateTime EventDate { get; set; }
            public TimeSpan EventTime { get; set; }
            public DateTime EventDateTime => EventDate.Date + EventTime;
            public string FormattedDateTime => $"{EventDate:dddd, MMMM d, yyyy} • {(EventDate.Date + EventTime):h:mm tt}";  // do not chamge!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
            public List<string> Seats { get; set; }
            public string SeatsDisplay => Seats != null ? $"Seats: {string.Join(", ", Seats)}" : "";
            public decimal Amount { get; set; }
            public string AmountDisplay => $"₹{Amount:N0}";
            public string Status { get; set; }
            public string CancellationPolicy => GetCancellationPolicy(EventDate);
            public string PaymentId { get; set; }
            public string OrderId { get; set; }

            private static string GetCancellationPolicy(DateTime eventDate)
            {
                var daysUntilEvent = (eventDate - DateTime.Now).TotalDays;

                if (daysUntilEvent > 2)
                    return "100% refund available until 48 hours before event";
                else if (daysUntilEvent > 1)
                    return "50% refund available until 24 hours before event";
                else
                    return "No refund available within 24 hours of event";
            }
        }

        public MyBookings()
        {
            InitializeComponent();
            _bookingService = new BookingService();
            _eventService = new EventService();

            Loaded += async (s, e) =>
            {
                await LoadUserSession();
                await LoadUserBookings();
            };
        }

        private async System.Threading.Tasks.Task LoadUserSession()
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
                    MessageBox.Show("Please login to view your bookings.", "Session Required",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    UserHome home = new UserHome();
                    home.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading session: {ex.Message}");
                lblEmail.Text = "Guest";
            }
        }

        private async System.Threading.Tasks.Task LoadUserBookings()
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;

                var userSession = SessionManager.GetCurrentUserSession();
                if (userSession == null) return;

                // Get user's bookings from database
                var userBookings = await _bookingService.GetUserBookingsWithDetailsAsync(userSession.UserID);

                _allBookings = new List<UserBookingViewModel>();

                foreach (var booking in userBookings)
                {
                    // Get seats for this booking
                    var seats = await _bookingService.GetBookingSeatsAsync(booking.BookingId);

                    var viewModel = new UserBookingViewModel
                    {
                        BookingId = booking.BookingId,
                        EventId = booking.EventId,
                        EventName = booking.EventName,
                        Venue = booking.Venue,
                        EventDate = booking.EventDate,
                        EventTime = booking.EventTime,
                        Amount = booking.Amount,
                        Status = booking.Status,
                        Seats = seats,
                        PaymentId = booking.RazorpayPaymentId,
                        OrderId = booking.RazorpayOrderId
                    };

                    _allBookings.Add(viewModel);
                }

                // Categorize bookings
                CategorizeBookings();

                // Update statistics
                UpdateStatistics();

                // Update filter button counts
                UpdateFilterButtonCounts();

                // Show default filter (Upcoming)
                ShowUpcomingBookings();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading bookings: {ex.Message}");
                MessageBox.Show($"Error loading your bookings: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        private void CategorizeBookings()
        {
            var now = DateTime.Now;

            _upcomingBookings = _allBookings?
                .Where(b => b.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) &&
                           b.EventDate >= now.Date)
                .OrderBy(b => b.EventDate)
                .ToList() ?? new List<UserBookingViewModel>();

            _pastBookings = _allBookings?
                .Where(b => b.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase) &&
                           b.EventDate < now.Date)
                .OrderByDescending(b => b.EventDate)
                .ToList() ?? new List<UserBookingViewModel>();

            _cancelledBookings = _allBookings?
                .Where(b => b.Status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase) ||
                           b.Status.Equals("Refunded", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(b => b.EventDate)
                .ToList() ?? new List<UserBookingViewModel>();
        }

        private void UpdateStatistics()
        {
            if (_allBookings != null)
            {
                // Total Bookings (all confirmed bookings)
                int totalBookings = _allBookings.Count(b => b.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase));
                txtTotalBookings.Text = totalBookings.ToString();

                // Upcoming Count
                txtUpcomingCount.Text = _upcomingBookings.Count.ToString();

                // Total Spent (sum of all confirmed bookings)
                decimal totalSpent = _allBookings
                    .Where(b => b.Status.Equals("Confirmed", StringComparison.OrdinalIgnoreCase))
                    .Sum(b => b.Amount);
                txtTotalSpent.Text = $"₹{totalSpent:N0}";
            }
        }

        private void UpdateFilterButtonCounts()
        {
            btnUpcoming.Content = $"Upcoming Events ({_upcomingBookings.Count})";
            btnPast.Content = $"Past Events ({_pastBookings.Count})";
            btnCancelled.Content = $"Cancelled ({_cancelledBookings.Count})";
        }

        private void ShowUpcomingBookings()
        {
            _currentFilter = "Upcoming";
            UpdateFilterButtonStyles(btnUpcoming);

            if (_upcomingBookings.Any())
            {
                EmptyStateBorder.Visibility = Visibility.Collapsed;
                BookingsContainer.ItemsSource = _upcomingBookings;
            }
            else
            {
                EmptyStateBorder.Visibility = Visibility.Visible;
                txtEmptyMessage.Text = "No upcoming bookings";
                txtEmptySubMessage.Text = "Book your next event and create amazing memories";
                BookingsContainer.ItemsSource = null;
            }
        }

        private void ShowPastBookings()
        {
            _currentFilter = "Past";
            UpdateFilterButtonStyles(btnPast);

            if (_pastBookings.Any())
            {
                EmptyStateBorder.Visibility = Visibility.Collapsed;
                BookingsContainer.ItemsSource = _pastBookings;
            }
            else
            {
                EmptyStateBorder.Visibility = Visibility.Visible;
                txtEmptyMessage.Text = "No past bookings";
                txtEmptySubMessage.Text = "Your booking history will appear here";
                BookingsContainer.ItemsSource = null;
            }
        }

        private void ShowCancelledBookings()
        {
            _currentFilter = "Cancelled";
            UpdateFilterButtonStyles(btnCancelled);

            if (_cancelledBookings.Any())
            {
                EmptyStateBorder.Visibility = Visibility.Collapsed;
                BookingsContainer.ItemsSource = _cancelledBookings;
            }
            else
            {
                EmptyStateBorder.Visibility = Visibility.Visible;
                txtEmptyMessage.Text = "No cancelled bookings";
                txtEmptySubMessage.Text = "Your cancelled bookings will appear here";
                BookingsContainer.ItemsSource = null;
            }
        }

        private void UpdateFilterButtonStyles(Button activeButton)
        {
            // Reset all buttons to inactive style
            btnUpcoming.Style = (Style)FindResource("InactiveFilterButton");
            btnPast.Style = (Style)FindResource("InactiveFilterButton");
            btnCancelled.Style = (Style)FindResource("InactiveFilterButton");

            // Set active button style
            activeButton.Style = (Style)FindResource("ActiveFilterButton");
        }

        // Filter Button Click Handlers
        private void btnUpcoming_Click(object sender, RoutedEventArgs e)
        {
            ShowUpcomingBookings();
        }

        private void btnPast_Click(object sender, RoutedEventArgs e)
        {
            ShowPastBookings();
        }

        private void btnCancelled_Click(object sender, RoutedEventArgs e)
        {
            ShowCancelledBookings();
        }

        // Action Button Handlers
        private async void DownloadTicket_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button btn = sender as Button;
                int bookingId = (int)btn.Tag;

                // Find the booking
                var booking = _allBookings.FirstOrDefault(b => b.BookingId == bookingId);

                if (booking != null)
                {
                    // Navigate to confirmation page with booking ID
                    ConfirmBookingPage confirmPage = new ConfirmBookingPage(bookingId);
                    confirmPage.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error downloading ticket: {ex.Message}");
                MessageBox.Show("Error downloading ticket", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ViewQRCode_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button btn = sender as Button;
                int bookingId = (int)btn.Tag;

                // Navigate to confirmation page with booking ID
                ConfirmBookingPage confirmPage = new ConfirmBookingPage(bookingId);
                confirmPage.ShowDialog();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error viewing QR code: {ex.Message}");
                MessageBox.Show("Error viewing QR code", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void CancelBooking_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button btn = sender as Button;
                int bookingId = (int)btn.Tag;

                var result = MessageBox.Show(
                    "Are you sure you want to cancel this booking? Refund will be processed according to the cancellation policy.",
                    "Confirm Cancellation",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    Mouse.OverrideCursor = Cursors.Wait;

                    // Update booking status in database
                    bool success = await _bookingService.CancelBookingAsync(bookingId);

                    if (success)
                    {
                        MessageBox.Show("Booking cancelled successfully. Refund will be processed within 5-7 business days.",
                            "Cancellation Successful", MessageBoxButton.OK, MessageBoxImage.Information);

                        // Reload bookings
                        await LoadUserBookings();
                    }
                    else
                    {
                        MessageBox.Show("Failed to cancel booking. Please try again or contact support.",
                            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cancelling booking: {ex.Message}");
                MessageBox.Show($"Error cancelling booking: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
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

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show("Are you sure you want to logout?", "Logout",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    SessionManager.ClearCurrentSession();
                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error during logout: {ex.Message}");
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SessionManager.UpdateLastActivity();
        }
    }
}