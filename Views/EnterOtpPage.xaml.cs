using System;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using EventEase.Views;

//========================================================================================================================

// ================================ DO NOT TOUCH ==================================
//========================================================================================================================

namespace EventEase.View
{
    public partial class EnterOtpPage : Page
    {
        private readonly string _email;

        private readonly string connectionString = @"Data Source=localhost; Initial Catalog=EventEaseDB; Integrated Security=True; TrustServerCertificate=True;";

        public EnterOtpPage(string email)
        {
            InitializeComponent();
            _email = email;
            txtEmail.Text = email;
        }

        private void VerifyOtp_Click(object sender, RoutedEventArgs e)
        {
            string otp = txtOtp.Text.Trim();

            if (string.IsNullOrEmpty(otp) || otp.Length != 6)
            {
                MessageBox.Show("Please enter a valid 6-digit OTP.");
                return;
            }

            if (!IsOtpValidFromDb(otp))
            {
                MessageBox.Show("Invalid or expired OTP.");
                return;
            }

            DeleteOtp();

            // ✅ C# 7.3 compatible
            if (this.NavigationService != null)
            {
                this.NavigationService.Navigate(new ResetPasswordPage());
            }
        }

        private bool IsOtpValidFromDb(string otp)
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query =
                    "SELECT COUNT(*) FROM OTPs " + "WHERE Email=@Email AND OTP=@OTP AND ExpiresAt > GETDATE()";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Email", _email);
                    cmd.Parameters.AddWithValue("@OTP", otp);

                    con.Open();
                    int count = (int)cmd.ExecuteScalar();
                    return count == 1;
                }
            }
        }

        private void DeleteOtp()
        {
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                string query = "DELETE FROM OTPs WHERE Email=@Email";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Email", _email);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
