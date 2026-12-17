using System;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using EventEase.Data;
using System.Threading.Tasks;
using EventEase.Extensions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EventEase.Services
{
    public static class AuthService
    {
        private static readonly string _connectionString = DbHelper.ConnectionString;

        // ═══════════════════════════════════════════════════════════════
        // SHA256 PASSWORD HASHING
        // ═══════════════════════════════════════════════════════════════
        private static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("X2"));
                }
                return builder.ToString();
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //                        LOGIN 
        // ═══════════════════════════════════════════════════════════════
        public static bool Login(string email, string password, string accessCode, out bool isAdmin, out int userId, out int adminId, out string fullName, out string message)
        {
            isAdmin = false;
            userId = 0;
            adminId = 0;
            fullName = "";
            message = "";

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                message = "Email and password are required.";
                return false;
            }

            email = email.Trim();
            password = password.Trim();
            accessCode = accessCode?.Trim();

            using (SqlConnection con = new SqlConnection(_connectionString))
            {
                con.Open();

                // ✅ FIRST: Hash the password before comparing
                string hashedPassword = HashPassword(password);

                // ================= USER CHECK =================
                string userQuery = @"SELECT UserId, FullName FROM Users WHERE Email = @Email AND Password = @Password";

                using (SqlCommand cmd = new SqlCommand(userQuery, con))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    cmd.Parameters.AddWithValue("@Password", hashedPassword); // Use hashed password

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            userId = reader.GetInt32(0);
                            fullName = reader.GetString(1);
                        }
                        else
                        {
                            message = "Invalid email or password.";
                            return false;
                        }
                    }
                }

                // ================= ADMIN ACCESS (OPTIONAL) =================
                if (!string.IsNullOrWhiteSpace(accessCode))
                {
                    // ✅ For admin login, also use hashed password in the query
                    string adminQuery = @"SELECT AccessCode FROM Admins WHERE Email = @Email AND Password = @Password";

                    using (SqlCommand cmd = new SqlCommand(adminQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Password", hashedPassword); // Use hashed password
                        object dbCode = cmd.ExecuteScalar();

                        if (dbCode == null)
                        {
                            message = "Admin account not found or invalid password.";
                            return false;
                        }

                        if (dbCode.ToString() != accessCode)
                        {
                            message = "Invalid admin access code.";
                            return false;
                        }

                        // ✅ ADMIN LOGIN SUCCESS
                        isAdmin = true;
                        //show windows message box with admin login successful
                        message = "Admin login successful.";
                        return true;
                    }
                }

                // ================= NORMAL USER LOGIN =================
                isAdmin = false;
                message = "Login successful."; // Set success message for normal user login
                return true;
            }
        }


        // ═══════════════════════════════════════════════════════════════
        // USER REGISTRATION     **(DO NOT CHANGE)**
        // ═══════════════════════════════════════════════════════════════
        public static bool RegisterUser( string fullName, string email, string password, string contact, out string message)
        {
            int newUserId = 0;
            message = "";

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                message = "Please fill all required fields.";
                return false;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    con.Open();

                    // Hash the password
                    string hashedPassword = HashPassword(password);

                    string query = @"INSERT INTO Users (FullName, Email, Password, Contact) VALUES (@FullName, @Email, @Password, @Contact)";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@FullName", fullName);
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Password", hashedPassword);
                        cmd.Parameters.AddWithValue("@Contact", contact ?? "");

                        int rows = cmd.ExecuteNonQuery();

                        if (rows > 0)
                        {
                            message = "Registration successful! Please login.";
                            // Send welcome email
                            _ = Task.Run(async () =>
                            {
                                try
                                {
                                    await EmailIntegration.SendWelcomeEmail(newUserId);
                                }
                                catch (Exception ex)
                                {
                                    System.Diagnostics.Debug.WriteLine($"Failed to send welcome email: {ex.Message}");
                                }
                            });
                            return true;
                        }
                        else
                        {
                            message = "Registration failed. Please try again.";
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                message = "Registration error: " + ex.Message;
                return false;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // ADMIN REGISTRATION **(DO NOT CHANGE)**
        // ═══════════════════════════════════════════════════════════════
        public static bool RegisterAdmin( string fullName, string email, string password, string contact, string accessCode, out string message)
        {
            message = "";

            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(accessCode))
            {
                message = "Please fill all required fields including access code.";
                return false;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    con.Open();
                    SqlTransaction tx = con.BeginTransaction();

                    try
                    {
                        // Hash the password
                        string hashedPassword = HashPassword(password);

                        // Insert into Users table
                        string userQuery = @"INSERT INTO Users (FullName, Email, Password, Contact) VALUES (@FullName, @Email, @Password, @Contact)";

                        using (SqlCommand userCmd = new SqlCommand(userQuery, con, tx))
                        {
                            userCmd.Parameters.AddWithValue("@FullName", fullName);
                            userCmd.Parameters.AddWithValue("@Email", email);
                            userCmd.Parameters.AddWithValue("@Password", hashedPassword);
                            userCmd.Parameters.AddWithValue("@Contact", contact ?? "");
                            userCmd.ExecuteNonQuery();
                        }

                        // Insert into Admins table
                        string adminQuery = @"INSERT INTO Admins (AccessCode, FullName, Email, Password, Contact) VALUES (@AccessCode, @FullName, @Email, @Password, @Contact)";

                        using (SqlCommand adminCmd = new SqlCommand(adminQuery, con, tx))
                        {
                            adminCmd.Parameters.AddWithValue("@AccessCode", accessCode);
                            adminCmd.Parameters.AddWithValue("@FullName", fullName);
                            adminCmd.Parameters.AddWithValue("@Email", email);
                            adminCmd.Parameters.AddWithValue("@Password", hashedPassword);
                            adminCmd.Parameters.AddWithValue("@Contact", contact ?? "");
                            adminCmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        message = "Admin registration successful! Please login.";
                        return true;
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                message = "Admin registration error: " + ex.Message;
                return false;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //       DO NOT CHANGE ANYTHING!!!!
        //       EMAIL VALIDATION
        // ═══════════════════════════════════════════════════════════════
        public static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //       DO NOT CHANGE ANYTHING!!!!
        // ═══════════════════════════════════════════════════════════════

        // Check if email exists in database
        public static bool EmailExists(string email)
        {
            try
            {
                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    con.Open();

                    string query = "SELECT COUNT(*) FROM Users WHERE Email = @Email";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);

                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }
        //___________________________________________________________________________________________________
        // ═══════════════════════════════════════════════════════════════
        //DO NOT CHANGE ANYTHING!!!!
        // ═══════════════════════════════════════════════════════════════
        // Login with just email (for Google users)
        public static bool LoginWithEmail( string email, out int userId, out string fullName, out string message)
        {
            userId = 0;
            fullName = "";
            message = "";

            try
            {
                using (SqlConnection con = new SqlConnection(_connectionString))
                {
                    con.Open();

                    string query = @" SELECT UserId, FullName FROM Users WHERE Email = @Email";

                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userId = reader.GetInt32(0);
                                fullName = reader.GetString(1);
                                message = "Login successful!";
                                return true;
                            }
                            else
                            {
                                message = "User not found.";
                                return false;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                message = "Login error: " + ex.Message;
                return false;
            }
        }
    }
}