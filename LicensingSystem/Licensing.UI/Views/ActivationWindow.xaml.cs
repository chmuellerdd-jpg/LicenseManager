using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Licensing.Core.Exceptions;
using Licensing.Core.Licensing;

namespace Licensing.UI.Views
{
    public partial class ActivationWindow : Window
    {
        private readonly LicenseValidator _validator;
        private readonly TextBox[] _keyBoxes;

        /// <summary>
        /// Set to true if activation succeeds.
        /// </summary>
        public bool IsActivated { get; private set; }

        /// <summary>
        /// The expiry date returned after successful activation.
        /// </summary>
        public DateTime ExpiryDate { get; private set; }

        public ActivationWindow(LicenseValidator validator)
        {
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));

            InitializeComponent();

            _keyBoxes = new[] { Key1, Key2, Key3, Key4, Key5 };
            MachineIdBox.Text = _validator.MachineId;
        }

        private void CopyMachineId_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(MachineIdBox.Text);
            StatusText.Foreground = System.Windows.Media.Brushes.Green;
            StatusText.Text = "Machine ID copied to clipboard.";
        }

        private void KeyBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var box = (TextBox)sender;

            // Auto-advance to next box when 5 chars typed
            if (box.Text.Length == 5)
            {
                int idx = Array.IndexOf(_keyBoxes, box);
                if (idx >= 0 && idx < _keyBoxes.Length - 1)
                {
                    _keyBoxes[idx + 1].Focus();
                    _keyBoxes[idx + 1].SelectAll();
                }
            }

            // Enable Activate button only when all 5 boxes have exactly 5 characters
            bool allFilled = true;
            foreach (var kb in _keyBoxes)
            {
                if (kb.Text.Length != 5)
                {
                    allFilled = false;
                    break;
                }
            }
            ActivateButton.IsEnabled = allFilled;
        }

        private void KeyBox_GotFocus(object sender, RoutedEventArgs e)
        {
            ((TextBox)sender).SelectAll();
        }

        private void Activate_Click(object sender, RoutedEventArgs e)
        {
            string fullKey = string.Join("-", Key1.Text, Key2.Text, Key3.Text, Key4.Text, Key5.Text);

            try
            {
                ExpiryDate = _validator.Activate(fullKey);
                IsActivated = true;
                StatusText.Foreground = System.Windows.Media.Brushes.Green;
                StatusText.Text = $"Activation successful! License valid until {ExpiryDate:yyyy-MM-dd}.";

                MessageBox.Show(
                    $"Product activated successfully!\nLicense valid until: {ExpiryDate:yyyy-MM-dd}",
                    "Activation Successful",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (ClockTamperException ex)
            {
                StatusText.Foreground = System.Windows.Media.Brushes.Red;
                StatusText.Text = ex.Message;
            }
            catch (LicenseException ex)
            {
                StatusText.Foreground = System.Windows.Media.Brushes.Red;
                StatusText.Text = ex.Message;
            }
            catch (Exception ex)
            {
                StatusText.Foreground = System.Windows.Media.Brushes.Red;
                StatusText.Text = "Activation failed: " + ex.Message;
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
