using System;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EventEase.View;
using EventEase.Views;


//========================================================================================================================
// ================================ DO NOT TOUCH ==================================
//========================================================================================================================

namespace EventEase.Views
{
    public partial class ForgotPasswordPage : Page
    {
        private readonly string connectionString = @"Data Source=localhost; Initial Catalog=EventEaseDB; Integrated Security=True; TrustServerCertificate=True;";
            
        public ForgotPasswordPage()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string email = EmailTextBox.Text.Trim();

            // 1️⃣ Empty Check
            if (string.IsNullOrWhiteSpace(email))
            {
                MessageBox.Show("Email is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2️⃣ Email Format Validation
            if (!IsValidEmail(email))
            {
                MessageBox.Show("Please enter a valid email address.",
                    "Invalid Email", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3️⃣ Check if email exists
            if (!IsEmailRegistered(email))
            {
                MessageBox.Show("This email is not registered.",
                    "Not Found", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 4️⃣ Generate OTP
            string otp = GenerateOTP();
            DateTime expiresAt = DateTime.Now.AddMinutes(5);

            // 5️⃣ Save OTP
            SaveOTP(email, otp, expiresAt);

            // 6️⃣ Send Email
            try
            {
                SendOtpEmail(email, otp);

                MessageBox.Show("OTP has been sent to your email.",
                    "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // 7️⃣ Navigate to Reset Password Page
                NavigationService.Navigate(new EnterOtpPage(email));

            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to send email.\n" + ex.Message,
                    "Email Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // 🔍 Check Email Exists
        private bool IsEmailRegistered(string email)
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Email", email);

                con.Open();
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        // 🔢 Generate 6-Digit OTP
        private string GenerateOTP()
        {
            Random rnd = new Random();
            return rnd.Next(100000, 999999).ToString();
        }

        // 💾 Save OTP to DB
        private void SaveOTP(string email, string otp, DateTime expiresAt)
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = @"INSERT INTO OTPs (Email, OTP, ExpiresAt)
                                 VALUES (@Email, @OTP, @ExpiresAt)";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@OTP", otp);
                cmd.Parameters.AddWithValue("@ExpiresAt", expiresAt);

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // 📧 Send OTP Email
        private void SendOtpEmail(string email, string otp)
        {
            MailMessage mail = new MailMessage();
            mail.From = new MailAddress("deepal.girase@gmailcom");
            mail.To.Add(email);
            mail.Subject = "EventEase Password Reset OTP";
            mail.Body = $"Your OTP for password reset is: {otp}\n\n" +
                $"This OTP is valid for 5 minutes.\n\n" +
                $"If you did not request this, please ignore this email.";

            SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587);
            smtp.Credentials = new NetworkCredential("deepal.girase@gmail.com", "wsgrbqncozeztswh");
            smtp.EnableSsl = true;
            smtp.Send(mail);
        }

        // ✅ Email Validation (RFC-Safe)
        private bool IsValidEmail(string email)
        {
            try
            {
                MailAddress addr = new MailAddress(email);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void BackToHome(object sender, MouseButtonEventArgs e)
        {
            NavigationService.Navigate(new HomePage());
        }
    }
}