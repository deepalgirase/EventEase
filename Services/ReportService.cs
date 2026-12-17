using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Models;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using System.IO;

namespace EventEase.Services
{
    public class ReportService
    {
        private readonly string _connectionString;

        public ReportService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        // Get revenue report for date range
        public async Task<List<RevenueReportModel>> GetRevenueReportAsync(DateTime startDate, DateTime endDate)
        {
            var report = new List<RevenueReportModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            CAST(b.BookingTime AS DATE) as BookingDate,
                            COUNT(DISTINCT b.BookingId) as BookingsCount,
                            SUM(b.TicketsBooked) as TicketsSold,
                            ISNULL(SUM(p.Amount), 0) as Revenue
                        FROM dbo.Bookings b
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        WHERE b.Status = 'Confirmed'
                            AND CAST(b.BookingTime AS DATE) BETWEEN @StartDate AND @EndDate
                        GROUP BY CAST(b.BookingTime AS DATE)
                        ORDER BY BookingDate";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StartDate", startDate.Date);
                        cmd.Parameters.AddWithValue("@EndDate", endDate.Date);

                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                report.Add(new RevenueReportModel
                                {
                                    Date = reader.GetDateTime(0),
                                    BookingsCount = reader.GetInt32(1),
                                    TicketsSold = reader.GetInt32(2),
                                    Revenue = reader.GetDecimal(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetRevenueReportAsync: {ex.Message}");
            }

            return report;
        }

        // Get booking report for date range
        public async Task<List<BookingManagementModel>> GetBookingReportAsync(DateTime startDate, DateTime endDate)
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
                        WHERE b.Status = 'Confirmed'
                            AND CAST(b.BookingTime AS DATE) BETWEEN @StartDate AND @EndDate
                        ORDER BY b.BookingTime DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StartDate", startDate.Date);
                        cmd.Parameters.AddWithValue("@EndDate", endDate.Date);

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
                                    BookingDate = reader.GetDateTime(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetBookingReportAsync: {ex.Message}");
            }

            return bookings;
        }

        // Get event performance report
        public async Task<List<EventPerformanceModel>> GetEventPerformanceReportAsync(DateTime startDate, DateTime endDate)
        {
            var events = new List<EventPerformanceModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            e.EventName,
                            e.Category,
                            e.EventDate,
                            e.TotalSeats,
                            ISNULL(SUM(b.TicketsBooked), 0) as BookedSeats,
                            ISNULL(SUM(p.Amount), 0) as Revenue
                        FROM dbo.Events e
                        LEFT JOIN dbo.Bookings b ON e.EventId = b.EventId AND b.Status = 'Confirmed'
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        WHERE e.EventDate BETWEEN @StartDate AND @EndDate
                        GROUP BY e.EventId, e.EventName, e.Category, e.EventDate, e.TotalSeats
                        ORDER BY Revenue DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StartDate", startDate.Date);
                        cmd.Parameters.AddWithValue("@EndDate", endDate.Date);

                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                events.Add(new EventPerformanceModel
                                {
                                    EventName = reader.GetString(0),
                                    Category = reader.IsDBNull(1) ? "General" : reader.GetString(1),
                                    EventDate = reader.GetDateTime(2),
                                    TotalSeats = reader.GetInt32(3),
                                    BookedSeats = reader.GetInt32(4),
                                    Revenue = reader.GetDecimal(5)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetEventPerformanceReportAsync: {ex.Message}");
            }

            return events;
        }

        // Get customer analytics report
        public async Task<List<CustomerAnalyticsModel>> GetCustomerAnalyticsReportAsync(DateTime startDate, DateTime endDate)
        {
            var customers = new List<CustomerAnalyticsModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT 
                            u.FullName,
                            u.Email,
                            COUNT(DISTINCT b.BookingId) as TotalBookings,
                            ISNULL(SUM(p.Amount), 0) as TotalSpent,
                            MIN(b.BookingTime) as FirstBooking,
                            MAX(b.BookingTime) as LastBooking,
                            ISNULL(
                                (SELECT TOP 1 e.Category 
                                 FROM dbo.Bookings b2
                                 INNER JOIN dbo.Events e ON b2.EventId = e.EventId
                                 WHERE b2.UserId = u.UserId AND b2.Status = 'Confirmed'
                                 GROUP BY e.Category
                                 ORDER BY COUNT(*) DESC), 'N/A') as FavoriteCategory
                        FROM dbo.Users u
                        LEFT JOIN dbo.Bookings b ON u.UserId = b.UserId 
                            AND b.Status = 'Confirmed'
                            AND CAST(b.BookingTime AS DATE) BETWEEN @StartDate AND @EndDate
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        GROUP BY u.UserId, u.FullName, u.Email
                        HAVING COUNT(DISTINCT b.BookingId) > 0
                        ORDER BY TotalSpent DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StartDate", startDate.Date);
                        cmd.Parameters.AddWithValue("@EndDate", endDate.Date);

                        await conn.OpenAsync();
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                customers.Add(new CustomerAnalyticsModel
                                {
                                    CustomerName = reader.GetString(0),
                                    Email = reader.GetString(1),
                                    TotalBookings = reader.GetInt32(2),
                                    TotalSpent = reader.GetDecimal(3),
                                    FirstBooking = reader.GetDateTime(4),
                                    LastBooking = reader.GetDateTime(5),
                                    FavoriteCategory = reader.GetString(6)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetCustomerAnalyticsReportAsync: {ex.Message}");
            }

            return customers;
        }

        // Export to Excel
        public void ExportToExcel<T>(List<T> data, string reportName)
        {
            try
            {
                string fileName = $"{reportName}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);

                using (SpreadsheetDocument document = SpreadsheetDocument.Create(filePath, SpreadsheetDocumentType.Workbook))
                {
                    WorkbookPart workbookPart = document.AddWorkbookPart();
                    workbookPart.Workbook = new Workbook();

                    WorksheetPart worksheetPart = workbookPart.AddNewPart<WorksheetPart>();
                    worksheetPart.Worksheet = new Worksheet(new SheetData());

                    Sheets sheets = workbookPart.Workbook.AppendChild(new Sheets());
                    Sheet sheet = new Sheet()
                    {
                        Id = workbookPart.GetIdOfPart(worksheetPart),
                        SheetId = 1,
                        Name = reportName
                    };
                    sheets.Append(sheet);

                    SheetData sheetData = worksheetPart.Worksheet.GetFirstChild<SheetData>();

                    // Add header row
                    Row headerRow = new Row();

                    var properties = typeof(T).GetProperties();
                    foreach (var prop in properties)
                    {
                        if (!prop.Name.Contains("Formatted") && !prop.Name.Contains("Display"))
                        {
                            Cell cell = new Cell()
                            {
                                DataType = CellValues.String,
                                CellValue = new CellValue(prop.Name)
                            };
                            headerRow.AppendChild(cell);
                        }
                    }
                    sheetData.AppendChild(headerRow);

                    // Add data rows
                    foreach (var item in data)
                    {
                        Row dataRow = new Row();
                        foreach (var prop in properties)
                        {
                            if (!prop.Name.Contains("Formatted") && !prop.Name.Contains("Display"))
                            {
                                object value = prop.GetValue(item);
                                Cell cell = new Cell();

                                if (value is decimal || value is int || value is double)
                                {
                                    cell.DataType = CellValues.Number;
                                    cell.CellValue = new CellValue(value.ToString());
                                }
                                else if (value is DateTime dateTime)
                                {
                                    cell.DataType = CellValues.Date;
                                    cell.CellValue = new CellValue(dateTime.ToString("yyyy-MM-dd"));
                                }
                                else
                                {
                                    cell.DataType = CellValues.String;
                                    cell.CellValue = new CellValue(value?.ToString() ?? "");
                                }

                                dataRow.AppendChild(cell);
                            }
                        }
                        sheetData.AppendChild(dataRow);
                    }
                }

                System.Windows.MessageBox.Show($"Report exported successfully!\n\nFile saved to:\n{filePath}",
                    "Export Complete", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

                // Open the file
                System.Diagnostics.Process.Start(filePath);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Error exporting to Excel: {ex.Message}",
                    "Export Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }
}