using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Alachisoft.NCache.Common.Monitoring;
using EventEase.Models;
using EventEase.Services;
using EventEase.UserPages;
using EventEase.ViewModels;
using EventEase.Data;

namespace EventEase.Views
{
    public partial class EventDetails : Window
    {
        private readonly int _eventId;
        private readonly EventService _eventService;
        private readonly PriceTierService _priceTierService;
        private Event _event;
        private readonly bool _isAdmin;
        private List<PriceTierModel> _priceTiers;
        //private string _connectionString = @"Data Source=localhost; Initial Catalog=EventEaseDB; Integrated Security=True; TrustServerCertificate=True;";


        public EventDetails(int eventId) : this(eventId, false)
        {
            InitializeComponent();
        }

        // Overloaded constructor to allow admin mode
        public EventDetails(int eventId, bool isAdmin = false)
        {
            InitializeComponent();
            _eventId = eventId;
            _isAdmin = isAdmin;
            _eventService = new EventService();
            _priceTierService = new PriceTierService();

            this.Loaded += async (s, e) =>
            {
                await LoadEventDetails();
                await LoadPriceTiers();
                LoadUserSession();
                SetupAdminControls();
            };
        }
        // Load event details and populate UI
        private async System.Threading.Tasks.Task LoadEventDetails()
        {
            try
            {
                _event = await _eventService.GetEventByIdAsync(_eventId);

                if (_event != null)
                {
                    // Set event name
                    txtEventName.Text = _event.EventName;

                    // Format date properly like in UserHome
                    try
                    {
                        string formattedDate = _event.EventDate.ToString("dddd, MMMM d, yyyy");
                        string formattedTime = _event.EventTime.ToString(@"hh\:mm");
                        //string formattedDate = eventDate.ToString("dddd, MMMM d, yyyy");
                        //string formattedTime = eventTime.ToString(@"hh\:mm tt");

                        txtDateTime.Text = $"📅 {formattedDate} • ⏰ {formattedTime}";
                    }
                    catch
                    {
                        txtDateTime.Text = "📅 Date not available";
                    }

                    // Set venue
                    txtVenue.Text = $"📍 {_event.Venue}";

                    // Set category
                    txtCategory.Text = _event.Category ?? "General";

                    // Set description
                    txtDescription.Text = string.IsNullOrEmpty(_event.Description)
                        ? "No description available."
                        : _event.Description;

                    // Set event highlights
                    LoadEventHighlights(_event.EventHighlight);

                    // Set event image
                    if (_event.EventImage != null && _event.EventImage.Length > 0)
                    {
                        imgEvent.Source = _event.EventImageSource;
                    }

                    this.Title = $"EventEase - {_event.EventName}";
                }
                else
                {
                    MessageBox.Show("Event not found.", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading event details: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // Load event highlights with defaults and error handling
        private void LoadEventHighlights(string eventHighlight)
        {
            // Default values
            txtDuration.Text = "Approximately 2-3 hours";
            txtAgeRestriction.Text = "All ages welcome";
            txtParking.Text = "Available on-site";
            txtAccessibility.Text = "Wheelchair accessible";

            if (!string.IsNullOrEmpty(eventHighlight))
            {
                try
                {
                    string[] pairs = eventHighlight.Split('|');
                    foreach (string pair in pairs)
                    {
                        string[] keyValue = pair.Split(':');
                        if (keyValue.Length == 2)
                        {
                            string key = keyValue[0].Trim().ToLower();
                            string value = keyValue[1].Trim();

                            if (key.Contains("duration"))
                                txtDuration.Text = value;
                            else if (key.Contains("age"))
                                txtAgeRestriction.Text = value;
                            else if (key.Contains("parking"))
                                txtParking.Text = value;
                            else if (key.Contains("access"))
                                txtAccessibility.Text = value;
                        }
                    }
                }
                catch
                {
                    // Use defaults if parsing fails

                }
            }
        }
        // Load price tiers and distribute available seats
        private async System.Threading.Tasks.Task LoadPriceTiers()
        {
            try
            {
                _priceTiers = await _priceTierService.GetEventPriceTiersAsync(_eventId);

                if (_priceTiers != null && _priceTiers.Count > 0)
                {
                    // Get available seats from event
                    int availableSeats = _event?.AvailableSeats ?? 0;

                    // Distribute seats among tiers
                    int totalTiers = _priceTiers.Count;
                    int seatsPerTier = availableSeats / totalTiers;

                    for (int i = 0; i < _priceTiers.Count; i++)
                    {
                        if (i == _priceTiers.Count - 1)
                        {
                            // Last tier gets remaining seats
                            _priceTiers[i].AvailableSeats = availableSeats - (seatsPerTier * i);
                        }
                        else
                        {
                            _priceTiers[i].AvailableSeats = seatsPerTier;
                        }
                    }

                    priceTiersItems.ItemsSource = _priceTiers;
                }
                else
                {
                    // Create default tiers if none in database
                    CreateDefaultTiers();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading price tiers: {ex.Message}");
                CreateDefaultTiers();
            }
        }

        private void CreateDefaultTiers()
        {
            var defaultTiers = new List<PriceTierModel>();

            if (_event != null)
            {
                int available = _event.AvailableSeats;

                defaultTiers.Add(new PriceTierModel
                {
                    TierName = "VIP",
                    Price = _event.Price * 2,
                    AvailableSeats = Math.Min(20, available),
                    ColorCode = "#D4AF37"
                });

                defaultTiers.Add(new PriceTierModel
                {
                    TierName = "PREMIUM",
                    Price = _event.Price,
                    AvailableSeats = Math.Min(50, Math.Max(0, available - 20)),
                    ColorCode = "#C0C0C0"
                });

                defaultTiers.Add(new PriceTierModel
                {
                    TierName = "STANDARD",
                    Price = _event.Price * 3 / 4,
                    AvailableSeats = Math.Min(100, Math.Max(0, available - 70)),
                    ColorCode = "#8B4513"
                });

                defaultTiers.Add(new PriceTierModel
                {
                    TierName = "GENERAL",
                    Price = _event.Price / 2,
                    AvailableSeats = Math.Max(0, available - 170),
                    ColorCode = "#2563EB"
                });
            }

            priceTiersItems.ItemsSource = defaultTiers;
        }

        private void btnViewSeatsAndBook_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Directly redirect to BookingWindow since user is already logged in
                if (_event != null)
                {
                    // navigate to booking page with event ID
                    BookingWindow bookingWindow = new BookingWindow(_eventId);
                    bookingWindow.Show();
                    this.Close();
                    this.Close();

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SetupAdminControls()
        {
            adminControls.Visibility = _isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadUserSession()
        {
            try
            {
                if (UserSession.IsLoggedIn())
                {
                    lblEmail.Text = UserSession.Email;
                }
                else
                {
                    lblEmail.Text = "Guest";
                }
            }
            catch
            {
                lblEmail.Text = "Guest";
            }
        }

        private void btnEvents_Click(object sender, RoutedEventArgs e)
        {
            UserHome userHome = new UserHome();
            userHome.Show();
            this.Close();
        }

        private void btnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            if (!UserSession.IsLoggedIn())  // Fixed: Added IsLoggedIn()
            {
                MessageBox.Show("Please login to view your bookings.", "Login Required", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBox.Show("Navigate to My Bookings", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("Are you sure you want to logout?", "Logout", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                UserSession.Clear();
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
        }

        private void BackToEvents_Click(object sender, MouseButtonEventArgs e)
        {
            UserHome userHome = new UserHome();
            userHome.Show();
            this.Close();
        }

        private void btnEditEvent_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;
            MessageBox.Show($"Edit Event: {_event?.EventName}", "Edit Event", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnViewBookings_Click(object sender, RoutedEventArgs e)
        {
            if (!_isAdmin) return;
            MessageBox.Show($"View all bookings for: {_event?.EventName}", "Event Bookings", MessageBoxButton.OK, MessageBoxImage.Information);
        }

    }
}