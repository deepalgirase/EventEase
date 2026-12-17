using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Models;

namespace EventEase.Services
{
    public class AdminUserService
    {
        private readonly string _connectionString;

        public AdminUserService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        // Get all users with their booking statistics
        public async Task<List<UserManagementModel>> GetAllUsersWithStatsAsync()
        {
            var users = new List<UserManagementModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    // Fixed query - removed IsActive column and set default Status to "Active"
                    string query = @"
                        SELECT 
                            u.UserId,
                            u.FullName,
                            u.Email,
                            COUNT(DISTINCT b.BookingId) as TotalBookings,
                            ISNULL(SUM(p.Amount), 0) as TotalSpent,
                            'Active' as Status, -- Default status since IsActive column doesn't exist
                            ISNULL(MAX(b.BookingTime), '1900-01-01') as LastBookingDate
                        FROM dbo.Users u
                        LEFT JOIN dbo.Bookings b ON u.UserId = b.UserId AND b.Status = 'Confirmed'
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        GROUP BY u.UserId, u.FullName, u.Email
                        ORDER BY TotalSpent DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                users.Add(new UserManagementModel
                                {
                                    UserId = reader.GetInt32(0),
                                    FullName = reader.GetString(1),
                                    Email = reader.GetString(2),
                                    TotalBookings = reader.GetInt32(3),
                                    TotalSpent = reader.GetDecimal(4),
                                    Status = reader.GetString(5), // Now always "Active"
                                    LastBookingDate = reader.GetDateTime(6)
                                });
                            }
                        }
                    }
                }

                System.Diagnostics.Debug.WriteLine($"Loaded {users.Count} users successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetAllUsersWithStatsAsync: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }

            return users;
        }
    }
}