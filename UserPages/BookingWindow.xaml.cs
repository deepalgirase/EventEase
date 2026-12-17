using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EventEase.Models;
using EventEase.Services;
using EventEase.UserPages;
using EventEase.Views;

namespace EventEase
{
    public partial class BookingWindow : Window
    {
        private readonly int _eventId;
        private Event _event;
        private List<PriceTierModel> _priceTiers;
        private readonly EventService _eventService;
        private readonly PriceTierService _priceTierService;
        private readonly BookingService _bookingService;

        // Selected seats collection
        private ObservableCollection<SelectedSeatModel> _selectedSeats;
        private List<SeatModel> _allSeats;
        private List<SeatModel> _occupiedSeats;
        private Dictionary<string, Button> _seatButtons;

        // Tier colors
        private Dictionary<string, string> _tierColors = new Dictionary<string, string>
        {
            { "VIP", "#10B981" },
            { "PREMIUM", "#3B82F6" },
            { "STANDARD", "#F59E0B" },
            { "GENERAL", "#EF4444" }
        };

        public BookingWindow(int eventId)
        {
            InitializeComponent();
            _eventId = eventId;
            _eventService = new EventService();
            _priceTierService = new PriceTierService();
            _bookingService = new BookingService();

            _selectedSeats = new ObservableCollection<SelectedSeatModel>();
            _seatButtons = new Dictionary<string, Button>();
            _allSeats = new List<SeatModel>();

            SelectedSeatsList.ItemsSource = _selectedSeats;

            Loaded += async (s, e) =>
            {
                await LoadEventDetails();
                await LoadPriceTiers();
                await LoadOccupiedSeats();
                GenerateSeatingLayout();
                LoadUserSession();
            };
        }

        private async System.Threading.Tasks.Task LoadEventDetails()
        {
            try
            {
                _event = await _eventService.GetEventByIdAsync(_eventId);
                if (_event != null)
                {
                    txtEventName.Text = _event.EventName;
                    txtVenue.Text = _event.Venue;
                    txtTotalSeats.Text = $"{_event.TotalSeats} Seats";

                    // Safe date formatting
                    try
                    {
                        string formattedDate = _event.EventDate.ToString("dddd, MMMM d, yyyy");
                        string formattedTime = _event.EventTime.ToString(@"hh\:mm"); // ✓ Correct
                        txtEventDateTime.Text = $"{formattedDate} • {formattedTime}";

                        // Update summary
                        SummaryEventDateTime.Text = $"{_event.EventDate:dd/MM/yyyy} • {formattedTime}";
                    }
                    catch
                    {
                        txtEventDateTime.Text = "Date not available";
                        SummaryEventDateTime.Text = "Date not available";
                    }

                    SummaryEventName.Text = _event.EventName;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading event: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadPriceTiers()
        {
            try
            {
                _priceTiers = await _priceTierService.GetEventPriceTiersAsync(_eventId);

                if (_priceTiers != null && _priceTiers.Count > 0)
                {
                    // After loading occupied seats, calculate available seats per tier
                    await CalculateAvailableSeatsPerTier();

                    PriceTiersList.ItemsSource = _priceTiers;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading price tiers: {ex.Message}");
            }
        }

        private async System.Threading.Tasks.Task CalculateAvailableSeatsPerTier()
        {
            try
            {
                // Make sure we have occupied seats loaded
                if (_occupiedSeats == null || _occupiedSeats.Count == 0)
                {
                    await LoadOccupiedSeats();
                }

                // Define tier seat counts based on your layout
                var tierSeatCounts = new Dictionary<string, int>
                {
                    { "VIP", 20 },
                    { "PREMIUM", 40 },
                    { "STANDARD", 60 },
                    { "GENERAL", 80 }
                };

                // Count occupied seats per tier
                var occupiedCounts = new Dictionary<string, int>();

                if (_occupiedSeats != null)
                {
                    foreach (var seat in _occupiedSeats)
                    {
                        string tier = seat.TierName?.ToUpper() ?? "";
                        if (!occupiedCounts.ContainsKey(tier))
                            occupiedCounts[tier] = 0;
                        occupiedCounts[tier]++;
                    }
                }

                // Update price tiers with available seat counts
                foreach (var tier in _priceTiers)
                {
                    string tierKey = tier.TierName.ToUpper();
                    int totalSeats = tierSeatCounts.ContainsKey(tierKey) ? tierSeatCounts[tierKey] : 0;
                    int occupied = occupiedCounts.ContainsKey(tierKey) ? occupiedCounts[tierKey] : 0;

                    tier.AvailableSeats = totalSeats - occupied;

                    // Also update the display text in legend
                    UpdateLegendForTier(tier);
                }

                // Refresh the UI
                PriceTiersList.ItemsSource = null;
                PriceTiersList.ItemsSource = _priceTiers;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error calculating available seats: {ex.Message}");
            }
        }

        private void UpdateLegendForTier(PriceTierModel tier)
        {
            string tierName = tier.TierName.ToUpper();

            if (tierName.Contains("VIP") && txtVIPInfo != null)
                txtVIPInfo.Text = $"VIP ({tier.AvailableSeats} seats left) - ₹{tier.Price:N0}";
            else if (tierName.Contains("PREMIUM") && txtPremiumInfo != null)
                txtPremiumInfo.Text = $"Premium ({tier.AvailableSeats} seats left) - ₹{tier.Price:N0}";
            else if (tierName.Contains("STANDARD") && txtStandardInfo != null)
                txtStandardInfo.Text = $"Standard ({tier.AvailableSeats} seats left) - ₹{tier.Price:N0}";
            else if (tierName.Contains("GENERAL") && txtGeneralInfo != null)
                txtGeneralInfo.Text = $"General ({tier.AvailableSeats} seats left) - ₹{tier.Price:N0}";
        }

        //private async System.Threading.Tasks.Task LoadPriceTiers()
        //{
        //    try
        //    {
        //        _priceTiers = await _priceTierService.GetEventPriceTiersAsync(_eventId);

        //        if (_priceTiers != null && _priceTiers.Count > 0)
        //        {
        //            PriceTiersList.ItemsSource = _priceTiers;
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"Error loading price tiers: {ex.Message}");
        //    }
        //}

        private async System.Threading.Tasks.Task LoadOccupiedSeats()
        {
            try
            {
                _occupiedSeats = await _bookingService.GetOccupiedSeatsAsync(_eventId);

                // Ensure each occupied seat has its tier name set
                if (_occupiedSeats != null)
                {
                    foreach (var seat in _occupiedSeats)
                    {
                        if (string.IsNullOrEmpty(seat.TierName))
                        {
                            // Extract row letter from seat ID (e.g., "A1" -> 'A')
                            if (!string.IsNullOrEmpty(seat.SeatId) && seat.SeatId.Length > 0)
                            {
                                char rowChar = seat.SeatId[0];
                                int rowIndex = rowChar - 'A';
                                seat.TierName = GetTierNameBasedOnPosition(rowIndex);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading occupied seats: {ex.Message}");
                _occupiedSeats = new List<SeatModel>();
            }
        }

        // After payment success, refresh seat availability
        private async void RefreshSeatAvailability()
        {
            try
            {
                // Show loading indicator if you have one
                Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;

                // Reload occupied seats from database
                await LoadOccupiedSeats();

                // Recalculate available seats per tier
                await CalculateAvailableSeatsPerTier();

                // Regenerate seating layout to reflect changes
                GenerateSeatingLayout();

                // Clear selected seats
                _selectedSeats.Clear();

                // Update summary to reflect empty selection
                UpdateSummary();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error refreshing seats: {ex.Message}");
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }


        // Generate the seating layout based on rows and columns, and mark occupied seats
        private void GenerateSeatingLayout()
        {
            try
            {
                if (SeatGrid == null) return;

                SeatGrid.Children.Clear();
                _seatButtons.Clear();
                _allSeats.Clear();

                // Define rows A through T (20 rows) - Exactly as shown in screenshots
                char[] rows = {
                    'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J',
                    'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T'
                };
                int columns = 10; // 10 seats per row (1-10)

                // Clear existing row/column definitions
                SeatGrid.RowDefinitions.Clear();
                SeatGrid.ColumnDefinitions.Clear();

                // Create grid rows and columns
                for (int i = 0; i < rows.Length; i++)
                {
                    SeatGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                for (int i = 0; i < columns; i++)
                {
                    SeatGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                }

                // Generate seats
                for (int row = 0; row < rows.Length; row++)
                {
                    for (int col = 0; col < columns; col++)
                    {
                        string seatCode = $"{rows[row]}{col + 1}";
                        string tierName = GetTierNameBasedOnPosition(row);

                        // Check if seat is occupied
                        bool isOccupied = _occupiedSeats?.Any(s => s.SeatId == seatCode) ?? false;

                        SeatModel seat = new SeatModel
                        {
                            SeatId = seatCode,
                            RowLetter = rows[row].ToString(),
                            SeatNumber = (col + 1).ToString(),
                            TierName = tierName,
                            IsOccupied = isOccupied,
                            IsSelected = false
                        };

                        _allSeats.Add(seat);

                        Button seatButton = new Button
                        {
                            Content = seatCode, // Show full seat code like "A1", "B2", etc.
                            Tag = seat,
                            Style = GetSeatStyle(seat),
                            FontSize = 10 // Slightly smaller font to fit the code
                        };

                        if (!isOccupied)
                        {
                            seatButton.Click += Seat_Click;
                        }

                        Grid.SetRow(seatButton, row);
                        Grid.SetColumn(seatButton, col);
                        SeatGrid.Children.Add(seatButton);
                        _seatButtons[seatCode] = seatButton;
                    }
                }

                // Update total seats display
                txtTotalSeats.Text = $"{rows.Length * columns} Seats";

                // Update legend texts with correct seat counts
                UpdateLegendTexts();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating seating layout: {ex.Message}");
            }
        }
        // Determine tier name based on row position
        private string GetTierNameBasedOnPosition(int row)
        {
            // VIP (20 seats): Rows A-B (2 rows × 10 seats = 20)
            // Premium (40 seats): Rows C-D (2 rows × 10 seats = 20? Wait, this doesn't match)

            // VIP: Rows A-B (2 rows) = 20 seats
            if (row < 2) // A-B (index 0-1)
                return "VIP";

            // Premium: Rows C-F (4 rows) = 40 seats
            else if (row < 6) // C-F (index 2-5)
                return "PREMIUM";

            // Standard: Rows G-L (6 rows) = 60 seats
            else if (row < 12) // G-L (index 6-11)
                return "STANDARD";

            // General: Rows M-T (8 rows) = 80 seats
            else // M-T (index 12-19)
                return "GENERAL";
        }

        private void UpdateLegendTexts()
        {
            // Update with correct seat counts based on row distribution
            if (txtVIPInfo != null)
                txtVIPInfo.Text = "VIP (20 seats) - ₹1000";

            if (txtPremiumInfo != null)
                txtPremiumInfo.Text = "Premium (40 seats) - ₹750";

            if (txtStandardInfo != null)
                txtStandardInfo.Text = "Standard (60 seats) - ₹500";

            if (txtGeneralInfo != null)
                txtGeneralInfo.Text = "General (80 seats) - ₹250";

            // If price tiers are loaded, update with actual prices
            if (_priceTiers != null && _priceTiers.Count > 0)
            {
                foreach (var tier in _priceTiers)
                {
                    string tierName = tier.TierName.ToUpper();
                    if (tierName.Contains("VIP") && txtVIPInfo != null)
                        txtVIPInfo.Text = $"VIP (20 seats) - ₹{tier.Price:N0}";
                    else if (tierName.Contains("PREMIUM") && txtPremiumInfo != null)
                        txtPremiumInfo.Text = $"Premium (40 seats) - ₹{tier.Price:N0}";
                    else if (tierName.Contains("STANDARD") && txtStandardInfo != null)
                        txtStandardInfo.Text = $"Standard (60 seats) - ₹{tier.Price:N0}";
                    else if (tierName.Contains("GENERAL") && txtGeneralInfo != null)
                        txtGeneralInfo.Text = $"General (80 seats) - ₹{tier.Price:N0}";
                }
            }
        }
        // Get the appropriate style for a seat based on its status and tier
        private Style GetSeatStyle(SeatModel seat)
        {
            if (seat == null) return (Style)FindResource("SeatAvailable");

            if (seat.IsOccupied)
                return (Style)FindResource("SeatOccupied");
            if (seat.IsSelected)
                return (Style)FindResource("SeatSelected");

            // Return style based on tier
            string tierName = seat.TierName?.ToUpper() ?? "";
            if (tierName.Contains("VIP"))
                return (Style)FindResource("SeatAvailable");
            else if (tierName.Contains("PREMIUM"))
                return (Style)FindResource("SeatPremium");
            else if (tierName.Contains("STANDARD"))
                return (Style)FindResource("SeatStandard");
            else
                return (Style)FindResource("SeatGeneral");
        }
        // Handle seat button click to toggle selection
        private void Seat_Click(object sender, RoutedEventArgs e)
        {
            Button seatButton = sender as Button;
            SeatModel seat = seatButton?.Tag as SeatModel;

            if (seat == null || seat.IsOccupied) return;

            // Toggle selection
            if (seat.IsSelected)
            {
                // Deselect
                seat.IsSelected = false;
                seatButton.Style = GetSeatStyle(seat);

                // Remove from selected collection
                var selected = _selectedSeats.FirstOrDefault(s => s.SeatId == seat.SeatId);
                if (selected != null)
                    _selectedSeats.Remove(selected);
            }
            else
            {
                // Select
                seat.IsSelected = true;
                seatButton.Style = (Style)FindResource("SeatSelected");

                // Add to selected collection
                decimal price = GetPriceForTier(seat.TierName);
                _selectedSeats.Add(new SelectedSeatModel
                {
                    SeatId = seat.SeatId,
                    SeatDisplay = seat.SeatId,
                    TierName = seat.TierName,
                    Price = price
                });
            }

            UpdateSummary();
        }
        // Get price for a given tier name
        private decimal GetPriceForTier(string tierName)
        {
            var tier = _priceTiers?.FirstOrDefault(t =>
                t.TierName.Equals(tierName, StringComparison.OrdinalIgnoreCase));
            return tier?.Price ?? 0;
        }
        // Update the summary section with selected seats and totals
        private void UpdateSummary()
        {
            // Update selected seats text
            if (_selectedSeats.Count > 0)
            {
                string seats = string.Join(", ", _selectedSeats.Select(s => s.SeatId));
                SelectedSeatsText.Text = $"Selected Seats: {seats}";
            }
            else
            {
                SelectedSeatsText.Text = "Selected Seats: None";
            }

            // Calculate totals
            decimal subtotal = _selectedSeats.Sum(s => s.Price);
            decimal serviceFee = subtotal * 0.05m; // 5% service fee
            decimal total = subtotal + serviceFee;

            SubtotalText.Text = $"₹{subtotal:N0}";
            ServiceFeeText.Text = $"₹{serviceFee:N0}";
            TotalText.Text = $"₹{total:N0}";

            // Enable/disable proceed button
            ProceedButton.IsEnabled = _selectedSeats.Count > 0;
            if (_selectedSeats.Count > 0)
            {
                ProceedButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2563EB"));
            }
            else
            {
                ProceedButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF"));
            }
        }
        // Handle proceed button click to go to payment
        private void ProceedButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedSeats.Count == 0)
            {
                MessageBox.Show("Please select at least one seat.", "No Seats Selected",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Calculate total with service fee
                decimal subtotal = _selectedSeats.Sum(s => s.Price);
                decimal totalWithFee = subtotal * 1.05m; // Including 5% service fee

                // Open Payment Window
                PaymentPage paymentPage = new PaymentPage(
                    _eventId,
                    _selectedSeats.ToList(),
                    totalWithFee
                );

                paymentPage.Owner = this;

                // Show as dialog and check result
                bool? result = paymentPage.ShowDialog();

                if (result == true)
                {
                    // Payment was successful - refresh the seat availability
                    RefreshSeatAvailability();

                    // Show success message
                    MessageBox.Show("Booking completed successfully! You can continue booking more seats.",
                        "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                    // DO NOT CLOSE THE WINDOW - user can book more seats
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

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
                    MessageBox.Show("Please login to continue.", "Session Required",
                        MessageBoxButton.OK, MessageBoxImage.Warning);

                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LoadUserSession: {ex.Message}");
                lblEmail.Text = "Guest";
            }
        }

        private void btnEvents_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                UserPages.UserHome userHome = new UserPages.UserHome();
                userHome.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error navigating to events: {ex.Message}");
            }
        }

        private void btnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsUserLoggedIn())
            {
                MessageBox.Show("Please login to view your bookings.", "Login Required",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Open My Bookings window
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

        private void Back_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                EventDetails eventDetails = new EventDetails(_eventId);
                eventDetails.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error navigating back: {ex.Message}");
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            try
            {
                SessionManager.UpdateLastActivity();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating session: {ex.Message}");
            }
        }
    }

    // Model classes
    public class SeatModel
    {
        public string SeatId { get; set; }
        public string RowLetter { get; set; }
        public string SeatNumber { get; set; }
        public string TierName { get; set; }
        public bool IsOccupied { get; set; }
        public bool IsSelected { get; set; }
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