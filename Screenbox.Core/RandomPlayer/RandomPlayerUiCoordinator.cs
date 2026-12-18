using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 随机播放器的 UI 命令协调器：订阅命令消息，调用 UI 宿主或服务执行。
/// 在 App 启动时注册一次，作为消息与 UI 之间的单一桥梁。
/// </summary>
public sealed class RandomPlayerUiCoordinator : ObservableRecipient,
    IRecipient<OpenRandomPlayerSettingsMessage>,
    IRecipient<PickRandomFolderMessage>,
    IRecipient<TogglePlaylistMessage>,
    IRecipient<ChangePlayModeMessage>,
    IRecipient<RandomPlayerNoticeMessage>,
    IRecipient<ApplyWindowPreferencesMessage>
{
    private readonly IRandomPlayerUiHost _host;
    private readonly IRandomPlayerStartupService _startup;
    private readonly RandomPlaybackService _playback;
    private readonly IRandomPlayerSettingsService _settings;
    private readonly ILogger<RandomPlayerUiCoordinator> _logger;

    public RandomPlayerUiCoordinator(
        IRandomPlayerUiHost host,
        IRandomPlayerStartupService startup,
        RandomPlaybackService playback,
        IRandomPlayerSettingsService settings,
        ILogger<RandomPlayerUiCoordinator> logger,
        IMessenger? messenger = null)
        : base(messenger ?? WeakReferenceMessenger.Default)
    {
        _host = host;
        _startup = startup;
        _playback = playback;
        _settings = settings;
        _logger = logger;

        Messenger.Register<OpenRandomPlayerSettingsMessage>(this);
        Messenger.Register<PickRandomFolderMessage>(this);
        Messenger.Register<TogglePlaylistMessage>(this);
        Messenger.Register<ChangePlayModeMessage>(this);
        Messenger.Register<RandomPlayerNoticeMessage>(this);
        Messenger.Register<ApplyWindowPreferencesMessage>(this);
    }

    public void Receive(ApplyWindowPreferencesMessage message) => _host.SetAlwaysOnTop(message.AlwaysOnTop);

    public void Receive(OpenRandomPlayerSettingsMessage message) => _host.ShowSettings();

    public void Receive(TogglePlaylistMessage message) => _host.TogglePlaylist();

    public void Receive(RandomPlayerNoticeMessage message) => _host.ShowNotice(message.Message, message.IsError);

    public async void Receive(PickRandomFolderMessage message)
    {
        try
        {
            RandomStartupResult result = await _startup.PickAndPlayFolderAsync();
            switch (result.Outcome)
            {
                case RandomStartupOutcome.NoVideoFound:
                    _host.ShowNotice(result.Message ?? "没有找到视频文件", isError: true);
                    break;
                case RandomStartupOutcome.Cancelled:
                    // 取消选择：停留空闲界面，控制栏保持常驻，不做其他动作。
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to pick random folder.");
            _host.ShowNotice("选择文件夹失败", isError: true);
        }
    }

    public async void Receive(ChangePlayModeMessage message)
    {
        try
        {
            var settings = _settings.Current.Clone();
            settings.PlayMode = message.Mode;
            await _settings.UpdateAsync(settings);
            await _playback.ApplyPlayModeAsync(message.Mode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to change play mode.");
        }
    }
}
