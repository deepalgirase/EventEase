using System;
using System.Windows;
using System.Windows.Input;
using EventEase.Models;
using EventEase.ViewModels;
using EventEase.Views;
using EventEase.Services;
using EventEase.Converters;
using EventEase.AdminPages;

namespace EventEase.AdminPages
{
    public partial class AdminHomeWindow : Window
    {
        private AdminHomeViewModel ViewModel { get; set; }
        private int _adminId;

        public AdminHomeWindow(int adminId)
        {
            InitializeComponent();
            _adminId = adminId;

            // Initialize ViewModel first
            ViewModel = new AdminHomeViewModel(adminId, "", "");
            this.DataContext = ViewModel;

            // Subscribe to events
            ViewModel.ViewDetailsRequested += OnViewDetailsRequested;
            ViewModel.NavigateToAdminPanelRequested += OnNavigateToAdminPanelRequested;
            ViewModel.LogoutRequested += OnLogoutRequested;

            // Load data when window is loaded
            this.Loaded += async (s, e) =>
            {
                await LoadAdminSession();
                await LoadEvents();
            };
        }

        private async System.Threading.Tasks.Task LoadAdminSession()
        {
            try
            {
                var adminSession = SessionManager.GetCurrentAdminSession();
                if (adminSession != null)
                {
                    // Update ViewModel with session data
                    ViewModel.AdminEmail = adminSession.Email;
                    ViewModel.WelcomeMessage = $"Hello, {adminSession.FullName}!";
                    ViewModel.AdminId = adminSession.AdminID;

                    this.Title = $"EventEase Admin - {adminSession.FullName}";

                    // Update UI labels
                    lblEmail.Content = adminSession.Email;
                    lblWelcome.Content = ViewModel.WelcomeMessage;
                }
                else
                {
                    var result = MessageBox.Show("Session expired. Please login again.", "Session Expired", MessageBoxButton.OK, MessageBoxImage.Warning);

                    if (result == MessageBoxResult.OK)
                    {
                        MainWindow mainWindow = new MainWindow();
                        mainWindow.Show();
                        this.Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading session: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadEvents()
        {
            try
            {
                // Show loading indicator
                LoadingIndicator.Visibility = Visibility.Visible;
                EventsItemsControl.Visibility = Visibility.Collapsed;
                NoEventsBorder.Visibility = Visibility.Collapsed;

                var service = new EventService();

                // Get upcoming active events
                var events = await service.GetUpcomingActiveEventsAsync();

                // Clear existing events and add new ones
                ViewModel.Events.Clear();
                foreach (var evt in events)
                {
                    ViewModel.Events.Add(evt);
                }

                // Update filtered events
                ViewModel.FilterEvents();

                // Update UI based on results
                LoadingIndicator.Visibility = Visibility.Collapsed;

                if (ViewModel.FilteredEvents.Count > 0)
                {
                    EventsItemsControl.Visibility = Visibility.Visible;
                    NoEventsBorder.Visibility = Visibility.Collapsed;
                }
                else
                {
                    EventsItemsControl.Visibility = Visibility.Collapsed;
                    NoEventsBorder.Visibility = Visibility.Visible;
                }

                // Update event count text
                txtEventCount.Text = $"Found {ViewModel.FilteredEvents.Count} events";
            }
            catch (Exception ex)
            {
                LoadingIndicator.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Error loading events: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnViewDetailsRequested(Event selectedEvent)
        {
            try
            {
                if (selectedEvent != null)
                {
                    // Navigate to AdminEventDetails with the selected event ID
                    AdminEventDetails eventDetailsWindow = new AdminEventDetails(selectedEvent.EventId);

                    // Show the event details window
                    eventDetailsWindow.Show();

                    // Close the current admin home window (optional)
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening event details: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnNavigateToAdminPanelRequested()
        {
            try
            {
                AdminDashboardWindow dashboard = new AdminDashboardWindow(_adminId);
                dashboard.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error navigating to admin panel: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnLogoutRequested()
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
                MessageBox.Show($"Error during logout: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Handled in constructor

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

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (ViewModel != null)
            {
                ViewModel.ViewDetailsRequested -= OnViewDetailsRequested;
                ViewModel.NavigateToAdminPanelRequested -= OnNavigateToAdminPanelRequested;
                ViewModel.LogoutRequested -= OnLogoutRequested;
            }
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
           
        }
    }
}