using System;
using System.Windows;
using System.Windows.Controls;
using EventEase.Models;
using EventEase.ViewModels;

namespace EventEase.AdminPages
{
    public partial class AdminDashboardWindow : Window
    {
        private int _adminId;
        private AdminDashboardViewModel ViewModel { get; set; }

        public AdminDashboardWindow(int adminId)
        {
            InitializeComponent();
            _adminId = adminId;

            // Initialize ViewModel
            ViewModel = new AdminDashboardViewModel();
            this.DataContext = ViewModel;
        }

        private async void QuickReport_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button btn = sender as Button;
                string reportType = btn?.Tag?.ToString() ?? "";

                DateTime startDate = DateTime.Today;
                DateTime endDate = DateTime.Today;

                switch (reportType)
                {
                    case "Weekly":
                        startDate = DateTime.Today.AddDays(-7);
                        endDate = DateTime.Today;
                        ViewModel.SelectedReportType = "Revenue Report";
                        break;
                    case "Monthly":
                        startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                        endDate = DateTime.Today;
                        ViewModel.SelectedReportType = "Revenue Report";
                        break;
                    case "TopCustomers":
                        startDate = DateTime.Today.AddMonths(-3);
                        endDate = DateTime.Today;
                        ViewModel.SelectedReportType = "Customer Analytics";
                        break;
                }

                ViewModel.ReportStartDate = startDate;
                ViewModel.ReportEndDate = endDate;

                // Call the generate report method - make sure it's awaitable
                if (ViewModel.GenerateReportCommand != null && ViewModel.GenerateReportCommand.CanExecute(null))
                {
                    ViewModel.GenerateReportCommand.Execute(null);
                }

                // Optional: Show a message that report is being generated
                System.Windows.MessageBox.Show("Report is being generated and will open shortly...",
                    "Generating Report", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating quick report: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void HideAll()
        {
            OverviewSection.Visibility = Visibility.Collapsed;
            EventSection.Visibility = Visibility.Collapsed;
            BookingSection.Visibility = Visibility.Collapsed;
            ReportSection.Visibility = Visibility.Collapsed;
            UserSection.Visibility = Visibility.Collapsed;
        }

        private void Overview_Click(object sender, RoutedEventArgs e)
        {
            HideAll();
            OverviewSection.Visibility = Visibility.Visible;
        }

        private void Events_Click(object sender, RoutedEventArgs e)
        {
            HideAll();
            EventSection.Visibility = Visibility.Visible;
        }

        private void Bookings_Click(object sender, RoutedEventArgs e)
        {
            HideAll();
            BookingSection.Visibility = Visibility.Visible;
        }

        private void Reports_Click(object sender, RoutedEventArgs e)
        {
            HideAll();
            ReportSection.Visibility = Visibility.Visible;
        }

        private void Users_Click(object sender, RoutedEventArgs e)
        {
            HideAll();
            UserSection.Visibility = Visibility.Visible;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            AdminHomeWindow adminHome = new AdminHomeWindow(_adminId);
            adminHome.Show();
            this.Close();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            AddNewEvent addEvent = new AddNewEvent();
            addEvent.Show();
            this.Close();
        }
        // LOGOUT FUNCTIONALITY
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show("Are you sure you want to logout?", "Logout",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // Clear the admin session
                    SessionManager.ClearCurrentSession();

                    // Open login window
                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();

                    // Close current window
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error during logout: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}