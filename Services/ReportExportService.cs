using System.IO;
using System.Text;
using System.Text.Json;
using SpecPulse.Localization;
using SpecPulse.Models;

namespace SpecPulse.Services;

public static class ReportExportService
{
    public static void Export(HardwareSnapshot snapshot, string filePath, LocalizationService loc)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext == ".json")
        {
            var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            File.WriteAllText(filePath, json, Encoding.UTF8);
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"SpecPulse Hardware Report — {snapshot.MachineName}");
        sb.AppendLine($"Generated: {snapshot.Timestamp:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine(new string('=', 64));

        foreach (var (category, items) in snapshot.StaticInfo)
        {
            sb.AppendLine();
            sb.AppendLine($"[{loc.Get($"Cat_{category}")}]");
            foreach (var item in items)
            {
                var label = loc.Get(item.LabelKey, item.LabelFallback);
                var prefix = string.IsNullOrEmpty(item.Group) ? "" : $"({item.Group}) ";
                sb.AppendLine($"  {prefix}{label}: {item.Value}");
            }
        }

        sb.AppendLine();
        sb.AppendLine($"[{loc.Get("Sec_LiveSensors")}]");
        foreach (var s in snapshot.Sensors.OrderBy(x => x.Category).ThenBy(x => x.HardwareName).ThenBy(x => x.SensorType))
        {
            sb.AppendLine($"  [{s.HardwareName}] {s.SensorName} ({s.SensorType}): {s.FormattedValue} (Min: {s.FormattedMin}, Max: {s.FormattedMax})");
        }

        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }
}
