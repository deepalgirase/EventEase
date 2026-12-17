using System;
using System.Windows;
using System.Windows.Controls;
using EventEase.Models;
using EventEase.Services;
using EventEase.ViewModels;
using EventEase.Views; // For EventDetails

namespace EventEase.UserPages
{
    public partial class UserHome : Window
    {
        private UserHomeViewModel ViewModel { get; set; }

        public UserHome()
        {
            InitializeComponent();

            // Initialize ViewModel
            ViewModel = new UserHomeViewModel();
            this.DataContext = ViewModel;

            // Subscribe to the event
            ViewModel.ViewDetailsRequested += OnViewDetailsRequested;

            // Subscribe to PropertyChanged event to update UI when events load
            ViewModel.PropertyChanged += ViewModel_PropertyChanged;

            // Load user session data
            LoadUserSessionData();

            // IMPORTANT: Load events when the window is loaded
            this.Loaded += async (s, e) => await LoadEvents();
        }

        // Handles the event when user clicks View Details
        private void OnViewDetailsRequested(Event selectedEvent)
        {
            try
            {
                if (selectedEvent != null)
                {
                    // Check if user is logged in
                    if (SessionManager.IsUserLoggedIn())
                    {
                        // Open EventDetails window with the selected event ID
                        EventDetails eventDetailsWindow = new EventDetails(selectedEvent.EventId);
                        eventDetailsWindow.Show();
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Please login to view event details.", "Login Required",
                            MessageBoxButton.OK, MessageBoxImage.Information);

                        MainWindow loginWindow = new MainWindow();
                        loginWindow.ShowDialog();

                        // After login, check session and open event if logged in
                        if (SessionManager.IsUserLoggedIn())
                        {
                            EventDetails eventDetailsWindow = new EventDetails(selectedEvent.EventId);
                            eventDetailsWindow.Show();
                            this.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening event details: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ViewModel_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "FilteredEvents" || e.PropertyName == "IsLoading")
            {
                // Update UI when events change
                if (ViewModel.FilteredEvents != null && ViewModel.FilteredEvents.Count > 0)
                {
                    EventsItemsControl.Visibility = Visibility.Visible;
                    NoEventsBorder.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void LoadUserSessionData()
        {
            try
            {
                var userSession = SessionManager.GetCurrentUserSession();
                if (userSession != null)
                {
                    lblWelcome.Content = $"Hello, {userSession.FullName}!";
                    lblEmail.Content = userSession.Email;
                    this.Title = $"EventEase - Welcome {userSession.FullName}";
                }
                else
                {
                    // Don't close the window for guests, just show guest message
                    lblWelcome.Content = "Hello, Guest!";
                    lblEmail.Content = "Guest";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading session: {ex.Message}");
                lblWelcome.Content = "Hello, Guest!";
                lblEmail.Content = "Guest";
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

                // Use the ViewModel's LoadEventsAsync method
                await ViewModel.LoadEventsAsync();

                // Update UI based on results
                LoadingIndicator.Visibility = Visibility.Collapsed;

                if (ViewModel.FilteredEvents != null && ViewModel.FilteredEvents.Count > 0)
                {
                    EventsItemsControl.Visibility = Visibility.Visible;
                    NoEventsBorder.Visibility = Visibility.Collapsed;
                }
                else
                {
                    EventsItemsControl.Visibility = Visibility.Collapsed;
                    NoEventsBorder.Visibility = Visibility.Visible;
                }

                // Update event count text (though it's bound, this ensures it updates)
                txtEventCount.Text = $"Found {ViewModel.FilteredEvents?.Count ?? 0} events";
            }
            catch (Exception ex)
            {
                LoadingIndicator.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Error loading events: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnMyBookings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Navigate to My Bookings window
                if (SessionManager.IsUserLoggedIn())
                {
                    MyBookings myBookingsWindow = new MyBookings();
                    myBookingsWindow.Show();
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Please login to view your bookings.", "Login Required",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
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
                MessageBox.Show($"Error during logout: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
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

        // Clean up event subscriptions to prevent memory leaks
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (ViewModel != null)
            {
                ViewModel.ViewDetailsRequested -= OnViewDetailsRequested;
                ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            }
        }
    }
}