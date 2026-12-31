using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SpecPulse.Localization;

public sealed class LocalizationService : INotifyPropertyChanged
{
    public const string ZhTw = "zh-TW";
    public const string EnUs = "en-US";

    private string _currentLanguage = ZhTw;

    private static readonly Dictionary<string, Dictionary<string, string>> Strings = new()
    {
        [ZhTw] = new()
        {
            ["AppTitle"] = "SpecPulse 硬體監控",
            ["AppSubtitle"] = ".NET 10 • Windows 10 / 11",
            ["AdminActive"] = "系統管理員模式",
            ["AdminMissing"] = "標準權限（部分溫度感測器可能受限）",
            ["RelaunchAdmin"] = "以系統管理員重啟",
            ["RefreshRate"] = "更新頻率",
            ["Paused"] = "暫停",
            ["RefreshNow"] = "立即重新整理",
            ["ExportReport"] = "匯出報告",
            ["Language"] = "語言",
            ["ExportSuccess"] = "報告已匯出至：",
            ["ExportFailed"] = "匯出失敗：",
            ["LastUpdated"] = "最後更新",
            ["Theme_Dark"] = "深色",
            ["Theme_Light"] = "淺色",
            ["Tray_Show"] = "顯示主視窗",
            ["Tray_Minimize"] = "縮小到系統匣",
            ["Tray_Exit"] = "結束程式",
            ["Tray_Tooltip_Title"] = "SpecPulse 即時監控",
            ["Summary_DrivesFormat"] = "{0} 顆儲存裝置（總計 {1}）",

            // Categories
            ["Cat_Summary"] = "總覽",
            ["Cat_OS"] = "作業系統",
            ["Cat_CPU"] = "處理器 (CPU)",
            ["Cat_RAM"] = "記憶體 (RAM)",
            ["Cat_Motherboard"] = "主機板",
            ["Cat_Graphics"] = "顯示卡",
            ["Cat_Storage"] = "儲存裝置",
            ["Cat_Network"] = "網路介面",
            ["Cat_Audio"] = "音效裝置",
            ["Cat_Devices"] = "裝置管理",
            ["Menu_File"] = "檔案",
            ["Menu_Settings"] = "設定",
            ["Menu_Options"] = "偏好設定...",
            ["Menu_Help"] = "說明",
            ["Menu_About"] = "關於 SpecPulse...",
            ["Menu_View"] = "檢視",
            ["Sec_PerfTrends"] = "效能趨勢（CPU / RAM / GPU / Disk / Network）",
            ["Settings_Title"] = "偏好設定",
            ["Settings_Interface"] = "介面",
            ["Settings_Monitoring"] = "監控",
            ["Settings_Theme"] = "主題",
            ["Settings_Dark"] = "深色",
            ["Settings_Light"] = "淺色",
            ["Settings_TempUnit"] = "溫度單位",
            ["Settings_Alerts"] = "告警門檻（0 = 停用）",
            ["Alert_CpuTemp"] = "CPU 溫度上限 (°C ≥)",
            ["Alert_GpuTemp"] = "GPU 溫度上限 (°C ≥)",
            ["Alert_DiskTemp"] = "Disk 溫度上限 (°C ≥)",
            ["Alert_CpuUsage"] = "CPU 使用率上限 (% ≥)",
            ["Alert_RamUsage"] = "RAM 使用率上限 (% ≥)",
            ["Alert_DiskHealth"] = "SSD 健康度下限 (% ≤)",
            ["Btn_OK"] = "確定",
            ["Btn_Cancel"] = "取消",
            ["About_Title"] = "關於 SpecPulse",
            ["About_Desc"] = "使用 .NET 10 與 WPF 開發的現代化 Windows 10/11 硬體規格與即時感測器監控工具。",
            ["About_Runtime"] = "執行環境",
            ["About_Libs"] = "使用套件：LibreHardwareMonitorLib 0.9.6, System.Management",
            ["Dev_ProblemOnly"] = "僅顯示問題裝置",
            ["Dev_Enable"] = "啟用",
            ["Dev_Disable"] = "停用",
            ["Dev_Refresh"] = "重新掃描",
            ["Dev_Empty"] = "目前沒有符合條件的裝置。",
            ["Dev_NeedAdmin"] = "停用或啟用裝置需要系統管理員權限。",
            ["Usage_Label"] = "使用率",

            // Sections
            ["Sec_HardwareSummary"] = "硬體摘要",
            ["Sec_TempTrend"] = "即時溫度趨勢（最近 60 筆取樣）",
            ["Sec_StaticSpecs"] = "硬體規格",
            ["Sec_LiveSensors"] = "即時感測器",
            ["Sec_NoSensors"] = "目前此分類沒有可用的感測器資料（若缺少 CPU/主機板溫度，請嘗試以系統管理員權限執行）。",
            ["Sec_NoSpecs"] = "找不到規格資訊。",

            // Table Columns
            ["Col_Item"] = "項目",
            ["Col_Value"] = "數值",
            ["Col_Hardware"] = "硬體",
            ["Col_Sensor"] = "感測器",
            ["Col_Type"] = "類型",
            ["Col_Current"] = "目前",
            ["Col_Min"] = "最低",
            ["Col_Max"] = "最高",

            // Summary Labels
            ["Legend_CPU"] = "CPU 溫度",
            ["Legend_GPU"] = "GPU 溫度",
            ["Legend_Storage"] = "SSD/硬碟最高溫",
            ["NoDataYet"] = "等待感測器資料...",

            // Spec Labels
            ["Lbl_OSName"] = "作業系統名稱",
            ["Lbl_Version"] = "版本",
            ["Lbl_Build"] = "組建編號",
            ["Lbl_Arch"] = "系統架構",
            ["Lbl_ComputerName"] = "電腦名稱",
            ["Lbl_UserName"] = "目前使用者",
            ["Lbl_InstallDate"] = "安裝日期",
            ["Lbl_Uptime"] = "開機時間",

            ["Lbl_Name"] = "型號",
            ["Lbl_Manufacturer"] = "製造商",
            ["Lbl_Cores"] = "實體核心數",
            ["Lbl_Logical"] = "邏輯處理器",
            ["Lbl_BaseClock"] = "基礎時脈",
            ["Lbl_MaxClock"] = "最大時脈",
            ["Lbl_Socket"] = "腳位",
            ["Lbl_Virtualization"] = "模擬 (虛擬化)",
            ["Lbl_L1Cache"] = "L1 快取",
            ["Lbl_L2Cache"] = "L2 快取",
            ["Lbl_L3Cache"] = "L3 快取",

            ["Lbl_TotalRam"] = "總記憶體容量",
            ["Lbl_SlotCount"] = "已安裝插槽數",
            ["Lbl_RamChannels"] = "記憶體通道",
            ["Lbl_Slot"] = "插槽",
            ["Lbl_Capacity"] = "容量",
            ["Lbl_Speed"] = "頻率",
            ["Lbl_MemoryType"] = "記憶體類型",
            ["Lbl_PartNumber"] = "料號",

            ["Lbl_Product"] = "型號名稱",
            ["Lbl_Serial"] = "序號",
            ["Lbl_BiosVendor"] = "BIOS 廠商",
            ["Lbl_BiosVersion"] = "BIOS 版本",
            ["Lbl_BiosDate"] = "BIOS 日期",

            ["Lbl_DriverVersion"] = "驅動程式版本",
            ["Lbl_VideoProcessor"] = "GPU 晶片",
            ["Lbl_VRAM"] = "視訊記憶體 (VRAM)",
            ["Lbl_Resolution"] = "目前解析度",
            ["Lbl_RefreshRateHz"] = "更新率",

            ["Lbl_Interface"] = "介面",
            ["Lbl_MediaType"] = "媒體類型",
            ["Lbl_DriveLetter"] = "磁碟機",
            ["Lbl_FreeSpace"] = "可用空間",

            ["Lbl_MAC"] = "MAC 位址",
            ["Lbl_IPv4"] = "IPv4 位址",
            ["Lbl_LinkSpeed"] = "連線速度",
            ["Lbl_Status"] = "狀態",
            ["Lbl_WifiProtocol"] = "Wi-Fi 協定",
            ["Lbl_WifiSsid"] = "Wi-Fi SSID",
            ["Lbl_WifiSignal"] = "訊號強度",
            ["Lbl_WifiRxTx"] = "接收 / 傳送速度",
            ["Lbl_SmartHealth"] = "SMART 健康狀態",
            ["Lbl_SmartWear"] = "磨損程度 (Wear)",
            ["Lbl_SmartTemp"] = "SMART 溫度",
            ["Lbl_SmartPowerOn"] = "通電時數",
            ["Lbl_SmartReadErrors"] = "讀取錯誤",
            ["Lbl_SmartWriteErrors"] = "寫入錯誤",
            ["Lbl_SmartDataWritten"] = "累計寫入量",
            ["Lbl_SmartDataRead"] = "累計讀取量",
        },
        [EnUs] = new()
        {
            ["AppTitle"] = "SpecPulse Hardware Monitor",
            ["AppSubtitle"] = ".NET 10 • Windows 10 / 11",
            ["AdminActive"] = "Administrator",
            ["AdminMissing"] = "Standard User (some sensors may be unavailable)",
            ["RelaunchAdmin"] = "Restart as Admin",
            ["RefreshRate"] = "Interval",
            ["Paused"] = "Paused",
            ["RefreshNow"] = "Refresh",
            ["ExportReport"] = "Export",
            ["Language"] = "Language",
            ["ExportSuccess"] = "Report exported to: ",
            ["ExportFailed"] = "Export failed: ",
            ["LastUpdated"] = "Updated",
            ["Theme_Dark"] = "Dark",
            ["Theme_Light"] = "Light",
            ["Tray_Show"] = "Show Window",
            ["Tray_Minimize"] = "Hide to Tray",
            ["Tray_Exit"] = "Exit",
            ["Tray_Tooltip_Title"] = "SpecPulse Monitor",
            ["Summary_DrivesFormat"] = "{0} Drives ({1} total)",

            // Categories
            ["Cat_Summary"] = "Summary",
            ["Cat_OS"] = "Operating System",
            ["Cat_CPU"] = "Processor (CPU)",
            ["Cat_RAM"] = "Memory (RAM)",
            ["Cat_Motherboard"] = "Motherboard",
            ["Cat_Graphics"] = "Graphics",
            ["Cat_Storage"] = "Storage",
            ["Cat_Network"] = "Network",
            ["Cat_Audio"] = "Audio",
            ["Cat_Devices"] = "Device Manager",
            ["Menu_File"] = "File",
            ["Menu_Settings"] = "Settings",
            ["Menu_Options"] = "Options...",
            ["Menu_Help"] = "Help",
            ["Menu_About"] = "About SpecPulse...",
            ["Menu_View"] = "View",
            ["Sec_PerfTrends"] = "Performance Trends (CPU / RAM / GPU / Disk / Network)",
            ["Settings_Title"] = "Settings",
            ["Settings_Interface"] = "Interface",
            ["Settings_Monitoring"] = "Monitoring",
            ["Settings_Theme"] = "Theme",
            ["Settings_Dark"] = "Dark",
            ["Settings_Light"] = "Light",
            ["Settings_TempUnit"] = "Temperature",
            ["Settings_Alerts"] = "Alert Thresholds (0 = off)",
            ["Alert_CpuTemp"] = "CPU Temp Max (°C ≥)",
            ["Alert_GpuTemp"] = "GPU Temp Max (°C ≥)",
            ["Alert_DiskTemp"] = "Disk Temp Max (°C ≥)",
            ["Alert_CpuUsage"] = "CPU Load Max (% ≥)",
            ["Alert_RamUsage"] = "RAM Load Max (% ≥)",
            ["Alert_DiskHealth"] = "SSD Health Min (% ≤)",
            ["Btn_OK"] = "OK",
            ["Btn_Cancel"] = "Cancel",
            ["About_Title"] = "About SpecPulse",
            ["About_Desc"] = "Modern Windows 10/11 hardware specification and real-time sensor monitor built with .NET 10 & WPF.",
            ["About_Runtime"] = "Runtime",
            ["About_Libs"] = "Libraries: LibreHardwareMonitorLib 0.9.6, System.Management",
            ["Dev_ProblemOnly"] = "Problem devices only",
            ["Dev_Enable"] = "Enable",
            ["Dev_Disable"] = "Disable",
            ["Dev_Refresh"] = "Rescan",
            ["Dev_Empty"] = "No matching devices found.",
            ["Dev_NeedAdmin"] = "Administrator privileges are required to enable/disable devices.",
            ["Usage_Label"] = "Usage",

            // Sections
            ["Sec_HardwareSummary"] = "Hardware Summary",
            ["Sec_TempTrend"] = "Live Temperature Trend (last 60 samples)",
            ["Sec_StaticSpecs"] = "Specifications",
            ["Sec_LiveSensors"] = "Live Sensors",
            ["Sec_NoSensors"] = "No sensors available for this category (run as Administrator for full CPU/motherboard readings).",
            ["Sec_NoSpecs"] = "No specification entries found.",

            // Table Columns
            ["Col_Item"] = "Item",
            ["Col_Value"] = "Value",
            ["Col_Hardware"] = "Hardware",
            ["Col_Sensor"] = "Sensor",
            ["Col_Type"] = "Type",
            ["Col_Current"] = "Current",
            ["Col_Min"] = "Min",
            ["Col_Max"] = "Max",

            // Summary Labels
            ["Legend_CPU"] = "CPU Temp",
            ["Legend_GPU"] = "GPU Temp",
            ["Legend_Storage"] = "Storage Max",
            ["NoDataYet"] = "Waiting for sensor data...",

            // Spec Labels
            ["Lbl_OSName"] = "OS Edition",
            ["Lbl_Version"] = "Version",
            ["Lbl_Build"] = "Build",
            ["Lbl_Arch"] = "Architecture",
            ["Lbl_ComputerName"] = "Computer Name",
            ["Lbl_UserName"] = "User",
            ["Lbl_InstallDate"] = "Install Date",
            ["Lbl_Uptime"] = "Uptime",

            ["Lbl_Name"] = "Model",
            ["Lbl_Manufacturer"] = "Manufacturer",
            ["Lbl_Cores"] = "Physical Cores",
            ["Lbl_Logical"] = "Logical Processors",
            ["Lbl_BaseClock"] = "Base Clock",
            ["Lbl_MaxClock"] = "Max Clock",
            ["Lbl_Socket"] = "Socket",
            ["Lbl_Virtualization"] = "Virtualization",
            ["Lbl_L1Cache"] = "L1 Cache",
            ["Lbl_L2Cache"] = "L2 Cache",
            ["Lbl_L3Cache"] = "L3 Cache",

            ["Lbl_TotalRam"] = "Total Memory",
            ["Lbl_SlotCount"] = "Installed Modules",
            ["Lbl_RamChannels"] = "Memory Channels",
            ["Lbl_Slot"] = "Slot",
            ["Lbl_Capacity"] = "Capacity",
            ["Lbl_Speed"] = "Speed",
            ["Lbl_MemoryType"] = "Type",
            ["Lbl_PartNumber"] = "Part Number",

            ["Lbl_Product"] = "Model Name",
            ["Lbl_Serial"] = "Serial Number",
            ["Lbl_BiosVendor"] = "BIOS Vendor",
            ["Lbl_BiosVersion"] = "BIOS Version",
            ["Lbl_BiosDate"] = "BIOS Date",

            ["Lbl_DriverVersion"] = "Driver Version",
            ["Lbl_VideoProcessor"] = "GPU Chip",
            ["Lbl_VRAM"] = "Video Memory (VRAM)",
            ["Lbl_Resolution"] = "Resolution",
            ["Lbl_RefreshRateHz"] = "Refresh Rate",

            ["Lbl_Interface"] = "Interface",
            ["Lbl_MediaType"] = "Media Type",
            ["Lbl_DriveLetter"] = "Drive",
            ["Lbl_FreeSpace"] = "Free Space",

            ["Lbl_MAC"] = "MAC Address",
            ["Lbl_IPv4"] = "IPv4 Address",
            ["Lbl_LinkSpeed"] = "Link Speed",
            ["Lbl_Status"] = "Status",
            ["Lbl_WifiProtocol"] = "Wi-Fi Protocol",
            ["Lbl_WifiSsid"] = "Wi-Fi SSID",
            ["Lbl_WifiSignal"] = "Signal",
            ["Lbl_WifiRxTx"] = "Rx / Tx Speed",
            ["Lbl_SmartHealth"] = "SMART Health",
            ["Lbl_SmartWear"] = "Wear Level",
            ["Lbl_SmartTemp"] = "SMART Temp",
            ["Lbl_SmartPowerOn"] = "Power-On Hours",
            ["Lbl_SmartReadErrors"] = "Read Errors",
            ["Lbl_SmartWriteErrors"] = "Write Errors",
            ["Lbl_SmartDataWritten"] = "Data Written",
            ["Lbl_SmartDataRead"] = "Data Read",
        }
    };

    public string CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (_currentLanguage == value || !Strings.ContainsKey(value))
                return;

            _currentLanguage = value;
            OnPropertyChanged();
            OnPropertyChanged("Item[]");
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? LanguageChanged;
    public event PropertyChangedEventHandler? PropertyChanged;

    public string this[string key] => Get(key);

    public string Get(string key, string? fallback = null)
    {
        if (Strings.TryGetValue(_currentLanguage, out var dict) && dict.TryGetValue(key, out var val))
            return val;

        if (Strings[EnUs].TryGetValue(key, out var enVal))
            return enVal;

        return fallback ?? key;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
