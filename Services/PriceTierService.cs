using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Models;  // Changed from EventEase.Views
using EventEase.Data;

namespace EventEase.Services
{
    public class PriceTierService
    {
        private readonly string _connectionString;

        public PriceTierService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        public PriceTierService(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Get price tiers for an event
        public async Task<List<PriceTierModel>> GetEventPriceTiersAsync(int eventId)
        {
            var tiers = new List<PriceTierModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT TierId, TierName, Price, ColorCode
                        FROM dbo.EventPriceTiers 
                        WHERE EventId = @EventId
                        ORDER BY 
                            CASE 
                                WHEN TierName LIKE '%VIP%' THEN 1
                                WHEN TierName LIKE '%PREMIUM%' THEN 2
                                WHEN TierName LIKE '%STANDARD%' THEN 3
                                ELSE 4
                            END";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EventId", eventId);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                tiers.Add(new PriceTierModel
                                {
                                    TierId = reader.GetInt32(0),
                                    TierName = reader.IsDBNull(1) ? "" : reader.GetString(1),
                                    Price = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2),
                                    ColorCode = reader.IsDBNull(3) ? "#2563EB" : reader.GetString(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetEventPriceTiersAsync: {ex.Message}");
            }

            return tiers;
        }
    }
}