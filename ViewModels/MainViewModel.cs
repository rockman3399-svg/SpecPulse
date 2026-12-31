using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using SpecPulse.Localization;
using SpecPulse.Models;
using SpecPulse.Services;

namespace SpecPulse.ViewModels;

public sealed class NavItem : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string _badge = string.Empty;
    private bool _isSelected;

    public HardwareCategory Category { get; init; }
    public string Icon { get; init; } = string.Empty;

    public string Title
    {
        get => _title;
        set { _title = value; OnPropertyChanged(); }
    }

    public string Badge
    {
        get => _badge;
        set { _badge = value; OnPropertyChanged(); }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class DisplaySpecRow
{
    public string Group { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public string Value { get; init; } = string.Empty;
}

public sealed class RefreshOption
{
    public string Label { get; init; } = string.Empty;
    public int? Seconds { get; init; }
}

public sealed class LanguageOption
{
    public string Code { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
}

public sealed class UnitOption
{
    public string Code { get; init; } = "C";
    public string Label { get; init; } = "°C";
}

public sealed class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private const int MaxHistoryPoints = 60;

    private readonly StaticInfoService _staticInfoService = new();
    private readonly HardwareMonitorService _monitorService = new();
    private readonly PerformanceMetricsService _perfService = new();
    private readonly DispatcherTimer _timer;
    private readonly AppSettings _settings;
    private PerformanceSnapshot _latestPerf = new();

    private bool _isDarkTheme;
    private string _trayTooltipText = "SpecPulse";

    private Dictionary<HardwareCategory, List<InfoItem>> _staticData = new();
    private List<SensorReading> _latestSensors = new();

    private readonly List<double?> _cpuTempHistory = new();
    private readonly List<double?> _gpuTempHistory = new();
    private readonly List<double?> _storageTempHistory = new();
    private readonly List<double?> _cpuUsageHistory = new();
    private readonly List<double?> _ramUsageHistory = new();
    private readonly List<double?> _gpu0UsageHistory = new();
    private readonly List<double?> _gpu1UsageHistory = new();
    private readonly List<double?> _diskUsageHistory = new();
    private readonly List<double?> _netRxHistory = new();
    private readonly List<double?> _netTxHistory = new();

    private HardwareCategory _selectedCategory = HardwareCategory.Summary;
    private string _lastUpdatedText = "--:--:--";
    private string _statusMessage = string.Empty;
    private PointCollection _cpuChartPoints = new();
    private PointCollection _gpuChartPoints = new();
    private PointCollection _storageChartPoints = new();
    private string _cpuLegendValue = "N/A";
    private string _gpuLegendValue = "N/A";
    private string _storageLegendValue = "N/A";

    private PointCollection _cpuUsageChartPoints = new();
    private PointCollection _ramUsageChartPoints = new();
    private PointCollection _gpu0UsageChartPoints = new();
    private PointCollection _gpu1UsageChartPoints = new();
    private PointCollection _diskUsageChartPoints = new();
    private PointCollection _netUsageChartPoints = new();
    private PointCollection _netTxChartPoints = new();
    private PointCollection _cpuUsageAreaPoints = new();
    private PointCollection _ramUsageAreaPoints = new();
    private PointCollection _gpu0UsageAreaPoints = new();
    private PointCollection _gpu1UsageAreaPoints = new();
    private PointCollection _diskUsageAreaPoints = new();
    private PointCollection _netUsageAreaPoints = new();
    private string _cpuUsageLegend = "0%";
    private string _ramUsageLegend = "0%";
    private string _gpu0UsageLegend = "N/A";
    private string _gpu1UsageLegend = "N/A";
    private bool _hasGpu1;
    private string _diskUsageLegend = "N/A";
    private string _netUsageLegend = "↓0 ↑0 Kbps";
    private string _netMaxLabel = "100 Kbps";
    private string _ramMaxLabel = "100%";
    private string _alertStatusText = string.Empty;
    private bool _hasActiveAlert;

    public AppSettings Settings => _settings;

    public string AlertStatusText
    {
        get => _alertStatusText;
        private set { _alertStatusText = value; OnPropertyChanged(); }
    }

    public bool HasActiveAlert
    {
        get => _hasActiveAlert;
        private set { _hasActiveAlert = value; OnPropertyChanged(); }
    }

    public void SaveSettings() => SettingsService.Save(_settings);

    public LocalizationService Loc { get; } = new();

    public ObservableCollection<NavItem> NavItems { get; } = new();
    public ObservableCollection<SummaryCardModel> SummaryCards { get; } = new();
    public ObservableCollection<DisplaySpecRow> CurrentSpecs { get; } = new();
    public ObservableCollection<SensorReading> CurrentSensors { get; } = new();
    public ObservableCollection<PnpDeviceItem> Devices { get; } = new();

    private List<PnpDeviceItem> _allDevices = new();
    private bool _showProblemDevicesOnly = true;
    private string _deviceSearchText = string.Empty;

    public bool ShowProblemDevicesOnly
    {
        get => _showProblemDevicesOnly;
        set
        {
            if (_showProblemDevicesOnly == value) return;
            _showProblemDevicesOnly = value;
            OnPropertyChanged();
            ApplyDeviceFilter();
        }
    }

    public string DeviceSearchText
    {
        get => _deviceSearchText;
        set
        {
            if (_deviceSearchText == value) return;
            _deviceSearchText = value;
            OnPropertyChanged();
            ApplyDeviceFilter();
        }
    }

    public bool HasNoDevices => Devices.Count == 0;

    public List<RefreshOption> RefreshOptions { get; } = new()
    {
        new() { Label = "1s", Seconds = 1 },
        new() { Label = "2s", Seconds = 2 },
        new() { Label = "5s", Seconds = 5 },
        new() { Label = "Pause", Seconds = null }
    };

    public List<LanguageOption> LanguageOptions { get; } = new()
    {
        new() { Code = LocalizationService.ZhTw, Label = "繁體中文" },
        new() { Code = LocalizationService.EnUs, Label = "English" }
    };

    public List<UnitOption> UnitOptions { get; } = new()
    {
        new() { Code = "C", Label = "°C" },
        new() { Code = "F", Label = "°F" }
    };

    private RefreshOption _selectedRefreshOption;
    public RefreshOption SelectedRefreshOption
    {
        get => _selectedRefreshOption;
        set
        {
            if (value is null || _selectedRefreshOption == value) return;
            _selectedRefreshOption = value;
            OnPropertyChanged();
            ApplyRefreshInterval();
            _settings.RefreshSeconds = value.Seconds;
            SettingsService.Save(_settings);
        }
    }

    private LanguageOption _selectedLanguageOption;
    public LanguageOption SelectedLanguageOption
    {
        get => _selectedLanguageOption;
        set
        {
            if (value is null || _selectedLanguageOption == value) return;
            _selectedLanguageOption = value;
            Loc.CurrentLanguage = value.Code;
            OnPropertyChanged();
            _settings.Language = value.Code;
            SettingsService.Save(_settings);
        }
    }

    private UnitOption _selectedUnitOption;
    public UnitOption SelectedUnitOption
    {
        get => _selectedUnitOption;
        set
        {
            if (value is null || _selectedUnitOption == value) return;
            _selectedUnitOption = value;
            SensorReading.UseFahrenheit = value.Code == "F";
            _settings.TemperatureUnit = value.Code;
            SettingsService.Save(_settings);
            OnPropertyChanged();
            OnPropertyChanged(nameof(ChartHighLabel));
            OnPropertyChanged(nameof(ChartMidLabel));
            OnPropertyChanged(nameof(ChartLowLabel));
            RecordHistoryAndUpdateUI();
        }
    }

    public string ChartHighLabel => SensorReading.UseFahrenheit ? "212°F" : "100°C";
    public string ChartMidLabel => SensorReading.UseFahrenheit ? "140°F" : "60°C";
    public string ChartLowLabel => SensorReading.UseFahrenheit ? "68°F" : "20°C";

    private string FormatTemp(double? celsius, bool oneDecimal = true)
    {
        if (celsius is not double c) return "N/A";
        if (SensorReading.UseFahrenheit)
        {
            var f = c * 9.0 / 5.0 + 32.0;
            return oneDecimal ? $"{f:0.0} °F" : $"{f:0}°F";
        }
        return oneDecimal ? $"{c:0.0} °C" : $"{c:0}°C";
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        set
        {
            if (_isDarkTheme == value) return;
            _isDarkTheme = value;
            ThemeService.ApplyTheme(value);
            _settings.IsDarkTheme = value;
            SettingsService.Save(_settings);
            OnPropertyChanged();
            OnPropertyChanged(nameof(ThemeToggleLabel));
        }
    }

    public string ThemeToggleLabel => IsDarkTheme ? $"☀ {Loc.Get("Theme_Light")}" : $"☾ {Loc.Get("Theme_Dark")}";

    public string TrayTooltipText
    {
        get => _trayTooltipText;
        private set
        {
            _trayTooltipText = value;
            OnPropertyChanged();
            TrayTooltipChanged?.Invoke(this, value);
        }
    }

    public event EventHandler<string>? TrayTooltipChanged;

    public void ToggleTheme() => IsDarkTheme = !IsDarkTheme;

    public bool IsAdministrator { get; }

    public HardwareCategory SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (_selectedCategory == value) return;
            _selectedCategory = value;
            foreach (var item in NavItems)
                item.IsSelected = item.Category == value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSummarySelected));
            OnPropertyChanged(nameof(IsDevicesSelected));
            OnPropertyChanged(nameof(IsDetailSelected));
            OnPropertyChanged(nameof(SelectedCategoryTitle));
            if (value == HardwareCategory.Devices && _allDevices.Count == 0)
                _ = RefreshDevicesAsync();
            RefreshCategoryView();
        }
    }

    public bool IsSummarySelected => SelectedCategory == HardwareCategory.Summary;
    public bool IsDevicesSelected => SelectedCategory == HardwareCategory.Devices;
    public bool IsDetailSelected => !IsSummarySelected && !IsDevicesSelected;
    public string SelectedCategoryTitle => Loc.Get($"Cat_{SelectedCategory}");

    public string LastUpdatedText
    {
        get => _lastUpdatedText;
        private set { _lastUpdatedText = value; OnPropertyChanged(); }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set { _statusMessage = value; OnPropertyChanged(); }
    }

    public PointCollection CpuChartPoints
    {
        get => _cpuChartPoints;
        private set { _cpuChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection GpuChartPoints
    {
        get => _gpuChartPoints;
        private set { _gpuChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection StorageChartPoints
    {
        get => _storageChartPoints;
        private set { _storageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection CpuUsageChartPoints
    {
        get => _cpuUsageChartPoints;
        private set { _cpuUsageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection RamUsageChartPoints
    {
        get => _ramUsageChartPoints;
        private set { _ramUsageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection Gpu0UsageChartPoints
    {
        get => _gpu0UsageChartPoints;
        private set { _gpu0UsageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection Gpu1UsageChartPoints
    {
        get => _gpu1UsageChartPoints;
        private set { _gpu1UsageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection DiskUsageChartPoints
    {
        get => _diskUsageChartPoints;
        private set { _diskUsageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection NetUsageChartPoints
    {
        get => _netUsageChartPoints;
        private set { _netUsageChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection NetTxChartPoints
    {
        get => _netTxChartPoints;
        private set { _netTxChartPoints = value; OnPropertyChanged(); }
    }

    public PointCollection CpuUsageAreaPoints
    {
        get => _cpuUsageAreaPoints;
        private set { _cpuUsageAreaPoints = value; OnPropertyChanged(); }
    }

    public PointCollection RamUsageAreaPoints
    {
        get => _ramUsageAreaPoints;
        private set { _ramUsageAreaPoints = value; OnPropertyChanged(); }
    }

    public PointCollection Gpu0UsageAreaPoints
    {
        get => _gpu0UsageAreaPoints;
        private set { _gpu0UsageAreaPoints = value; OnPropertyChanged(); }
    }

    public PointCollection Gpu1UsageAreaPoints
    {
        get => _gpu1UsageAreaPoints;
        private set { _gpu1UsageAreaPoints = value; OnPropertyChanged(); }
    }

    public PointCollection DiskUsageAreaPoints
    {
        get => _diskUsageAreaPoints;
        private set { _diskUsageAreaPoints = value; OnPropertyChanged(); }
    }

    public PointCollection NetUsageAreaPoints
    {
        get => _netUsageAreaPoints;
        private set { _netUsageAreaPoints = value; OnPropertyChanged(); }
    }

    public string NetMaxLabel
    {
        get => _netMaxLabel;
        private set { _netMaxLabel = value; OnPropertyChanged(); }
    }

    public string RamMaxLabel
    {
        get => _ramMaxLabel;
        private set { _ramMaxLabel = value; OnPropertyChanged(); }
    }

    public string CpuUsageLegend
    {
        get => _cpuUsageLegend;
        private set { _cpuUsageLegend = value; OnPropertyChanged(); }
    }

    public string RamUsageLegend
    {
        get => _ramUsageLegend;
        private set { _ramUsageLegend = value; OnPropertyChanged(); }
    }

    public string Gpu0UsageLegend
    {
        get => _gpu0UsageLegend;
        private set { _gpu0UsageLegend = value; OnPropertyChanged(); }
    }

    public string Gpu1UsageLegend
    {
        get => _gpu1UsageLegend;
        private set { _gpu1UsageLegend = value; OnPropertyChanged(); }
    }

    public bool HasGpu1
    {
        get => _hasGpu1;
        private set { _hasGpu1 = value; OnPropertyChanged(); }
    }

    public string DiskUsageLegend
    {
        get => _diskUsageLegend;
        private set { _diskUsageLegend = value; OnPropertyChanged(); }
    }

    public string NetUsageLegend
    {
        get => _netUsageLegend;
        private set { _netUsageLegend = value; OnPropertyChanged(); }
    }

    public string CpuLegendValue
    {
        get => _cpuLegendValue;
        private set { _cpuLegendValue = value; OnPropertyChanged(); }
    }

    public string GpuLegendValue
    {
        get => _gpuLegendValue;
        private set { _gpuLegendValue = value; OnPropertyChanged(); }
    }

    public string StorageLegendValue
    {
        get => _storageLegendValue;
        private set { _storageLegendValue = value; OnPropertyChanged(); }
    }

    public bool HasNoSensors => CurrentSensors.Count == 0;
    public bool HasNoSpecs => CurrentSpecs.Count == 0;

    public MainViewModel()
    {
        IsAdministrator = CheckIsAdministrator();
        _settings = SettingsService.Load();

        _isDarkTheme = _settings.IsDarkTheme;
        ThemeService.ApplyTheme(_isDarkTheme);

        _selectedRefreshOption = RefreshOptions.FirstOrDefault(r => r.Seconds == _settings.RefreshSeconds) ?? RefreshOptions[1];
        _selectedLanguageOption = LanguageOptions.FirstOrDefault(l => l.Code == _settings.Language) ?? LanguageOptions[0];
        _selectedUnitOption = UnitOptions.FirstOrDefault(u => u.Code == _settings.TemperatureUnit) ?? UnitOptions[0];
        SensorReading.UseFahrenheit = _selectedUnitOption.Code == "F";
        Loc.CurrentLanguage = _selectedLanguageOption.Code;

        BuildNavItems();
        Loc.LanguageChanged += (_, _) => OnLanguageChanged();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(_selectedRefreshOption.Seconds ?? 2) };
        _timer.Tick += async (_, _) => await PollSensorsAsync();

        _ = InitializeAsync();
    }

    private void BuildNavItems()
    {
        NavItems.Clear();
        var defs = new (HardwareCategory Cat, string Icon)[]
        {
            (HardwareCategory.Summary, "◈"),
            (HardwareCategory.OS, "⊞"),
            (HardwareCategory.CPU, "▣"),
            (HardwareCategory.RAM, "▤"),
            (HardwareCategory.Motherboard, "▦"),
            (HardwareCategory.Graphics, "◧"),
            (HardwareCategory.Storage, "◫"),
            (HardwareCategory.Network, "◎"),
            (HardwareCategory.Audio, "♪"),
            (HardwareCategory.Devices, "⚙")
        };

        foreach (var (cat, icon) in defs)
        {
            NavItems.Add(new NavItem
            {
                Category = cat,
                Icon = icon,
                Title = Loc.Get($"Cat_{cat}"),
                IsSelected = cat == SelectedCategory
            });
        }
    }

    private async Task InitializeAsync()
    {
        await Task.Run(() =>
        {
            _staticData = _staticInfoService.CollectAll();
            _monitorService.Initialize();
            _latestSensors = _monitorService.PollSensors();
            _latestPerf = _perfService.Collect();
        });

        RecordHistoryAndUpdateUI();
        ApplyRefreshInterval();
    }

    public async Task RefreshAllAsync()
    {
        await Task.Run(() =>
        {
            _staticData = _staticInfoService.CollectAll();
            _latestSensors = _monitorService.PollSensors();
        });
        RecordHistoryAndUpdateUI();
    }

    public async Task PollSensorsAsync()
    {
        var (sensors, perf) = await Task.Run(() => (_monitorService.PollSensors(), _perfService.Collect()));
        _latestSensors = sensors;
        _latestPerf = perf;
        RecordHistoryAndUpdateUI();
    }

    private void RecordHistoryAndUpdateUI()
    {
        var cpuTemp = GetPrimaryTemp(HardwareCategory.CPU);
        var gpuTemp = GetPrimaryTemp(HardwareCategory.Graphics);
        var storageTemp = GetMaxTemp(HardwareCategory.Storage);

        AddHistory(_cpuTempHistory, cpuTemp);
        AddHistory(_gpuTempHistory, gpuTemp);
        AddHistory(_storageTempHistory, storageTemp);

        CpuLegendValue = FormatTemp(cpuTemp);
        GpuLegendValue = FormatTemp(gpuTemp);
        StorageLegendValue = FormatTemp(storageTemp);

        CpuChartPoints = BuildPolylinePoints(_cpuTempHistory, 680, 150, 20, 100);
        GpuChartPoints = BuildPolylinePoints(_gpuTempHistory, 680, 150, 20, 100);
        StorageChartPoints = BuildPolylinePoints(_storageTempHistory, 680, 150, 20, 100);

        // Task Manager-style utilization charts
        double? cpuLoad = _latestSensors
            .Where(s => s.Category == HardwareCategory.CPU && s.SensorType == "Load" && s.Value.HasValue && s.SensorName.Contains("Total", StringComparison.OrdinalIgnoreCase))
            .Select(s => (double?)s.Value!.Value)
            .FirstOrDefault()
            ?? _latestSensors
                .Where(s => s.Category == HardwareCategory.CPU && s.SensorType == "Load" && s.Value.HasValue)
                .Select(s => (double?)s.Value!.Value)
                .FirstOrDefault();

        double ramLoad = _latestPerf.MemoryLoadPercent;

        var gpuLoads = _latestSensors
            .Where(s => s.Category == HardwareCategory.Graphics && s.SensorType == "Load" && s.Value.HasValue && s.SensorName.Contains("Core", StringComparison.OrdinalIgnoreCase))
            .GroupBy(s => s.HardwareName)
            .Select(g => (double?)g.First().Value!.Value)
            .ToList();
        double? gpu0Load = gpuLoads.Count > 0 ? gpuLoads[0] : null;
        double? gpu1Load = gpuLoads.Count > 1 ? gpuLoads[1] : null;
        HasGpu1 = gpuLoads.Count > 1;

        double? diskLoad = _latestSensors
            .Where(s => s.Category == HardwareCategory.Storage && s.SensorType == "Load" && s.Value.HasValue && s.SensorName.Contains("Total", StringComparison.OrdinalIgnoreCase))
            .Select(s => (double?)s.Value!.Value)
            .FirstOrDefault()
            ?? _latestSensors
                .Where(s => s.Category == HardwareCategory.Storage && s.SensorType == "Load" && s.Value.HasValue)
                .Select(s => (double?)s.Value!.Value)
                .FirstOrDefault();

        double diskReadBps = _latestSensors
            .Where(s => s.Category == HardwareCategory.Storage && s.SensorType == "Throughput" && s.Value.HasValue && s.SensorName.Contains("Read", StringComparison.OrdinalIgnoreCase))
            .Sum(s => (double)s.Value!.Value);
        double diskWriteBps = _latestSensors
            .Where(s => s.Category == HardwareCategory.Storage && s.SensorType == "Throughput" && s.Value.HasValue && s.SensorName.Contains("Write", StringComparison.OrdinalIgnoreCase))
            .Sum(s => (double)s.Value!.Value);

        var rxKbps = _latestPerf.NetworkRxKbps;
        var txKbps = _latestPerf.NetworkTxKbps;

        AddHistory(_cpuUsageHistory, cpuLoad);
        AddHistory(_ramUsageHistory, ramLoad);
        AddHistory(_gpu0UsageHistory, gpu0Load);
        AddHistory(_gpu1UsageHistory, gpu1Load);
        AddHistory(_diskUsageHistory, diskLoad);
        AddHistory(_netRxHistory, rxKbps);
        AddHistory(_netTxHistory, txKbps);

        CpuUsageLegend = cpuLoad.HasValue ? $"{cpuLoad.Value:0}%" : "N/A";
        RamUsageLegend = _latestPerf.MemoryTotalGb > 0
            ? $"{_latestPerf.MemoryUsedGb:0.0}/{_latestPerf.MemoryTotalGb:0.0} GB ({ramLoad:0}%)"
            : $"{ramLoad:0}%";
        var gpuMemUsedMb = _latestSensors
            .Where(s => s.Category == HardwareCategory.Graphics && s.SensorType == "SmallData" && s.Value.HasValue && s.SensorName.Contains("Memory Used", StringComparison.OrdinalIgnoreCase))
            .Select(s => (double?)s.Value!.Value)
            .FirstOrDefault();
        var gpuMemTotalMb = _latestSensors
            .Where(s => s.Category == HardwareCategory.Graphics && s.SensorType == "SmallData" && s.Value.HasValue && s.SensorName.Contains("Memory Total", StringComparison.OrdinalIgnoreCase))
            .Select(s => (double?)s.Value!.Value)
            .FirstOrDefault();

        var gpuVramText = (gpuMemUsedMb.HasValue && gpuMemTotalMb.HasValue && gpuMemTotalMb.Value > 0)
            ? $" · {gpuMemUsedMb.Value / 1024.0:0.0}/{gpuMemTotalMb.Value / 1024.0:0.0} GB"
            : string.Empty;

        Gpu0UsageLegend = gpu0Load.HasValue
            ? (gpuTemp.HasValue ? $"{gpu0Load.Value:0}% ({FormatTemp(gpuTemp)}){gpuVramText}" : $"{gpu0Load.Value:0}%{gpuVramText}")
            : "N/A";
        Gpu1UsageLegend = gpu1Load.HasValue ? $"{gpu1Load.Value:0}%" : "N/A";
        if (diskReadBps > 0 || diskWriteBps > 0)
        {
            var rKb = diskReadBps / 1024.0;
            var wKb = diskWriteBps / 1024.0;
            var speedText = (rKb >= 1024 || wKb >= 1024)
                ? $"R {rKb / 1024:0.0} W {wKb / 1024:0.0} MB/s"
                : $"R {rKb:0.0} W {wKb:0.0} KB/s";
            DiskUsageLegend = diskLoad.HasValue ? $"{diskLoad.Value:0}% · {speedText}" : speedText;
        }
        else
        {
            DiskUsageLegend = diskLoad.HasValue ? $"{diskLoad.Value:0}%" : "N/A";
        }

        var rxDisp = rxKbps >= 1000 ? $"{rxKbps / 1000:0.0} Mbps" : $"{rxKbps:0} Kbps";
        var txDisp = txKbps >= 1000 ? $"{txKbps / 1000:0.0} Mbps" : $"{txKbps:0} Kbps";
        NetUsageLegend = $"↓{rxDisp}  ↑{txDisp}";

        double netMax = Math.Max(100, _netRxHistory.Concat(_netTxHistory).Where(v => v.HasValue).Select(v => v!.Value).DefaultIfEmpty(100).Max());
        NetMaxLabel = netMax >= 1000 ? $"{netMax / 1000:0.0} Mbps" : $"{netMax:0} Kbps";
        RamMaxLabel = _latestPerf.MemoryTotalGb > 0 ? $"{_latestPerf.MemoryTotalGb:0.0} GB" : "100%";

        CpuUsageChartPoints = BuildPolylinePoints(_cpuUsageHistory, 200, 60, 0, 100);
        RamUsageChartPoints = BuildPolylinePoints(_ramUsageHistory, 200, 60, 0, 100);
        Gpu0UsageChartPoints = BuildPolylinePoints(_gpu0UsageHistory, 200, 60, 0, 100);
        Gpu1UsageChartPoints = BuildPolylinePoints(_gpu1UsageHistory, 200, 60, 0, 100);
        DiskUsageChartPoints = BuildPolylinePoints(_diskUsageHistory, 200, 60, 0, 100);
        NetUsageChartPoints = BuildPolylinePoints(_netRxHistory, 200, 60, 0, netMax);
        NetTxChartPoints = BuildPolylinePoints(_netTxHistory, 200, 60, 0, netMax);

        CpuUsageAreaPoints = BuildAreaPoints(CpuUsageChartPoints, 60);
        RamUsageAreaPoints = BuildAreaPoints(RamUsageChartPoints, 60);
        Gpu0UsageAreaPoints = BuildAreaPoints(Gpu0UsageChartPoints, 60);
        Gpu1UsageAreaPoints = BuildAreaPoints(Gpu1UsageChartPoints, 60);
        DiskUsageAreaPoints = BuildAreaPoints(DiskUsageChartPoints, 60);
        NetUsageAreaPoints = BuildAreaPoints(NetUsageChartPoints, 60);

        UpdateNavBadges(cpuTemp, gpuTemp, storageTemp);
        UpdateSummaryCards(cpuTemp, gpuTemp, storageTemp);
        RefreshCategoryView();

        LastUpdatedText = DateTime.Now.ToString("HH:mm:ss");
        // NotifyIcon.Text has a 63-char limit on Windows
        var tip = $"SpecPulse\nCPU: {CpuLegendValue} | GPU: {GpuLegendValue}\nSSD: {StorageLegendValue}";
        TrayTooltipText = tip.Length > 63 ? tip[..63] : tip;

        EvaluateAlerts(cpuTemp, gpuTemp, storageTemp, cpuLoad, ramLoad);
    }

    private void EvaluateAlerts(double? cpuTemp, double? gpuTemp, double? storageTemp, double? cpuLoad, double ramLoad)
    {
        var alerts = new List<string>();
        if (_settings.CpuTempWarnC > 0 && cpuTemp.HasValue && cpuTemp.Value >= _settings.CpuTempWarnC)
            alerts.Add($"CPU {FormatTemp(cpuTemp)} ≥ {_settings.CpuTempWarnC:0}°C");
        if (_settings.GpuTempWarnC > 0 && gpuTemp.HasValue && gpuTemp.Value >= _settings.GpuTempWarnC)
            alerts.Add($"GPU {FormatTemp(gpuTemp)} ≥ {_settings.GpuTempWarnC:0}°C");
        if (_settings.DiskTempWarnC > 0 && storageTemp.HasValue && storageTemp.Value >= _settings.DiskTempWarnC)
            alerts.Add($"Disk {FormatTemp(storageTemp)} ≥ {_settings.DiskTempWarnC:0}°C");
        if (_settings.CpuUsageWarnPct > 0 && cpuLoad.HasValue && cpuLoad.Value >= _settings.CpuUsageWarnPct)
            alerts.Add($"CPU {cpuLoad.Value:0}% ≥ {_settings.CpuUsageWarnPct:0}%");
        if (_settings.RamUsageWarnPct > 0 && ramLoad >= _settings.RamUsageWarnPct)
            alerts.Add($"RAM {ramLoad:0}% ≥ {_settings.RamUsageWarnPct:0}%");

        if (_settings.DiskHealthLowPct > 0 && _staticData.TryGetValue(HardwareCategory.Storage, out var storageSpecs))
        {
            foreach (var spec in storageSpecs.Where(s => s.LabelKey == "Lbl_SmartHealth"))
            {
                var lp = spec.Value.IndexOf('(');
                var pctIdx = spec.Value.IndexOf('%');
                if (lp >= 0 && pctIdx > lp && double.TryParse(spec.Value[(lp + 1)..pctIdx], out var health) && health <= _settings.DiskHealthLowPct)
                    alerts.Add($"SSD Health {health:0}% ≤ {_settings.DiskHealthLowPct:0}%");
            }
        }

        HasActiveAlert = alerts.Count > 0;
        AlertStatusText = HasActiveAlert ? "⚠ " + string.Join("  |  ", alerts) : string.Empty;
    }

    private void UpdateNavBadges(double? cpuTemp, double? gpuTemp, double? storageTemp)
    {
        foreach (var item in NavItems)
        {
            item.Badge = item.Category switch
            {
                HardwareCategory.CPU when cpuTemp.HasValue => FormatTemp(cpuTemp, false),
                HardwareCategory.Graphics when gpuTemp.HasValue => FormatTemp(gpuTemp, false),
                HardwareCategory.Storage when storageTemp.HasValue => FormatTemp(storageTemp, false),
                _ => string.Empty
            };
        }
    }

    private void UpdateSummaryCards(double? cpuTemp, double? gpuTemp, double? storageTemp)
    {
        SummaryCards.Clear();

        void AddCard(HardwareCategory cat, string primary, string secondary, double? temp = null)
        {
            var status = temp switch
            {
                >= 85 => StatusLevel.Critical,
                >= 70 => StatusLevel.Warning,
                not null => StatusLevel.Good,
                _ => StatusLevel.Normal
            };

            SummaryCards.Add(new SummaryCardModel
            {
                Category = cat,
                Title = Loc.Get($"Cat_{cat}"),
                PrimaryText = primary,
                SecondaryText = secondary,
                BadgeText = temp.HasValue ? FormatTemp(temp) : string.Empty,
                Status = status
            });
        }

        AddCard(HardwareCategory.OS,
            GetSpecValue(HardwareCategory.OS, "Lbl_OSName"),
            $"Build {GetSpecValue(HardwareCategory.OS, "Lbl_Build")} • {GetSpecValue(HardwareCategory.OS, "Lbl_Arch")}");

        var cpuLoad = GetPrimaryLoad(HardwareCategory.CPU);
        var ramLoad = GetPrimaryLoad(HardwareCategory.RAM);
        var gpuLoad = GetPrimaryLoad(HardwareCategory.Graphics);
        var usageLbl = Loc.Get("Usage_Label");

        AddCard(HardwareCategory.CPU,
            GetSpecValue(HardwareCategory.CPU, "Lbl_Name"),
            $"{GetSpecValue(HardwareCategory.CPU, "Lbl_Cores")}C / {GetSpecValue(HardwareCategory.CPU, "Lbl_Logical")}T" + (cpuLoad.HasValue ? $" • {usageLbl} {cpuLoad.Value:0}%" : string.Empty),
            cpuTemp);

        var ramTemp = GetMaxTemp(HardwareCategory.RAM);
        var mbTemp = GetMaxTemp(HardwareCategory.Motherboard);

        AddCard(HardwareCategory.RAM,
            GetSpecValue(HardwareCategory.RAM, "Lbl_TotalRam"),
            $"{GetSpecValue(HardwareCategory.RAM, "Lbl_SlotCount")} • {GetSpecValue(HardwareCategory.RAM, "Lbl_MemoryType")} @ {GetSpecValue(HardwareCategory.RAM, "Lbl_Speed")}" + (ramLoad.HasValue ? $" • {usageLbl} {ramLoad.Value:0}%" : string.Empty),
            ramTemp);

        AddCard(HardwareCategory.Motherboard,
            GetSpecValue(HardwareCategory.Motherboard, "Lbl_Product"),
            $"{GetSpecValue(HardwareCategory.Motherboard, "Lbl_Manufacturer")} • BIOS {GetSpecValue(HardwareCategory.Motherboard, "Lbl_BiosVersion")}",
            mbTemp);

        AddCard(HardwareCategory.Graphics,
            GetSpecValue(HardwareCategory.Graphics, "Lbl_Name"),
            $"{GetSpecValue(HardwareCategory.Graphics, "Lbl_Resolution")} @ {GetSpecValue(HardwareCategory.Graphics, "Lbl_RefreshRateHz")}" + (gpuLoad.HasValue ? $" • {usageLbl} {gpuLoad.Value:0}%" : string.Empty),
            gpuTemp);

        var storageSummary = BuildStorageSummary();
        AddCard(HardwareCategory.Storage,
            storageSummary.Primary,
            storageSummary.Secondary,
            storageTemp);

        var wifiProto = GetSpecValue(HardwareCategory.Network, "Lbl_WifiProtocol");
        var netPrimary = wifiProto != "N/A" ? wifiProto : GetSpecValue(HardwareCategory.Network, "Lbl_Name");
        var rxText = _latestPerf.NetworkRxKbps >= 1000 ? $"{_latestPerf.NetworkRxKbps / 1000.0:0.0} Mbps" : $"{_latestPerf.NetworkRxKbps:0} Kbps";
        var txText = _latestPerf.NetworkTxKbps >= 1000 ? $"{_latestPerf.NetworkTxKbps / 1000.0:0.0} Mbps" : $"{_latestPerf.NetworkTxKbps:0} Kbps";
        AddCard(HardwareCategory.Network,
            netPrimary,
            $"↓ {rxText}  ↑ {txText}");

        AddCard(HardwareCategory.Audio,
            GetSpecValue(HardwareCategory.Audio, "Lbl_Name"),
            GetSpecValue(HardwareCategory.Audio, "Lbl_Manufacturer"));

        AddCard(HardwareCategory.OS,
            $"{_latestPerf.ProcessCount:N0} Processes • {_latestPerf.ThreadCount:N0} Threads",
            $"Uptime {(int)_latestPerf.Uptime.TotalDays}d {_latestPerf.Uptime.Hours:00}h {_latestPerf.Uptime.Minutes:00}m • {_latestPerf.HandleCount:N0} Handles");
    }

    private (string Primary, string Secondary) BuildStorageSummary()
    {
        if (!_staticData.TryGetValue(HardwareCategory.Storage, out var list))
            return ("N/A", "N/A");

        var diskGroups = list
            .Where(x => x.Group.StartsWith("#", StringComparison.Ordinal))
            .Select(x => x.Group)
            .Distinct()
            .ToList();

        if (diskGroups.Count <= 1)
        {
            return (
                GetSpecValue(HardwareCategory.Storage, "Lbl_Name"),
                $"{GetSpecValue(HardwareCategory.Storage, "Lbl_Capacity")} • {GetSpecValue(HardwareCategory.Storage, "Lbl_Interface")}");
        }

        double totalGb = 0;
        var names = new List<string>();
        foreach (var g in diskGroups)
        {
            var name = list.FirstOrDefault(x => x.Group == g && x.LabelKey == "Lbl_Name")?.Value;
            if (!string.IsNullOrEmpty(name)) names.Add(name);

            var capStr = list.FirstOrDefault(x => x.Group == g && x.LabelKey == "Lbl_Capacity")?.Value;
            if (capStr is not null && capStr.EndsWith(" GB", StringComparison.OrdinalIgnoreCase) &&
                double.TryParse(capStr[..^3], out var gb))
            {
                totalGb += gb;
            }
        }

        var totalText = totalGb >= 1000 ? $"{totalGb / 1000.0:0.00} TB" : $"{totalGb:0.##} GB";
        var primary = string.Format(Loc.Get("Summary_DrivesFormat"), diskGroups.Count, totalText);
        var secondary = string.Join(" • ", names.Take(2)) + (names.Count > 2 ? $" (+{names.Count - 2})" : string.Empty);
        return (primary, secondary);
    }

    private void RefreshCategoryView()
    {
        CurrentSpecs.Clear();
        CurrentSensors.Clear();

        if (_staticData.TryGetValue(SelectedCategory, out var specs))
        {
            foreach (var item in specs)
            {
                CurrentSpecs.Add(new DisplaySpecRow
                {
                    Group = item.Group,
                    Label = Loc.Get(item.LabelKey, item.LabelFallback),
                    Value = item.Value
                });
            }
        }

        foreach (var sensor in _latestSensors
                     .Where(s => s.Category == SelectedCategory)
                     .OrderBy(s => s.HardwareName)
                     .ThenBy(s => s.SensorType)
                     .ThenBy(s => s.SensorName))
        {
            CurrentSensors.Add(sensor);
        }

        AppendLivePerformanceRows();

        OnPropertyChanged(nameof(HasNoSpecs));
        OnPropertyChanged(nameof(HasNoSensors));
    }

    private void AppendLivePerformanceRows()
    {
        if (SelectedCategory == HardwareCategory.CPU)
        {
            CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Processes / Threads / Handles", Value = $"{_latestPerf.ProcessCount:N0} / {_latestPerf.ThreadCount:N0} / {_latestPerf.HandleCount:N0}" });
            CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Uptime", Value = $"{(int)_latestPerf.Uptime.TotalDays}d {_latestPerf.Uptime.Hours:00}h {_latestPerf.Uptime.Minutes:00}m {_latestPerf.Uptime.Seconds:00}s" });
        }
        else if (SelectedCategory == HardwareCategory.RAM && _latestPerf.MemoryTotalGb > 0)
        {
            CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "In Use / Available", Value = $"{_latestPerf.MemoryUsedGb:0.0} GB / {_latestPerf.MemoryAvailableGb:0.0} GB ({_latestPerf.MemoryLoadPercent}%)" });
            CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Committed", Value = $"{_latestPerf.MemoryCommittedGb:0.0} GB / {_latestPerf.MemoryCommitLimitGb:0.0} GB (Peak: {_latestPerf.MemoryCommitPeakGb:0.0} GB)" });
            if (_latestPerf.SystemCacheGb > 0)
                CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "System Cache", Value = $"{_latestPerf.SystemCacheGb:0.0} GB" });
            if (_latestPerf.KernelPagedMb > 0 || _latestPerf.KernelNonpagedMb > 0)
                CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Kernel Memory (Paged / Nonpaged)", Value = $"{_latestPerf.KernelPagedMb:0.0} MB / {_latestPerf.KernelNonpagedMb:0.0} MB" });

            var totalStr = GetSpecValue(HardwareCategory.RAM, "Lbl_TotalRam");
            if (totalStr.EndsWith(" GB", StringComparison.OrdinalIgnoreCase) &&
                double.TryParse(totalStr[..^3], out var installedGb))
            {
                var reservedMb = Math.Max(0, (installedGb - _latestPerf.MemoryTotalGb) * 1024.0);
                CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Hardware Reserved", Value = $"{reservedMb:0} MB" });
            }
        }
        else if (SelectedCategory == HardwareCategory.Network)
        {
            CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Receive (Rx)", Value = _latestPerf.NetworkRxKbps >= 1000 ? $"{_latestPerf.NetworkRxKbps / 1000.0:0.00} Mbps" : $"{_latestPerf.NetworkRxKbps:0.0} Kbps" });
            CurrentSpecs.Add(new DisplaySpecRow { Group = "Performance", Label = "Send (Tx)", Value = _latestPerf.NetworkTxKbps >= 1000 ? $"{_latestPerf.NetworkTxKbps / 1000.0:0.00} Mbps" : $"{_latestPerf.NetworkTxKbps:0.0} Kbps" });
        }
    }

    private string GetSpecValue(HardwareCategory category, string labelKey)
    {
        if (!_staticData.TryGetValue(category, out var list))
            return "N/A";
        return list.FirstOrDefault(x => x.LabelKey == labelKey)?.Value ?? "N/A";
    }

    private double? GetPrimaryTemp(HardwareCategory category)
    {
        var temps = _latestSensors
            .Where(s => s.Category == category && s.SensorType == "Temperature" && s.Value.HasValue && s.Value.Value > 0)
            .ToList();

        if (temps.Count == 0) return null;

        var preferred = temps.FirstOrDefault(s =>
            s.SensorName.Contains("Package", StringComparison.OrdinalIgnoreCase) ||
            s.SensorName.Contains("Tctl", StringComparison.OrdinalIgnoreCase) ||
            s.SensorName.Contains("GPU Core", StringComparison.OrdinalIgnoreCase));

        return (preferred ?? temps[0]).Value;
    }

    private double? GetMaxTemp(HardwareCategory category)
    {
        var temps = _latestSensors
            .Where(s => s.Category == category &&
                        s.SensorType == "Temperature" &&
                        s.Value.HasValue &&
                        s.Value.Value > 5 &&
                        s.Value.Value < 115 &&
                        !s.SensorName.Contains("Warning", StringComparison.OrdinalIgnoreCase) &&
                        !s.SensorName.Contains("Critical", StringComparison.OrdinalIgnoreCase) &&
                        !s.SensorName.Contains("Threshold", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (temps.Count == 0) return null;

        // For NVMe/SSD drives, prefer primary/composite temperature over secondary controller sensors
        var primary = temps.Where(s =>
            s.SensorName.Equals("Temperature", StringComparison.OrdinalIgnoreCase) ||
            s.SensorName.Contains("Composite", StringComparison.OrdinalIgnoreCase))
            .Select(s => (double)s.Value!.Value)
            .ToList();

        return primary.Count > 0 ? primary.Max() : temps.Max(s => (double)s.Value!.Value);
    }

    private double? GetPrimaryLoad(HardwareCategory category)
    {
        var loads = _latestSensors
            .Where(s => s.Category == category && s.SensorType == "Load" && s.Value.HasValue)
            .ToList();
        if (loads.Count == 0) return null;

        var preferred = category switch
        {
            HardwareCategory.CPU => loads.FirstOrDefault(s => s.SensorName.Contains("Total", StringComparison.OrdinalIgnoreCase)),
            HardwareCategory.RAM => loads.FirstOrDefault(s => s.SensorName.Equals("Memory", StringComparison.OrdinalIgnoreCase)),
            HardwareCategory.Graphics => loads.FirstOrDefault(s => s.SensorName.Contains("GPU Core", StringComparison.OrdinalIgnoreCase)),
            _ => loads[0]
        };

        return (preferred ?? loads[0]).Value;
    }

    public async Task RefreshDevicesAsync()
    {
        var list = await Task.Run(() => DeviceManagerService.GetDevices(problemOnly: false));
        _allDevices = list;
        ApplyDeviceFilter();
    }

    private void ApplyDeviceFilter()
    {
        Devices.Clear();
        var query = _deviceSearchText.Trim();
        foreach (var d in _allDevices)
        {
            if (_showProblemDevicesOnly && !d.IsProblem) continue;
            if (!string.IsNullOrEmpty(query) &&
                !d.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !d.DeviceClass.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            Devices.Add(d);
        }
        OnPropertyChanged(nameof(HasNoDevices));
    }

    public async Task ToggleDeviceAsync(PnpDeviceItem device, bool enable)
    {
        if (!IsAdministrator)
        {
            StatusMessage = Loc.Get("Dev_NeedAdmin");
            return;
        }

        var (ok, output) = await Task.Run(() => DeviceManagerService.SetDeviceEnabled(device.InstanceId, enable));
        StatusMessage = ok
            ? $"{(enable ? Loc.Get("Dev_Enable") : Loc.Get("Dev_Disable"))}: {device.Name}"
            : output;
        await RefreshDevicesAsync();
    }

    private static void AddHistory(List<double?> list, double? value)
    {
        list.Add(value);
        if (list.Count > MaxHistoryPoints)
            list.RemoveAt(0);
    }

    private static PointCollection BuildAreaPoints(PointCollection linePoints, double height)
    {
        var area = new PointCollection();
        if (linePoints.Count < 2) return area;

        area.Add(new Point(linePoints[0].X, height));
        foreach (var pt in linePoints)
            area.Add(pt);
        area.Add(new Point(linePoints[^1].X, height));
        return area;
    }

    private static PointCollection BuildPolylinePoints(List<double?> values, double width, double height, double minVal, double maxVal)
    {
        var points = new PointCollection();
        if (values.Count < 2) return points;

        var step = width / (MaxHistoryPoints - 1);
        var startIndex = MaxHistoryPoints - values.Count;

        for (var i = 0; i < values.Count; i++)
        {
            if (values[i] is not double v) continue;
            var clamped = Math.Clamp(v, minVal, maxVal);
            var x = (startIndex + i) * step;
            var y = height - ((clamped - minVal) / (maxVal - minVal) * height);
            points.Add(new Point(x, y));
        }

        return points;
    }

    private void ApplyRefreshInterval()
    {
        if (SelectedRefreshOption.Seconds is int sec)
        {
            _timer.Interval = TimeSpan.FromSeconds(sec);
            _timer.Start();
        }
        else
        {
            _timer.Stop();
        }
    }

    private void OnLanguageChanged()
    {
        foreach (var nav in NavItems)
            nav.Title = Loc.Get($"Cat_{nav.Category}");

        OnPropertyChanged(nameof(SelectedCategoryTitle));
        OnPropertyChanged(nameof(ThemeToggleLabel));
        RecordHistoryAndUpdateUI();
    }

    public void ExportReport()
    {
        var dialog = new SaveFileDialog
        {
            Title = Loc.Get("ExportReport"),
            Filter = "Text Report (*.txt)|*.txt|JSON Report (*.json)|*.json",
            FileName = $"SpecPulse_{Environment.MachineName}_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog() != true) return;

        try
        {
            var snapshot = new HardwareSnapshot
            {
                Timestamp = DateTime.Now,
                MachineName = Environment.MachineName,
                StaticInfo = _staticData,
                Sensors = _latestSensors
            };
            ReportExportService.Export(snapshot, dialog.FileName, Loc);
            StatusMessage = $"{Loc.Get("ExportSuccess")}{dialog.FileName}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"{Loc.Get("ExportFailed")}{ex.Message}";
        }
    }

    public void RelaunchAsAdministrator()
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) return;

            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                Verb = "runas"
            });
            Application.Current.Shutdown();
        }
        catch
        {
            // User canceled UAC prompt
        }
    }

    private static bool CheckIsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public void Dispose()
    {
        _timer.Stop();
        _monitorService.Dispose();
    }
}
