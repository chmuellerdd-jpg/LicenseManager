using System;
using System.Security.Cryptography;
using System.Text;

namespace Licensing.Core.Keys
{
    public class ProductKeyGenerator
    {
        private readonly byte[] _secretKey;

        /// <summary>
        /// Creates a generator with the vendor's master secret.
        /// </summary>
        public ProductKeyGenerator(string vendorSecret)
        {
            if (string.IsNullOrWhiteSpace(vendorSecret))
                throw new ArgumentException("Vendor secret must not be empty.", nameof(vendorSecret));

            // Derive a 32-byte key from the vendor secret using SHA-256
            using (var sha = SHA256.Create())
            {
                _secretKey = sha.ComputeHash(Encoding.UTF8.GetBytes(vendorSecret));
            }
        }

        /// <summary>
        /// Generates a 5x5 product key for the given machine and expiry.
        /// </summary>
        public string Generate(string machineId, DateTime expiryDateUtc)
        {
            if (string.IsNullOrWhiteSpace(machineId))
                throw new ArgumentException("Machine ID must not be empty.", nameof(machineId));

            byte[] payload = ProductKeyCodec.BuildPayload(machineId, expiryDateUtc);
            ProductKeyCodec.SignPayload(payload, _secretKey);
            return ProductKeyCodec.EncodeToKey(payload);
        }
    }
}
