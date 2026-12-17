using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading;
using System.Threading.Tasks;
using EventEase.Data;

namespace EventEase.Services
{
    public class EmailSchedulerService
    {
        private readonly EmailService _emailService;
        private readonly string _connectionString;
        private Timer _timer;

        public EmailSchedulerService()
        {
            _emailService = new EmailService();
            _connectionString = DbHelper.ConnectionString;
        }

        // Start the scheduler
        public void Start()
        {
            // Check every hour
            _timer = new Timer(async (e) => await CheckAndSendReminders(), null, TimeSpan.Zero, TimeSpan.FromHours(1));
            System.Diagnostics.Debug.WriteLine("Email scheduler started");
        }

        // Stop the scheduler
        public void Stop()
        {
            _timer?.Dispose();
            System.Diagnostics.Debug.WriteLine("Email scheduler stopped");
        }

        // Check for events that need reminders
        private async Task CheckAndSendReminders()
        {
            try
            {
                await Send24HourReminders();
                await Send2HourReminders();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in email scheduler: {ex.Message}");
            }
        }

        // Send reminders 24 hours before event
        private async Task Send24HourReminders()
        {
            DateTime targetTime = DateTime.Now.AddHours(24);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT 
                        b.BookingId,
                        u.Email,
                        u.FullName,
                        e.EventName,
                        e.EventDate,
                        e.EventTime,
                        e.Venue,
                        STUFF((SELECT ', ' + bs.SeatCode 
                               FROM dbo.BookingSeats bs 
                               WHERE bs.BookingId = b.BookingId 
                               FOR XML PATH('')), 1, 2, '') as Seats
                    FROM dbo.Bookings b
                    INNER JOIN dbo.Users u ON b.UserId = u.UserId
                    INNER JOIN dbo.Events e ON b.EventId = e.EventId
                    WHERE b.Status = 'Confirmed'
                        AND e.Status = 'Active'
                        AND CAST(e.EventDate AS DATE) = CAST(@TargetDate AS DATE)
                        AND DATEPART(HOUR, e.EventTime) = DATEPART(HOUR, @TargetTime)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@TargetDate", targetTime.Date);
                    cmd.Parameters.AddWithValue("@TargetTime", targetTime.TimeOfDay);

                    await conn.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string email = reader.GetString(1);
                            string name = reader.GetString(2);
                            string eventName = reader.GetString(3);
                            DateTime eventDate = reader.GetDateTime(4);
                            TimeSpan eventTime = reader.GetTimeSpan(5);
                            string venue = reader.GetString(6);
                            string seats = reader.IsDBNull(7) ? "Not assigned" : reader.GetString(7);
                            int eventId = reader.GetInt32(0);

                            // Send 24-hour reminder
                            await _emailService.SendEventReminderAsync(
                                email, name, eventName, eventDate, eventTime,
                                venue, seats, eventId);
                        }
                    }
                }
            }
        }

        // Send reminders 2 hours before event
        private async Task Send2HourReminders()
        {
            DateTime targetTime = DateTime.Now.AddHours(2);

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT 
                        b.BookingId,
                        u.Email,
                        u.FullName,
                        e.EventName,
                        e.EventDate,
                        e.EventTime,
                        e.Venue,
                        STUFF((SELECT ', ' + bs.SeatCode 
                               FROM dbo.BookingSeats bs 
                               WHERE bs.BookingId = b.BookingId 
                               FOR XML PATH('')), 1, 2, '') as Seats
                    FROM dbo.Bookings b
                    INNER JOIN dbo.Users u ON b.UserId = u.UserId
                    INNER JOIN dbo.Events e ON b.EventId = e.EventId
                    WHERE b.Status = 'Confirmed'
                        AND e.Status = 'Active'
                        AND CAST(e.EventDate AS DATE) = CAST(@TargetDate AS DATE)
                        AND DATEPART(HOUR, e.EventTime) = DATEPART(HOUR, @TargetTime)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@TargetDate", targetTime.Date);
                    cmd.Parameters.AddWithValue("@TargetTime", targetTime.TimeOfDay);

                    await conn.OpenAsync();
                    using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string email = reader.GetString(1);
                            string name = reader.GetString(2);
                            string eventName = reader.GetString(3);
                            DateTime eventDate = reader.GetDateTime(4);
                            TimeSpan eventTime = reader.GetTimeSpan(5);
                            string venue = reader.GetString(6);
                            string seats = reader.IsDBNull(7) ? "Not assigned" : reader.GetString(7);
                            int eventId = reader.GetInt32(0);

                            // Send 2-hour reminder
                            string subject = $"🔔 {eventName} Starts in 2 Hours!";
                            string body = $@"
                            <h2>Hello {name},</h2>
                            <p>Just a quick reminder that <strong>{eventName}</strong> starts in 2 hours!</p>
                            <p><strong>Time:</strong> {eventTime:hh\:mm tt}</p>
                            <p><strong>Venue:</strong> {venue}</p>
                            <p><strong>Your Seats:</strong> {seats}</p>
                            <p>Please arrive soon!</p>";

                            await _emailService.SendEventReminderAsync(
                                email, name, eventName, eventDate, eventTime,
                                venue, seats, eventId);
                        }
                    }
                }
            }
        }
    }
}