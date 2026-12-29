using LibreHardwareMonitor.Hardware;
using SpecPulse.Models;

namespace SpecPulse.Services;

public sealed class HardwareMonitorService : IDisposable
{
    private readonly Computer _computer;
    private readonly object _sync = new();
    private bool _disposed;

    public bool IsInitialized { get; private set; }
    public string? InitError { get; private set; }

    public HardwareMonitorService()
    {
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMemoryEnabled = true,
            IsMotherboardEnabled = true,
            IsControllerEnabled = true,
            IsStorageEnabled = true,
            IsNetworkEnabled = true,
            IsBatteryEnabled = true
        };
    }

    public void Initialize()
    {
        lock (_sync)
        {
            if (IsInitialized || _disposed) return;

            try
            {
                _computer.Open();
                _computer.Accept(new UpdateVisitor());
                IsInitialized = true;
                InitError = null;
            }
            catch (Exception ex)
            {
                InitError = ex.Message;
            }
        }
    }

    public List<SensorReading> PollSensors()
    {
        lock (_sync)
        {
            var results = new List<SensorReading>();
            if (_disposed || !IsInitialized)
                return results;

            try
            {
                _computer.Accept(new UpdateVisitor());

                foreach (var hardware in _computer.Hardware)
                {
                    CollectHardwareSensors(hardware, results);
                }
            }
            catch (Exception ex)
            {
                InitError = ex.Message;
            }

            return results;
        }
    }

    private static void CollectHardwareSensors(IHardware hardware, List<SensorReading> results)
    {
        var category = MapCategory(hardware.HardwareType);

        foreach (var sensor in hardware.Sensors)
        {
            results.Add(new SensorReading
            {
                Category = category,
                HardwareName = hardware.Name,
                HardwareType = hardware.HardwareType.ToString(),
                SensorName = sensor.Name,
                SensorType = sensor.SensorType.ToString(),
                Value = sensor.Value,
                Min = sensor.Min,
                Max = sensor.Max,
                Unit = GetUnit(sensor.SensorType)
            });
        }

        foreach (var sub in hardware.SubHardware)
        {
            CollectHardwareSensors(sub, results);
        }
    }

    private static HardwareCategory MapCategory(HardwareType type) => type switch
    {
        HardwareType.Cpu => HardwareCategory.CPU,
        HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel => HardwareCategory.Graphics,
        HardwareType.Memory => HardwareCategory.RAM,
        HardwareType.Motherboard or HardwareType.SuperIO or HardwareType.EmbeddedController => HardwareCategory.Motherboard,
        HardwareType.Storage => HardwareCategory.Storage,
        HardwareType.Network => HardwareCategory.Network,
        _ => HardwareCategory.Motherboard
    };

    private static string GetUnit(SensorType type) => type switch
    {
        SensorType.Temperature => "°C",
        SensorType.Load => "%",
        SensorType.Clock => "MHz",
        SensorType.Fan => "RPM",
        SensorType.Voltage => "V",
        SensorType.Power => "W",
        SensorType.Data => "GB",
        SensorType.SmallData => "MB",
        SensorType.Throughput => "B/s",
        SensorType.Control => "%",
        SensorType.Level => "%",
        SensorType.Frequency => "Hz",
        _ => string.Empty
    };

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                if (IsInitialized)
                    _computer.Close();
            }
            catch { }
        }
    }

    private sealed class UpdateVisitor : IVisitor
    {
        public void VisitComputer(IComputer computer) => computer.Traverse(this);

        public void VisitHardware(IHardware hardware)
        {
            hardware.Update();
            foreach (var subHardware in hardware.SubHardware)
                subHardware.Accept(this);
        }

        public void VisitSensor(ISensor sensor) { }
        public void VisitParameter(IParameter parameter) { }
    }
}
