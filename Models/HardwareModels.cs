namespace SpecPulse.Models;

public enum HardwareCategory
{
    Summary,
    OS,
    CPU,
    RAM,
    Motherboard,
    Graphics,
    Storage,
    Network,
    Audio,
    Devices
}

public enum StatusLevel
{
    Normal,
    Good,
    Warning,
    Critical
}

public sealed class InfoItem
{
    public string LabelKey { get; set; } = string.Empty;
    public string LabelFallback { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public StatusLevel Status { get; set; } = StatusLevel.Normal;
}

public sealed class SensorReading
{
    public HardwareCategory Category { get; set; }
    public string HardwareName { get; set; } = string.Empty;
    public string HardwareType { get; set; } = string.Empty;
    public string SensorName { get; set; } = string.Empty;
    public string SensorType { get; set; } = string.Empty;
    public float? Value { get; set; }
    public float? Min { get; set; }
    public float? Max { get; set; }
    public string Unit { get; set; } = string.Empty;
    public static bool UseFahrenheit { get; set; }

    public string FormattedValue => Format(Value);
    public string FormattedMin => Format(Min);
    public string FormattedMax => Format(Max);

    public StatusLevel TemperatureLevel
    {
        get
        {
            if (SensorType != "Temperature" || Value is null)
                return StatusLevel.Normal;

            return Value.Value switch
            {
                >= 85f => StatusLevel.Critical,
                >= 70f => StatusLevel.Warning,
                _ => StatusLevel.Good
            };
        }
    }

    private string Format(float? v)
    {
        if (v is null) return "N/A";
        return SensorType switch
        {
            "Temperature" when UseFahrenheit => $"{v.Value * 9f / 5f + 32f:0.0} °F",
            "Temperature" => $"{v.Value:0.0} {Unit}",
            "Load" => $"{v.Value:0.0} {Unit}",
            "Fan" => $"{v.Value:0} {Unit}",
            "Clock" => $"{v.Value:0} {Unit}",
            "Power" => $"{v.Value:0.0} {Unit}",
            "Voltage" => $"{v.Value:0.000} {Unit}",
            "Data" => $"{v.Value:0.00} {Unit}",
            _ => $"{v.Value:0.0} {Unit}"
        };
    }
}

public sealed class SummaryCardModel
{
    public HardwareCategory Category { get; set; }
    public string Title { get; set; } = string.Empty;
    public string PrimaryText { get; set; } = string.Empty;
    public string SecondaryText { get; set; } = string.Empty;
    public string BadgeText { get; set; } = string.Empty;
    public StatusLevel Status { get; set; } = StatusLevel.Normal;
}

public sealed class PnpDeviceItem
{
    public string InstanceId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string DeviceClass { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public uint ErrorCode { get; init; }
    public bool IsProblem => ErrorCode != 0;
    public bool IsDisabled => ErrorCode == 22; // CM_PROB_DISABLED
}

public sealed class HardwareSnapshot
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string MachineName { get; set; } = Environment.MachineName;
    public Dictionary<HardwareCategory, List<InfoItem>> StaticInfo { get; set; } = new();
    public List<SensorReading> Sensors { get; set; } = new();
}
