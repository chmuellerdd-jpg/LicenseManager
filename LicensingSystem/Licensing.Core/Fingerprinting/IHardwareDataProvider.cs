namespace Licensing.Core.Fingerprinting
{
    public interface IHardwareDataProvider
    {
        string GetCpuId();
        string GetBiosSerial();
        string GetDiskSerial();
    }
}
