using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace SpecPulse.Services;

public sealed class NvmeHealthInfo
{
    public string? NvmeVersion { get; set; }
    public string? FirmwareRevision { get; set; }
    public byte CriticalWarning { get; set; }
    public int? TemperatureC { get; set; }
    public byte AvailableSpare { get; set; }
    public byte AvailableSpareThreshold { get; set; }
    public byte PercentageUsed { get; set; }
    public int HealthPercent => Math.Max(0, 100 - PercentageUsed);
    public ulong DataUnitsReadGb { get; set; }
    public ulong DataUnitsWrittenGb { get; set; }
    public ulong HostReadCommands { get; set; }
    public ulong HostWriteCommands { get; set; }
    public ulong ControllerBusyMinutes { get; set; }
    public ulong PowerCycles { get; set; }
    public ulong PowerOnHours { get; set; }
    public ulong UnsafeShutdowns { get; set; }
    public ulong MediaErrors { get; set; }
    public ulong ErrorLogEntries { get; set; }
}

public static class NvmeInfoService
{
    private const uint GENERIC_READ = 0x80000000;
    private const uint GENERIC_WRITE = 0x40000000;
    private const uint FILE_SHARE_READ = 0x00000001;
    private const uint FILE_SHARE_WRITE = 0x00000002;
    private const uint OPEN_EXISTING = 3;
    private const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x002D1400;

    private const uint StorageAdapterProtocolSpecificProperty = 49;
    private const uint PropertyStandardQuery = 0;
    private const uint ProtocolTypeNvme = 3;
    private const uint NVMeDataTypeIdentify = 1;
    private const uint NVMeDataTypeLogPage = 2;
    private const uint NVMeIdentifyController = 1;
    private const uint NVMeLogPageHealthInfo = 0x02;
    private const int IdentifyDataSize = 4096;
    private const int LogPageDataSize = 512;

    public static NvmeHealthInfo? GetHealthInfo(int physicalDriveIndex)
    {
        try
        {
            var path = $@"\\.\PhysicalDrive{physicalDriveIndex}";
            using var handle = CreateFileW(
                path,
                GENERIC_READ | GENERIC_WRITE,
                FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero,
                OPEN_EXISTING,
                0,
                IntPtr.Zero);

            if (handle.IsInvalid)
                return null;

            var info = new NvmeHealthInfo();
            var hasAny = false;

            // 1. Identify Controller (NVMe Version + Firmware)
            var idData = QueryProtocolData(handle, NVMeDataTypeIdentify, NVMeIdentifyController, IdentifyDataSize);
            if (idData is not null && idData.Length >= 84)
            {
                var ver = BitConverter.ToUInt32(idData, 80);
                if (ver > 0)
                {
                    var major = (ver >> 16) & 0xFFFF;
                    var minor = (ver >> 8) & 0xFF;
                    var tertiary = ver & 0xFF;
                    info.NvmeVersion = tertiary > 0 ? $"NVMe {major}.{minor}.{tertiary}" : $"NVMe {major}.{minor}";
                    hasAny = true;
                }

                // Firmware Revision (bytes 64..71, ASCII)
                var fw = Encoding.ASCII.GetString(idData, 64, 8).Trim('\0', ' ');
                if (!string.IsNullOrEmpty(fw))
                {
                    info.FirmwareRevision = fw;
                    hasAny = true;
                }
            }

            // 2. SMART / Health Information Log Page (ID 0x02)
            var logData = QueryProtocolData(handle, NVMeDataTypeLogPage, NVMeLogPageHealthInfo, LogPageDataSize);
            if (logData is not null && logData.Length >= 192)
            {
                info.CriticalWarning = logData[0];
                var tempK = BitConverter.ToUInt16(logData, 1);
                if (tempK > 273)
                    info.TemperatureC = tempK - 273;

                info.AvailableSpare = logData[3];
                info.AvailableSpareThreshold = logData[4];
                info.PercentageUsed = logData[5];

                // 128-bit little-endian counters (use lower 64-bit)
                var readUnits = BitConverter.ToUInt64(logData, 32);
                var writeUnits = BitConverter.ToUInt64(logData, 48);
                info.DataUnitsReadGb = (ulong)(readUnits * 512000.0 / 1_000_000_000.0);
                info.DataUnitsWrittenGb = (ulong)(writeUnits * 512000.0 / 1_000_000_000.0);

                info.HostReadCommands = BitConverter.ToUInt64(logData, 64);
                info.HostWriteCommands = BitConverter.ToUInt64(logData, 80);
                info.ControllerBusyMinutes = BitConverter.ToUInt64(logData, 96);
                info.PowerCycles = BitConverter.ToUInt64(logData, 112);
                info.PowerOnHours = BitConverter.ToUInt64(logData, 128);
                info.UnsafeShutdowns = BitConverter.ToUInt64(logData, 144);
                info.MediaErrors = BitConverter.ToUInt64(logData, 160);
                info.ErrorLogEntries = BitConverter.ToUInt64(logData, 176);
                hasAny = true;
            }

            return hasAny ? info : null;
        }
        catch
        {
            return null;
        }
    }

    public static string? GetNvmeVersion(int physicalDriveIndex) => GetHealthInfo(physicalDriveIndex)?.NvmeVersion;

    private static byte[]? QueryProtocolData(SafeFileHandle handle, uint dataType, uint requestValue, int dataSize)
    {
        const int headerSize = 8 + 40;
        var bufferSize = headerSize + dataSize;
        var buffer = Marshal.AllocHGlobal(bufferSize);
        try
        {
            for (var i = 0; i < bufferSize; i++)
                Marshal.WriteByte(buffer, i, 0);

            Marshal.WriteInt32(buffer, 0, (int)StorageAdapterProtocolSpecificProperty);
            Marshal.WriteInt32(buffer, 4, (int)PropertyStandardQuery);

            const int protoOffset = 8;
            Marshal.WriteInt32(buffer, protoOffset + 0, (int)ProtocolTypeNvme);
            Marshal.WriteInt32(buffer, protoOffset + 4, (int)dataType);
            Marshal.WriteInt32(buffer, protoOffset + 8, (int)requestValue);
            Marshal.WriteInt32(buffer, protoOffset + 12, 0);
            Marshal.WriteInt32(buffer, protoOffset + 16, 40);
            Marshal.WriteInt32(buffer, protoOffset + 20, dataSize);

            if (!DeviceIoControl(handle, IOCTL_STORAGE_QUERY_PROPERTY, buffer, bufferSize, buffer, bufferSize, out _, IntPtr.Zero))
                return null;

            var returnedOffset = Marshal.ReadInt32(buffer, protoOffset + 16);
            var returnedLength = Marshal.ReadInt32(buffer, protoOffset + 20);
            if (returnedLength <= 0 || protoOffset + returnedOffset + returnedLength > bufferSize)
                return null;

            var result = new byte[returnedLength];
            Marshal.Copy(IntPtr.Add(buffer, protoOffset + returnedOffset), result, 0, returnedLength);
            return result;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice,
        uint dwIoControlCode,
        IntPtr lpInBuffer,
        int nInBufferSize,
        IntPtr lpOutBuffer,
        int nOutBufferSize,
        out int lpBytesReturned,
        IntPtr lpOverlapped);
}
