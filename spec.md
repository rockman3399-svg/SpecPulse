# SpecPulse 系統規格書 (`spec.md`)

## 1. 專案目標與範圍

打造一款輕量、免安裝（支援 Single-File Self-Contained 發佈）的 Windows 10 / 11 硬體規格與即時監控工具，涵蓋以下核心能力：

- 靜態硬體規格盤點（OS / CPU / RAM / 主機板 / 顯示卡 / 多顆儲存裝置 / 網路 / 音效）
- 即時硬體感測器監控（溫度、使用率、時脈、風扇 RPM、電壓、功耗）
- 快速檢視與啟停問題裝置（類似精簡版裝置管理員）
- 繁體中文 / English 雙語、深色 / 淺色主題、`°C` / `°F` 溫度單位切換與設定持久化
- 系統匣常駐監控與單一執行個體控制

> **相容性說明**：因採用 `.NET 10`（`net10.0-windows`），官方支援目標為 Windows 10 / Windows 11。

---

## 2. 技術架構

| 層級 | 技術 / 套件 | 說明 |
| :--- | :--- | :--- |
| 執行平台 | `.NET 10` (`net10.0-windows`) | 支援 Single-File Self-Contained 發佈 |
| UI 框架 | WPF（`UseWPF=true`）+ WinForms（`UseWindowsForms=true`） | WPF 負責主畫面；WinForms 提供 `NotifyIcon` 系統匣 |
| 感測器核心 | `LibreHardwareMonitorLib 0.9.6` | 讀取 CPU / GPU / RAM / 主機板 / 儲存 / 網路即時感測器 |
| 系統查詢 | `System.Management 10.0.2`（WMI）+ Registry | 讀取硬體規格、SMART 與 PnP 裝置 |
| 裝置控制 | `pnputil.exe` | 執行 `/enable-device` 與 `/disable-device` |
| 設定儲存 | `System.Text.Json` | 儲存於 `%AppData%\SpecPulse\settings.json` |

---

## 3. 核心功能規格

### 3.1 硬體總覽（Summary）
- 卡片顯示（3×3 網格）：OS、CPU、RAM、主機板、顯示卡、儲存裝置、網路（Wi-Fi 協定 / 即時 Rx/Tx）、音效裝置、系統狀態（Processes / Threads / Handles / Uptime）。
- **使用率**：CPU Total、RAM Memory、GPU Core 負載百分比顯示於卡片副標題。
- **多顆儲存裝置**：偵測超過 1 顆實體硬碟時，顯示總顆數與加總容量（GB / TB），並列出前兩顆型號與剩餘顆數。
- **溫度趨勢圖**：以 `Canvas` + `Polyline` 繪製最近 60 筆取樣的 CPU / GPU / Storage 溫度曲線，Y 軸刻度隨 `°C` / `°F` 動態切換（`20–100°C` / `68–212°F`）。

### 3.2 靜態規格與感測器擷取
- **OS 版本**：讀取登錄檔 `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` 的 `DisplayVersion`（如 `26H2`）與 `UBR` 完整組建編號。
- **CPU 資訊**：含虛擬化狀態（`VirtualizationFirmwareEnabled`）與 L1 / L2 / L3 快取（L1 由 `Win32_CacheMemory WHERE Level = 3` 加總）。
- **RAM 資訊**：依 `BankLabel` 計算通道數（`Single / Dual / Quad Channel`），由 `Win32_PhysicalMemoryArray.MemoryDevices` 顯示總插槽數（如 `2 / 4 DIMMs`）與 `#1 DIMM ...` 插槽編號。
- **GPU 資訊**：查詢 `AdapterCompatibility`（製造商）、`VideoProcessor`（晶片型號）、`DriverDate`（驅動程式日期），自動標註 **`[dGPU]` / `[iGPU]`**，並讀取登錄檔 `HardwareInformation.qwMemorySize`（64 位元）繞過 WMI `AdapterRAM` 4GB 上限。
- **多設備分組呈現**：詳細頁規格清單透過 WPF `CollectionViewSource` + `GroupStyle` 依裝置自動分段（如 `#1 [SSD / NVMe] ...`、`#2 [SSD / NVMe] ...`、`Volume C:`、`[iGPU]`、`[dGPU]`、`#1 DIMM ...`、`[Bluetooth]`）。
- **多顆硬碟、NVMe 版本與協定**：查詢 `MSFT_PhysicalDisk` 區分 **`[SSD / NVMe]`、`[SSD / SATA]`、`[HDD (RPM) / SATA]`** 與協定速度；透過 `NvmeInfoService` 呼叫 `IOCTL_STORAGE_QUERY_PROPERTY` 解析 `NVME_IDENTIFY_CONTROLLER_DATA.VER`（需管理員）；標示系統磁碟 / 分頁檔案（`Win32_PageFileUsage`）；並以 `#1 ...`、`#2 ...` 分組避免同型號資料混疊。
- **NVMe / Storage SMART（CrystalDiskInfo 風格）**：
  - 透過 `NvmeInfoService` 讀取 NVMe **Identify Controller**（`VER` 規格版本、`FR` 韌體版本）與 **Health Info Log Page (`0x02`)**：嚴重警告、溫度、可用備用空間/臨界值、健康度（`100 - PercentageUsed`）、累計讀寫量（GB）、通電次數、通電時數、異常關機次數、媒體錯誤、錯誤記錄項目數（需管理員）。
  - 同時保留 `root\Microsoft\Windows\Storage` 的 `MSFT_StorageReliabilityCounter` 作為 SATA / 通用硬碟備援。
- **SSD 溫度修正**：過濾 `<= 5°C` 或 `>= 115°C` 的異常值，並排除 `Warning` / `Critical` / `Threshold` 門檻感測器，優先採用 `Temperature` / `Composite` 主溫度感測器。
- **網路 / Wi-Fi / 藍牙**：解析 `netsh wlan show interfaces`（相容中/英文系統）取得 Wi-Fi 協定（`Wi-Fi 5/6/6E/7`）、SSID、訊號強度與 Rx/Tx 速度；藍牙介面標註 `[Bluetooth]`。
- **音效裝置**：先查詢 `Win32_SoundDevice`，若無資料則備援查詢 `Win32_PnPEntity` 的 `AudioEndpoint` / `MEDIA` 類別。
- **即時效能指標（`PerformanceMetricsService`）**：
  - **CPU**：處理程序數 / 執行緒數 / 控制代碼數、即時開機時間
  - **RAM**：透過 `GlobalMemoryStatusEx` 取得使用中 / 可用容量與即時使用率 %
  - **網路**：計算即時 Rx / Tx 吞吐量（Kbps / Mbps）

### 3.3 裝置管理（Device Manager）
- 透過 `Win32_PnPEntity` 讀取裝置名稱、類別（`PNPClass`）、狀態（`Status`）、錯誤碼（`ConfigManagerErrorCode`）與 `DeviceID`。
- 預設勾選「**僅顯示問題裝置**」（`ErrorCode != 0`），並支援關鍵字篩選與重新掃描。
- 提供 **啟用 / 停用** 按鈕（呼叫 `pnputil.exe`），非系統管理員執行時顯示提示訊息。

### 3.4 上方功能列與設定持久化
- **檔案（File）**：重新整理、匯出報告（`.txt` / `.json`）、縮小到系統匣、結束程式。
- **設定（Settings）**：深色 / 淺色主題、繁體中文 / English、`°C` / `°F`、更新頻率（`1s` / `2s` / `5s` / `Pause`）。
- **設定檔格式（`%AppData%\SpecPulse\settings.json`）**：

```json
{
  "IsDarkTheme": true,
  "Language": "zh-TW",
  "TemperatureUnit": "C",
  "RefreshSeconds": 2,
  "MinimizeToTray": false
}
```

### 3.5 主題與控制項樣式
- 全站採用 `DynamicResource` 筆刷，由 `ThemeService.ApplyTheme(bool isDark)` 即時切換。
- 在 `App.xaml` 自訂 `ComboBox`、`ComboBoxItem`、`Menu`、`MenuItem` 與 `Separator` 的 `ControlTemplate`，確保深色與淺色模式下文字與下拉清單外觀一致。

### 3.6 系統匣與單一執行個體
- **關閉行為**：預設 `MinimizeToTray = false`，點擊右上角 `X` 直接完全關閉並釋放資源；點擊 `▼` 或「檔案 → 縮小到系統匣」仍可手動縮小至系統匣持續監控。
- **系統匣**：滑鼠懸停顯示即時 `CPU / GPU / SSD` 溫度（裁切至 Windows 63 字元上限）；雙擊還原視窗；右鍵選單提供顯示主視窗、切換主題、結束程式。
- **單一執行個體**：以具名 `Mutex`（`Local\SpecPulse_SingleInstance_Mutex`）防止重複開啟，並透過 `EventWaitHandle`（`Local\SpecPulse_Activate_Event`）通知既有執行個體還原視窗。

---

## 4. 安全性與權限
- `app.manifest` 採用 `asInvoker`，確保標準使用者可直接啟動檢視大部分規格與 GPU / 系統資訊。
- 若需完整存取 CPU / 主機板 Super I/O 感測器或使用 `pnputil.exe` 啟停裝置，可透過右上角「以系統管理員重啟」按鈕進行 UAC 提權。

---

## 5. 未來可擴充方向
- **HWiNFO64 Shared Memory（`Global\HWiNFO_SENS_SM2`）整合**：當 HWiNFO64 開啟共享記憶體時優先讀取，補齊 CPU / RAM / VRM 溫度並避開 Win11 HVCI 攔截 `WinRing0`
- **記憶體 JEDEC ID 對照表**與進階 SMBus SPD 讀取
- 自訂應用程式圖示（`.ico`）與系統匣動態溫度數字圖示
- 溫度過高通知（Toast / Balloon Tip）與開機自動啟動選項
