using System.Management;

namespace SpecPulse.Services;

public sealed class SataSmartAttribute
{
    public byte Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public byte Current { get; init; }
    public byte Worst { get; init; }
    public byte Threshold { get; init; }
    public ulong RawValue { get; init; }
    public string RawHex => $"{RawValue:X12}";
}

public sealed class SataSmartInfo
{
    public int? HealthPercent { get; init; }
    public int? TemperatureC { get; init; }
    public ulong? PowerOnHours { get; init; }
    public ulong? PowerCycles { get; init; }
    public double? TotalWrittenGib { get; init; }
    public double? TotalReadGib { get; init; }
    public List<SataSmartAttribute> Attributes { get; init; } = new();
}

/// <summary>
/// Reads SATA / ATA SMART attributes via WMI (MSStorageDriver_FailurePredictData / Thresholds).
/// Requires Administrator privileges.
/// </summary>
public static class SataSmartService
{
    private static readonly Dictionary<byte, string> KnownNames = new()
    {
        [0x01] = "Read Error Rate",
        [0x05] = "Reallocated Sector Count",
        [0x09] = "Power-On Hours",
        [0x0A] = "Spin Retry Count",
        [0x0C] = "Power Cycle Count",
        [0xB1] = "Wear Leveling Count",
        [0xB3] = "Used Reserved Block Count (Total)",
        [0xB5] = "Program Fail Count (Total)",
        [0xB6] = "Erase Fail Count (Total)",
        [0xB7] = "Runtime Bad Block (Total)",
        [0xB8] = "End-to-End Error",
        [0xBB] = "Uncorrectable Error Count",
        [0xBC] = "Command Timeout",
        [0xBE] = "Airflow Temperature",
        [0xC2] = "Temperature",
        [0xC3] = "ECC Error Rate",
        [0xC4] = "Reallocation Event Count",
        [0xC5] = "Current Pending Sector Count",
        [0xC6] = "Uncorrectable Sector Count",
        [0xC7] = "UltraDMA CRC Error Count",
        [0xE7] = "SSD Life Left",
        [0xEB] = "POR Recovery Count",
        [0xF1] = "Total Host Writes (LBAs)",
        [0xF2] = "Total Host Reads (LBAs)"
    };

    public static List<(string InstanceName, SataSmartInfo Info)> ReadAll()
    {
        var results = new List<(string, SataSmartInfo)>();
        var thresholdsByInstance = new Dictionary<string, Dictionary<byte, byte>>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using var threshSearcher = new ManagementObjectSearcher(
                @"root\wmi",
                "SELECT InstanceName, VendorSpecific FROM MSStorageDriver_FailurePredictThresholds");
            foreach (var obj in threshSearcher.Get().Cast<ManagementObject>())
            {
                var inst = obj["InstanceName"]?.ToString() ?? string.Empty;
                if (obj["VendorSpecific"] is not byte[] raw || raw.Length < 362) continue;

                var map = new Dictionary<byte, byte>();
                for (int i = 2; i + 12 <= Math.Min(raw.Length, 362); i += 12)
                {
                    byte id = raw[i];
                    if (id == 0) continue;
                    map[id] = raw[i + 1];
                }
                thresholdsByInstance[inst] = map;
            }
        }
        catch { }

        try
        {
            using var dataSearcher = new ManagementObjectSearcher(
                @"root\wmi",
                "SELECT InstanceName, VendorSpecific FROM MSStorageDriver_FailurePredictData");
            foreach (var obj in dataSearcher.Get().Cast<ManagementObject>())
            {
                var inst = obj["InstanceName"]?.ToString() ?? string.Empty;
                if (obj["VendorSpecific"] is not byte[] raw || raw.Length < 362) continue;

                thresholdsByInstance.TryGetValue(inst, out var thresholds);
                var attrs = new List<SataSmartAttribute>();

                int? healthPct = null;
                int? tempC = null;
                ulong? powerOnHours = null;
                ulong? powerCycles = null;
                double? writtenGib = null;
                double? readGib = null;

                for (int i = 2; i + 12 <= Math.Min(raw.Length, 362); i += 12)
                {
                    byte id = raw[i];
                    if (id == 0) continue;

                    byte current = raw[i + 3];
                    byte worst = raw[i + 4];
                    ulong rawVal = 0;
                    for (int b = 0; b < 6; b++)
                        rawVal |= ((ulong)raw[i + 5 + b]) << (8 * b);

                    byte threshold = thresholds is not null && thresholds.TryGetValue(id, out var t) ? t : (byte)0;
                    var name = KnownNames.TryGetValue(id, out var known) ? known : $"Attribute 0x{id:X2}";

                    attrs.Add(new SataSmartAttribute
                    {
                        Id = id,
                        Name = name,
                        Current = current,
                        Worst = worst,
                        Threshold = threshold,
                        RawValue = rawVal
                    });

                    switch (id)
                    {
                        case 0x09:
                            powerOnHours = rawVal;
                            break;
                        case 0x0C:
                            powerCycles = rawVal;
                            break;
                        case 0xB1:
                        case 0xE7:
                            if (healthPct is null && current is >= 1 and <= 100)
                                healthPct = current;
                            break;
                        case 0xBE:
                        case 0xC2:
                            byte cTemp = raw[i + 5];
                            if (cTemp is >= 1 and <= 110)
                                tempC ??= cTemp;
                            break;
                        case 0xF1:
                            writtenGib = rawVal * 512.0 / (1024.0 * 1024.0 * 1024.0);
                            break;
                        case 0xF2:
                            readGib = rawVal * 512.0 / (1024.0 * 1024.0 * 1024.0);
                            break;
                    }
                }

                if (attrs.Count > 0)
                {
                    results.Add((inst, new SataSmartInfo
                    {
                        HealthPercent = healthPct,
                        TemperatureC = tempC,
                        PowerOnHours = powerOnHours,
                        PowerCycles = powerCycles,
                        TotalWrittenGib = writtenGib,
                        TotalReadGib = readGib,
                        Attributes = attrs
                    }));
                }
            }
        }
        catch { }

        return results;
    }
}
