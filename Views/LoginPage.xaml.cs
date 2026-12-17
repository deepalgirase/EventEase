using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EventEase.AdminPages;
using EventEase.Models;
using EventEase.Services;
using EventEase.UserPages;

namespace EventEase.Views
{
    public partial class LoginPage : Page
    {
        // Track login attempts
        private int loginAttempts = 0;
        private const int MAX_ATTEMPTS = 3;

        public LoginPage()
        {
            InitializeComponent();
        }

        //═══════════════════════════════════════════════════════════════
        // ================= SIGN IN BUTTON CLICK ===================
        // ================= DO NOT change anything =================
        //═══════════════════════════════════════════════════════════════
        private void SignIn_Click(object sender, RoutedEventArgs e)
        {

            // Check if max attempts reached
            loginAttempts++;
            if (loginAttempts >= MAX_ATTEMPTS)
            {
                MessageBox.Show($"You have exceeded the maximum login attempts ({MAX_ATTEMPTS}).\n\n" + "You will be redirected to the Forgot Password page to reset your password.", "Login Attempts Exceeded",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                // Redirect to Forgot Password page
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new ForgotPasswordPage());
                }
                return;
            }

            // Get email from TextBox inside Border
            var emailTextBox = FindChild<TextBox>(EmailTextBox.Parent as Border, "TextBox");
            
            string email = EmailInput.Text;
            string password = PasswordBox.Password;
            string accessCode = AccessCodeBox?.Password ?? "";

            // Validate
            if (string.IsNullOrWhiteSpace(email))
            {
                MessageBox.Show("Please enter email address.");
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter password.");
                return;
            }

            // Call AuthService
            bool isLoginSuccess = AuthService.Login(email, password, accessCode, out bool isAdmin, out int userId, out int adminId, out string fullName, out string message);

            if (isLoginSuccess)
            {
                //// Store user info in application or session
                //Application.Current.Properties["UserId"] = userId;
                //Application.Current.Properties["AdminId"] = adminId;
                //Application.Current.Properties["FullName"] = fullName;
                //Application.Current.Properties["IsAdmin"] = isAdmin;
                //Application.Current.Properties["Email"] = email;

                MessageBox.Show(message);

                // Navigate based on user type
                if (isAdmin)
                {
                    SessionManager.CreateAdminSession(adminId, fullName, email);

                    // 2. THEN open the new window
                    AdminHomeWindow adminWindow = new AdminHomeWindow(adminId);
                    adminWindow.Show();

                    // 3. FINALLY close the login window
                    var parentWindow = Window.GetWindow(this);
                    if (parentWindow != null)
                    {
                        parentWindow.Close();
                    }

                }
                else
                {
                    SessionManager.CreateUserSession(userId, fullName, email);

                    // 2. THEN open the new window
                    UserHome userHome = new UserHome();
                    userHome.Show();

                    // 3. FINALLY close the login window
                    var parentWindow = Window.GetWindow(this);
                    if (parentWindow != null)
                    {
                        parentWindow.Close();
                    }
                }

            }
            else
            {
                MessageBox.Show(message, "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        // Helper method to find child control
        private T FindChild<T>(DependencyObject parent, string childName) where T : DependencyObject
        {
            if (parent == null) return null;

            int childrenCount = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childrenCount; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T && ((FrameworkElement)child).Name == childName)
                    return (T)child;

                var result = FindChild<T>(child, childName);
                if (result != null)
                    return result;
            }
            return null;
        }

        // ================= NAVIGATION =================

        private void BackToHome(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new HomePage());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Navigation error: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ForgotPassword_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new ForgotPasswordPage());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Navigation error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ================= ENTER KEY SUPPORT =================
        private void EmailTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PasswordBox.Focus();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AccessCodeBox.Focus();
            }
        }

        private void AccessCodeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SignIn_Click(sender, e);
            }
        }

        // ================= GOOGLE SIGN-IN =================
        // DO NOT MODIFY THIS METHOD (DO NOT CHANGE!!!)
        //═══════════════════════════════════════════════════════════════
        private async void ContinueWithGoogle_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Show loading message
                MessageBox.Show("A browser window will open for Google sign-in.\n\n" +
                    "Please sign in with your Google account.",
                    "Google Sign-In",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                // Call Google authentication
                var googleUser = await GoogleAuthService.LoginWithGoogleAsync();

                if (googleUser != null)
                {
                    // Save/login user
                    int userId;
                    string fullName;
                    string message;

                    bool success = GoogleAuthService.SaveGoogleUser(googleUser, out userId, out fullName, out message);

                    if (success)
                    {
                        // Create user session login
                        SessionManager.CreateUserSession(userId, fullName, googleUser.Email);

                        // Success!
                        MessageBox.Show( $"Welcome, {fullName}!\n\nSigned in with: {googleUser.Email}", "Login Successful", MessageBoxButton.OK, MessageBoxImage.Information);

                        // Open UserHome
                        UserHome userHome = new UserHome();
                        userHome.Show();

                        // Close login window
                        var parentWindow = Window.GetWindow(this);
                        if (parentWindow != null)
                        {
                            parentWindow.Close();
                        }
                    }
                    else
                    {
                        // Failed to save/login user
                        MessageBox.Show(message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    // User cancelled Google sign-in
                    MessageBox.Show("Google sign-in was cancelled.",
                        "Cancelled",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                // Handle errors
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}