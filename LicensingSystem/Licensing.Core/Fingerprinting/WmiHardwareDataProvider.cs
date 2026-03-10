using System.Management;

namespace Licensing.Core.Fingerprinting
{
    public class WmiHardwareDataProvider : IHardwareDataProvider
    {
        public string GetCpuId()
        {
            return QueryWmi("SELECT ProcessorId FROM Win32_Processor", "ProcessorId");
        }

        public string GetBiosSerial()
        {
            return QueryWmi("SELECT SerialNumber FROM Win32_BIOS", "SerialNumber");
        }

        public string GetDiskSerial()
        {
            return QueryWmi("SELECT SerialNumber FROM Win32_DiskDrive WHERE Index=0", "SerialNumber");
        }

        private static string QueryWmi(string query, string property)
        {
            using (var searcher = new ManagementObjectSearcher(query))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    var value = obj[property];
                    if (value != null)
                        return value.ToString().Trim();
                }
            }
            return string.Empty;
        }
    }
}
