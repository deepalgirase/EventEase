using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Models;

namespace EventEase.Services
{
    public class AdminEventService
    {
        private readonly string _connectionString;

        public AdminEventService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        // Get all events for management
        public async Task<List<EventManagementModel>> GetAllEventsForManagementAsync()
        {
            var events = new List<EventManagementModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            e.EventId, 
                            e.EventName, 
                            e.Category, 
                            e.EventDate, 
                            e.Venue,
                            e.Status,
                            ISNULL(MIN(pt.Price), e.Price) as MinPrice,
                            ISNULL(MAX(pt.Price), e.Price) as MaxPrice
                        FROM dbo.Events e
                        LEFT JOIN dbo.EventPriceTiers pt ON e.EventId = pt.EventId
                        WHERE e.Status = 'Active'
                        GROUP BY 
                            e.EventId, e.EventName, e.Category, 
                            e.EventDate, e.Venue, e.Status, e.Price
                        ORDER BY e.EventDate DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                events.Add(new EventManagementModel
                                {
                                    EventId = reader.GetInt32(0),
                                    EventName = reader.GetString(1),
                                    Category = reader.IsDBNull(2) ? "General" : reader.GetString(2),
                                    EventDate = reader.GetDateTime(3),
                                    Venue = reader.GetString(4),
                                    Status = reader.GetString(5),
                                    MinPrice = reader.GetDecimal(6),
                                    MaxPrice = reader.GetDecimal(7)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetAllEventsForManagementAsync: {ex.Message}");
            }

            return events;
        }

        // Cancel event
        public async Task<bool> CancelEventAsync(int eventId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // Check if event has any confirmed bookings
                            string checkBookingsQuery = @"
                                SELECT COUNT(*) 
                                FROM dbo.Bookings 
                                WHERE EventId = @EventId AND Status = 'Confirmed'";

                            int bookingCount;
                            using (SqlCommand cmd = new SqlCommand(checkBookingsQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@EventId", eventId);
                                bookingCount = (int)await cmd.ExecuteScalarAsync();
                            }

                            // Update all confirmed bookings to 'Cancelled'
                            if (bookingCount > 0)
                            {
                                string updateBookingsQuery = @"
                                    UPDATE dbo.Bookings 
                                    SET Status = 'Cancelled' 
                                    WHERE EventId = @EventId AND Status = 'Confirmed'";

                                using (SqlCommand cmd = new SqlCommand(updateBookingsQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@EventId", eventId);
                                    await cmd.ExecuteNonQueryAsync();
                                }
                            }

                            // Update event status to 'Cancelled'
                            string updateEventQuery = @"
                                UPDATE dbo.Events 
                                SET Status = 'Cancelled' 
                                WHERE EventId = @EventId";

                            using (SqlCommand cmd = new SqlCommand(updateEventQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@EventId", eventId);
                                await cmd.ExecuteNonQueryAsync();
                            }

                            transaction.Commit();
                            return true;
                        }
                        catch
                        {
                            transaction.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cancelling event: {ex.Message}");
                return false;
            }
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
                                return new Event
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
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetEventByIdAsync: {ex.Message}");
            }

            return null;
        }
    }
}