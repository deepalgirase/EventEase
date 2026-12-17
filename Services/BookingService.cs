using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using EventEase.Data;
using EventEase.Extensions;
using EventEase.Models;
using EventEase.ViewModels;


namespace EventEase.Services
{
    public class BookingService
    {
        private readonly string _connectionString;

        public BookingService()
        {
            _connectionString = DbHelper.ConnectionString;
        }

        public BookingService(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Get occupied seats for an event
        public async Task<List<SeatModel>> GetOccupiedSeatsAsync(int eventId)
        {
            var occupiedSeats = new List<SeatModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT DISTINCT bs.SeatCode
                        FROM dbo.BookingSeats bs
                        INNER JOIN dbo.Bookings b ON bs.BookingId = b.BookingId
                        WHERE b.EventId = @EventId AND b.Status = 'Confirmed' 
                        AND bs.SeatCode IS NOT NULL";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@EventId", eventId);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                occupiedSeats.Add(new SeatModel
                                {
                                    SeatId = reader.GetString(0),
                                    IsOccupied = true
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting occupied seats: {ex.Message}");
            }

            return occupiedSeats;
        }

        // Book seats with complete payment and booking data
        public async Task<int> BookSeatsAsync(int eventId, int userId, List<SelectedSeatModel> selectedSeats, decimal totalAmount,
                                               string paymentId, string orderId, string paymentMode = "Razorpay")
        {
            int bookingId = 0;
            SqlConnection conn = null;
            SqlTransaction transaction = null;

            try
            {
                conn = new SqlConnection(_connectionString);
                await conn.OpenAsync();
                transaction = conn.BeginTransaction();

                // 1. Insert into Bookings table
                string bookingQuery = @" INSERT INTO dbo.Bookings (UserId, EventId, TicketsBooked, Status, BookingTime) OUTPUT INSERTED.BookingId VALUES (@UserId, @EventId, @TicketsBooked, @Status, @BookingTime)";

                int bookingIdResult;
                using (SqlCommand cmd = new SqlCommand(bookingQuery, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@UserId", userId);
                    cmd.Parameters.AddWithValue("@EventId", eventId);
                    cmd.Parameters.AddWithValue("@TicketsBooked", selectedSeats.Count);
                    cmd.Parameters.AddWithValue("@Status", "Confirmed");
                    cmd.Parameters.AddWithValue("@BookingTime", DateTime.Now);

                    bookingIdResult = (int)await cmd.ExecuteScalarAsync();
                }

                // 2. Insert into Payments table
                string paymentQuery = @"
                    INSERT INTO dbo.Payments (BookingId, Mode, Amount, Status, PaymentDate, RazorpayPaymentId, RazorpayOrderId)
                    OUTPUT INSERTED.PaymentId
                    VALUES (@BookingId, @Mode, @Amount, @Status, @PaymentDate, @RazorpayPaymentId, @RazorpayOrderId)";

                int paymentIdResult;
                using (SqlCommand cmd = new SqlCommand(paymentQuery, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@BookingId", bookingIdResult);
                    cmd.Parameters.AddWithValue("@Mode", paymentMode);
                    cmd.Parameters.AddWithValue("@Amount", totalAmount);
                    cmd.Parameters.AddWithValue("@Status", "Success");
                    cmd.Parameters.AddWithValue("@PaymentDate", DateTime.Now);
                    cmd.Parameters.AddWithValue("@RazorpayPaymentId", paymentId ?? "");
                    cmd.Parameters.AddWithValue("@RazorpayOrderId", orderId ?? "");

                    paymentIdResult = (int)await cmd.ExecuteScalarAsync();
                }

                // 3. Update Bookings table with PaymentId
                string updateBookingQuery = @"
                    UPDATE dbo.Bookings 
                    SET PaymentId = @PaymentId 
                    WHERE BookingId = @BookingId";

                using (SqlCommand cmd = new SqlCommand(updateBookingQuery, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@PaymentId", paymentIdResult);
                    cmd.Parameters.AddWithValue("@BookingId", bookingIdResult);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 4. Insert into BookingSeats table for each selected seat
                string seatQuery = @"
                    INSERT INTO dbo.BookingSeats (BookingId, SeatCode)
                    VALUES (@BookingId, @SeatCode)";

                foreach (var seat in selectedSeats)
                {
                    using (SqlCommand cmd = new SqlCommand(seatQuery, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingIdResult);
                        cmd.Parameters.AddWithValue("@SeatCode", seat.SeatId);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                // 5. Update available seats in Events table
                string updateEventQuery = @"
                    UPDATE dbo.Events 
                    SET AvailableSeats = AvailableSeats - @SeatCount 
                    WHERE EventId = @EventId AND AvailableSeats >= @SeatCount";

                using (SqlCommand cmd = new SqlCommand(updateEventQuery, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@EventId", eventId);
                    cmd.Parameters.AddWithValue("@SeatCount", selectedSeats.Count);

                    int rowsAffected = await cmd.ExecuteNonQueryAsync();
                    if (rowsAffected == 0)
                    {
                        throw new Exception("Not enough available seats");
                    }
                }

                transaction.Commit();
                bookingId = bookingIdResult;

                System.Diagnostics.Debug.WriteLine($"Booking successful! Booking ID: {bookingId}, Payment ID: {paymentIdResult}");

                // Send confirmation email (fire and forget - won't affect booking if email fails)
                _ = Task.Run(async () =>
                {
                    try
                    {
                        string seatNumbers = string.Join(", ", selectedSeats.Select(s => s.SeatId));
                        await EmailIntegration.SendBookingConfirmation(bookingIdResult, userId, eventId, seatNumbers, totalAmount);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to send confirmation email: {ex.Message}");
                    }
                });
            }
            catch (Exception ex)
            {
                transaction?.Rollback();
                System.Diagnostics.Debug.WriteLine($"Error booking seats: {ex.Message}");
                // Send payment failure email
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await EmailIntegration.SendPaymentFailure(userId, eventId, orderId ?? "N/A", ex.Message);
                    }
                    catch (Exception emailEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to send failure email: {emailEx.Message}");
                    }
                });
                throw new Exception($"Failed to complete booking: {ex.Message}", ex);

            }
            finally
            {
                transaction?.Dispose();
                conn?.Close();
                conn?.Dispose();
            }

            return bookingId;

        }

        // NEW METHOD: Get booking by ID
        public async Task<Booking> GetBookingByIdAsync(int bookingId)
        {
            Booking booking = null;

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT b.BookingId, b.UserId, b.EventId, b.TicketsBooked, b.PaymentId, b.Status, b.BookingTime,
                               p.PaymentId, p.Mode, p.Amount, p.Status, p.PaymentDate, p.RazorpayPaymentId, p.RazorpayOrderId
                        FROM dbo.Bookings b
                        LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                        WHERE b.BookingId = @BookingId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                booking = new Booking
                                {
                                    BookingId = reader.GetInt32(0),
                                    UserId = reader.GetInt32(1),
                                    EventId = reader.GetInt32(2),
                                    TicketsBooked = reader.GetInt32(3),
                                    PaymentId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                                    Status = reader.GetString(5),
                                    BookingTime = reader.IsDBNull(6) ? (DateTime?)null : reader.GetDateTime(6)
                                };

                                if (!reader.IsDBNull(7))
                                {
                                    booking.Payment = new Payment
                                    {
                                        PaymentId = reader.GetInt32(7),
                                        BookingId = booking.BookingId,
                                        Mode = reader.GetString(8),
                                        Amount = reader.GetDecimal(9),
                                        Status = reader.GetString(10),
                                        PaymentDate = reader.IsDBNull(11) ? (DateTime?)null : reader.GetDateTime(11),
                                        RazorpayPaymentId = reader.IsDBNull(12) ? "" : reader.GetString(12),
                                        RazorpayOrderId = reader.IsDBNull(13) ? "" : reader.GetString(13)
                                    };
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting booking: {ex.Message}");
            }

            return booking;
        }

        // Get seats for a booking
        public async Task<List<string>> GetBookingSeatsAsync(int bookingId)
        {
            var seats = new List<string>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                        SELECT SeatCode
                        FROM dbo.BookingSeats
                        WHERE BookingId = @BookingId AND SeatCode IS NOT NULL";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@BookingId", bookingId);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                seats.Add(reader.GetString(0));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting booking seats: {ex.Message}");
            }

            return seats;
        }

        // Get user's bookings with details
        // Get user's bookings with details
        public async Task<List<dynamic>> GetUserBookingsWithDetailsAsync(int userId)
        {
            var bookings = new List<dynamic>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @" SELECT b.BookingId, b.EventId, b.TicketsBooked, b.Status, b.BookingTime,
                       e.EventName, e.EventDate, e.EventTime, e.Venue,
                       p.PaymentId, p.Amount, p.RazorpayPaymentId, p.RazorpayOrderId
                FROM dbo.Bookings b
                INNER JOIN dbo.Events e ON b.EventId = e.EventId
                LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                WHERE b.UserId = @UserId
                ORDER BY b.BookingTime DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var booking = new
                                {
                                    BookingId = reader.GetInt32(0),
                                    EventId = reader.GetInt32(1),
                                    TicketsBooked = reader.GetInt32(2),
                                    Status = reader.GetString(3),
                                    BookingTime = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4),
                                    EventName = reader.GetString(5),
                                    EventDate = reader.GetDateTime(6),
                                    EventTime = reader.GetTimeSpan(7),
                                    Venue = reader.GetString(8),
                                    PaymentId = reader.IsDBNull(9) ? (int?)null : reader.GetInt32(9),
                                    Amount = reader.IsDBNull(10) ? 0 : reader.GetDecimal(10),
                                    RazorpayPaymentId = reader.IsDBNull(11) ? "" : reader.GetString(11),
                                    RazorpayOrderId = reader.IsDBNull(12) ? "" : reader.GetString(12)
                                };
                                bookings.Add(booking);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting user bookings: {ex.Message}");
            }

            return bookings;
        }

        // Cancel a booking
        // This method will update the booking status to 'Cancelled' and restore the available seats for the event
        public async Task<bool> CancelBookingAsync(int bookingId)
        {
            int userId = 0;
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    await conn.OpenAsync();
                    using (SqlTransaction transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            // Get booking details first
                            string getBookingQuery = @"SELECT EventId, TicketsBooked FROM dbo.Bookings WHERE BookingId = @BookingId AND Status = 'Confirmed'";

                            int eventId = 0;
                            int ticketsBooked = 0;

                            using (SqlCommand cmd = new SqlCommand(getBookingQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@BookingId", bookingId);
                                using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                                {
                                    if (await reader.ReadAsync())
                                    {
                                        eventId = reader.GetInt32(0);
                                        ticketsBooked = reader.GetInt32(1);
                                    }
                                    else
                                    {
                                        return false; // Booking not found or already cancelled
                                    }
                                }
                            }

                            // Update booking status
                            string updateBookingQuery = @"UPDATE dbo.Bookings SET Status = 'Cancelled' WHERE BookingId = @BookingId";

                            using (SqlCommand cmd = new SqlCommand(updateBookingQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@BookingId", bookingId);
                                await cmd.ExecuteNonQueryAsync();
                            }

                            // Restore available seats
                            string updateEventQuery = @"UPDATE dbo.Events SET AvailableSeats = AvailableSeats + @TicketsBooked WHERE EventId = @EventId";

                            using (SqlCommand cmd = new SqlCommand(updateEventQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@EventId", eventId);
                                cmd.Parameters.AddWithValue("@TicketsBooked", ticketsBooked);
                                await cmd.ExecuteNonQueryAsync();
                            }

                            transaction.Commit();
                            // Send cancellation email
                            _ = Task.Run(async () =>
                            {
                                try
                                {
                                    await EmailIntegration.SendCancellationConfirmation(bookingId, userId,
                                        "Processing", "5-7 business days");
                                }
                                catch (Exception ex)
                                {
                                    System.Diagnostics.Debug.WriteLine($"Failed to send cancellation email: {ex.Message}");
                                }
                            });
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
                System.Diagnostics.Debug.WriteLine($"Error cancelling booking: {ex.Message}");
                return false;
            }
        }

        public async Task<List<RecentBookingModel>> GetRecentBookingsAsync(int count)
        {
            var bookings = new List<RecentBookingModel>();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    string query = @"
                SELECT TOP (@Count) 
                    e.EventName,
                    u.Email as CustomerEmail,
                    p.Amount,
                    b.BookingTime
                FROM dbo.Bookings b
                INNER JOIN dbo.Events e ON b.EventId = e.EventId
                INNER JOIN dbo.Users u ON b.UserId = u.UserId
                LEFT JOIN dbo.Payments p ON b.PaymentId = p.PaymentId
                ORDER BY b.BookingTime DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Count", count);
                        await conn.OpenAsync();

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                bookings.Add(new RecentBookingModel
                                {
                                    EventName = reader.GetString(0),
                                    CustomerEmail = reader.GetString(1),
                                    Amount = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2),
                                    BookingDate = reader.IsDBNull(3) ? DateTime.Now : reader.GetDateTime(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting recent bookings: {ex.Message}");
            }

            return bookings;
        }


    }
}