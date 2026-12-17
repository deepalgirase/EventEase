using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Models;

namespace EventEase.Services
{
    public class AdminBookingService
    {
        private readonly string _connectionString;

        public AdminBookingService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        // Get all bookings for management
        public async Task<List<BookingManagementModel>> GetAllBookingsAsync()
        {
            var bookings = new List<BookingManagementModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            b.BookingId,
                            u.FullName as CustomerName,
                            e.EventName,
                            b.TicketsBooked,
                            ISNULL(p.Amount, 0) as Amount,
                            b.Status,
                            b.BookingTime
                        FROM dbo.Bookings b
                        INNER JOIN dbo.Users u ON b.UserId = u.UserId
                        INNER JOIN dbo.Events e ON b.EventId = e.EventId
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        ORDER BY b.BookingTime DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                bookings.Add(new BookingManagementModel
                                {
                                    BookingId = reader.GetInt32(0),
                                    CustomerName = reader.GetString(1),
                                    EventName = reader.GetString(2),
                                    SeatsBooked = reader.GetInt32(3),
                                    TotalAmount = reader.GetDecimal(4),
                                    Status = reader.GetString(5),
                                    BookingDate = reader.IsDBNull(6) ? DateTime.Now : reader.GetDateTime(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetAllBookingsAsync: {ex.Message}");
            }

            return bookings;
        }
    }
}