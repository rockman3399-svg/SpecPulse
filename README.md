# SpecPulse

**SpecPulse** 是一款使用 **.NET 10 + WPF** 開發的現代化 Windows 10 / 11 硬體規格與即時感測器監控工具，介面風格參考 Speccy，並支援繁體中文 / English 雙語、深色 / 淺色主題、溫度單位切換與系統匣常駐監控。

## 功能特色

- **硬體總覽（Summary）**：3×3 儀表板卡片一覽作業系統、CPU、RAM、主機板、顯示卡、多顆儲存裝置、網路（即時 Rx/Tx 速率）、音效裝置與系統狀態（Processes / Threads / Handles / Uptime），並顯示 **CPU / RAM / GPU 使用率**與即時溫度趨勢折線圖（最近 60 筆取樣）。
- **完整硬體規格**：
  - **OS**：從登錄檔讀取 `DisplayVersion`（如 `26H2`）與完整 `UBR` 組建編號，並顯示電腦名稱、使用者、執行時間（`Uptime`）、上次開機時間、系統目錄、時區、系統語系、`.NET Runtime` 版本，以及 **UEFI / Secure Boot / HVCI / Driver Blocklist** 安全性狀態
  - **CPU / RAM / 主機板 / BIOS**：顯示 `Code Name / Stepping`、外頻（`ExtClock`）、電壓、`ProcessorId`、虛擬化（`Virtualization`）、L1/L2/L3 快取、RAM 通道數（`Single / Dual / Quad Channel`）、插槽數量（如 `2 / 4 DIMMs`）、序號 / Bank / 電壓 / 尺寸 / Data Width / ECC、**CPU / RAM 超頻與 XMP 提示標籤**，以及 **System Cache / Commit Peak / Kernel Memory (Paged / Nonpaged)**
  - **顯示卡與螢幕**：顯示製造商、**子製造商（`Subvendor`，解析 PCI `SUBSYS_`）**、GPU 晶片、驅動程式日期、自動標註 **`[dGPU]` / `[iGPU]`**，透過登錄檔 64 位元 `HardwareInformation.qwMemorySize` 讀取真實 VRAM，並透過 `WmiMonitorID` 偵測 **螢幕型號、製造商、序號與製造年份**
  - **多顆儲存裝置與 CrystalDiskInfo 風格 NVMe / SATA SMART**：透過 `MSFT_PhysicalDisk` 區分 **`[SSD / NVMe]`、`[SSD / SATA]`、`[HDD (RPM) / SATA]`** 與協定速度；NVMe 使用 `IOCTL_STORAGE_QUERY_PROPERTY`、SATA 使用 `MSStorageDriver_FailurePredictData / Thresholds`（依 `PNPDeviceID` 精準配對多顆硬碟，避免順序錯亂），讀取韌體版本、健康狀態 %、SMART 溫度、總讀寫量 (GB)、通電次數/時數與完整 SATA SMART 屬性表
  - **網路 / Wi-Fi / 藍牙**：顯示 `Manufacturer`、`Service Name`（`Win32_NetworkAdapter`）、Wi-Fi 協定（`Wi-Fi 5/6/6E/7`）、SSID、訊號強度與 Rx/Tx 速度，含 DNS 名稱、IPv4 / IPv6 與 `[Bluetooth]` 藍牙介面標記
  - **音效裝置**：`Win32_SoundDevice` + `Win32_PnPEntity`（`AudioEndpoint` / `MEDIA`）雙重查詢
- **工作管理員風格即時效能**：於 CPU（Processes / Threads / Handles / Uptime）、RAM（使用中 / 可用 / 使用率 %）、網路（即時 Rx / Tx 速率）詳細頁呈現即時效能列。
- **多設備分組清單**：所有詳細頁的規格表皆依裝置自動分段顯示標題列（例如 `#1 [SSD / NVMe]`、`#2 [SSD / NVMe]`、`Volume C:`、`[iGPU]`、`[dGPU]`、`#1 DIMM ...`、`[Bluetooth]`）。
- **即時感測器監控**：基於 `LibreHardwareMonitorLib 0.9.6`，顯示溫度、負載、時脈、風扇 RPM、電壓、功耗與 Min / Max，並對 SSD 主溫度感測器做合理性過濾。
- **裝置管理（Device Manager）**：列出 `Win32_PnPEntity` 裝置，預設僅顯示問題裝置，支援關鍵字搜尋、重新掃描，以及透過 `pnputil.exe` 快速 **啟用 / 停用**（需系統管理員權限）。
- **上方功能列整合設定**：
  - 統一跟隨深色 / 淺色主題的自訂 `Menu` / `MenuItem` 下拉選單樣式
  - 檔案：重新整理、匯出報告（`.txt` / `.json`）、縮小至系統匣、結束程式
  - 設定：深色 / 淺色主題、繁體中文 / English、`°C` / `°F`、更新頻率（`1s` / `2s` / `5s` / `Pause`）
  - 所有設定自動儲存至 `%AppData%\SpecPulse\settings.json`
- **工作管理員風格效能圖表與底部抽屜**：總覽頁內建 3×2 網格＋半透明填色折線圖（`CPU`、`RAM`、`GPU 0`、雙顯卡自動顯示 `GPU 1`、`Disk` 含讀寫速率、`Network` Rx 實線 / Tx 虛線雙曲線）；底部常駐狀態列可展開 **`▲ / ▼` 即時圖表抽屜**。
- **獨立設定與關於視窗**：提供遵循深色 / 淺色主題的 **Settings / 偏好設定**（含雙語切換、主題、°C/°F、更新頻率與 **單邊告警上限／下限門檻**）與 **About / 關於** 視窗。
- **深色標題列與自訂捲軸**：透過 `dwmapi.dll`（`DWMWA_USE_IMMERSIVE_DARK_MODE`）讓視窗標題列／外框同步深淺色，並提供極簡圓角 `ScrollBar` 主題樣式。
- **獨立分頁捲軸記憶**：每個分頁各自記錄並還原捲動位置，不再連動。
- **自適應縮放與文字複製**：以 `960×640` 為基準支援雙向等比例縮放（`0.7` ~ `1.25`），兼顧 `800×600` 低解析度與高解析度大螢幕；側邊欄與卡片加上文字防溢位／`ToolTip`；詳細規格表數值欄改為唯讀透明 `TextBox`，支援直接框選與 `Ctrl+C` 複製。
- **關閉行為與單一執行個體**：預設點擊右上角 **`X` 完全結束程式**（不常駐背景）；亦可透過 `▼` 按鈕或「檔案 → 縮小到系統匣」手動常駐。重複開啟程式會自動喚醒原本視窗。

## 環境需求

- **作業系統**：Windows 10 / Windows 11（x64）
- **開發環境**：.NET 10 SDK（或更新版本，如 .NET 11 SDK）
- **權限**：預設以系統管理員權限啟動（`requireAdministrator`），以完整讀取底層感測器及執行裝置管理員的啟用/停用功能。
  > **已知限制**：`LibreHardwareMonitorLib 0.9.6` 依賴的 `WinRing0` 驅動程式若被 Windows「**Microsoft 易受攻擊的驅動程式封鎖清單**」（`VulnerableDriverBlocklistEnable = 1`）或 Defender 攔截，即使以系統管理員身分執行也無法讀取 CPU 與主機板溫度。

## 建置、執行與 Debug

### 使用 .NET CLI

```powershell
# 還原並建置
dotnet build SpecPulse.csproj

# 直接執行
dotnet run --project SpecPulse.csproj

# 打包為單一獨立執行檔（win-x64）
dotnet publish SpecPulse.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false `
  -o publish
```

### 使用 VS Code Debug

專案已內建 `.vscode/launch.json` 與 `.vscode/tasks.json`：

1. 在 VS Code 開啟 `SpecPulse` 資料夾作為工作區。
2. 確認已安裝 **C# Dev Kit**（或 C# 擴充功能）。
3. 按 **`F5`** 即可自動建置並啟動 `coreclr` 除錯。

> 若 C# Dev Kit 出現暫存專案 `SpecPulse_*_wpftmp.csproj` 的警告，按 `Ctrl+Shift+P` 執行 **`Developer: Reload Window`** 即可清除快取。

## 專案結構

```text
SpecPulse/
├── .vscode/
│   ├── launch.json               # VS Code Debug 設定
│   └── tasks.json                # build / publish 工作
├── Localization/
│   └── LocalizationService.cs    # 繁中 / English 即時切換
├── Models/
│   └── HardwareModels.cs         # 資料模型與 °C / °F 格式化
├── Services/
│   ├── DeviceManagerService.cs   # PnP 裝置查詢與 pnputil 啟停
│   ├── HardwareMonitorService.cs # LibreHardwareMonitorLib 封裝
│   ├── NvmeInfoService.cs        # 低階 IOCTL 讀取 NVMe 規格版本
│   ├── SataSmartService.cs       # WMI 讀取 SATA/ATA SMART 屬性表
│   ├── PerformanceMetricsService.cs # CPU/RAM/核心記憶體/網路即時效能指標
│   ├── ReportExportService.cs    # TXT / JSON 報告匯出
│   ├── SettingsService.cs        # settings.json 讀寫
│   ├── StaticInfoService.cs      # WMI / 登錄檔 VRAM / SMART
│   └── ThemeService.cs           # 深色 / 淺色主題資源
├── ViewModels/
│   └── MainViewModel.cs          # 狀態管理、圖表、輪詢與篩選
├── App.xaml / App.xaml.cs        # 全域樣式、ComboBox / ScrollBar 範本、單一執行個體
├── MainWindow.xaml / .cs         # 主視窗、功能列、底部圖表抽屜與系統匣
├── SettingsWindow.xaml / .cs     # 偏好設定與告警門檻視窗
├── AboutWindow.xaml / .cs        # 關於視窗
├── app.manifest                  # DPI 與 UAC 設定
├── SpecPulse.csproj
├── spec.md                       # 系統規格書
└── README.md
```
