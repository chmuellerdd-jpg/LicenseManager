using System;
using System.Security.Cryptography;
using System.Text;
using Licensing.Core.Exceptions;

namespace Licensing.Core.Keys
{
    public class ProductKeyValidator
    {
        private readonly byte[] _secretKey;

        public ProductKeyValidator(string vendorSecret)
        {
            if (string.IsNullOrWhiteSpace(vendorSecret))
                throw new ArgumentException("Vendor secret must not be empty.", nameof(vendorSecret));

            using (var sha = SHA256.Create())
            {
                _secretKey = sha.ComputeHash(Encoding.UTF8.GetBytes(vendorSecret));
            }
        }

        /// <summary>
        /// Validates a product key against a machine ID. Returns the expiry date on success.
        /// </summary>
        public DateTime Validate(string productKey, string machineId)
        {
            if (string.IsNullOrWhiteSpace(productKey))
                throw new LicenseException("Product key is empty.");

            byte[] payload;
            try
            {
                payload = ProductKeyCodec.DecodeFromKey(productKey);
            }
            catch (ArgumentException ex)
            {
                throw new LicenseException("Invalid product key format: " + ex.Message);
            }

            // Verify HMAC signature
            if (!ProductKeyCodec.VerifySignature(payload, _secretKey))
                throw new LicenseException("Product key signature is invalid. The key may be forged or corrupted.");

            // Verify machine ID
            if (!ProductKeyCodec.MatchesMachineId(payload, machineId))
                throw new LicenseException("This product key is not valid for this machine.");

            // Extract and check expiry
            DateTime expiry = ProductKeyCodec.ExtractExpiryDate(payload);

            return expiry;
        }
    }
}
