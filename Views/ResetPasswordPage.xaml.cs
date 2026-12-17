using System.Windows;
using System.Windows.Controls;
using EventEase.Views;
using System;

//========================================================================================================================
// ================================ DO NOT TOUCH ==================================
//========================================================================================================================
namespace EventEase.Views
{
    public partial class ResetPasswordPage : Page
    {
        // ✅ REQUIRED constructor
        public ResetPasswordPage()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Password reset successful!");

            if (this.NavigationService != null)
            {
                this.NavigationService.Navigate(new LoginPage());
            }
        }
    }
}
