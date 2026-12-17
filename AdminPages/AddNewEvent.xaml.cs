using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using EventEase.Models; 

namespace EventEase.AdminPages
{
    
    public partial class AddNewEvent : Window
    {
        private string connectionString = @"Data Source=localhost; Initial Catalog=EventEaseDB; Integrated Security=True; TrustServerCertificate=True;";
        private List<string> eventHighlights = new List<string>();
        private List<Button> seatButtons = new List<Button>();
        private Dictionary<string, string> tierColors = new Dictionary<string, string>();

        private int _adminId;    // Simulated logged-in admin ID
       // //int eventId;


        public AddNewEvent()
        {
            InitializeComponent();
            InitializeTierColors();
            InitializeTimeLists();
            HideSeatingDesignSection();

            // Get admin ID from session
            var adminSession = SessionManager.GetCurrentAdminSession();
            if (adminSession != null)
            {
                _adminId = adminSession.AdminID;
            }
            else
            {
                MessageBox.Show("Your session has expired. Please login again.", "Session Expired",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                AdminHomeWindow adminHome = new AdminHomeWindow(0);
                adminHome.Show();
                this.Close();
            }
        }

        private void InitializeTierColors()
        {
            // Initialize tier colors from XAML
            tierColors["VIP"] = "#10B981";
            tierColors["PREMIUM"] = "#3B82F6";
            tierColors["STANDARD"] = "#F59E0B";
            tierColors["GENERAL"] = "#EF4444";
        }

        private void InitializeTimeLists()
        {
            // Select default time values
            if (lstHour.Items.Count > 0) lstHour.SelectedIndex = 8; // 09:00
            if (lstMinute.Items.Count > 0) lstMinute.SelectedIndex = 0; // 00
            if (lstMeridiem.Items.Count > 0) lstMeridiem.SelectedIndex = 0; // AM
            UpdateTimeDisplay();
        }

        #region Event Handlers for Basic Information

        private void ImageBorder_Click(object sender, MouseButtonEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.jpg; *.jpeg; *.png; *.bmp)|*.jpg; *.jpeg; *.png; *.bmp",
                Title = "Select Event Image",
                CheckFileExists = true,
                Multiselect = false
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    FileInfo fileInfo = new FileInfo(openFileDialog.FileName);

                    // Check file size (5MB limit)
                    if (fileInfo.Length > 5 * 1024 * 1024)
                    {
                        MessageBox.Show("File size exceeds 5MB limit. Please select a smaller image.", "File Too Large", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    // Load and display image
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(openFileDialog.FileName);
                    bitmap.EndInit();

                    imgPreview.Source = bitmap;
                    imgPreview.Visibility = Visibility.Visible;
                    imgPlaceholder.Visibility = Visibility.Collapsed;
                    txtStatus.Text = $"{fileInfo.Name} ({fileInfo.Length / 1024} KB)";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading image: {ex.Message}",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void txtEventTime_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            TimePopup.IsOpen = true;
        }

        private void Time_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstHour.SelectedItem != null && lstMinute.SelectedItem != null && lstMeridiem.SelectedItem != null)
            {
                UpdateTimeDisplay();
            }
        }

        private void UpdateTimeDisplay()
        {
            string hour = ((ListBoxItem)lstHour.SelectedItem).Content.ToString();
            string minute = ((ListBoxItem)lstMinute.SelectedItem).Content.ToString();
            string meridiem = ((ListBoxItem)lstMeridiem.SelectedItem).Content.ToString();
            txtEventTime.Text = $"{hour}:{minute} {meridiem}";
        }

        #endregion

        #region Seating Configuration Handlers

        private void chkUnlimitedBooking_Checked(object sender, RoutedEventArgs e)
        {
            HideSeatingDesignSection();
            txtTotalSeats.IsEnabled = false;
            txtTotalSeats.Background = Brushes.LightGray;
        }

        private void chkUnlimitedBooking_Unchecked(object sender, RoutedEventArgs e)
        {
            ShowSeatingDesignSection();
            txtTotalSeats.IsEnabled = true;
            txtTotalSeats.Background = Brushes.White;
        }

        private void HideSeatingDesignSection()
        {
            DesignSeatingSection.Visibility = Visibility.Collapsed;
            DesignSeatingSection.Height = 0;
        }

        private void ShowSeatingDesignSection()
        {
            DesignSeatingSection.Visibility = Visibility.Visible;
            DesignSeatingSection.Height = 916;
            GenerateSeatingLayout();
        }

        private void GenerateSeatingLayout()
        {
            try
            {
                SeatGrid.Children.Clear();
                seatButtons.Clear();

                if (!int.TryParse(txtRows.Text, out int rows) || !int.TryParse(txtColumns.Text, out int columns))
                {
                    MessageBox.Show("Please enter valid numbers for rows and columns.");
                    return;
                }

                // Validate seat limits
                int totalSeats = rows * columns;
                if (totalSeats > 200)
                {
                    MessageBox.Show("Maximum 200 seats allowed. Reduce rows or columns.");
                    return;
                }
                if (totalSeats < 10)
                {
                    MessageBox.Show("Minimum 10 seats required. Increase rows or columns.");
                    return;
                }

                // Update total seats display
                txtTotalSeats.Text = totalSeats.ToString();

                // Create grid layout
                for (int row = 0; row < rows; row++)
                {
                    for (int col = 0; col < columns; col++)
                    {
                        string seatCode = $"{(char)('A' + row)}{col + 1}";

                        Button seatButton = new Button
                        {
                            Content = seatCode,
                            Style = (Style)FindResource("SeatButtonStyle"),
                            Tag = seatCode,
                            Background = GetSeatColorBasedOnPosition(row, rows)
                        };

                        // Assign tier name based on position
                        string tierName = GetTierNameBasedOnPosition(row, rows);
                        seatButton.Tag = $"{seatCode}|{tierName}";

                        seatButton.Click += SeatButton_Click;

                        Grid.SetRow(seatButton, row);
                        Grid.SetColumn(seatButton, col);
                        SeatGrid.Children.Add(seatButton);
                        seatButtons.Add(seatButton);
                    }
                }

                // Update grid rows and columns definitions
                SeatGrid.RowDefinitions.Clear();
                SeatGrid.ColumnDefinitions.Clear();

                for (int i = 0; i < rows; i++)
                {
                    SeatGrid.RowDefinitions.Add(new RowDefinition());
                }

                for (int i = 0; i < columns; i++)
                {
                    SeatGrid.ColumnDefinitions.Add(new ColumnDefinition());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating seating layout: {ex.Message}");
            }
        }

        private SolidColorBrush GetSeatColorBasedOnPosition(int row, int totalRows)
        {
            // Assign colors based on row position (front rows get VIP colors, etc.)
            if (row < totalRows * 0.25) // First 25% rows - VIP
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#10B981"));
            else if (row < totalRows * 0.5) // 25-50% rows - Premium
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6"));
            else if (row < totalRows * 0.75) // 50-75% rows - Standard
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B"));
            else // Last 25% rows - General
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));
        }

        private string GetTierNameBasedOnPosition(int row, int totalRows)
        {
            if (row < totalRows * 0.25)
                return "VIP";
            else if (row < totalRows * 0.5)
                return "PREMIUM";
            else if (row < totalRows * 0.75)
                return "STANDARD";
            else
                return "GENERAL";
        }

        private void SeatButton_Click(object sender, RoutedEventArgs e)
        {
            Button seatButton = (Button)sender;
            // Toggle seat selection (you can implement seat selection logic here)
            if (seatButton.Background == Brushes.LightGray)
            {
                // Reset to original color based on position
                string[] parts = seatButton.Tag.ToString().Split('|');
                if (parts.Length > 1)
                {
                    string tierName = parts[1];
                    if (tierColors.ContainsKey(tierName))
                    {
                        seatButton.Background = new SolidColorBrush(
                            (Color)ColorConverter.ConvertFromString(tierColors[tierName]));
                    }
                }
            }
            else
            {
                seatButton.Background = Brushes.LightGray; // Mark as unavailable
            }
        }

        #endregion

        #region Button Click Handlers

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            // Clear all input fields
            imgPreview.Source = null;
            imgPreview.Visibility = Visibility.Collapsed;
            imgPlaceholder.Visibility = Visibility.Visible;
            txtEventName.Text = "";
            cmbCategory.SelectedIndex = -1;
            dpEventDate.SelectedDate = null;
            txtEventTime.Text = "--:-- --";
            txtVenue.Text = "";
            txtDescription.Text = "";
            txtEventHighlight.Text = "";
            txtVIPName.Text = "VIP";
            txtVIPPrice.Text = "1000";
            txtPremiumName.Text = "PREMIUM";
            txtPremiumPrice.Text = "750";
            txtStandardName.Text = "STANDARD";
            txtStandardPrice.Text = "500";
            txtGeneralName.Text = "GENERAL";
            txtGeneralPrice.Text = "250";
            chkUnlimitedBooking.IsChecked = false;
            txtTotalSeats.Text = "200";
            txtRows.Text = "20";
            txtColumns.Text = "10";
            txtUpiId.Text = "";
            txtAccountHolderName.Text = "";
            txtBankName.Text = "";
            txtAccountNumber.Text = "";
            txtIfscCode.Text = "";

            MessageBox.Show("All fields have been cleared.", "Cancelled",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void btnCreateEvent_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Validate all required fields
                if (!ValidateInputs())
                    return;

                // Save event to database
                int eventId = SaveEventToDatabase();

                if (eventId > 0)
                {
                    // Save price tiers
                    SavePriceTiers(eventId);

                    // Save admin payout details
                    SaveAdminPayoutDetails(eventId);

                    // Save seating arrangement if applicable
                    if (!chkUnlimitedBooking.IsChecked == true)
                    {
                        SaveSeatingArrangement(eventId);
                    }
                    // Show success message
                    MessageBox.Show("Event created successfully!", "Success",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    // navigate to event details page or refresh event list (you can implement navigation here)
                    AdminHomeWindow adminHome = new AdminHomeWindow(_adminId);
                    adminHome.Show();
                    // Close window or navigate away
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                // Log error (you can implement logging here)
                MessageBox.Show($"Error creating event: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                
            }
        }

        private bool ValidateInputs()
        {
            // Validate Event Name
            if (string.IsNullOrWhiteSpace(txtEventName.Text))
            {
                MessageBox.Show("Event Name is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtEventName.Focus();
                return false;
            }

            // Validate Category
            if (cmbCategory.SelectedItem == null)
            {
                MessageBox.Show("Please select a category.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbCategory.Focus();
                return false;
            }

            // Validate Date (must be future date)
            if (dpEventDate.SelectedDate == null)
            {
                MessageBox.Show("Event Date is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                dpEventDate.Focus();
                return false;
            }

            DateTime selectedDate = dpEventDate.SelectedDate.Value;
            if (selectedDate.Date <= DateTime.Today)
            {
                MessageBox.Show("Event Date must be a future date.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                dpEventDate.Focus();
                return false;
            }

            // Validate Time
            if (txtEventTime.Text == "--:-- --")
            {
                MessageBox.Show("Event Time is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtEventTime.Focus();
                return false;
            }

            // Validate Venue
            if (string.IsNullOrWhiteSpace(txtVenue.Text))
            {
                MessageBox.Show("Venue is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtVenue.Focus();
                return false;
            }

            // Validate Description
            if (string.IsNullOrWhiteSpace(txtDescription.Text))
            {
                MessageBox.Show("Description is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtDescription.Focus();
                return false;
            }

            // Validate Total Seats
            if (!int.TryParse(txtTotalSeats.Text, out int totalSeats))
            {
                MessageBox.Show("Please enter a valid number for Total Seats.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTotalSeats.Focus();
                return false;
            }

            if (totalSeats < 10 || totalSeats > 200)
            {
                MessageBox.Show("Total Seats must be between 10 and 200.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtTotalSeats.Focus();
                return false;
            }

            // Validate pricing tiers
            if (!ValidatePriceTiers())
                return false;

            // Validate admin payout details
            if (!ValidateAdminPayoutDetails())
                return false;

            return true;
        }

        private bool ValidatePriceTiers()
        {
            // Validate VIP
            if (string.IsNullOrWhiteSpace(txtVIPName.Text) || !decimal.TryParse(txtVIPPrice.Text, out decimal vipPrice))
            {
                MessageBox.Show("Please enter valid VIP tier details.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Validate Premium
            if (string.IsNullOrWhiteSpace(txtPremiumName.Text) || !decimal.TryParse(txtPremiumPrice.Text, out decimal premiumPrice))
            {
                MessageBox.Show("Please enter valid Premium tier details.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Validate Standard
            if (string.IsNullOrWhiteSpace(txtStandardName.Text) || !decimal.TryParse(txtStandardPrice.Text, out decimal standardPrice))
            {
                MessageBox.Show("Please enter valid Standard tier details.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Validate General
            if (string.IsNullOrWhiteSpace(txtGeneralName.Text) || !decimal.TryParse(txtGeneralPrice.Text, out decimal generalPrice))
            {
                MessageBox.Show("Please enter valid General tier details.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private bool ValidateAdminPayoutDetails()
        {
            if (string.IsNullOrWhiteSpace(txtUpiId.Text))
            {
                MessageBox.Show("UPI ID is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtUpiId.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtAccountHolderName.Text))
            {
                MessageBox.Show("Account Holder Name is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtAccountHolderName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtBankName.Text))
            {
                MessageBox.Show("Bank Name is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtBankName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtAccountNumber.Text))
            {
                MessageBox.Show("Account Number is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtAccountNumber.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtIfscCode.Text))
            {
                MessageBox.Show("IFSC Code is required.", "Validation Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtIfscCode.Focus();
                return false;
            }

            return true;
        }

        #endregion

        #region Database OperationS

        private int SaveEventToDatabase()
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"
                INSERT INTO dbo.Events 
                (EventName, Venue, EventDate, EventTime, TotalSeats, AvailableSeats, 
                 Price, Description, Category, Status, CreatedBy, CreatedAt, 
                 EventImage, UnlimitedBooking, EventHighlight)
                OUTPUT INSERTED.EventId
                VALUES 
                (@EventName, @Venue, @EventDate, @EventTime, @TotalSeats, @AvailableSeats, 
                 @Price, @Description, @Category, @Status, @CreatedBy, @CreatedAt, 
                 @EventImage, @UnlimitedBooking, @EventHighlight)";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    // Get average price from tiers for main event price
                    decimal avgPrice = (GetPrice(txtVIPPrice.Text) + GetPrice(txtPremiumPrice.Text) +
                                       GetPrice(txtStandardPrice.Text) + GetPrice(txtGeneralPrice.Text)) / 4;

                    command.Parameters.AddWithValue("@EventName", txtEventName.Text);
                    command.Parameters.AddWithValue("@Venue", txtVenue.Text);
                    command.Parameters.AddWithValue("@EventDate", dpEventDate.SelectedDate.Value);
                    command.Parameters.AddWithValue("@EventTime", TimeSpan.Parse(ConvertTo24HourFormat(txtEventTime.Text)));
                    command.Parameters.AddWithValue("@TotalSeats", int.Parse(txtTotalSeats.Text));
                    command.Parameters.AddWithValue("@AvailableSeats", int.Parse(txtTotalSeats.Text));
                    command.Parameters.AddWithValue("@Price", avgPrice);
                    command.Parameters.AddWithValue("@Description", txtDescription.Text);
                    command.Parameters.AddWithValue("@Category", ((ComboBoxItem)cmbCategory.SelectedItem).Content.ToString());
                    command.Parameters.AddWithValue("@Status", "Active");
                    command.Parameters.AddWithValue("@CreatedBy", 1); // Admin ID (replace with actual)
                    command.Parameters.AddWithValue("@CreatedAt", DateTime.Now);
                    command.Parameters.AddWithValue("@UnlimitedBooking", chkUnlimitedBooking.IsChecked == true);
                    command.Parameters.AddWithValue("@EventHighlight", txtEventHighlight.Text);

                    // Handle event image
                    if (imgPreview.Source != null)
                    {
                        byte[] imageBytes = ConvertImageToBytes(imgPreview.Source as BitmapImage);
                        command.Parameters.AddWithValue("@EventImage", imageBytes);
                    }
                    else
                    {
                        command.Parameters.AddWithValue("@EventImage", DBNull.Value);
                    }

                    int eventId = (int)command.ExecuteScalar();
                    return eventId;
                }
            }
        }

        private void SavePriceTiers(int eventId)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"
                INSERT INTO dbo.EventPriceTiers (EventId, TierName, Price, ColorCode)
                VALUES (@EventId, @TierName, @Price, @ColorCode)";

                // Save VIP tier
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@EventId", eventId);
                    command.Parameters.AddWithValue("@TierName", txtVIPName.Text);
                    command.Parameters.AddWithValue("@Price", GetPrice(txtVIPPrice.Text));
                    command.Parameters.AddWithValue("@ColorCode", "#10B981");
                    command.ExecuteNonQuery();
                }

                // Save Premium tier
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Clear();
                    command.Parameters.AddWithValue("@EventId", eventId);
                    command.Parameters.AddWithValue("@TierName", txtPremiumName.Text);
                    command.Parameters.AddWithValue("@Price", GetPrice(txtPremiumPrice.Text));
                    command.Parameters.AddWithValue("@ColorCode", "#3B82F6");
                    command.ExecuteNonQuery();
                }

                // Save Standard tier
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Clear();
                    command.Parameters.AddWithValue("@EventId", eventId);
                    command.Parameters.AddWithValue("@TierName", txtStandardName.Text);
                    command.Parameters.AddWithValue("@Price", GetPrice(txtStandardPrice.Text));
                    command.Parameters.AddWithValue("@ColorCode", "#F59E0B");
                    command.ExecuteNonQuery();
                }

                // Save General tier
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Clear();
                    command.Parameters.AddWithValue("@EventId", eventId);
                    command.Parameters.AddWithValue("@TierName", txtGeneralName.Text);
                    command.Parameters.AddWithValue("@Price", GetPrice(txtGeneralPrice.Text));
                    command.Parameters.AddWithValue("@ColorCode", "#EF4444");
                    command.ExecuteNonQuery();
                }
            }
        }

        private void SaveAdminPayoutDetails(int eventId)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"
                INSERT INTO dbo.AdminPayoutDetails 
                (EventId, UpiId, AccountHolderName, BankName, AccountNumber, IFSCCode, CreatedAt)
                VALUES (@EventId, @UpiId, @AccountHolderName, @BankName, @AccountNumber, @IFSCCode, @CreatedAt)";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@EventId", eventId);
                    command.Parameters.AddWithValue("@UpiId", txtUpiId.Text.Trim());
                    command.Parameters.AddWithValue("@AccountHolderName", txtAccountHolderName.Text);
                    command.Parameters.AddWithValue("@BankName", txtBankName.Text);
                    command.Parameters.AddWithValue("@AccountNumber", txtAccountNumber.Text);
                    command.Parameters.AddWithValue("@IFSCCode", txtIfscCode.Text);
                    command.Parameters.AddWithValue("@CreatedAt", DateTime.Now);

                    command.ExecuteNonQuery();
                }
            }
        }

        private void SaveSeatingArrangement(int eventId)
        {
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();

                string query = @"INSERT INTO dbo.EventSeats 
                (EventId, SeatCode, Status, RowLabel, TierName, IsBooked, SeatingRows, SeatingColumns)
                VALUES (@EventId, @SeatCode, @Status, @RowLabel, @TierName, @IsBooked, @SeatingRows, @SeatingColumns)";

                int rows = int.Parse(txtRows.Text);
                int columns = int.Parse(txtColumns.Text);

                foreach (Button seatButton in seatButtons)
                {
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        string[] parts = seatButton.Tag.ToString().Split('|');
                        string seatCode = parts[0];
                        string tierName = parts[1];

                        command.Parameters.AddWithValue("@EventId", eventId);
                        command.Parameters.AddWithValue("@SeatCode", seatCode);
                        command.Parameters.AddWithValue("@Status", "Available");
                        command.Parameters.AddWithValue("@RowLabel", seatCode[0].ToString());
                        command.Parameters.AddWithValue("@TierName", tierName);
                        command.Parameters.AddWithValue("@IsBooked", false);
                        command.Parameters.AddWithValue("@SeatingRows", rows);
                        command.Parameters.AddWithValue("@SeatingColumns", columns);

                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        #endregion

        #region Helper Methods

        private decimal GetPrice(string priceText)
        {
            if (decimal.TryParse(priceText, out decimal price))
                return price;
            return 0;
        }

        private string ConvertTo24HourFormat(string time12Hour)
        {
            try
            {
                string[] parts = time12Hour.Split(' ');
                string[] timeParts = parts[0].Split(':');

                int hour = int.Parse(timeParts[0]);
                int minute = int.Parse(timeParts[1]);
                string meridiem = parts[1];

                if (meridiem.ToUpper() == "PM" && hour != 12)
                    hour += 12;
                else if (meridiem.ToUpper() == "AM" && hour == 12)
                    hour = 0;

                return $"{hour:D2}:{minute:D2}:00";
            }
            catch
            {
                return "09:00:00"; // Default time
            }
        }

        private byte[] ConvertImageToBytes(BitmapImage image)
        {
            if (image == null) return null;

            byte[] data;
            JpegBitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));

            using (MemoryStream ms = new MemoryStream())
            {
                encoder.Save(ms);
                data = ms.ToArray();
            }

            return data;
        }

        #endregion

        #region Navigation Handlers

        private void btnEvents_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to Events page
            AdminHomeWindow adminHome = new AdminHomeWindow(_adminId);
            adminHome.Show();
            this.Close();

            MessageBox.Show("Navigate to Events page");
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // Navigate to Admin Panel
            AdminDashboardWindow dash = new AdminDashboardWindow(_adminId);
            dash.Show();
            this.Close();

            MessageBox.Show("Navigate to Admin Panel");
        }

        protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SessionManager.UpdateLastActivity(); // Reset session timeout on user activity
        }

        #endregion


    }
}