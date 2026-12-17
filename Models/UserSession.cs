using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace EventEase.Models
{
    public static class UserSession
    {
        public static int UserID { get; set; }
        public static string FullName { get; set; }
        public static string Email { get; set; }
        public static DateTime LastActivityTime { get; set; }


        public static void StartSession(int userId, string fullName, string email)
        {
            UserID = userId;
            FullName = fullName;
            Email = email;
        }

        public static void Clear()
        {
            UserID = 0;
            FullName = null;
            Email = null;
        }

        // For future development: Add session timeout functionality
        public static bool IsLoggedIn()
        {
            return UserID > 0 && !string.IsNullOrEmpty(Email);
        }
        // For future development: Track last activity time for session timeout
        public static void UpdateLastActivity()
        {
            LastActivityTime = DateTime.Now;
        }
    }
}