using System.IO;
using System.Text.Json;

namespace SpecPulse.Services;

public sealed class AppSettings
{
    public bool IsDarkTheme { get; set; } = true;
    public string Language { get; set; } = "zh-TW";
    public string TemperatureUnit { get; set; } = "C";
    public int? RefreshSeconds { get; set; } = 2;
    public bool MinimizeToTray { get; set; } = false;

    // Alert thresholds (0 = disabled)
    public double CpuTempWarnC { get; set; } = 80;
    public double GpuTempWarnC { get; set; } = 85;
    public double DiskTempWarnC { get; set; } = 60;
    public double CpuUsageWarnPct { get; set; } = 95;
    public double RamUsageWarnPct { get; set; } = 90;
    public double DiskHealthLowPct { get; set; } = 20;
}

public static class SettingsService
{
    private static string SettingsPath
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "SpecPulse");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }
    }

    public static AppSettings Load()
    {
        try
        {
            var path = SettingsPath;
            if (!File.Exists(path))
                return new AppSettings();

            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Ignore write errors on read-only environments
        }
    }
}
