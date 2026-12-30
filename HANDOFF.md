# Kitsune 開發交接文件（原名 ColorGrade｜Antigravity / 跨筆電遷移）

> 最後更新：2026-12-30｜目前版本：**`v0.1.8`**

---

## 1. 專案現況總覽

* **技術棧**：`.NET 8 (C# WPF)` 純 Windows 原生桌面執行檔 + `Direct3D 11 (Vortice.Direct3D11 3.6.2)` + 原生 HLSL（Windows 內建 `d3dcompiler_47.dll`，`ps_5_0` / `vs_5_0`）。
* **方案結構（`Kitsune.sln`）**：
  * `src/Kitsune.Core/`：D3D11 渲染引擎、HLSL `@feature` JSON 解析、`cbuffer` 16-byte 打包器、共通函式庫注入、Hot-Reload 倉儲、WIC 影像 I/O、色彩分析引擎（直方圖／波形／RGB Parade／向量示波器／統計）。
  * `src/Kitsune.App/`：Swiss Editorial Dark Monochrome（瑞士極簡黑白編輯風）零圓角高對比 WPF 介面（編譯產物為 `Kitsune.exe`）。
  * `tests/Kitsune.Core.Tests/`：xUnit 單元測試與真實 D3D11 GPU 整合測試（目前 **33 / 33 通過**）。
* **規格與參考圖**：
  * `ToolDesc.md`（Single Source of Truth，所有調整與確認架構紀錄於此）
  * `image-1.png`（最新五區塊排版參考：`工具列`｜`讀取影像區塊`｜`色彩分析區塊`｜`Feature區塊`｜`資訊列`）
  * `Directory.Build.props`（唯一版本號來源，目前 `0.1.8`）

---

## 2. 已定案架構與 AI 協作規範（請新筆電 Antigravity 務必遵守）

1. **版本管理與文件同步**：
   * 每次功能更新或修正皆自動遞增 `Directory.Build.props` 內的 `<Version>`（各 `.csproj` 不重複寫 `<Version>`）。
   * 每個對話變更整理為**一個 Git commit**。
   * 每次變更皆須同步更新 Notion 開發紀錄頁面（[【Proj.】Kitsune](https://app.notion.com/p/446b9e0d4f1180558804fe119f67625e)），包含**變更內容**、**設計思路**與**注意重點**。
2. **HLSL 介面原則（重要）**：
   * **絕不自動改寫使用者的 `Process(float2 uv)` 程式碼**。
   * 卡片切換輸入來源（`上一層` ↔ `原始圖`）時，僅更新 `@feature` JSON 區塊內的 `"inputSource": "previous" | "original"`。
   * 系統介面函式 `Sample(uv)` 會自動依目前 JSON / 卡片狀態分派至 `SamplePrevious(uv)`（`t2`）或 `SampleOriginal(uv)`（`t1`）。
   * 其他內建函式：`SampleInput(uv)`（向後相容別名）、`IsOriginalInput()`、`InputIsOriginal`、`PassIndex`、`ImageSize`、`TexelSize`、`SrgbToLinear(c)`、`LinearToSrgb(c)`、`Luminance(c)`。
3. **可擴充共通函式庫**：
   * `Features/Common/*.hlsl` / `*.hlsli` 會自動依檔名順序注入至每個 Feature（搭配 `#line 1 "Common/<檔名>"` 精準回報行號錯誤），支援存檔連動重編與清除 GPU 快取。
4. **熱重載（Hot-Reload）機制**：
   * `FileSystemWatcher` 監聽 `*.*` 並於 C# 過濾副檔名（以 `File.Exists` 判斷避免原子暫存檔覆寫誤判刪除），另含 **500ms 輪詢備援** 與手動「更新影像」按鈕（快捷鍵 **`F5`**）。
5. **色彩管線現況**：
   * WIC 讀取後目前統一轉為 8-bit `Bgra32`（支援 EXIF 旋轉、CMYK、ICC Profile、`MemoryStream` 避免鎖檔與 JPEG 延遲讀取問題）→ 上傳 GPU 後轉 **Linear `R16G16B16A16_Float`（RGBA16F）** Ping-Pong 計算 → 顯示與存檔前再轉回 8-bit sRGB。
6. **UI 主題與參數互動（v0.1.8 Swiss Editorial Dark Monochrome）**：
   * 全面採用瑞士極簡黑白編輯風：零圓角（`0px`）、禁止漸層／毛玻璃／霓虹發光，主背景 `#0A0A0A`、次級卡片 `#121216`、選中列 `#202028`、浮層與彈窗 `1px solid #52525B` 配 `6px 6px 0px #000000` 硬邊偏移黑影、主按鈕 `#FAFAFA` 反白底配 `#0A0A0A` 粗體字、次按鈕 Hover 直接反白、狀態標籤全大寫 `10px` + `0.08em` 字距 + 左側 `5×5` 實心白方點、主標題下方 `44×2` 白線 + `5×5` 空心方塊、活躍項目左側 `3px` 白指示條、所有數值啟用 `tabular-nums`。
   * 所有 Feature 參數（`float` / `int` / `color` Hex & RGB / `vec2` / `vec3`）皆支援直接輸入數值（`Enter` 套用、`Esc` 還原、離焦夾限）。

---

## 3. 目前收錄的 Shader 清單

* **共通函式庫**：
  * `Features/Common/ColorMath.hlsl`（`RgbToHsv`、`HsvToRgb`、`ApplySaturation`、`ApplyContrast`、`ACESFilm`）
* **模板與自定義 Feature**：
  * `Features/Custom/_Template.hlsl`（支援 `{{ID}}` / `{{NAME}}` 佔位符，`_` 開頭不列入 Feature 清單）
  * `Features/Custom/Exposure.hlsl`
  * `Features/Custom/Contrast.hlsl`
  * `Features/Custom/Saturation.hlsl`

*(註：原初始範例 `Features/BuiltIn/Exposure.hlsl` 與 `Features/Custom/Vignette.hlsl` 已依本地調整移除，統一由 `Features/Custom/` 管理。)*

---

## 4. 新筆電環境建置與啟動步驟

### 必要工具
* Windows 10 / 11（64-bit）
* **.NET 8 SDK**（含 Windows Desktop Runtime）
* Git

### 指令
```powershell
git clone https://github.com/JingWen-GameMkrPro/Kitsune.git
cd Kitsune

# 還原 NuGet 套件
dotnet restore Kitsune.sln

# 建置（Release）
dotnet build Kitsune.sln --no-restore -c Release

# 在 Antigravity Windows 沙盒環境建置建議加上：
dotnet build Kitsune.sln --no-restore -c Debug -m:1 /p:UseSharedCompilation=false

# 執行單元與 D3D11 GPU 測試
dotnet test tests/Kitsune.Core.Tests/Kitsune.Core.Tests.csproj --no-build -c Debug --verbosity normal

# 啟動工具（擇一）
dotnet run --project src/Kitsune.App/Kitsune.App.csproj
# 或直接執行：src\Kitsune.App\bin\Release\net8.0-windows\Kitsune.exe
```

---

## 5. 未納入 Git 的本地設定提醒

* 個人主題色調、按鈕配色與外部編輯器清單儲存於：
  `%LocalAppData%\Kitsune\settings.json`
* 此檔案不在 Git Repo 內；若想保留原本設定，可手動複製到新筆電相同路徑，或在工具列「配色」與外部編輯器視窗重新挑選。

---

## 6. 新筆電 Antigravity 快速接手提示詞

在新筆電開啟此 Repo 後，可直接貼上以下內容給 Antigravity：

> 請先閱讀 `ToolDesc.md` 與 `HANDOFF.md` 掌握目前 Kitsune v0.1.8 的架構與規範（注意：單一版本來源在 `Directory.Build.props`、不修改使用者 `Process(uv)` 程式碼、UI 嚴守 Swiss Editorial Dark Monochrome 零圓角無漸層規範、每次對話一個 commit、每次變更同步更新 Notion 頁面），確認完畢後等我指示下一步調整。

### 後續可選擴充方向
* **高位元輸入支援**：升級 `ImageFileService` 與 `D3D11PipelineEngine.SetSourceImage` 以保留 16-bit PNG / TIFF 或 EXR 浮點輸入精度（避免大拉曝光時產生色階斷層）。
* **色彩分析擴充**：加入色彩取樣點釘選、RGB 曲線／區域曝光提示或 GPU Compute Shader 加速統計。
* **更多內建／自定義 Feature**：Tone Mapping、Color Wheels（Lift/Gamma/Gain）、HSL 局部調整、3D LUT 等。
