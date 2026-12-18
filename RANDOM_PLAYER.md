# 随机视频播放器（基于 Screenbox 二次开发）

> 本项目基于开源项目 [Screenbox](https://github.com/huynhsontung/Screenbox)（GPL-3.0）二次开发，
> 在保留其完整播放能力（LibVLC 内核 / Fluent Design UI）的基础上，加入「本地视频目录随机播放」能力。
> 原项目版权归 Tung Huynh 及贡献者所有；第三方组件声明见 `NOTICE.md`，许可证见 `LICENSE`。

## 一、与原需求清单的差异（已确认的决策）

| 项目 | 原需求清单 | 本实现 | 原因 |
| --- | --- | --- | --- |
| 基础项目 | mpv.net (GPL-2.0) | Screenbox (GPL-3.0) | mpv.net UI 偏传统、主力开发已停滞；Screenbox 为 WinUI 3 现代 UI，2026-12 仍活跃 |
| 播放内核 | libmpv | LibVLC | 跟随 Screenbox；mpv 专属能力用 VLC 等价实现 |
| 分发形态 | 绿色 exe | MSIXbundle 侧载 | UWP 架构，用 GitHub Actions 云端产包，无需本地 VS2026 |
| 优先独显 | 强制指定独显 | 尽力而为 | VLC 无对应 API，无法保证生效（见遗留事项） |
| 许可证 | GPL-2.0 | GPL-3.0 | 跟随 Screenbox |

## 二、已实现功能

### 随机播放
- 指定目录扫描：按常见视频扩展名识别，可选递归子目录，忽略隐藏/系统文件
- 加载时自动洗牌（复用 Screenbox 的 `IQueueService.Shuffle`）
- 5 种循环方式：顺序播放 / 列表循环 / 单曲循环 / 随机播放 / 随机循环
  - 映射为 Screenbox 引擎的 `(RepeatMode, ShuffleMode)` 组合，无需改动播放内核
  - 「随机循环」在每轮播完时重新洗牌（在 `PlayQueueCoordinator.OnEndReached` 中实现）
- 启动：命令行目录/多文件（manifest 已声明 `windows.commandLine`）、首次无参数弹文件夹选择框、记住上次目录、可开启「启动时自动播放上次目录」
- `Ctrl+O` 或右键菜单「随机播放 > 选择视频文件夹…」随时重选

### 播放器基础（复用 Screenbox 原生）
- 播放/暂停、进度拖动、音量/静音、倍速、全屏、字幕/音轨切换、截图、播放列表（F8 切换）
- 单实例运行（manifest `SupportsMultipleInstances=false`）
- 标题栏、窗口几何记忆

### 鼠标与浮层
- 单击左键暂停/继续：复用 Screenbox 的 `PlayerSettingsContext.GestureTap`，设置页开关会同步
- 双击全屏：Screenbox 原生支持，且其内部单击抑制机制保证双击不误触发暂停
- 鼠标静止隐藏控制栏/光标：复用 Screenbox 机制，延迟秒数（1–30）通过 `OverrideControlsHideDelayMessage` 应用
- 空闲时控制栏常驻

### 设置页
- 入口 `Ctrl+,` 或右键菜单「随机播放 > 设置…」
- 四组设置：随机播放 / 播放 / 鼠标与浮层 / 窗口与解码
- 确定/应用即写入 `randomplayer.json`（位于应用 `LocalFolder`），取消不保存
- 保存：目录、递归开关、循环方式、自动播放、音量、倍速、静音、单击/双击、隐藏延迟、置顶、窗口几何、硬解开关、独显开关

### 健壮性
- 空目录 / 不存在目录 / 仅非视频文件：提示「没有找到视频文件」，不崩溃
- 选择框取消：停留空闲界面
- 多文件命令行：全部加载并洗牌
- 网络 URL：回退原版播放器逻辑（不拦截）
- 播放列表反复开关无需重启

## 三、关键源码文件

**新增（core 层，独立于现有架构）**
- `Screenbox.Core/RandomPlayer/RandomPlayMode.cs` — 5 种循环枚举
- `Screenbox.Core/RandomPlayer/RandomPlayerSettings.cs` — 设置模型 + JSON source-gen 上下文
- `Screenbox.Core/RandomPlayer/RandomPlayerSettingsService.cs` — `randomplayer.json` 读写
- `Screenbox.Core/RandomPlayer/VideoDirectoryScanner.cs` — 目录扫描（UWP QueryOptions）
- `Screenbox.Core/RandomPlayer/RandomPlaybackService.cs` — 扫描→洗牌→循环→播放编排
- `Screenbox.Core/RandomPlayer/RandomPlayerStartupService.cs` — 启动引导（命令行/历史/首次弹框）
- `Screenbox.Core/RandomPlayer/RandomPlayerUiCoordinator.cs` — UI 命令协调器
- `Screenbox.Core/ViewModels/RandomPlayerSettingsViewModel.cs` — 设置页 VM

**修改（最小侵入接入）**
- `Screenbox.Core/Common/ServiceHelpers.cs` — DI 注册
- `Screenbox.Core/Coordinators/PlayQueueCoordinator.cs` — 随机循环重洗牌 + 引擎模式消息
- `Screenbox/App.xaml.cs` — 设置页导航注册
- `Screenbox/Package.appxmanifest` — 单实例 + 命令行激活
- `Screenbox/Pages/MainPage.xaml.cs` / `MainPage.RandomPlayer.cs` — 启动引导、快捷键、UI host
- `Screenbox/Pages/RandomPlayerSettingsPage.xaml(.cs)` — 设置页 UI
- `Screenbox/Controls/PlayerControls.xaml(.cs)` — 右键菜单

## 四、构建与打包（关键：全程在 GitHub 云端，无需本地 VS2026）

1. 在 GitHub 上 **Fork** 本仓库（或把本目录内容推送到你自己的新仓库）。
2. 进入仓库 `Actions` → 找到 **Build unsigned app package** → 点击 **Run workflow**。
3. 等待构建完成，在本次运行的 Artifacts 中下载 `*.msixbundle`。
4. 在目标 Windows 10/11 电脑上：
   - 打开「设置 → 开发者选项 → 开发人员模式」；
   - 双击 `.msixbundle` 安装（未签名侧载包）。
5. 首次启动会弹出「选择视频文件夹」，选中后自动洗牌播放。

> 提示：CI 脚本会把应用显示名改为「随机视频播放器」（见 `scripts/Update-AppxManifest.ps1`）。
> 若想正式分发，需申请微软商店开发者账号并对包签名；未签名包每台机器首次安装需开启开发人员模式。

## 五、遗留事项 / 已知限制（如实说明）

1. **优先独立显卡**：LibVLC 没有 mpv 的 `--gpu-context` / 适配器指定能力，本实现仅在设置中保存开关，渲染仍由系统默认 GPU 决定；如确需强制独显，需在 Windows 图形设置中为本应用手动指定「高性能」。这是分支 3 已确认的「尽力而为」范围。
2. **无法本地编译验证**：当前环境无 UWP 工作负载与 .NET 11 SDK，代码已做静态一致性检查，但最终编译以 GitHub Actions 为准；若 CI 报错，请把错误贴回，我按错误修正。
3. **标题栏文案**：未逐帧改成「文件名 - 随机视频播放器」格式（应用显示名已改为「随机视频播放器」）。如需精确格式可后续补一个播放项切换时的标题更新。
4. **命令行激活**：依赖 manifest 的 `windows.commandLine` 扩展；若你的系统通过「打开方式/文件关联」启动，走 Screenbox 原有的文件激活逻辑，同样支持多文件随机播放。
5. **构建 SDK 版本**：CI 使用 `windows-latest` + .NET 11 SDK，与原项目 `CONTRIBUTING.md` 一致；如官方后续升级 SDK，工作流会自动跟随。

## 六、许可证

本项目为 Screenbox 的衍生作品，整体遵循 **GNU GPL v3.0**。分发源码与安装包时请保留：
- `LICENSE`（GPL-3.0 全文）
- `NOTICE.md`（第三方组件声明）
- 本文件（署名与差异说明）
