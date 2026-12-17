using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EventEase.Services;

namespace EventEase.Views
{
    public partial class RegisterPage : Page
    {
        public RegisterPage()
        {
            InitializeComponent();
            AdminSection.Visibility = Visibility.Collapsed;
        }

        // ================= VALIDATION HELPERS =================

        private bool IsValidName(string name)
        {
            return Regex.IsMatch(name, @"^[A-Za-z ]{3,}$");
        }

        private bool IsValidEmail(string email)
        {
            return AuthService.IsValidEmail(email);
        }

        private bool IsValidContact(string contact)
        {
            return Regex.IsMatch(contact, @"^\d{10}$");
        }

        private bool IsValidPassword(string password)
        {
            // At least 8 characters with uppercase, lowercase, number, and special char
            return Regex.IsMatch(
                password,
                @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$"
            );
        }

        // ================= UI EVENTS =================

        private void AdminCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            AdminSection.Visibility = Visibility.Visible;
        }

        private void AdminCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            AdminSection.Visibility = Visibility.Collapsed;
            AccessCodeTextBox.Clear();
        }

        // ================= CREATE ACCOUNT =================

        private void CreateAccount_Click(object sender, RoutedEventArgs e)
        {
            // Get input values
            string fullName = FullNameTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            string contact = ContactTextBox.Text.Trim();
            string password = PasswordBox.Password;
            string confirmPassword = ConfirmPasswordBox.Password;
            bool isAdmin = AdminCheckBox.IsChecked == true;
            string accessCode = AccessCodeTextBox.Text.Trim();

            // ---------- EMPTY FIELD CHECK ----------
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(contact) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                MessageBox.Show(
                    "Please fill all the required fields.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // ---------- FIELD VALIDATIONS ----------
            if (!IsValidName(fullName))
            {
                MessageBox.Show(
                    "Full name must contain at least 3 letters (no numbers or special characters).",
                    "Invalid Name",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                FullNameTextBox.Focus();
                return;
            }

            if (!IsValidEmail(email))
            {
                MessageBox.Show(
                    "Please enter a valid email address (e.g., user@example.com).",
                    "Invalid Email",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                EmailTextBox.Focus();
                return;
            }

            if (!IsValidContact(contact))
            {
                MessageBox.Show(
                    "Contact number must be exactly 10 digits.",
                    "Invalid Contact",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                ContactTextBox.Focus();
                return;
            }

            if (!IsValidPassword(password))
            {
                MessageBox.Show(
                    "Password must be at least 8 characters and include:\n" +
                    "• At least one uppercase letter (A-Z)\n" +
                    "• At least one lowercase letter (a-z)\n" +
                    "• At least one number (0-9)\n" +
                    "• At least one special character (@, #, $, etc.)",
                    "Weak Password",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                PasswordBox.Focus();
                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show(
                    "Password and Confirm Password do not match.",
                    "Password Mismatch",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                ConfirmPasswordBox.Clear();
                ConfirmPasswordBox.Focus();
                return;
            }

            // ---------- ADMIN VALIDATION ----------
            if (isAdmin && string.IsNullOrWhiteSpace(accessCode))
            {
                MessageBox.Show(
                    "Admin access code is required for admin registration.",
                    "Admin Validation",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                AccessCodeTextBox.Focus();
                return;
            }

            // ---------- CALL AUTH SERVICE ----------
            try
            {
                string message;
                bool success;

                if (isAdmin)
                {
                    // Register as Admin
                    success = AuthService.RegisterAdmin(
                        fullName,
                        email,
                        password,
                        contact,
                        accessCode,
                        out message);
                }
                else
                {
                    // Register as User
                    success = AuthService.RegisterUser(
                        fullName,
                        email,
                        password,
                        contact,
                        out message);
                }

                // Show result message
                MessageBox.Show(
                    message,
                    success ? "Registration Successful" : "Registration Failed",
                    MessageBoxButton.OK,
                    success ? MessageBoxImage.Information : MessageBoxImage.Error);

                // ---------- NAVIGATION ----------
                if (success)
                {
                    // Clear all fields
                    ClearAllFields();

                    // Navigate to login page
                    if (NavigationService != null)
                    {
                        NavigationService.Navigate(new LoginPage());
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "An error occurred during registration:\n\n" + ex.Message,
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ================= HELPER METHODS =================

        private void ClearAllFields()
        {
            FullNameTextBox.Clear();
            EmailTextBox.Clear();
            ContactTextBox.Clear();
            PasswordBox.Clear();
            ConfirmPasswordBox.Clear();
            AccessCodeTextBox.Clear();
            AdminCheckBox.IsChecked = false;
        }

        // ================= NAVIGATION =================

        private void BackToLogin_Click(object sender, MouseButtonEventArgs e)
        {
            if (NavigationService != null)
            {
                NavigationService.Navigate(new LoginPage());
            }
        }

        private void BackToHome_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null)
            {
                NavigationService.Navigate(new HomePage());
            }
        }

        // ================= OPTIONAL: TERMS CHECKBOX =================

        private void TermsCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            CreateAccountButton.IsEnabled = true;
        }

        private void TermsCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            CreateAccountButton.IsEnabled = false;
        }

        // ================= OPTIONAL: ENTER KEY SUPPORT =================

        private void ConfirmPasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && CreateAccountButton.IsEnabled)
            {
                CreateAccount_Click(sender, e);
            }
        }
    }
}