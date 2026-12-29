using System.Diagnostics;
using System.Management;
using SpecPulse.Models;

namespace SpecPulse.Services;

public static class DeviceManagerService
{
    public static List<PnpDeviceItem> GetDevices(bool problemOnly = false)
    {
        var results = new List<PnpDeviceItem>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, Name, PNPClass, Status, ConfigManagerErrorCode FROM Win32_PnPEntity");
            foreach (var obj in searcher.Get().Cast<ManagementObject>())
            {
                var err = obj["ConfigManagerErrorCode"] is uint c ? c : 0u;
                if (problemOnly && err == 0)
                    continue;

                var id = obj["DeviceID"]?.ToString() ?? string.Empty;
                var name = obj["Name"]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(name)) continue;

                results.Add(new PnpDeviceItem
                {
                    InstanceId = id,
                    Name = name,
                    DeviceClass = obj["PNPClass"]?.ToString() ?? "Other",
                    Status = obj["Status"]?.ToString() ?? "Unknown",
                    ErrorCode = err
                });
            }
        }
        catch { }

        return results
            .OrderByDescending(d => d.IsProblem)
            .ThenBy(d => d.DeviceClass)
            .ThenBy(d => d.Name)
            .ToList();
    }

    public static (bool Success, string Output) SetDeviceEnabled(string instanceId, bool enable)
    {
        if (string.IsNullOrWhiteSpace(instanceId))
            return (false, "Invalid device instance ID.");

        try
        {
            var verb = enable ? "/enable-device" : "/disable-device";
            var psi = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"{verb} \"{instanceId}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi);
            if (proc is null)
                return (false, "Failed to start pnputil.exe.");

            var stdout = proc.StandardOutput.ReadToEnd().Trim();
            var stderr = proc.StandardError.ReadToEnd().Trim();
            proc.WaitForExit(10000);

            var msg = string.IsNullOrEmpty(stderr) ? stdout : $"{stdout} {stderr}".Trim();
            return (proc.ExitCode == 0, msg);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}
