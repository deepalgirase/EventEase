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
    public class UserHomeViewModel : INotifyPropertyChanged
    {
        private readonly EventService _eventService;
        private ObservableCollection<Event> _events;
        private ObservableCollection<Event> _filteredEvents;
        private string _searchText;
        private string _selectedCategory;
        private bool _isLoading;
        private string _connectionString = @"Data Source=localhost; Initial Catalog=EventEaseDB; Integrated Security=True; TrustServerCertificate=True;";

        public event PropertyChangedEventHandler PropertyChanged;

        // Command for View Details button
        public ICommand ViewDetailsCommand { get; private set; }

        // Event to notify the window when a event is selected
        public event Action<Event> ViewDetailsRequested;

        public UserHomeViewModel()
        {
            _eventService = new EventService(_connectionString);
            _events = new ObservableCollection<Event>();
            _filteredEvents = new ObservableCollection<Event>();

            // Initialize the command
            ViewDetailsCommand = new RelayCommand<Event>(ExecuteViewDetails);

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

        // Executes when View Details button is clicked
        private void ExecuteViewDetails(Event selectedEvent)
        {
            if (selectedEvent != null)
            {
                ViewDetailsRequested?.Invoke(selectedEvent);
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

        public ObservableCollection<string> Categories { get; set; }

        public async Task LoadEventsAsync()
        {
            try
            {
                IsLoading = true;
                System.Diagnostics.Debug.WriteLine("Starting to load events...");

                // Use GetUpcomingActiveEventsAsync to get only today and future events
                var events = await _eventService.GetUpcomingActiveEventsAsync();

                System.Diagnostics.Debug.WriteLine($"Loaded {events.Count} events from database");

                Events.Clear();
                foreach (var evt in events)
                {
                    Events.Add(evt);
                    System.Diagnostics.Debug.WriteLine($"Added event: {evt.EventName} - Date: {evt.EventDate}");
                }

                FilteredEvents = new ObservableCollection<Event>(Events);
                System.Diagnostics.Debug.WriteLine($"FilteredEvents count: {FilteredEvents.Count}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading events: {ex.Message}");
                System.Windows.MessageBox.Show($"Error loading events: {ex.Message}", "Error",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
                System.Diagnostics.Debug.WriteLine("Loading completed");
            }
        }

        public void FilterEvents()
        {
            if (Events == null || Events.Count == 0)
            {
                FilteredEvents = new ObservableCollection<Event>();
                return;
            }

            var query = Events.AsEnumerable();

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(SearchText) && SearchText != "🔍 Search your events here")
            {
                string search = SearchText.ToLower();
                query = query.Where(e =>
                    (e.EventName != null && e.EventName.ToLower().Contains(search)) ||
                    (e.Venue != null && e.Venue.ToLower().Contains(search)));
            }

            // Apply category filter
            if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != "All Categories")
            {
                query = query.Where(e => e.Category == SelectedCategory);
            }

            FilteredEvents = new ObservableCollection<Event>(query.OrderBy(e => e.EventDate));
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}