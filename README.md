# SpecPulse

**SpecPulse** 是一款使用 **.NET 10 + WPF** 開發的現代化 Windows 10 / 11 硬體規格與即時感測器監控工具，介面風格參考 Speccy，並支援繁體中文 / English 雙語、深色 / 淺色主題、溫度單位切換與系統匣常駐監控。

## 功能特色

- **硬體總覽（Summary）**：3×3 儀表板卡片一覽作業系統、CPU、RAM、主機板、顯示卡、多顆儲存裝置、網路（即時 Rx/Tx 速率）、音效裝置與系統狀態（Processes / Threads / Handles / Uptime），並顯示 **CPU / RAM / GPU 使用率**與即時溫度趨勢折線圖（最近 60 筆取樣）。
- **完整硬體規格**：
  - **OS**：從登錄檔讀取 `DisplayVersion`（如 `26H2`）與完整 `UBR` 組建編號
  - **CPU / RAM / 主機板 / BIOS**：顯示虛擬化（`Virtualization`）、L1/L2/L3 快取、RAM 通道數（`Single / Dual / Quad Channel`）、插槽數量（如 `2 / 4 DIMMs`）與 `#1 DIMM ...` 插槽編號
  - **顯示卡**：顯示製造商、GPU 晶片、驅動程式日期、自動標註 **`[dGPU]` / `[iGPU]`**，並透過登錄檔 64 位元 `HardwareInformation.qwMemorySize` 讀取真實 VRAM（繞過 WMI 4GB 上限）
  - **多顆儲存裝置與 CrystalDiskInfo 風格 NVMe SMART**：透過 `MSFT_PhysicalDisk` 區分 **`[SSD / NVMe]`、`[SSD / SATA]`、`[HDD (RPM) / SATA]`** 與協定速度；以 `IOCTL_STORAGE_QUERY_PROPERTY` 讀取真實 **NVMe 規格版本、韌體版本、健康狀態 %、SMART 溫度、可用備用空間、總讀寫量 (GB)、通電次數/時數、異常關機次數、媒體錯誤與錯誤記錄數**（需管理員）；並標示系統磁碟 / 分頁檔案
  - **網路 / Wi-Fi / 藍牙**：解析 `netsh wlan show interfaces` 顯示 Wi-Fi 協定（`Wi-Fi 5/6/6E/7`）、SSID、訊號強度與 Rx/Tx 速度，含 DNS 名稱、IPv4 / IPv6 與 `[Bluetooth]` 藍牙介面標記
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
- **關閉行為與單一執行個體**：預設點擊右上角 **`X` 完全結束程式**（不常駐背景）；亦可透過 `▼` 按鈕或「檔案 → 縮小到系統匣」手動常駐。重複開啟程式會自動喚醒原本視窗。

## 環境需求

- **作業系統**：Windows 10 / Windows 11（x64）
- **開發環境**：.NET 10 SDK（或更新版本，如 .NET 11 SDK）
- **權限**：預設以標準權限啟動；若需完整讀取 CPU / 主機板底層感測器或啟用/停用裝置，請使用視窗右上角「**以系統管理員重啟**」。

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
│   ├── PerformanceMetricsService.cs # CPU/RAM/網路即時效能指標
│   ├── ReportExportService.cs    # TXT / JSON 報告匯出
│   ├── SettingsService.cs        # settings.json 讀寫
│   ├── StaticInfoService.cs      # WMI / 登錄檔 VRAM / SMART
│   └── ThemeService.cs           # 深色 / 淺色主題資源
├── ViewModels/
│   └── MainViewModel.cs          # 狀態管理、圖表、輪詢與篩選
├── App.xaml / App.xaml.cs        # 全域樣式、ComboBox 範本、單一執行個體
├── MainWindow.xaml / .cs         # 主視窗、功能列與系統匣
├── app.manifest                  # DPI 與 UAC 設定
├── SpecPulse.csproj
├── spec.md                       # 系統規格書
└── README.md
```
