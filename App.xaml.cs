using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using EventEase.Models;
using EventEase.Services;
using EventEase.Views;

namespace EventEase
{
    public partial class App : Application
    {
        private EmailSchedulerService _emailScheduler;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Subscribe to session expired event
            SessionManager.SessionExpired += OnSessionExpired;

            // Start the email scheduler
            _emailScheduler = new EmailSchedulerService();
            _emailScheduler.Start();

            // Register global event handlers for ALL input events
            EventManager.RegisterClassHandler(typeof(System.Windows.UIElement),
                System.Windows.UIElement.MouseDownEvent,
                new System.Windows.Input.MouseButtonEventHandler(OnGlobalInput));

            EventManager.RegisterClassHandler(typeof(System.Windows.UIElement),
                System.Windows.UIElement.KeyDownEvent,
                new System.Windows.Input.KeyEventHandler(OnGlobalInput));

            EventManager.RegisterClassHandler(typeof(System.Windows.Controls.TextBox),
                System.Windows.Controls.TextBox.TextChangedEvent,
                new System.Windows.Controls.TextChangedEventHandler(OnGlobalTextInput));
        }

        private void OnGlobalInput(object sender, System.Windows.Input.InputEventArgs e)
        {
            SessionManager.UpdateLastActivity();
            System.Diagnostics.Debug.WriteLine($"Global input detected - session updated at {DateTime.Now:T}");
        }

        private void OnGlobalTextInput(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            SessionManager.UpdateLastActivity();
            System.Diagnostics.Debug.WriteLine($"Text input detected - session updated at {DateTime.Now:T}");
        }

        //protected override void OnStartup(StartupEventArgs e)
        //{
        //    base.OnStartup(e);

        //    // Subscribe to session expired event
        //    SessionManager.SessionExpired += OnSessionExpired;

        //    // Start the email scheduler
        //    _emailScheduler = new EmailSchedulerService();
        //    _emailScheduler.Start();
        //}

        private void OnSessionExpired(object sender, EventArgs e)
        {
            // Show session expired message
            MessageBox.Show("Your session has expired due to inactivity. Please login again.",
                          "Session Expired",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);

            // Close all windows and show login
            foreach (Window window in Current.Windows)
            {
                window.Close();
            }

            // Show main window
            MainWindow mainWindow = new MainWindow();
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // Stop the email scheduler
            _emailScheduler?.Stop();
            // Unsubscribe from session expired event
            base.OnExit(e);
        }


    }
}

