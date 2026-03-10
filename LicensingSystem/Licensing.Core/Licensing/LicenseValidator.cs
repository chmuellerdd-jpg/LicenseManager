using System;
using Licensing.Core.Clock;
using Licensing.Core.Exceptions;
using Licensing.Core.Fingerprinting;
using Licensing.Core.Keys;

namespace Licensing.Core.Licensing
{
    /// <summary>
    /// High-level license validation that combines key validation, hardware check,
    /// expiry check, and clock tamper detection.
    /// </summary>
    public class LicenseValidator
    {
        private readonly ProductKeyValidator _keyValidator;
        private readonly HardwareIdentifier _hwId;
        private readonly ClockGuard _clockGuard;

        public LicenseValidator(string vendorSecret)
            : this(vendorSecret, new HardwareIdentifier()) { }

        public LicenseValidator(string vendorSecret, HardwareIdentifier hwId)
        {
            _keyValidator = new ProductKeyValidator(vendorSecret);
            _hwId = hwId ?? throw new ArgumentNullException(nameof(hwId));
            _clockGuard = new ClockGuard();
        }

        /// <summary>
        /// Gets the Machine ID for this hardware.
        /// </summary>
        public string MachineId => _hwId.GetMachineId();

        /// <summary>
        /// Validates the currently stored license. Returns the expiry date.
        /// Throws LicenseException if invalid, ClockTamperException if clock was rolled back.
        /// </summary>
        public DateTime ValidateStoredLicense()
        {
            // 1. Clock tamper check
            _clockGuard.Enforce();

            // 2. Read stored key
            string storedKey = LicenseFile.ReadKey();
            if (string.IsNullOrWhiteSpace(storedKey))
                throw new LicenseException("No license key found. Please activate the product.");

            // 3. Validate key against this machine
            string machineId = _hwId.GetMachineId();
            DateTime expiry = _keyValidator.Validate(storedKey, machineId);

            // 4. Check expiry
            if (DateTime.UtcNow.Date > expiry)
                throw new LicenseException($"License expired on {expiry:yyyy-MM-dd}. Please renew your license.");

            return expiry;
        }

        /// <summary>
        /// Activates with a given product key. Validates and stores if valid.
        /// Returns the expiry date.
        /// </summary>
        public DateTime Activate(string productKey)
        {
            // Clock tamper check first
            _clockGuard.Enforce();

            string machineId = _hwId.GetMachineId();
            DateTime expiry = _keyValidator.Validate(productKey, machineId);

            if (DateTime.UtcNow.Date > expiry)
                throw new LicenseException($"This license key has already expired ({expiry:yyyy-MM-dd}).");

            // Store the key
            LicenseFile.WriteKey(productKey);

            return expiry;
        }
    }
}
