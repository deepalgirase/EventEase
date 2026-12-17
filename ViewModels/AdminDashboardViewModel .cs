using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using EventEase.AdminPages;
using EventEase.Commands;
using EventEase.Models;
using EventEase.Services;


namespace EventEase.ViewModels
{
    public class AdminDashboardViewModel : INotifyPropertyChanged
    {
        private readonly EventService _eventService;
        private readonly BookingService _bookingService;
        private readonly AdminEventService _adminEventService;
        private readonly AdminBookingService _adminBookingService;
        private readonly AdminUserService _adminUserService;
        private readonly ReportService _reportService;
        private ObservableCollection<CategoryRevenueModel> _categoryRevenue;
        private ObservableCollection<DailyRevenueModel> _dailyRevenue;
        private decimal _totalRevenueAllTime;
        private int _totalBookingsAllTime;
        private double _averageGrowth;

        // Stats properties
        private int _totalEvents;
        private int _totalBookings;
        private decimal _totalRevenue;
        private decimal _avgTicketPrice;

        // Collections for different sections
        private ObservableCollection<RecentBookingModel> _recentBookings;
        private ObservableCollection<EventManagementModel> _events;
        private ObservableCollection<BookingManagementModel> _allBookings;
        private ObservableCollection<UserManagementModel> _users;

        // Report properties
        private DateTime _reportStartDate = DateTime.Today.AddMonths(-1);
        private DateTime _reportEndDate = DateTime.Today;
        private string _selectedReportType;
        private ObservableCollection<string> _reportTypes;

        // Commands
        public ICommand CancelEventCommand { get; private set; }
        public ICommand GenerateReportCommand { get; private set; }

        public event PropertyChangedEventHandler PropertyChanged;

        public AdminDashboardViewModel()
        {
            _eventService = new EventService();
            _bookingService = new BookingService();
            _adminEventService = new AdminEventService();
            _adminBookingService = new AdminBookingService();
            _adminUserService = new AdminUserService();
            _reportService = new ReportService(); 
            _chartService = new ChartService(); // Initialize chart service
            _recentBookings = new ObservableCollection<RecentBookingModel>();
            _events = new ObservableCollection<EventManagementModel>();
            _allBookings = new ObservableCollection<BookingManagementModel>();
            _users = new ObservableCollection<UserManagementModel>();
            _categoryRevenue = new ObservableCollection<CategoryRevenueModel>();
            _dailyRevenue = new ObservableCollection<DailyRevenueModel>();

            // Initialize report types
            _reportTypes = new ObservableCollection<string>
            {
                "Revenue Report",
                "Booking Report",
                "Event Performance",
                "Customer Analytics"
            };
            _selectedReportType = "Revenue Report";

            // Initialize commands - use RelayCommand without async void
            CancelEventCommand = new RelayCommand<int>(async (eventId) => await CancelEventAsync(eventId));
            GenerateReportCommand = new RelayCommand(async () => await GenerateReportAsync());

            LoadDashboardData();
            LoadEventsData();
            LoadAllBookingsData();
            LoadUsersData();
            LoadChartData(); // Load chart data on initialization

        }

        // Stats Properties
        public int TotalEvents
        {
            get => _totalEvents;
            set { _totalEvents = value; OnPropertyChanged(); }
        }

        public int TotalBookings
        {
            get => _totalBookings;
            set { _totalBookings = value; OnPropertyChanged(); }
        }

        public decimal TotalRevenue
        {
            get => _totalRevenue;
            set { _totalRevenue = value; OnPropertyChanged(); }
        }

        public decimal AvgTicketPrice
        {
            get => _avgTicketPrice;
            set { _avgTicketPrice = value; OnPropertyChanged(); }
        }

        private readonly ChartService _chartService;

        // Collections
        public ObservableCollection<RecentBookingModel> RecentBookings
        {
            get => _recentBookings;
            set { _recentBookings = value; OnPropertyChanged(); }
        }

        public ObservableCollection<EventManagementModel> Events
        {
            get => _events;
            set { _events = value; OnPropertyChanged(); }
        }

        public ObservableCollection<BookingManagementModel> AllBookings
        {
            get => _allBookings;
            set { _allBookings = value; OnPropertyChanged(); }
        }

        public ObservableCollection<UserManagementModel> Users
        {
            get => _users;
            set { _users = value; OnPropertyChanged(); }
        }

        // Report Properties
        public DateTime ReportStartDate
        {
            get => _reportStartDate;
            set { _reportStartDate = value; OnPropertyChanged(); }
        }

        public DateTime ReportEndDate
        {
            get => _reportEndDate;
            set { _reportEndDate = value; OnPropertyChanged(); }
        }

        public ObservableCollection<string> ReportTypes
        {
            get => _reportTypes;
            set { _reportTypes = value; OnPropertyChanged(); }
        }

        public string SelectedReportType
        {
            get => _selectedReportType;
            set { _selectedReportType = value; OnPropertyChanged(); }
        }

        public ObservableCollection<CategoryRevenueModel> CategoryRevenue
        {
            get => _categoryRevenue;
            set { _categoryRevenue = value; OnPropertyChanged(); }
        }

        public ObservableCollection<DailyRevenueModel> DailyRevenue
        {
            get => _dailyRevenue;
            set { _dailyRevenue = value; OnPropertyChanged(); }
        }

        public decimal TotalRevenueAllTime
        {
            get => _totalRevenueAllTime;
            set { _totalRevenueAllTime = value; OnPropertyChanged(); }
        }

        public int TotalBookingsAllTime
        {
            get => _totalBookingsAllTime;
            set { _totalBookingsAllTime = value; OnPropertyChanged(); }
        }

        public double AverageGrowth
        {
            get => _averageGrowth;
            set { _averageGrowth = value; OnPropertyChanged(); }
        }

        // Data Loading Methods
        private async void LoadDashboardData()
        {
            try
            {
                var events = await _eventService.GetAllActiveEventsAsync();
                TotalEvents = events.Count;

                var recentBookings = await _bookingService.GetRecentBookingsAsync(5);
                RecentBookings.Clear();
                foreach (var booking in recentBookings)
                {
                    RecentBookings.Add(booking);
                }

                TotalBookings = RecentBookings.Count;
                TotalRevenue = RecentBookings.Sum(b => b.Amount);
                AvgTicketPrice = TotalBookings > 0 ? TotalRevenue / TotalBookings : 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading dashboard: {ex.Message}");
            }
        }

        // change signature
        private async Task LoadChartDataAsync()
        {
            try
            {
                var categoryData = (await _chartService.GetCategoryRevenueAsync()) ?? new List<CategoryRevenueModel>();
                if (CategoryRevenue == null) CategoryRevenue = new ObservableCollection<CategoryRevenueModel>();
                CategoryRevenue.Clear();
                foreach (var item in categoryData) CategoryRevenue.Add(item);

                var dailyData = (await _chartService.GetDailyRevenueAsync(7)) ?? new List<DailyRevenueModel>();
                if (DailyRevenue == null) DailyRevenue = new ObservableCollection<DailyRevenueModel>();
                DailyRevenue.Clear();
                foreach (var item in dailyData) DailyRevenue.Add(item);

                TotalRevenueAllTime = CategoryRevenue.Sum(c => c.Revenue);
                TotalBookingsAllTime = DailyRevenue.Sum(d => d.Bookings);

                if (DailyRevenue.Count >= 2)
                {
                    var firstHalf = DailyRevenue.Take(DailyRevenue.Count / 2).Average(d => d.Revenue);
                    var secondHalf = DailyRevenue.Skip(DailyRevenue.Count / 2).Average(d => d.Revenue);
                    AverageGrowth = firstHalf > 0
                        ? Math.Round(((double)(secondHalf - firstHalf) / (double)firstHalf) * 100, 1)
                        : 0;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading chart data: {ex.Message}");
            }
        }

        private async void LoadChartData()
        {
            try
            {
                var categoryData = await _chartService.GetCategoryRevenueAsync();
                CategoryRevenue.Clear();
                foreach (var item in categoryData)
                {
                    CategoryRevenue.Add(item);
                }

                var dailyData = await _chartService.GetDailyRevenueAsync(7);
                DailyRevenue.Clear();
                foreach (var item in dailyData)
                {
                    DailyRevenue.Add(item);
                }

                // Calculate totals
                TotalRevenueAllTime = CategoryRevenue.Sum(c => c.Revenue);
                TotalBookingsAllTime = DailyRevenue.Sum(d => d.Bookings);

                // Calculate average growth (simplified)
                if (DailyRevenue.Count >= 2)
                {
                    var firstHalf = DailyRevenue.Take(DailyRevenue.Count / 2).Average(d => d.Revenue);
                    var secondHalf = DailyRevenue.Skip(DailyRevenue.Count / 2).Average(d => d.Revenue);
                    AverageGrowth = firstHalf > 0 ? Math.Round(((double)(secondHalf - firstHalf) / (double)firstHalf) * 100, 1) : 0;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading chart data: {ex.Message}");
            }
        }

        private async void LoadEventsData()
        {
            try
            {
                var events = await _adminEventService.GetAllEventsForManagementAsync();
                Events.Clear();
                foreach (var evt in events)
                {
                    Events.Add(evt);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading events: {ex.Message}");
            }
        }

        private async void LoadAllBookingsData()
        {
            try
            {
                var bookings = await _adminBookingService.GetAllBookingsAsync();
                AllBookings.Clear();
                foreach (var booking in bookings)
                {
                    AllBookings.Add(booking);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading bookings: {ex.Message}");
            }
        }

        private async void LoadUsersData()
        {
            try
            {
                var users = await _adminUserService.GetAllUsersWithStatsAsync();
                Users.Clear();
                foreach (var user in users)
                {
                    Users.Add(user);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading users: {ex.Message}");
            }
        }

        // Command Handlers
        private async Task CancelEventAsync(int eventId)
        {
            try
            {
                var evt = Events.FirstOrDefault(e => e.EventId == eventId);
                if (evt == null) return;

                var timeUntilEvent = evt.EventDate - DateTime.Now;
                var hoursUntilEvent = timeUntilEvent.TotalHours;

                if (hoursUntilEvent < 24)
                {
                    System.Windows.MessageBox.Show(
                        "❌ Cannot cancel event within 24 hours of start time.\n\n" +
                        "Reason: Attendees may already be traveling to the venue.",
                        "Cancellation Denied",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Warning);
                    return;
                }

                var result = System.Windows.MessageBox.Show(
                    $"⚠️ Are you sure you want to cancel this event?\n\n" +
                    $"Event: {evt.EventName}\n" +
                    $"Date: {evt.FormattedEventDate}\n\n" +
                    $"This will cancel all bookings and notify affected customers.",
                    "Confirm Cancellation",
                    System.Windows.MessageBoxButton.YesNo,
                    System.Windows.MessageBoxImage.Question);

                if (result == System.Windows.MessageBoxResult.Yes)
                {
                    bool success = await _adminEventService.CancelEventAsync(eventId);

                    if (success)
                    {
                        System.Windows.MessageBox.Show(
                            "✅ Event cancelled successfully!\n\n" +
                            "All bookings have been cancelled and seats have been released.",
                            "Cancellation Successful",
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Information);

                        // Refresh data
                        LoadEventsData();
                        LoadAllBookingsData();
                        LoadDashboardData();
                    }
                    else
                    {
                        System.Windows.MessageBox.Show(
                            "❌ Failed to cancel event. Please try again.",
                            "Error",
                            System.Windows.MessageBoxButton.OK,
                            System.Windows.MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error cancelling event: {ex.Message}",
                    "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private async Task GenerateReportAsync()
        {
            try
            {
                System.Windows.MessageBox.Show("Generating report...", "Please Wait",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

                switch (SelectedReportType)
                {
                    case "Revenue Report":
                        var revenueData = await _reportService.GetRevenueReportAsync(ReportStartDate, ReportEndDate);
                        _reportService.ExportToExcel(revenueData, "Revenue_Report");
                        break;

                    case "Booking Report":
                        var bookingData = await _reportService.GetBookingReportAsync(ReportStartDate, ReportEndDate);
                        _reportService.ExportToExcel(bookingData, "Booking_Report");
                        break;

                    case "Event Performance":
                        var eventData = await _reportService.GetEventPerformanceReportAsync(ReportStartDate, ReportEndDate);
                        _reportService.ExportToExcel(eventData, "Event_Performance");
                        break;

                    case "Customer Analytics":
                        var customerData = await _reportService.GetCustomerAnalyticsReportAsync(ReportStartDate, ReportEndDate);
                        _reportService.ExportToExcel(customerData, "Customer_Analytics");
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error generating report: {ex.Message}",
                    "Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void ExecuteLogout()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                var result = System.Windows.MessageBox.Show("Are you sure you want to logout?", "Logout",
                    System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question);

                if (result == System.Windows.MessageBoxResult.Yes)
                {
                    SessionManager.ClearCurrentSession();

                    var mainWindow = new MainWindow();
                    mainWindow.Show();

                    foreach (System.Windows.Window window in System.Windows.Application.Current.Windows)
                    {
                        if (window is AdminDashboardWindow)
                        {
                            window.Close();
                            break;
                        }
                    }
                }
            });
        }
    }

    // RecentBookingModel (keep as is)
    public class RecentBookingModel
    {
        public string EventName { get; set; }
        public string CustomerEmail { get; set; }
        public decimal Amount { get; set; }
        public DateTime BookingDate { get; set; }
        public string FormattedDate => BookingDate.ToString("yyyy-MM-dd");
        public string FormattedAmount => $"₹{Amount:N0}";
    }
}