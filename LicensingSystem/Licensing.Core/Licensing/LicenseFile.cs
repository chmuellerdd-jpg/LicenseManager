using System;
using System.IO;

namespace Licensing.Core.Licensing
{
    /// <summary>
    /// Manages reading/writing the license key to a file in %AppData%.
    /// </summary>
    public static class LicenseFile
    {
        private const string FolderName = "AppLicensing";
        private const string FileName = "license.dat";

        /// <summary>
        /// Returns the full path to the license file.
        /// </summary>
        public static string GetLicenseFilePath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, FolderName, FileName);
        }

        /// <summary>
        /// Reads the stored product key from the license file. Returns null if not found.
        /// </summary>
        public static string ReadKey()
        {
            string path = GetLicenseFilePath();
            if (!File.Exists(path))
                return null;

            try
            {
                string content = File.ReadAllText(path).Trim();
                return string.IsNullOrWhiteSpace(content) ? null : content;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Writes a product key to the license file.
        /// </summary>
        public static void WriteKey(string productKey)
        {
            string path = GetLicenseFilePath();
            string dir = Path.GetDirectoryName(path);

            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(path, productKey);
        }

        /// <summary>
        /// Deletes the license file if it exists.
        /// </summary>
        public static void Delete()
        {
            string path = GetLicenseFilePath();
            if (File.Exists(path))
                File.Delete(path);
        }
    }
}
