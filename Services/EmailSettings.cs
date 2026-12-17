using System;

namespace EventEase.Services
{
    public static class EmailSettings
    {
        // Gmail SMTP settings
        public const string SmtpServer = "smtp.gmail.com"; // Gmail SMTP server
        public const int SmtpPort = 587; // TLS port

        // IMPORTANT: You need to use an App Password, NOT your regular Gmail password
        // Steps to create App Password:
        // 1. Go to your Google Account → Security
        // 2. Enable 2-Factor Authentication
        // 3. Go to App Passwords
        // 4. Select "Mail" and "Windows Computer"
        // 5. Generate password and use it here
        public const string SmtpUsername = "deepal.girase@gmail.com";
        public const string SmtpPassword = "wsgrbqncozeztswh"; // Replace with actual App Password //wsgrbqncozeztswh //uyginowrtfywcret

        public const string FromEmail = "deepal.girase@gmail.com";
        public const string FromName = "EventEase";

        // Base URL for links (change for production)
        public const string BaseUrl = "http://localhost:5000";
    }
}