using System;
using Microsoft.Win32;
using Licensing.Core.Exceptions;

namespace Licensing.Core.Clock
{
    public class ClockGuard
    {
        // Obfuscated registry path and value name
        private const string RegistryPath = @"Software\AppData\Licensing";
        private const string ValueName = "SyncToken"; // obfuscated name for LastKnownTicks

        /// <summary>
        /// Checks the current time against the last known tick count.
        /// If the clock has been rolled back, throws ClockTamperException.
        /// Updates the stored tick value on success.
        /// </summary>
        public void Enforce()
        {
            long currentTicks = DateTime.UtcNow.Ticks;
            long storedTicks = ReadLastKnownTicks();

            if (storedTicks > 0 && currentTicks < storedTicks)
            {
                throw new ClockTamperException(
                    "System clock tampering detected. The current system time is earlier than " +
                    "the last recorded valid time. Please correct your system clock.");
            }

            WriteLastKnownTicks(currentTicks);
        }

        /// <summary>
        /// Reads the last known ticks from the registry. Returns 0 if not found.
        /// </summary>
        private static long ReadLastKnownTicks()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath, false))
                {
                    if (key == null) return 0;

                    object value = key.GetValue(ValueName);
                    if (value == null) return 0;

                    // Stored as an obfuscated Base64 string
                    string encoded = value.ToString();
                    byte[] data = Convert.FromBase64String(encoded);
                    if (data.Length < 8) return 0;

                    // XOR deobfuscation with a fixed mask
                    DeobfuscateInPlace(data);

                    return BitConverter.ToInt64(data, 0);
                }
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Writes the current ticks to the registry in obfuscated form.
        /// </summary>
        private static void WriteLastKnownTicks(long ticks)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RegistryPath))
                {
                    byte[] data = BitConverter.GetBytes(ticks);

                    // XOR obfuscation
                    DeobfuscateInPlace(data); // XOR is its own inverse

                    key.SetValue(ValueName, Convert.ToBase64String(data), RegistryValueKind.String);
                }
            }
            catch
            {
                // Silently fail on write — don't block the application
            }
        }

        private static readonly byte[] ObfuscationMask = { 0xA7, 0x3C, 0xF1, 0x5E, 0x82, 0xD9, 0x44, 0x6B };

        private static void DeobfuscateInPlace(byte[] data)
        {
            for (int i = 0; i < data.Length && i < ObfuscationMask.Length; i++)
            {
                data[i] ^= ObfuscationMask[i];
            }
        }
    }
}
