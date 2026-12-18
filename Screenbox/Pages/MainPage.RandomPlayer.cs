using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Screenbox.Core.RandomPlayer;
using Windows.ApplicationModel.Core;
using Windows.System;
using Windows.UI.Core;
using Windows.UI.Xaml;

namespace Screenbox.Pages;

/// <summary>
/// 随机视频播放器的 UI 接入层：实现 <see cref="IRandomPlayerUiHost"/>，
/// 并承载 Ctrl+O / Ctrl+, / F8 快捷键与启动引导。
/// </summary>
public sealed partial class MainPage
{
    private RandomPlayerUiCoordinator? _randomCoordinator;
    private bool _randomBootstrapped;

    private void RandomPlayer_Initialize()
    {
        var services = Ioc.Default;

        // 注册 UI 命令协调器（它依赖本页作为 UI 宿主，故在此手动构造）。
        _randomCoordinator = new RandomPlayerUiCoordinator(
            this,
            services.GetRequiredService<IRandomPlayerStartupService>(),
            services.GetRequiredService<RandomPlaybackService>(),
            services.GetRequiredService<IRandomPlayerSettingsService>(),
            services.GetRequiredService<ILogger<RandomPlayerUiCoordinator>>());
        _randomCoordinator.IsActive = true;

        // 快捷键与启动引导。
        Window.Current.Dispatcher.AcceleratorKeyActivated += RandomPlayer_AcceleratorKeyActivated;
        _ = RandomPlayer_BootstrapAsync();
    }

    private async Task RandomPlayer_BootstrapAsync()
    {
        if (_randomBootstrapped) return;
        _randomBootstrapped = true;

        try
        {
            var services = Ioc.Default;
            var startup = services.GetRequiredService<IRandomPlayerStartupService>();

            // 取命令行参数（UWP 通过 AppInstance 传递）。
            IReadOnlyList<string> args = RandomPlayer_GetCommandLineArguments();
            RandomStartupResult result = await startup.BootstrapAsync(args);

            switch (result.Outcome)
            {
                case RandomStartupOutcome.NeedPickFolder:
                    await PickRandomFolderAsync();
                    break;
                case RandomStartupOutcome.NoVideoFound:
                    ShowNotice(result.Message ?? "没有找到视频文件", isError: true);
                    break;
                case RandomStartupOutcome.DelegatedToOriginal:
                    // 网络 URL 由 App.OnFileActivated 的原版逻辑处理，此处不干预。
                    break;
            }

            // 应用窗口相关设置。
            await ApplyWindowSettingsAsync();
        }
        catch (Exception ex)
        {
            Ioc.Default.GetRequiredService<ILogger<MainPage>>()
                .LogWarning(ex, "Random player bootstrap failed; continuing with normal startup.");
        }
    }

    private static IReadOnlyList<string> RandomPlayer_GetCommandLineArguments()
    {
        try
        {
            var appInstance = Windows.ApplicationModel.AppInstance.GetCurrent();
            var eventArgs = appInstance.GetActivatedEventArgs();
            if (eventArgs is Windows.ApplicationModel.Activation.ICommandLineActivatedEventArgs cmd)
            {
                return new List<string> { cmd.Arguments };
            }
        }
        catch
        {
            // 未声明命令行激活扩展时抛异常，属正常情况。
        }

        return Array.Empty<string>();
    }

    private void RandomPlayer_AcceleratorKeyActivated(CoreDispatcher sender, AcceleratorKeyEventArgs args)
    {
        if (args.EventType != CoreAcceleratorKeyEventType.SystemKeyDown || args.Handled) return;

        // 用 CoreWindow 的标准 API 判断 Ctrl 是否按下，避免依赖 CorePhysicalKeyStatus 的字段。
        bool control = false;
        try
        {
            control = Window.Current.CoreWindow.GetKeyState(VirtualKey.Control)
                .HasFlag(CoreVirtualKeyStates.Down);
        }
        catch
        {
            // 某些视图下 CoreWindow 不可用，忽略快捷键。
        }

        if (!control) return;

        // Ctrl+O：重新选择视频文件夹并随机播放。
        if (args.VirtualKey == VirtualKey.O)
        {
            args.Handled = true;
            _ = PickRandomFolderAsync();
        }
        // Ctrl+, ：打开随机播放设置页（VK_OemComma = 188）。
        else if ((int)args.VirtualKey == 188)
        {
            args.Handled = true;
            WeakReferenceMessenger.Default.Send(new OpenRandomPlayerSettingsMessage());
        }
    }

    // ---- IRandomPlayerUiHost 实现 ----

    public void ShowSettings()
    {
        NavView_Navigate("randomplayer-settings");
    }

    public void TogglePlaylist()
    {
        NavView_Navigate("queue");
    }

    public async Task<string?> PickFolderPathAsync()
    {
        try
        {
            var filesService = Ioc.Default.GetRequiredService<Screenbox.Core.Services.IFilesService>();
            var folder = await filesService.PickFolderAsync();
            return folder?.Path;
        }
        catch
        {
            return null;
        }
    }

    public void ShowNotice(string message, bool isError = false)
    {
        try
        {
            var level = isError
                ? Screenbox.Core.Enums.NotificationLevel.Error
                : Screenbox.Core.Enums.NotificationLevel.Info;
            WeakReferenceMessenger.Default.Send(
                new Screenbox.Core.Messages.NotificationMessage(level, message: message));
        }
        catch
        {
            // 通知失败不能影响播放。
        }
    }

    public void SetAlwaysOnTop(bool enabled)
    {
        try
        {
            var view = Windows.UI.ViewManagement.ApplicationView.GetForCurrentView();
            // UWP 无原生置顶 API，借助 CompactOverlay 近似实现；不支持时静默跳过。
            if (enabled)
            {
                _ = view.TryEnterViewModeAsync(Windows.UI.ViewManagement.ApplicationViewMode.CompactOverlay);
            }
            else
            {
                _ = view.TryEnterViewModeAsync(Windows.UI.ViewManagement.ApplicationViewMode.Default);
            }
        }
        catch
        {
            // 某些设备不支持 CompactOverlay，忽略。
        }
    }

    private async Task PickRandomFolderAsync()
    {
        var startup = Ioc.Default.GetRequiredService<IRandomPlayerStartupService>();
        var result = await startup.PickAndPlayFolderAsync();
        if (result.Outcome == RandomStartupOutcome.NoVideoFound)
        {
            ShowNotice(result.Message ?? "没有找到视频文件", isError: true);
        }
    }

    private async Task ApplyWindowSettingsAsync()
    {
        var settings = Ioc.Default.GetRequiredService<IRandomPlayerSettingsService>().Current;

        if (settings.AlwaysOnTop)
        {
            SetAlwaysOnTop(true);
        }

        // 控制栏隐藏延迟：需求要求 1-30 秒可配。
        WeakReferenceMessenger.Default.Send(
            new Screenbox.Core.Messages.OverrideControlsHideDelayMessage(settings.HideDelaySeconds));

        // 播放音量与倍速在播放器就绪后由 PlayerContext 读取设置应用，此处仅记录。
        await Task.CompletedTask;
    }

    /// <summary>F8 切换播放列表，由 OnKeyDown 转发。</summary>
    internal void RandomPlayer_HandleF8()
    {
        WeakReferenceMessenger.Default.Send(new TogglePlaylistMessage());
    }
}
