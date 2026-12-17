// Models/AdminSession.cs
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System;

namespace EventEase.Models
{
    public class AdminSession
    {
        public int AdminID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public DateTime LoginTime { get; set; }

        // Computed property for welcome message
        public string WelcomeMessage => $"Welcome, {FullName}";

        public void Clear()
        {
            AdminID = 0;
            FullName = null;
            Email = null;
        }
    }
}