using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using SpecPulse.Models;

namespace SpecPulse.Services;

public sealed class StaticInfoService
{
    public Dictionary<HardwareCategory, List<InfoItem>> CollectAll()
    {
        return new Dictionary<HardwareCategory, List<InfoItem>>
        {
            [HardwareCategory.OS] = CollectOS(),
            [HardwareCategory.CPU] = CollectCpu(),
            [HardwareCategory.RAM] = CollectRam(),
            [HardwareCategory.Motherboard] = CollectMotherboard(),
            [HardwareCategory.Graphics] = CollectGraphics(),
            [HardwareCategory.Storage] = CollectStorage(),
            [HardwareCategory.Network] = CollectNetwork(),
            [HardwareCategory.Audio] = CollectAudio()
        };
    }

    private static List<InfoItem> CollectOS()
    {
        var items = new List<InfoItem>();
        string? displayVersion = null;
        string? ubr = null;
        try
        {
            using var cvKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            displayVersion = cvKey?.GetValue("DisplayVersion")?.ToString()?.Trim();
            ubr = cvKey?.GetValue("UBR")?.ToString()?.Trim();
        }
        catch { }

        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Caption, Version, BuildNumber, OSArchitecture, InstallDate FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                items.Add(Item("Lbl_OSName", "OS Edition", Str(obj["Caption"])));
                var ver = Str(obj["Version"]);
                items.Add(Item("Lbl_Version", "Version", !string.IsNullOrEmpty(displayVersion) ? $"{ver} ({displayVersion})" : ver));
                var build = Str(obj["BuildNumber"]);
                items.Add(Item("Lbl_Build", "Build", !string.IsNullOrEmpty(ubr) ? $"{build}.{ubr}" : build));
                items.Add(Item("Lbl_Arch", "Architecture", Str(obj["OSArchitecture"])));

                var rawDate = obj["InstallDate"]?.ToString();
                if (!string.IsNullOrEmpty(rawDate))
                {
                    var dt = ManagementDateTimeConverter.ToDateTime(rawDate);
                    items.Add(Item("Lbl_InstallDate", "Install Date", dt.ToString("yyyy-MM-dd HH:mm")));
                }
            }
        }
        catch
        {
            items.Add(Item("Lbl_OSName", "OS Edition", RuntimeInformation.OSDescription));
            if (!string.IsNullOrEmpty(displayVersion))
                items.Add(Item("Lbl_Version", "Version", displayVersion));
            items.Add(Item("Lbl_Arch", "Architecture", RuntimeInformation.OSArchitecture.ToString()));
        }

        items.Add(Item("Lbl_ComputerName", "Computer Name", Environment.MachineName));
        items.Add(Item("Lbl_UserName", "User", Environment.UserName));

        var uptime = TimeSpan.FromMilliseconds(Environment.TickCount64);
        items.Add(Item("Lbl_Uptime", "Uptime", $"{(int)uptime.TotalDays}d {uptime.Hours:00}h {uptime.Minutes:00}m"));
        return items;
    }

    private static List<InfoItem> CollectCpu()
    {
        var items = new List<InfoItem>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, Manufacturer, NumberOfCores, NumberOfLogicalProcessors, CurrentClockSpeed, MaxClockSpeed, SocketDesignation, VirtualizationFirmwareEnabled, L2CacheSize, L3CacheSize FROM Win32_Processor");
            uint l1CacheKb = 0;
            try
            {
                using var cacheSearcher = new ManagementObjectSearcher(
                    "SELECT Level, MaxCacheSize FROM Win32_CacheMemory WHERE Level = 3");
                foreach (var cObj in cacheSearcher.Get().Cast<ManagementObject>())
                {
                    if (cObj["MaxCacheSize"] is uint sz) l1CacheKb += sz;
                }
            }
            catch { }

            var idx = 0;
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                var group = idx == 0 ? "CPU" : $"CPU #{idx + 1}";
                items.Add(Item("Lbl_Name", "Model", Str(obj["Name"]), group));
                items.Add(Item("Lbl_Manufacturer", "Manufacturer", Str(obj["Manufacturer"]), group));
                items.Add(Item("Lbl_Cores", "Physical Cores", Str(obj["NumberOfCores"]), group));
                items.Add(Item("Lbl_Logical", "Logical Processors", Str(obj["NumberOfLogicalProcessors"]), group));
                items.Add(Item("Lbl_BaseClock", "Base Clock", $"{Str(obj["CurrentClockSpeed"])} MHz", group));
                items.Add(Item("Lbl_MaxClock", "Max Clock", $"{Str(obj["MaxClockSpeed"])} MHz", group));
                items.Add(Item("Lbl_Socket", "Socket", Str(obj["SocketDesignation"]), group));
                if (obj["VirtualizationFirmwareEnabled"] is bool virt)
                    items.Add(Item("Lbl_Virtualization", "Virtualization", virt ? "Enabled" : "Disabled", group));
                if (l1CacheKb > 0)
                    items.Add(Item("Lbl_L1Cache", "L1 Cache", $"{l1CacheKb} KB", group));
                if (obj["L2CacheSize"] is uint l2 && l2 > 0)
                    items.Add(Item("Lbl_L2Cache", "L2 Cache", $"{l2} KB", group));
                if (obj["L3CacheSize"] is uint l3 && l3 > 0)
                    items.Add(Item("Lbl_L3Cache", "L3 Cache", $"{l3 / 1024.0:0.0} MB", group));
                idx++;
            }
        }
        catch { }

        if (items.Count == 0)
            items.Add(Item("Lbl_Logical", "Logical Processors", Environment.ProcessorCount.ToString()));

        return items;
    }

    private static List<InfoItem> CollectRam()
    {
        var items = new List<InfoItem>();
        ulong totalBytes = 0;
        var modules = new List<InfoItem>();
        var slotCount = 0;

        var channels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceLocator, BankLabel, Manufacturer, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, PartNumber FROM Win32_PhysicalMemory");
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                slotCount++;
                var cap = obj["Capacity"] is ulong c ? c : 0UL;
                totalBytes += cap;
                var bank = Str(obj["BankLabel"], string.Empty);
                if (!string.IsNullOrEmpty(bank)) channels.Add(bank);
                var slot = $"#{slotCount} {Str(obj["DeviceLocator"], $"DIMM {slotCount}")}";
                var speed = obj["ConfiguredClockSpeed"] ?? obj["Speed"];
                var memType = DecodeSmbiosMemoryType(obj["SMBIOSMemoryType"]);

                modules.Add(Item("Lbl_Capacity", "Capacity", $"{cap / (1024.0 * 1024 * 1024):0.##} GB", slot));
                modules.Add(Item("Lbl_MemoryType", "Type", memType, slot));
                modules.Add(Item("Lbl_Speed", "Speed", speed is not null ? $"{speed} MT/s" : "N/A", slot));
                modules.Add(Item("Lbl_Manufacturer", "Manufacturer", Str(obj["Manufacturer"]), slot));
                modules.Add(Item("Lbl_PartNumber", "Part Number", Str(obj["PartNumber"]), slot));
            }
        }
        catch { }

        var channelCount = channels.Count > 0 ? channels.Count : slotCount;
        var channelText = channelCount switch
        {
            1 => "Single Channel (1)",
            2 => "Dual Channel (2)",
            4 => "Quad Channel (4)",
            > 0 => $"{channelCount} Channels",
            _ => "N/A"
        };

        var totalSlots = 0;
        try
        {
            using var arraySearcher = new ManagementObjectSearcher("SELECT MemoryDevices FROM Win32_PhysicalMemoryArray");
            foreach (var obj in arraySearcher.Get().Cast<ManagementObject>())
            {
                if (obj["MemoryDevices"] is ushort md) totalSlots += md;
            }
        }
        catch { }

        items.Add(Item("Lbl_TotalRam", "Total Memory", totalBytes > 0 ? $"{totalBytes / (1024.0 * 1024 * 1024):0.##} GB" : "N/A", "Summary"));
        items.Add(Item("Lbl_SlotCount", "Installed Modules", totalSlots > 0 ? $"{slotCount} / {totalSlots} DIMMs" : $"{slotCount} DIMMs", "Summary"));
        items.Add(Item("Lbl_RamChannels", "Memory Channels", channelText, "Summary"));
        items.AddRange(modules);
        return items;
    }

    private static List<InfoItem> CollectMotherboard()
    {
        var items = new List<InfoItem>();
        try
        {
            using var boardSearcher = new ManagementObjectSearcher(
                "SELECT Manufacturer, Product, Version, SerialNumber FROM Win32_BaseBoard");
            foreach (var obj in boardSearcher.Get().Cast<ManagementObject>())
            {
                items.Add(Item("Lbl_Manufacturer", "Manufacturer", Str(obj["Manufacturer"]), "BaseBoard"));
                items.Add(Item("Lbl_Product", "Model Name", Str(obj["Product"]), "BaseBoard"));
                items.Add(Item("Lbl_Version", "Version", Str(obj["Version"]), "BaseBoard"));
                items.Add(Item("Lbl_Serial", "Serial Number", Str(obj["SerialNumber"]), "BaseBoard"));
            }

            using var biosSearcher = new ManagementObjectSearcher(
                "SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS");
            foreach (var obj in biosSearcher.Get().Cast<ManagementObject>())
            {
                items.Add(Item("Lbl_BiosVendor", "BIOS Vendor", Str(obj["Manufacturer"]), "BIOS"));
                items.Add(Item("Lbl_BiosVersion", "BIOS Version", Str(obj["SMBIOSBIOSVersion"]), "BIOS"));
                var rawDate = obj["ReleaseDate"]?.ToString();
                if (!string.IsNullOrEmpty(rawDate))
                {
                    var dt = ManagementDateTimeConverter.ToDateTime(rawDate);
                    items.Add(Item("Lbl_BiosDate", "BIOS Date", dt.ToString("yyyy-MM-dd"), "BIOS"));
                }
            }
        }
        catch { }

        return items;
    }

    private static List<InfoItem> CollectGraphics()
    {
        var items = new List<InfoItem>();
        var registryVram = ReadRegistryGpuVram();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, AdapterCompatibility, VideoProcessor, DriverVersion, DriverDate, AdapterRAM, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController");
            var idx = 0;
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                var name = Str(obj["Name"], $"GPU #{idx + 1}");
                var role = ClassifyGpuRole(name);
                var group = string.IsNullOrEmpty(role) ? name : $"[{role}] {name}";
                items.Add(Item("Lbl_Name", "Model", name, group));
                var vendor = obj["AdapterCompatibility"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(vendor))
                    items.Add(Item("Lbl_Manufacturer", "Manufacturer", vendor, group));
                var chip = obj["VideoProcessor"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(chip))
                    items.Add(Item("Lbl_VideoProcessor", "GPU Chip", chip, group));
                items.Add(Item("Lbl_DriverVersion", "Driver Version", Str(obj["DriverVersion"]), group));
                var rawDriverDate = obj["DriverDate"]?.ToString();
                if (!string.IsNullOrEmpty(rawDriverDate))
                {
                    var dt = ManagementDateTimeConverter.ToDateTime(rawDriverDate);
                    items.Add(Item("Lbl_DriverDate", "Driver Date", dt.ToString("yyyy-MM-dd"), group));
                }

                var realBytes = FindMatchingGpuVram(registryVram, name);
                if (realBytes.HasValue && realBytes.Value > 0)
                {
                    var gb = realBytes.Value / (1024.0 * 1024 * 1024);
                    items.Add(Item("Lbl_VRAM", "Video Memory (VRAM)", $"{gb:0.##} GB", group));
                }
                else if (obj["AdapterRAM"] is uint vram && vram > 0)
                {
                    var gb = vram / (1024.0 * 1024 * 1024);
                    var note = vram >= 4293918720 ? " (WMI 4GB cap)" : string.Empty;
                    items.Add(Item("Lbl_VRAM", "Video Memory (VRAM)", $"{gb:0.##} GB{note}", group));
                }

                if (obj["CurrentHorizontalResolution"] is uint w && obj["CurrentVerticalResolution"] is uint h && w > 0 && h > 0)
                    items.Add(Item("Lbl_Resolution", "Resolution", $"{w} x {h}", group));

                if (obj["CurrentRefreshRate"] is uint hz && hz > 0)
                    items.Add(Item("Lbl_RefreshRateHz", "Refresh Rate", $"{hz} Hz", group));

                idx++;
            }
        }
        catch { }

        return items;
    }

    private static string ClassifyGpuRole(string name)
    {
        if (name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("RTX", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("GTX", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Radeon RX", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Intel Arc", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Quadro", StringComparison.OrdinalIgnoreCase))
        {
            return "dGPU";
        }

        if (name.Contains("Intel", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("UHD", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Iris", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Radeon(TM) Graphics", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Radeon Graphics", StringComparison.OrdinalIgnoreCase))
        {
            return "iGPU";
        }

        return string.Empty;
    }

    private static List<(string Desc, ulong Bytes)> ReadRegistryGpuVram()
    {
        var results = new List<(string, ulong)>();
        const string displayClassPath = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}";
        try
        {
            using var classKey = Registry.LocalMachine.OpenSubKey(displayClassPath);
            if (classKey is null) return results;

            foreach (var subName in classKey.GetSubKeyNames())
            {
                if (subName.Length != 4 || !subName.All(char.IsDigit)) continue;
                try
                {
                    using var subKey = classKey.OpenSubKey(subName);
                    if (subKey is null) continue;

                    var desc = subKey.GetValue("DriverDesc")?.ToString()?.Trim();
                    var rawSize = subKey.GetValue("HardwareInformation.qwMemorySize");
                    ulong bytes = rawSize switch
                    {
                        long l when l > 0 => (ulong)l,
                        ulong u when u > 0 => u,
                        byte[] b when b.Length >= 8 => BitConverter.ToUInt64(b, 0),
                        byte[] b when b.Length >= 4 => BitConverter.ToUInt32(b, 0),
                        _ => 0UL
                    };

                    if (!string.IsNullOrEmpty(desc) && bytes > 0)
                        results.Add((desc, bytes));
                }
                catch { }
            }
        }
        catch { }

        return results;
    }

    private static ulong? FindMatchingGpuVram(List<(string Desc, ulong Bytes)> list, string gpuName)
    {
        var exact = list.FirstOrDefault(x => string.Equals(x.Desc, gpuName, StringComparison.OrdinalIgnoreCase));
        if (exact.Bytes > 0) return exact.Bytes;

        var partial = list.FirstOrDefault(x =>
            gpuName.Contains(x.Desc, StringComparison.OrdinalIgnoreCase) ||
            x.Desc.Contains(gpuName, StringComparison.OrdinalIgnoreCase));
        return partial.Bytes > 0 ? partial.Bytes : null;
    }

    private static List<InfoItem> CollectStorage()
    {
        var items = new List<InfoItem>();
        var physicalDisks = ReadMsftPhysicalDisks();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Index, Model, InterfaceType, MediaType, Size, SerialNumber FROM Win32_DiskDrive");
            var diskIndex = 1;
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                var model = Str(obj["Model"], "Disk");
                var serial = Str(obj["SerialNumber"], string.Empty);
                var physicalIdx = obj["Index"] is uint pIdx ? (int)pIdx : diskIndex - 1;
                var match = physicalDisks.FirstOrDefault(d =>
                    (!string.IsNullOrEmpty(serial) && d.Serial.Equals(serial, StringComparison.OrdinalIgnoreCase)) ||
                    d.Model.Equals(model, StringComparison.OrdinalIgnoreCase));

                var kindTag = match.MediaLabel is not null && match.BusLabel is not null
                    ? $"[{match.MediaLabel} / {match.BusLabel}] "
                    : string.Empty;
                var group = $"#{diskIndex} {kindTag}{model}";
                var sizeBytes = obj["Size"] is ulong s ? s : 0UL;
                items.Add(Item("Lbl_Name", "Model", model, group));
                items.Add(Item("Lbl_Capacity", "Capacity", sizeBytes > 0 ? $"{sizeBytes / (1000.0 * 1000 * 1000):0.##} GB" : "N/A", group));
                items.Add(Item("Lbl_Interface", "Interface", match.BusLabel ?? Str(obj["InterfaceType"]), group));
                items.Add(Item("Lbl_MediaType", "Media Type", match.MediaLabel ?? Str(obj["MediaType"]), group));
                if (!string.IsNullOrEmpty(match.ProtocolHint))
                    items.Add(Item("Lbl_LinkSpeed", "Protocol Speed", match.ProtocolHint, group));
                if (string.Equals(match.BusLabel, "NVMe", StringComparison.OrdinalIgnoreCase))
                {
                    var nvme = NvmeInfoService.GetHealthInfo(physicalIdx);
                    if (nvme is not null)
                    {
                        if (!string.IsNullOrEmpty(nvme.NvmeVersion))
                            items.Add(Item("Lbl_NvmeVersion", "NVMe Version", nvme.NvmeVersion, group));
                        if (!string.IsNullOrEmpty(nvme.FirmwareRevision))
                            items.Add(Item("Lbl_Firmware", "Firmware", nvme.FirmwareRevision, group));
                        if (nvme.TemperatureC.HasValue)
                            items.Add(Item("Lbl_SmartTemp", "SMART Temp", $"{nvme.TemperatureC.Value} °C", group));

                        var healthText = nvme.CriticalWarning == 0
                            ? $"Good ({nvme.HealthPercent}%)"
                            : $"Warning 0x{nvme.CriticalWarning:X2} ({nvme.HealthPercent}%)";
                        items.Add(Item("Lbl_SmartHealth", "Health Status", healthText, group));
                        items.Add(Item("Lbl_SmartSpare", "Available Spare", $"{nvme.AvailableSpare}% (Threshold: {nvme.AvailableSpareThreshold}%)", group));
                        items.Add(Item("Lbl_SmartDataRead", "Total Host Reads", $"{nvme.DataUnitsReadGb:N0} GB", group));
                        items.Add(Item("Lbl_SmartDataWritten", "Total Host Writes", $"{nvme.DataUnitsWrittenGb:N0} GB", group));
                        items.Add(Item("Lbl_SmartPowerCycles", "Power Cycles", $"{nvme.PowerCycles:N0}", group));
                        items.Add(Item("Lbl_SmartPowerOn", "Power-On Hours", $"{nvme.PowerOnHours:N0} h", group));
                        items.Add(Item("Lbl_SmartUnsafeShutdowns", "Unsafe Shutdowns", $"{nvme.UnsafeShutdowns:N0}", group));
                        items.Add(Item("Lbl_SmartMediaErrors", "Media / Data Errors", $"{nvme.MediaErrors:N0}", group));
                        items.Add(Item("Lbl_SmartErrorLog", "Error Log Entries", $"{nvme.ErrorLogEntries:N0}", group));
                    }
                }
                items.Add(Item("Lbl_Serial", "Serial Number", string.IsNullOrEmpty(serial) ? "N/A" : serial, group));
                diskIndex++;
            }
        }
        catch { }

        try
        {
            using var storageSearcher = new ManagementObjectSearcher(
                @"root\Microsoft\Windows\Storage",
                "SELECT DeviceId, Temperature, Wear, PowerOnHours, ReadErrorsTotal, WriteErrorsTotal FROM MSFT_StorageReliabilityCounter");
            foreach (var obj in storageSearcher.Get().Cast<ManagementObject>())
            {
                var devId = Str(obj["DeviceId"], "Disk");
                var group = $"SMART #{devId}";
                if (obj["Wear"] is byte wear)
                    items.Add(Item("Lbl_SmartWear", "Wear Level", $"{wear}% (Remaining: {Math.Max(0, 100 - wear)}%)", group));
                if (obj["Temperature"] is byte temp && temp > 0)
                    items.Add(Item("Lbl_SmartTemp", "SMART Temp", $"{temp} °C", group));
                if (obj["PowerOnHours"] is uint hours && hours > 0)
                    items.Add(Item("Lbl_SmartPowerOn", "Power-On Hours", $"{hours:N0} h", group));
                if (obj["ReadErrorsTotal"] is ulong re)
                    items.Add(Item("Lbl_SmartReadErrors", "Read Errors", re.ToString("N0"), group));
                if (obj["WriteErrorsTotal"] is ulong we)
                    items.Add(Item("Lbl_SmartWriteErrors", "Write Errors", we.ToString("N0"), group));
            }
        }
        catch { }

        var systemDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? string.Empty;
        var pageFileDrives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var pfSearcher = new ManagementObjectSearcher("SELECT Name FROM Win32_PageFileUsage");
            foreach (var obj in pfSearcher.Get().Cast<ManagementObject>())
            {
                var pfRoot = Path.GetPathRoot(obj["Name"]?.ToString() ?? string.Empty);
                if (!string.IsNullOrEmpty(pfRoot)) pageFileDrives.Add(pfRoot);
            }
        }
        catch { }

        try
        {
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
            {
                var group = $"Volume {drive.Name.TrimEnd('\\')}";
                var freeGb = drive.AvailableFreeSpace / (1024.0 * 1024 * 1024);
                var totalGb = drive.TotalSize / (1024.0 * 1024 * 1024);
                var isSystem = drive.Name.Equals(systemDrive, StringComparison.OrdinalIgnoreCase);
                var hasPageFile = pageFileDrives.Contains(drive.Name);
                items.Add(Item("Lbl_DriveLetter", "Drive", $"{drive.Name} ({drive.DriveFormat})", group));
                items.Add(Item("Lbl_FreeSpace", "Free Space", $"{freeGb:0.0} GB / {totalGb:0.0} GB", group));
                items.Add(Item("Lbl_SystemDisk", "System Disk", isSystem ? "Yes" : "No", group));
                items.Add(Item("Lbl_PageFile", "Page File", hasPageFile ? "Yes" : "No", group));
            }
        }
        catch { }

        return items;
    }

    private static List<(string Model, string Serial, string? MediaLabel, string? BusLabel, string? ProtocolHint)> ReadMsftPhysicalDisks()
    {
        var list = new List<(string, string, string?, string?, string?)>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\Microsoft\Windows\Storage",
                "SELECT FriendlyName, SerialNumber, MediaType, BusType, SpindleSpeed FROM MSFT_PhysicalDisk");
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                var model = Str(obj["FriendlyName"], string.Empty);
                var serial = Str(obj["SerialNumber"], string.Empty);
                var mediaCode = obj["MediaType"] is ushort m ? m : (ushort)0;
                var busCode = obj["BusType"] is ushort b ? b : (ushort)0;
                var rpm = obj["SpindleSpeed"] is uint sp ? sp : 0u;

                var mediaLabel = mediaCode switch
                {
                    3 => "HDD",
                    4 => "SSD",
                    5 => "SCM",
                    _ => rpm > 0 ? $"HDD ({rpm} RPM)" : null
                };

                var (busLabel, protoHint) = busCode switch
                {
                    17 => ("NVMe", "PCIe / NVMe"),
                    11 => ("SATA", "SATA III (up to 6 Gbps)"),
                    10 => ("SAS", "SAS (up to 12 Gbps)"),
                    7 => ("USB", "USB Storage"),
                    8 => ("RAID", "RAID Controller"),
                    _ => (null, null)
                };

                if (mediaLabel == "HDD" && rpm > 0)
                    mediaLabel = $"HDD ({rpm} RPM)";

                list.Add((model, serial, mediaLabel, busLabel, protoHint));
            }
        }
        catch { }

        return list;
    }

    private static List<InfoItem> CollectNetwork()
    {
        var items = new List<InfoItem>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces()
                         .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                     n.OperationalStatus == OperationalStatus.Up))
            {
                var isBt = nic.Description.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) ||
                           nic.Name.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase) ||
                           nic.Name.Contains("藍牙");
                var group = isBt ? $"[Bluetooth] {nic.Name}" : nic.Name;
                items.Add(Item("Lbl_Name", "Model", nic.Description, group));
                items.Add(Item("Lbl_Status", "Status", nic.OperationalStatus.ToString(), group));
                items.Add(Item("Lbl_LinkSpeed", "Link Speed", $"{nic.Speed / 1_000_000.0:0} Mbps", group));
                items.Add(Item("Lbl_MAC", "MAC Address", FormatMac(nic.GetPhysicalAddress().GetAddressBytes()), group));

                var ipProps = nic.GetIPProperties();
                if (!string.IsNullOrWhiteSpace(ipProps.DnsSuffix))
                    items.Add(Item("Lbl_DnsSuffix", "DNS Name", ipProps.DnsSuffix, group));

                var ipv4 = ipProps.UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
                if (!string.IsNullOrEmpty(ipv4))
                    items.Add(Item("Lbl_IPv4", "IPv4 Address", ipv4, group));

                var ipv6 = ipProps.UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetworkV6 && !a.Address.IsIPv6LinkLocal)?.Address.ToString();
                if (!string.IsNullOrEmpty(ipv6))
                    items.Add(Item("Lbl_IPv6", "IPv6 Address", ipv6, group));
            }
        }
        catch { }

        var wifiInfo = CollectWifiDetails();
        if (wifiInfo.Count > 0)
            items.AddRange(wifiInfo);

        return items;
    }

    private static List<InfoItem> CollectWifiDetails()
    {
        var items = new List<InfoItem>();
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = "wlan show interfaces",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var proc = System.Diagnostics.Process.Start(psi);
            if (proc is null) return items;

            var output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit(3000);

            string? radio = null, ssid = null, signal = null, rx = null, tx = null;
            foreach (var rawLine in output.Split('\n'))
            {
                var line = rawLine.Trim();
                var colon = line.IndexOf(':');
                if (colon <= 0) continue;

                var key = line[..colon].Trim();
                var val = line[(colon + 1)..].Trim();
                if (string.IsNullOrEmpty(val)) continue;

                if (key.Contains("Radio type", StringComparison.OrdinalIgnoreCase) || key.Contains("無線電類型"))
                    radio = val;
                else if ((key.Equals("SSID", StringComparison.OrdinalIgnoreCase)) && ssid is null)
                    ssid = val;
                else if (key.Contains("Signal", StringComparison.OrdinalIgnoreCase) || key.Contains("訊號"))
                    signal = val;
                else if (key.Contains("Receive rate", StringComparison.OrdinalIgnoreCase) || key.Contains("接收速率"))
                    rx = val;
                else if (key.Contains("Transmit rate", StringComparison.OrdinalIgnoreCase) || key.Contains("傳輸速率"))
                    tx = val;
            }

            if (radio is null && ssid is null) return items;

            const string group = "Wi-Fi";
            if (!string.IsNullOrEmpty(ssid))
                items.Add(Item("Lbl_WifiSsid", "Wi-Fi SSID", ssid, group));
            if (!string.IsNullOrEmpty(radio))
                items.Add(Item("Lbl_WifiProtocol", "Wi-Fi Protocol", FormatWifiProtocol(radio), group));
            if (!string.IsNullOrEmpty(rx) || !string.IsNullOrEmpty(tx))
                items.Add(Item("Lbl_WifiRxTx", "Rx / Tx Speed", $"{rx ?? "?"} / {tx ?? "?"} Mbps", group));
            if (!string.IsNullOrEmpty(signal))
                items.Add(Item("Lbl_WifiSignal", "Signal", signal, group));
        }
        catch { }

        return items;
    }

    private static string FormatWifiProtocol(string radio)
    {
        if (radio.Contains("802.11be", StringComparison.OrdinalIgnoreCase)) return $"{radio} (Wi-Fi 7)";
        if (radio.Contains("802.11ax", StringComparison.OrdinalIgnoreCase)) return $"{radio} (Wi-Fi 6/6E)";
        if (radio.Contains("802.11ac", StringComparison.OrdinalIgnoreCase)) return $"{radio} (Wi-Fi 5)";
        if (radio.Contains("802.11n", StringComparison.OrdinalIgnoreCase)) return $"{radio} (Wi-Fi 4)";
        return radio;
    }

    private static List<InfoItem> CollectAudio()
    {
        var items = new List<InfoItem>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Name, Manufacturer, Status FROM Win32_SoundDevice");
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                var name = Str(obj["Name"], "Audio Device");
                items.Add(Item("Lbl_Name", "Model", name, name));
                items.Add(Item("Lbl_Manufacturer", "Manufacturer", Str(obj["Manufacturer"]), name));
                items.Add(Item("Lbl_Status", "Status", Str(obj["Status"]), name));
            }
        }
        catch { }

        if (items.Count == 0)
        {
            try
            {
                using var pnpSearcher = new ManagementObjectSearcher(
                    "SELECT Name, Manufacturer, Status, PNPClass FROM Win32_PnPEntity WHERE PNPClass = 'AudioEndpoint' OR PNPClass = 'MEDIA'");
                foreach (var obj in pnpSearcher.Get().Cast<ManagementObject>())
                {
                    var name = Str(obj["Name"], string.Empty);
                    if (string.IsNullOrEmpty(name)) continue;
                    var group = $"[{Str(obj["PNPClass"], "Audio")}] {name}";
                    items.Add(Item("Lbl_Name", "Model", name, group));
                    items.Add(Item("Lbl_Manufacturer", "Manufacturer", Str(obj["Manufacturer"]), group));
                    items.Add(Item("Lbl_Status", "Status", Str(obj["Status"]), group));
                }
            }
            catch { }
        }

        return items;
    }

    private static InfoItem Item(string labelKey, string fallback, string value, string group = "") => new()
    {
        LabelKey = labelKey,
        LabelFallback = fallback,
        Value = value,
        Group = group
    };

    private static string Str(object? value, string fallback = "N/A")
    {
        var s = value?.ToString()?.Trim();
        return string.IsNullOrWhiteSpace(s) ? fallback : s;
    }

    private static string FormatMac(byte[] bytes)
    {
        if (bytes.Length == 0) return "N/A";
        return string.Join(":", bytes.Select(b => b.ToString("X2")));
    }

    private static string DecodeSmbiosMemoryType(object? raw)
    {
        if (raw is null) return "Unknown";
        return Convert.ToUInt32(raw) switch
        {
            20 => "DDR",
            21 => "DDR2",
            24 => "DDR3",
            26 => "DDR4",
            34 => "DDR5",
            35 => "LPDDR5",
            _ => $"Type {raw}"
        };
    }
}
