namespace Licensing.Core.Fingerprinting
{
    public class MockHardwareDataProvider : IHardwareDataProvider
    {
        public string CpuId { get; set; } = "BFEBFBFF000906EA";
        public string BiosSerial { get; set; } = "MOCK-BIOS-00001";
        public string DiskSerial { get; set; } = "MOCK-DISK-S3R14L";

        public string GetCpuId() => CpuId;
        public string GetBiosSerial() => BiosSerial;
        public string GetDiskSerial() => DiskSerial;
    }
}
