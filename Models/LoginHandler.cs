using System;
using System.Data.SqlClient;
using System.Web;

namespace EventEase.Models
{
    public class LoginHandler
    {
        private string connectionString;

        public LoginHandler(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public LoginResult AuthenticateUser(string email, string password, string accessCode = null)
        {
            // Check if it's an admin login (access code provided)
            if (!string.IsNullOrEmpty(accessCode))
            {
                return AuthenticateAdmin(email, password, accessCode);
            }
            else
            {
                return AuthenticateRegularUser(email, password);
            }
        }

        private LoginResult AuthenticateAdmin(string email, string password, string accessCode)
        {
            // First verify admin credentials
            const string query = @"
                SELECT AdminID, FullName, Email, AccessCode 
                FROM Admins 
                WHERE Email = @Email AND Password = @Password AND IsActive = 1";

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@Email", email);
                command.Parameters.AddWithValue("@Password", HashPassword(password));

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int adminId = reader.GetInt32(0);
                        string fullName = reader.GetString(1);
                        string adminEmail = reader.GetString(2);
                        string dbAccessCode = reader.GetString(3);

                        // Verify access code
                        if (dbAccessCode == accessCode)
                        {
                            // Create admin session
                            SessionManager.CreateAdminSession(adminId, fullName, adminEmail);

                            return new LoginResult
                            {
                                Success = true,
                                Role = "Admin",
                                FullName = fullName,
                                Email = adminEmail,
                                RedirectUrl = "~/Admin/Home.aspx"
                            };
                        }
                        else
                        {
                            return new LoginResult
                            {
                                Success = false,
                                ErrorMessage = "Invalid access code"
                            };
                        }
                    }
                }
            }

            return new LoginResult
            {
                Success = false,
                ErrorMessage = "Invalid email or password"
            };
        }

        private LoginResult AuthenticateRegularUser(string email, string password)
        {
            const string query = @"
                SELECT UserID, FullName, Email 
                FROM Users 
                WHERE Email = @Email AND Password = @Password AND IsActive = 1";

            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.AddWithValue("@Email", email);
                command.Parameters.AddWithValue("@Password", HashPassword(password));

                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int userId = reader.GetInt32(0);
                        string FullName = reader.GetString(1);
                        string userEmail = reader.GetString(2);

                        // Create user session
                        SessionManager.CreateUserSession(userId, FullName, userEmail);

                        return new LoginResult
                        {
                            Success = true,
                            Role = "User",
                            FullName = FullName,
                            Email = userEmail,
                            RedirectUrl = "~/User/Home.aspx"
                        };
                    }
                }
            }

            return new LoginResult
            {
                Success = false,
                ErrorMessage = "Invalid email or password"
            };
        }

        private string HashPassword(string password)
        {
            // Implement your password hashing logic here
            // For now, returning the plain text (NOT RECOMMENDED for production)
            return password;
        }
    }

    public class LoginResult
    {
        public bool Success { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string RedirectUrl { get; set; }
        public string ErrorMessage { get; set; }
    }
}