using System;
using Licensing.Core.Exceptions;
using Licensing.Core.Fingerprinting;
using Licensing.Core.Licensing;
using Licensing.UI.Views;

namespace Licensing.UI.Services
{
    /// <summary>
    /// Main entry point for host applications to integrate the licensing system.
    /// Call Initialize() at application startup. If no valid license is found,
    /// the activation UI is presented automatically.
    /// </summary>
    public static class LicenseService
    {
        /// <summary>
        /// Gets the validated expiry date after successful initialization.
        /// </summary>
        public static DateTime? ExpiryDate { get; private set; }

        /// <summary>
        /// Gets whether the license has been validated successfully.
        /// </summary>
        public static bool IsLicensed { get; private set; }

        /// <summary>
        /// Initializes the licensing system using WMI hardware detection.
        /// Shows the activation window if no valid license exists.
        /// </summary>
        /// <param name="vendorSecret">The vendor's master secret (must match the generator).</param>
        /// <returns>True if licensed, false if the user cancelled activation.</returns>
        public static bool Initialize(string vendorSecret)
        {
            return Initialize(vendorSecret, new HardwareIdentifier());
        }

        /// <summary>
        /// Initializes the licensing system with a custom hardware identifier (for mock/testing).
        /// </summary>
        public static bool Initialize(string vendorSecret, HardwareIdentifier hwId)
        {
            if (string.IsNullOrWhiteSpace(vendorSecret))
                throw new ArgumentException("Vendor secret must not be empty.", nameof(vendorSecret));

            var validator = new LicenseValidator(vendorSecret, hwId);

            // Try to validate existing license
            try
            {
                ExpiryDate = validator.ValidateStoredLicense();
                IsLicensed = true;
                return true;
            }
            catch (ClockTamperException)
            {
                // Re-throw clock tampering — this is a security violation
                throw;
            }
            catch (LicenseException)
            {
                // No valid license — show activation UI
            }

            // Show activation window
            var window = new ActivationWindow(validator);
            bool? result = window.ShowDialog();

            if (result == true && window.IsActivated)
            {
                ExpiryDate = window.ExpiryDate;
                IsLicensed = true;
                return true;
            }

            IsLicensed = false;
            ExpiryDate = null;
            return false;
        }
    }
}
