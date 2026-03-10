using System;
using System.Security.Cryptography;
using System.Text;

namespace Licensing.Core.Keys
{
    /// <summary>
    /// Encodes and decodes the 25-character (5x5) product key.
    ///
    /// Key payload (15 bytes):
    ///   [0..4]   5 bytes - Machine ID fragment (first 5 bytes of Machine ID hash)
    ///   [5..6]   2 bytes - Expiry date encoded as days since 2020-01-01 (uint16, ~179 years range)
    ///   [7..14]  8 bytes - Truncated HMAC signature over bytes [0..6]
    ///
    /// The 15 bytes are encoded into 25 characters using a custom Base32 alphabet.
    /// Displayed as 5 groups of 5: XXXXX-XXXXX-XXXXX-XXXXX-XXXXX
    /// </summary>
    public static class ProductKeyCodec
    {
        private static readonly DateTime Epoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        internal const int PayloadLength = 15;
        internal const int MachineIdFragmentLength = 5;
        internal const int ExpiryLength = 2;
        internal const int SignatureLength = 8;
        internal const int KeyCharLength = 25;

        // Unambiguous Base32 alphabet (no I, O, 0, 1)
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        /// <summary>
        /// Builds the raw payload bytes from machine ID and expiry.
        /// </summary>
        public static byte[] BuildPayload(string machineId, DateTime expiryUtc)
        {
            byte[] machineIdHash = HashMachineId(machineId);
            ushort expiryDays = EncodeDateToDays(expiryUtc);

            var payload = new byte[PayloadLength];

            // Machine ID fragment
            Buffer.BlockCopy(machineIdHash, 0, payload, 0, MachineIdFragmentLength);

            // Expiry as big-endian uint16
            payload[MachineIdFragmentLength] = (byte)(expiryDays >> 8);
            payload[MachineIdFragmentLength + 1] = (byte)(expiryDays & 0xFF);

            return payload;
        }

        /// <summary>
        /// Signs the payload using HMAC-SHA256 and writes the truncated signature into the payload.
        /// </summary>
        public static void SignPayload(byte[] payload, byte[] secretKey)
        {
            // HMAC over machine fragment + expiry (first 7 bytes)
            byte[] dataToSign = new byte[MachineIdFragmentLength + ExpiryLength];
            Buffer.BlockCopy(payload, 0, dataToSign, 0, dataToSign.Length);

            byte[] hmac;
            using (var hmacSha = new HMACSHA256(secretKey))
            {
                hmac = hmacSha.ComputeHash(dataToSign);
            }

            // Truncated signature: first 8 bytes of HMAC
            Buffer.BlockCopy(hmac, 0, payload, MachineIdFragmentLength + ExpiryLength, SignatureLength);
        }

        /// <summary>
        /// Verifies the HMAC signature embedded in the payload.
        /// </summary>
        public static bool VerifySignature(byte[] payload, byte[] secretKey)
        {
            byte[] dataToSign = new byte[MachineIdFragmentLength + ExpiryLength];
            Buffer.BlockCopy(payload, 0, dataToSign, 0, dataToSign.Length);

            byte[] hmac;
            using (var hmacSha = new HMACSHA256(secretKey))
            {
                hmac = hmacSha.ComputeHash(dataToSign);
            }

            // Constant-time comparison of signature bytes
            int sigOffset = MachineIdFragmentLength + ExpiryLength;
            int diff = 0;
            for (int i = 0; i < SignatureLength; i++)
            {
                diff |= payload[sigOffset + i] ^ hmac[i];
            }
            return diff == 0;
        }

        /// <summary>
        /// Encodes the 15-byte payload into a 25-character key string.
        /// </summary>
        public static string EncodeToKey(byte[] payload)
        {
            if (payload.Length != PayloadLength)
                throw new ArgumentException($"Payload must be exactly {PayloadLength} bytes.");

            var sb = new StringBuilder(30); // 25 chars + 4 dashes
            int bitBuffer = 0;
            int bitsInBuffer = 0;
            int byteIndex = 0;
            int charCount = 0;

            while (charCount < KeyCharLength)
            {
                if (bitsInBuffer < 5)
                {
                    if (byteIndex < payload.Length)
                    {
                        bitBuffer = (bitBuffer << 8) | payload[byteIndex++];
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
                sb.Append(Alphabet[index]);
                charCount++;

                // Insert dash after every 5 characters (except the last group)
                if (charCount % 5 == 0 && charCount < KeyCharLength)
                    sb.Append('-');
            }

            return sb.ToString();
        }

        /// <summary>
        /// Decodes a 25-character key (with or without dashes) back to 15 bytes.
        /// </summary>
        public static byte[] DecodeFromKey(string key)
        {
            string cleaned = key.Replace("-", "").Replace(" ", "").ToUpperInvariant();
            if (cleaned.Length != KeyCharLength)
                throw new ArgumentException($"Key must be exactly {KeyCharLength} characters (excluding dashes).");

            // 25 chars * 5 bits = 125 bits = 15 bytes + 5 padding bits
            var result = new byte[PayloadLength];
            int bitBuffer = 0;
            int bitsInBuffer = 0;
            int byteIndex = 0;

            for (int i = 0; i < cleaned.Length; i++)
            {
                int val = Alphabet.IndexOf(cleaned[i]);
                if (val < 0)
                    throw new ArgumentException($"Invalid character '{cleaned[i]}' in product key.");

                bitBuffer = (bitBuffer << 5) | val;
                bitsInBuffer += 5;

                if (bitsInBuffer >= 8)
                {
                    bitsInBuffer -= 8;
                    if (byteIndex < PayloadLength)
                    {
                        result[byteIndex++] = (byte)((bitBuffer >> bitsInBuffer) & 0xFF);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Extracts the Machine ID fragment from a decoded payload.
        /// </summary>
        public static byte[] ExtractMachineIdFragment(byte[] payload)
        {
            var fragment = new byte[MachineIdFragmentLength];
            Buffer.BlockCopy(payload, 0, fragment, 0, MachineIdFragmentLength);
            return fragment;
        }

        /// <summary>
        /// Extracts the expiry date from a decoded payload.
        /// </summary>
        public static DateTime ExtractExpiryDate(byte[] payload)
        {
            ushort days = (ushort)((payload[MachineIdFragmentLength] << 8) | payload[MachineIdFragmentLength + 1]);
            return Epoch.AddDays(days);
        }

        /// <summary>
        /// Hashes a Machine ID string (SHA-256) to produce the fragment bytes for comparison.
        /// </summary>
        internal static byte[] HashMachineId(string machineId)
        {
            byte[] idBytes = Encoding.UTF8.GetBytes(machineId.ToUpperInvariant());
            using (var sha = SHA256.Create())
            {
                return sha.ComputeHash(idBytes);
            }
        }

        /// <summary>
        /// Checks if a machine ID matches the fragment in a decoded payload.
        /// </summary>
        public static bool MatchesMachineId(byte[] payload, string machineId)
        {
            byte[] fullHash = HashMachineId(machineId);
            int diff = 0;
            for (int i = 0; i < MachineIdFragmentLength; i++)
            {
                diff |= payload[i] ^ fullHash[i];
            }
            return diff == 0;
        }

        private static ushort EncodeDateToDays(DateTime dateUtc)
        {
            int days = (int)(dateUtc.Date - Epoch).TotalDays;
            if (days < 0 || days > ushort.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(dateUtc), "Expiry date is out of encodable range.");
            return (ushort)days;
        }
    }
}
