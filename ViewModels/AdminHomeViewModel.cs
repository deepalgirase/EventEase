using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using EventEase.Models;
using EventEase.Services;

namespace EventEase.ViewModels
{
    public class AdminHomeViewModel : INotifyPropertyChanged
    {
        private readonly EventService _eventService;
        private ObservableCollection<Event> _events;
        private ObservableCollection<Event> _filteredEvents;
        private string _searchText;
        private string _selectedCategory;
        private bool _isLoading;
        private int _adminId;
        private string _adminEmail;
        private string _welcomeMessage;

        // Dashboard stats properties
        private int _totalEvents;
        private int _totalBookings;
        private decimal _totalRevenue;

        // Commands
        public ICommand ViewDetailsCommand { get; private set; }
        public ICommand RefreshCommand { get; private set; }
        public ICommand NavigateToAdminPanelCommand { get; private set; }
        public ICommand LogoutCommand { get; private set; }

        // Events for View to subscribe to
        public event Action<Event> ViewDetailsRequested;
        public event Action NavigateToAdminPanelRequested;
        public event Action LogoutRequested;

        public event PropertyChangedEventHandler PropertyChanged;

        public AdminHomeViewModel(int adminId, string adminEmail, string adminName)
        {
            _adminId = adminId;
            _adminEmail = adminEmail;
            _welcomeMessage = $"Hello, {adminName}!";

            _eventService = new EventService();
            _events = new ObservableCollection<Event>();
            _filteredEvents = new ObservableCollection<Event>();

            // Initialize commands
            ViewDetailsCommand = new RelayCommand<Event>(OnViewDetails);
            RefreshCommand = new RelayCommand(async () => await LoadEventsAsync());
            NavigateToAdminPanelCommand = new RelayCommand(OnNavigateToAdminPanel);
            LogoutCommand = new RelayCommand(OnLogout);

            Categories = new ObservableCollection<string>
            {
                "All Categories",
                "Concerts",
                "Sports",
                "Theater",
                "Cultural",
                "Movies"
            };
        }

        // Properties for binding
        public int AdminId
        {
            get => _adminId;
            set
            {
                _adminId = value;
                OnPropertyChanged();
            }
        }

        public string AdminEmail
        {
            get => _adminEmail;
            set
            {
                _adminEmail = value;
                OnPropertyChanged();
            }
        }

        public string WelcomeMessage
        {
            get => _welcomeMessage;
            set
            {
                _welcomeMessage = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<Event> Events
        {
            get => _events;
            set
            {
                _events = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<Event> FilteredEvents
        {
            get => _filteredEvents;
            set
            {
                _filteredEvents = value;
                OnPropertyChanged();
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                FilterEvents();
            }
        }

        public string SelectedCategory
        {
            get => _selectedCategory;
            set
            {
                _selectedCategory = value;
                OnPropertyChanged();
                FilterEvents();
            }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        // Dashboard Stats Properties
        public int TotalEvents
        {
            get => _totalEvents;
            set
            {
                _totalEvents = value;
                OnPropertyChanged();
            }
        }

        public int TotalBookings
        {
            get => _totalBookings;
            set
            {
                _totalBookings = value;
                OnPropertyChanged();
            }
        }

        public decimal TotalRevenue
        {
            get => _totalRevenue;
            set
            {
                _totalRevenue = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<string> Categories { get; set; }

        // Data loading methods
        public async Task LoadEventsAsync()
        {
            try
            {
                IsLoading = true;
                var events = await _eventService.GetUpcomingActiveEventsAsync();

                Events.Clear();
                foreach (var evt in events)
                {
                    Events.Add(evt);
                }

                FilteredEvents = new ObservableCollection<Event>(Events);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error loading events: {ex.Message}", "Error",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task LoadDashboardStatsAsync()
        {
            try
            {
                var upcomingEvents = await _eventService.GetUpcomingActiveEventsAsync();

                TotalEvents = upcomingEvents.Count;
                TotalBookings = upcomingEvents.Sum(e => e.TotalSeats - e.AvailableSeats);
                TotalRevenue = upcomingEvents.Sum(e => (e.TotalSeats - e.AvailableSeats) * e.Price);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading dashboard stats: {ex.Message}");
            }
        }

        public void FilterEvents()
        {
            if (Events == null || Events.Count == 0)
            {
                FilteredEvents = new ObservableCollection<Event>();
                return;
            }

            var filtered = Events.AsEnumerable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var searchLower = SearchText.ToLower();
                filtered = filtered.Where(e =>
                    (e.EventName != null && e.EventName.ToLower().Contains(searchLower)) ||
                    (e.Venue != null && e.Venue.ToLower().Contains(searchLower)) ||
                    (e.Description != null && e.Description.ToLower().Contains(searchLower)));
            }

            // Apply category filter
            if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != "All Categories")
            {
                filtered = filtered.Where(e => e.Category == SelectedCategory);
            }

            FilteredEvents = new ObservableCollection<Event>(filtered);
        }

        // Command handlers
        private void OnViewDetails(Event selectedEvent)
        {
            ViewDetailsRequested?.Invoke(selectedEvent);
        }

        private void OnNavigateToAdminPanel()
        {
            NavigateToAdminPanelRequested?.Invoke();
        }

        private void OnLogout()
        {
            LogoutRequested?.Invoke();
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // RelayCommand implementation for ICommand
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object parameter) => _execute();
    }

    public class RelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;
        private readonly Predicate<T> _canExecute;

        public RelayCommand(Action<T> execute, Predicate<T> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke((T)parameter) ?? true;
        public void Execute(object parameter) => _execute((T)parameter);
    }
}