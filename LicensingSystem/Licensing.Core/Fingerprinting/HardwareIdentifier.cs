using System;
using System.Security.Cryptography;
using System.Text;

namespace Licensing.Core.Fingerprinting
{
    public class HardwareIdentifier
    {
        private static readonly byte[] Salt = Encoding.UTF8.GetBytes("LicCore_HwId_Salt_v1");

        private readonly IHardwareDataProvider _provider;

        public HardwareIdentifier() : this(new WmiHardwareDataProvider()) { }

        public HardwareIdentifier(IHardwareDataProvider provider)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        /// <summary>
        /// Generates a 10-character uppercase alphanumeric Machine ID from hardware fingerprints.
        /// </summary>
        public string GetMachineId()
        {
            string cpuId = _provider.GetCpuId();
            string biosSerial = _provider.GetBiosSerial();
            string diskSerial = _provider.GetDiskSerial();

            string raw = string.Concat(cpuId, "|", biosSerial, "|", diskSerial);
            byte[] rawBytes = Encoding.UTF8.GetBytes(raw);

            // Salted SHA-256 hash
            byte[] combined = new byte[Salt.Length + rawBytes.Length];
            Buffer.BlockCopy(Salt, 0, combined, 0, Salt.Length);
            Buffer.BlockCopy(rawBytes, 0, combined, Salt.Length, rawBytes.Length);

            byte[] hash;
            using (var sha = SHA256.Create())
            {
                hash = sha.ComputeHash(combined);
            }

            // Encode to Base32-like alphanumeric, take first 10 characters
            return ToBase32Alphanumeric(hash, 10);
        }

        /// <summary>
        /// Converts bytes to an uppercase alphanumeric string (A-Z, 2-7 per Base32).
        /// </summary>
        internal static string ToBase32Alphanumeric(byte[] data, int length)
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // 32 chars, no I/O/0/1 for clarity
            var sb = new StringBuilder(length);
            int bitBuffer = 0;
            int bitsInBuffer = 0;
            int byteIndex = 0;

            while (sb.Length < length)
            {
                if (bitsInBuffer < 5)
                {
                    if (byteIndex < data.Length)
                    {
                        bitBuffer = (bitBuffer << 8) | data[byteIndex++];
                        bitsInBuffer += 8;
                    }
                    else
                    {
                        bitBuffer <<= (5 - bitsInBuffer);
                        bitsInBuffer = 5;
                    }
                }

                bitsInBuffer -= 5;
                int index = (bitBuffer >> bitsInBuffer) & 0x1F;
                sb.Append(alphabet[index]);
            }

            return sb.ToString();
        }
    }
}
