using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using EventEase.Models;
using EventEase.Services;
using EventEase.UserPages;
using EventEase.Views;
using EventEase.AdminPages;

namespace EventEase.AdminPages
{
    public partial class AdminEventDetails : Window
    {
        private readonly int _eventId;
        private readonly EventService _eventService;
        private readonly PriceTierService _priceTierService;
        private Event _event;
        private readonly bool _isAdmin;
        private List<PriceTierModel> _priceTiers;
        private int _adminId; // Add this field to store admin ID

        public AdminEventDetails(int eventId) : this(eventId, true)
        {
            // This constructor calls the overloaded constructor with isAdmin set to true by default

        }

        // Overloaded constructor to allow admin mode
        public AdminEventDetails(int eventId, bool isAdmin = true)
        {
            InitializeComponent();
            _eventId = eventId;
            _isAdmin = isAdmin;
            _eventService = new EventService();
            _priceTierService = new PriceTierService();

            // Get admin ID from session
            _adminId = GetCurrentAdminId();

            this.Loaded += async (s, e) =>
            {
                await LoadEventDetails();
                await LoadPriceTiers();
                LoadUserSession();
                SetupAdminControls();
            };
        }

        // Helper method to get current admin ID from session
        private int GetCurrentAdminId()
        {
            try
            {
                if (SessionManager.IsAdminLoggedIn())
                {
                    var adminSession = SessionManager.GetCurrentAdminSession();
                    if (adminSession != null)
                    {
                        return adminSession.AdminID;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting admin ID: {ex.Message}");
            }
            return 0; // Return 0 if no admin session found
        }

        // Load event details and populate UI
        private async System.Threading.Tasks.Task LoadEventDetails()
        {
            try
            {
                // Fetch event details from database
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
            // Catch any unexpected errors during loading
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
                if (_event != null)
                {
                    // For admin, show a message instead of navigating to booking
                    MessageBox.Show("Admin users cannot book events. This is for demonstration purposes only.",
                        "Admin Demo Mode", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // Show admin controls only if user is admin
        private void SetupAdminControls()
        {
            adminControls.Visibility = _isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }
        // Load user session and display email or default admin text
        private void LoadUserSession()
        {
            try
            {
                if (SessionManager.IsAdminLoggedIn())
                {
                    var adminSession = SessionManager.GetCurrentAdminSession();
                    if (adminSession != null)
                    {
                        lblEmail.Text = adminSession.Email;
                    }
                    else
                    {
                        lblEmail.Text = "Admin";
                    }
                }
                else
                {
                    lblEmail.Text = "Admin";
                }
            }
            // Catch any unexpected errors when loading session
            catch
            {
                lblEmail.Text = "Admin";
            }
        }

        // Navigation buttons
        private void btnEvents_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to AdminHome with admin ID
            AdminHomeWindow adminHome = new AdminHomeWindow(_adminId);
            adminHome.Show();
            this.Close();
        }


        // Logout button with confirmation
        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show("Are you sure you want to logout?", "Logout", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                SessionManager.ClearCurrentSession();
                MainWindow mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
        }

        private void BackToEvents_Click(object sender, MouseButtonEventArgs e)
        {
            // Navigate to AdminDashboard with admin ID
            AdminHomeWindow adminHome = new AdminHomeWindow(_adminId);
            adminHome.Show();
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

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to AdminDashboard with admin ID
            AdminDashboardWindow adminDashboard = new AdminDashboardWindow(_adminId);
            adminDashboard.Show();
            this.Close();
        }
    }
}