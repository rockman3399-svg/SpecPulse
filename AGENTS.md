# SpecPulse

> 此檔案放置**僅限本專案**的補充規則（會自動與全域 `AGENTS.md` 疊加；若有衝突，以此檔案為準）。

## 專案概述
- 技術棧：.NET 10 + WPF（C#，含 WinForms `NotifyIcon` 系統匣）
- 目標平台：Windows 10 / Windows 11（x64）
- 套件相依：`LibreHardwareMonitorLib 0.9.6`、`System.Management 10.0.2`

## 常用指令
- 建置：`dotnet build SpecPulse.csproj`（還原完成後可用 `--no-restore`）
- 執行：`dotnet run --project SpecPulse.csproj`（或直接啟動 `bin\Debug\net10.0-windows\SpecPulse.exe`）
- 打包單一執行檔：
  ```powershell
  dotnet publish SpecPulse.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false `
    -o publish
  ```

## 目錄結構與重要檔案
- `App.xaml` / `App.xaml.cs`：全域樣式、主題資源（含自訂 `ScrollBar`、`ComboBox`、`Menu`）與單一執行個體
- `MainWindow.xaml` / `.cs`：主視窗、功能列、自適應縮放（`960×640` 基準、`0.7–1.25`）、底部即時圖表抽屜、獨立分頁捲軸記憶與系統匣
- `SettingsWindow.xaml` / `.cs`：偏好設定與單邊告警門檻視窗
- `AboutWindow.xaml` / `.cs`：關於視窗
- `ViewModels/MainViewModel.cs`：狀態管理、輪詢、圖表點位、告警判斷與篩選
- `Models/HardwareModels.cs`：資料模型與 `°C / °F` 格式化
- `Localization/LocalizationService.cs`：繁體中文（`zh-TW`）/ English（`en-US`）雙語資源
- `Services/`：
  - `StaticInfoService.cs`：WMI / 登錄檔靜態硬體規格（OS 安全狀態、CPU/RAM OC 提示、GPU Subvendor、螢幕、NVMe/SATA SMART 配對）
  - `HardwareMonitorService.cs`：`LibreHardwareMonitorLib` 感測器封裝
  - `NvmeInfoService.cs` / `SataSmartService.cs`：NVMe IOCTL 與 SATA WMI SMART 讀取
  - `PerformanceMetricsService.cs`：CPU / RAM / 核心記憶體（`GetPerformanceInfo`）/ 網路即時指標
  - `DeviceManagerService.cs`：PnP 裝置查詢與 `pnputil.exe` 啟停
  - `ThemeService.cs`：深淺色主題與 `dwmapi.dll` 視窗標題列同步
  - `SettingsService.cs`：`%AppData%\SpecPulse\settings.json` 讀寫
  - `ReportExportService.cs`：TXT / JSON 報告匯出
- `app.manifest`：預設 `requireAdministrator` 與 DPI 設定
- `README.md` / `spec.md`：使用說明與系統規格書

## 專案專屬規範與禁忌
- **雙語一致性**：新增 UI 文字請同步補齊 `Localization/LocalizationService.cs` 的 `zh-TW` 與 `en-US` 鍵值，不要在 XAML 寫死中英並陳字串。
- **主題一致性**：新增顏色或視窗請使用 `{DynamicResource ...}` 並呼叫 `ThemeService.ApplyWindowTitleBar(...)`，確保深色 / 淺色主題同步。
- **多裝置配對**：SATA SMART 必須依 `PNPDeviceID` 精準配對（不可盲目依清單索引），避免多顆硬碟資料錯亂。
- **驅動限制說明**：`LibreHardwareMonitorLib 0.9.6` 依賴的 `WinRing0` 會受 Windows「易受攻擊的驅動程式封鎖清單」（`VulnerableDriverBlocklistEnable = 1`）阻擋；切勿在程式內自行關閉系統安全性設定。
- **小尺寸與可複製性**：UI 改動需兼顧低解析度（如 `800×600`）與高解析度螢幕，長字串應加上 `TextTrimming` / `TextWrapping` 與 `ToolTip`。
- **已知建置警告**：目前 `app.manifest` 與 `UseWindowsForms=true` 會產生既有的 `WFO0003` 警告，確認 0 errors 即可；非必要請勿任意更動 `app.manifest` 的 DPI 宣告。
