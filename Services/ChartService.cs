using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Models;

namespace EventEase.Services
{
    public class ChartService
    {
        private readonly string _connectionString;

        public ChartService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        public async Task<List<CategoryRevenueModel>> GetCategoryRevenueAsync()
        {
            var categoryRevenue = new List<CategoryRevenueModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            ISNULL(e.Category, 'Other') as Category,
                            ISNULL(SUM(p.Amount), 0) as Revenue
                        FROM dbo.Events e
                        LEFT JOIN dbo.Bookings b ON e.EventId = b.EventId AND b.Status = 'Confirmed'
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        GROUP BY e.Category
                        ORDER BY Revenue DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            decimal totalRevenue = 0;
                            var tempList = new List<CategoryRevenueModel>();

                            while (await reader.ReadAsync())
                            {
                                var revenue = reader.GetDecimal(1);
                                totalRevenue += revenue;

                                tempList.Add(new CategoryRevenueModel
                                {
                                    Category = reader.GetString(0),
                                    Revenue = revenue,
                                    Color = GetCategoryColor(reader.GetString(0))
                                });
                            }

                            // Calculate percentages
                            foreach (var item in tempList)
                            {
                                item.RevenuePercentage = totalRevenue > 0
                                    ? Math.Round((double)(item.Revenue / totalRevenue) * 100, 1)
                                    : 0;
                                categoryRevenue.Add(item);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetCategoryRevenueAsync: {ex.Message}");
            }

            return categoryRevenue;
        }

        public async Task<List<DailyRevenueModel>> GetDailyRevenueAsync(int days = 7)
        {
            var dailyRevenue = new List<DailyRevenueModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            CAST(b.BookingTime AS DATE) as Date,
                            ISNULL(COUNT(DISTINCT b.BookingId), 0) as Bookings,
                            ISNULL(SUM(p.Amount), 0) as Revenue
                        FROM dbo.Bookings b
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        WHERE b.Status = 'Confirmed'
                            AND b.BookingTime >= DATEADD(day, -@Days, GETDATE())
                        GROUP BY CAST(b.BookingTime AS DATE)
                        ORDER BY Date";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Days", days);
                        await conn.OpenAsync();

                        var dateDict = new Dictionary<DateTime, DailyRevenueModel>();

                        // Initialize all dates in range
                        for (int i = days - 1; i >= 0; i--)
                        {
                            var date = DateTime.Today.AddDays(-i);
                            dateDict[date] = new DailyRevenueModel
                            {
                                Date = date,
                                Revenue = 0,
                                Bookings = 0
                            };
                        }

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var date = reader.GetDateTime(0);
                                if (dateDict.ContainsKey(date))
                                {
                                    dateDict[date].Bookings = reader.GetInt32(1);
                                    dateDict[date].Revenue = reader.GetDecimal(2);
                                }
                            }
                        }

                        // Convert to list in order
                        foreach (var date in dateDict.Keys)
                        {
                            dailyRevenue.Add(dateDict[date]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetDailyRevenueAsync: {ex.Message}");
            }

            return dailyRevenue;
        }

        private string GetCategoryColor(string category)
        {
            switch (category?.ToLower())
            {
                case "concerts":
                    return "#9333EA"; // Purple
                case "sports":
                    return "#3B82F6"; // Blue
                case "theater":
                    return "#EC4899"; // Pink
                case "cultural":
                    return "#F59E0B"; // Orange
                case "movies":
                    return "#10B981"; // Green
                default:
                    return "#6B7280"; // Gray
            }
        }
    }
}