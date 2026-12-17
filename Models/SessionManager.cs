// Models/SessionManager.cs
using System;
using System.Timers;
using System.Windows;

namespace EventEase.Models
{

    public static class SessionManager
    {
        // Current session property
        private static AdminSession _currentAdminSession;

        public static AdminSession CurrentAdminSession
        {
            get => _currentAdminSession;
            private set => _currentAdminSession = value;
        }

        // Constants for session keys
        private const string SESSION_TYPE_KEY = "EventEase_SessionType";
        private const string USER_DATA_KEY = "EventEase_UserData";
        private const string LAST_ACTIVITY_KEY = "EventEase_LastActivity";

        // Session timeout in minutes
        public static int SessionTimeoutMinutes = 30;

        // Timer for session timeout check
        private static Timer _sessionTimer;

        // Event for session expiration
        public static event EventHandler SessionExpired;

        public enum SessionType
        {
            None = 0,
            User = 1,
            Admin = 2
        }

        static SessionManager()
        {
            _sessionTimer = new Timer(60000);
            _sessionTimer.Elapsed += CheckSessionTimeout;
            _sessionTimer.AutoReset = true;
            _sessionTimer.Start();
        }

        private static void CheckSessionTimeout(object sender, ElapsedEventArgs e)
        {
            if (IsSessionExpired())
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    SessionExpired?.Invoke(null, EventArgs.Empty);
                    ClearCurrentSession();
                });
            }
        }

        // ============= ADMIN SESSION METHODS =============
        public static void CreateAdminSession(int adminId, string fullName, string email)
        {
            ClearCurrentSession();

            Application.Current.Properties[SESSION_TYPE_KEY] = SessionType.Admin;

            var adminData = new AdminSessionData
            {
                AdminID = adminId,
                FullName = fullName,
                Email = email
            };

            Application.Current.Properties[USER_DATA_KEY] = adminData;
            Application.Current.Properties[LAST_ACTIVITY_KEY] = DateTime.Now;

            _currentAdminSession = new AdminSession
            {
                AdminID = adminId,
                FullName = fullName,
                Email = email,
                LoginTime = DateTime.Now
            };
        }

        // ============= USER SESSION METHODS =============
        public static void CreateUserSession(int userId, string fullName, string email)
        {
            ClearCurrentSession();

            Application.Current.Properties[SESSION_TYPE_KEY] = SessionType.User;

            var userData = new UserSessionData
            {

                UserID = userId,
                FullName = fullName,
                Email = email
            };

            Application.Current.Properties[USER_DATA_KEY] = userData;
            Application.Current.Properties[LAST_ACTIVITY_KEY] = DateTime.Now;
        }

        // ============= CHECK LOGIN STATUS METHODS =============
        public static bool IsUserLoggedIn()
        {
            return GetCurrentSessionType() == SessionType.User;
        }

        public static bool IsAdminLoggedIn()
        {
            return GetCurrentSessionType() == SessionType.Admin;
        }

        public static bool IsLoggedIn()
        {
            return GetCurrentSessionType() != SessionType.None;
        }

        // ============= GET SESSION METHODS =============
        public static SessionType GetCurrentSessionType()
        {
            if (Application.Current?.Properties[SESSION_TYPE_KEY] == null)
                return SessionType.None;

            return (SessionType)Application.Current.Properties[SESSION_TYPE_KEY];
        }

        public static AdminSessionData GetCurrentAdminSession()
        {
            if (!IsAdminLoggedIn())
                return null;

            return Application.Current?.Properties[USER_DATA_KEY] as AdminSessionData;
        }

        public static UserSessionData GetCurrentUserSession()
        {
            if (!IsUserLoggedIn())
                return null;

            return Application.Current?.Properties[USER_DATA_KEY] as UserSessionData;
        }

        // ============= CLEAR SESSION METHODS =============
        public static void ClearCurrentSession()
        {
            if (Application.Current == null) return;

            Application.Current.Properties.Remove(SESSION_TYPE_KEY);
            Application.Current.Properties.Remove(USER_DATA_KEY);
            Application.Current.Properties.Remove(LAST_ACTIVITY_KEY);

            _currentAdminSession = null;
        }

        // ============= WELCOME MESSAGE METHODS =============
        public static string GetWelcomeMessage()
        {
            var sessionType = GetCurrentSessionType();

            switch (sessionType)
            {
                case SessionType.Admin:
                    var admin = GetCurrentAdminSession();
                    return admin != null ? $"Welcome back, {admin.FullName}! 👋 " : "Welcome, Admin!";

                case SessionType.User:
                    var user = GetCurrentUserSession();
                    return user != null ? $"Hello, {user.FullName}! 👋 " : "Hello, Guest!";

                default:
                    return "Hello, Guest!";
            }
        }

        public static string GetUserEmail()
        {
            var sessionType = GetCurrentSessionType();

            switch (sessionType)
            {
                case SessionType.Admin:
                    var admin = GetCurrentAdminSession();
                    return admin?.Email ?? string.Empty;

                case SessionType.User:
                    var user = GetCurrentUserSession();
                    return user?.Email ?? string.Empty;

                default:
                    return string.Empty;
            }
        }

        // ============= SESSION ACTIVITY METHODS =============
        public static void UpdateLastActivity()
        {
            if (Application.Current != null)
            {
                Application.Current.Properties[LAST_ACTIVITY_KEY] = DateTime.Now;
            }
        }

        public static bool IsSessionExpired()
        {
            if (Application.Current?.Properties[LAST_ACTIVITY_KEY] == null)
                return true;

            var lastActivity = (DateTime)Application.Current.Properties[LAST_ACTIVITY_KEY];
            return (DateTime.Now - lastActivity).TotalMinutes > SessionTimeoutMinutes;
        }
    }

    // ============= SESSION DATA CLASSES =============
    [Serializable]
    public class AdminSessionData
    {
        public int AdminID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
    }

    [Serializable]
    public class UserSessionData
    {
        public int UserID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
    }

}