using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Models;
using EventEase.Data;

namespace EventEase.Services
{
    public class EventService
    {
        private readonly string _connectionString;

        public EventService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        public EventService(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Get all active events
        public async Task<List<Event>> GetAllActiveEventsAsync()
        {
            var events = new List<Event>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT EventId, EventName, Venue, EventDate, EventTime, 
                               TotalSeats, AvailableSeats, Price, Description, 
                               Category, Status, EventImage, UnlimitedBooking, 
                               EventHighlight
                        FROM dbo.Events 
                        WHERE Status = 'Active' 
                        ORDER BY EventDate ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var evt = new Event
                                {
                                    EventId = reader.GetInt32(0),
                                    EventName = reader.GetString(1),
                                    Venue = reader.GetString(2),
                                    EventDate = reader.GetDateTime(3),
                                    EventTime = reader.GetTimeSpan(4),
                                    TotalSeats = reader.GetInt32(5),
                                    AvailableSeats = reader.GetInt32(6),
                                    Price = reader.GetDecimal(7),
                                    Description = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Category = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    Status = reader.GetString(10)
                                };

                                // Handle image separately to avoid issues
                                if (!reader.IsDBNull(11))
                                {
                                    long length = reader.GetBytes(11, 0, null, 0, 0);
                                    byte[] imageData = new byte[length];
                                    reader.GetBytes(11, 0, imageData, 0, (int)length);
                                    evt.EventImage = imageData;
                                }
                                else
                                {
                                    evt.EventImage = null;
                                }

                                evt.UnlimitedBooking = reader.IsDBNull(12) ? (bool?)null : reader.GetBoolean(12);
                                evt.EventHighlight = reader.IsDBNull(13) ? "" : reader.GetString(13);

                                events.Add(evt);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetAllActiveEventsAsync: {ex.Message}");
                throw;
            }

            return events;
        }

        // Get upcoming active events (today or future)
        public async Task<List<Event>> GetUpcomingActiveEventsAsync()
        {
            var events = new List<Event>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT EventId, EventName, Venue, EventDate, EventTime, 
                               TotalSeats, AvailableSeats, Price, Description, 
                               Category, Status, EventImage, UnlimitedBooking, 
                               EventHighlight
                        FROM dbo.Events 
                        WHERE Status = 'Active' 
                        AND EventDate >= @CurrentDate
                        ORDER BY EventDate ASC, EventTime ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CurrentDate", DateTime.Today);

                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var evt = new Event
                                {
                                    EventId = reader.GetInt32(0),
                                    EventName = reader.GetString(1),
                                    Venue = reader.GetString(2),
                                    EventDate = reader.GetDateTime(3),
                                    EventTime = reader.GetTimeSpan(4),
                                    TotalSeats = reader.GetInt32(5),
                                    AvailableSeats = reader.GetInt32(6),
                                    Price = reader.GetDecimal(7),
                                    Description = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Category = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    Status = reader.GetString(10)
                                };

                                // Handle image separately
                                if (!reader.IsDBNull(11))
                                {
                                    long length = reader.GetBytes(11, 0, null, 0, 0);
                                    byte[] imageData = new byte[length];
                                    reader.GetBytes(11, 0, imageData, 0, (int)length);
                                    evt.EventImage = imageData;
                                }
                                else
                                {
                                    evt.EventImage = null;
                                }

                                evt.UnlimitedBooking = reader.IsDBNull(12) ? (bool?)null : reader.GetBoolean(12);
                                evt.EventHighlight = reader.IsDBNull(13) ? "" : reader.GetString(13);

                                events.Add(evt);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetUpcomingActiveEventsAsync: {ex.Message}");
                throw;
            }

            return events;
        }

        // Get event by ID
        public async Task<Event> GetEventByIdAsync(int eventId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT EventId, EventName, Venue, EventDate, EventTime, 
                               TotalSeats, AvailableSeats, Price, Description, 
                               Category, Status, EventImage, UnlimitedBooking, 
                               EventHighlight
                        FROM dbo.Events 
                        WHERE EventId = @EventId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EventId", eventId);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                // Log the raw values for debugging
                                System.Diagnostics.Debug.WriteLine($"EventId: {reader.GetInt32(0)}");
                                System.Diagnostics.Debug.WriteLine($"EventName: {reader.GetString(1)}");
                                System.Diagnostics.Debug.WriteLine($"EventDate Raw: {reader.GetDateTime(3)}");
                                System.Diagnostics.Debug.WriteLine($"EventTime Raw: {reader.GetTimeSpan(4)}");

                                var evt = new Event
                                {
                                    EventId = reader.GetInt32(0),
                                    EventName = reader.GetString(1),
                                    Venue = reader.GetString(2),
                                    EventDate = reader.GetDateTime(3),
                                    EventTime = reader.GetTimeSpan(4),
                                    TotalSeats = reader.GetInt32(5),
                                    AvailableSeats = reader.GetInt32(6),
                                    Price = reader.GetDecimal(7),
                                    Description = reader.IsDBNull(8) ? "" : reader.GetString(8),
                                    Category = reader.IsDBNull(9) ? "" : reader.GetString(9),
                                    Status = reader.GetString(10)
                                };

                                // Handle image separately
                                if (!reader.IsDBNull(11))
                                {
                                    long length = reader.GetBytes(11, 0, null, 0, 0);
                                    byte[] imageData = new byte[length];
                                    reader.GetBytes(11, 0, imageData, 0, (int)length);
                                    evt.EventImage = imageData;
                                }
                                else
                                {
                                    evt.EventImage = null;
                                }

                                evt.UnlimitedBooking = reader.IsDBNull(12) ? (bool?)null : reader.GetBoolean(12);
                                evt.EventHighlight = reader.IsDBNull(13) ? "" : reader.GetString(13);

                                return evt;
                            }

                            else
                            {
                                System.Diagnostics.Debug.WriteLine($"No event found with ID: {eventId}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetEventByIdAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                throw;
            }

            return null;
        }
    }
}