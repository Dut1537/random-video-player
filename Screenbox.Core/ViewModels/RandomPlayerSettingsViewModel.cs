using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Screenbox.Core.Contexts;
using Screenbox.Core.Enums;
using Screenbox.Core.RandomPlayer;

namespace Screenbox.Core.ViewModels;

/// <summary>循环方式下拉项。</summary>
public sealed record PlayModeOption(RandomPlayMode Mode, string DisplayName);

/// <summary>
/// 随机播放设置页 ViewModel：编辑一个临时副本，确定/应用时写回，取消则丢弃。
/// </summary>
public sealed partial class RandomPlayerSettingsViewModel : ObservableRecipient
{
    private readonly IRandomPlayerSettingsService _settings;
    private readonly PlayerSettingsContext _playerSettings;
    private readonly IMessenger _messenger;

    [ObservableProperty] private string videoDirectory = string.Empty;
    [ObservableProperty] private bool includeSubfolders;
    [ObservableProperty] private RandomPlayMode playMode;
    [ObservableProperty] private bool autoPlayLastDirectory;
    [ObservableProperty] private int volume;
    [ObservableProperty] private double playbackRate;
    [ObservableProperty] private bool isMuted;
    [ObservableProperty] private bool singleClickToPause;
    [ObservableProperty] private bool doubleClickToFullscreen;
    [ObservableProperty] private bool autoHideControls;
    [ObservableProperty] private int hideDelaySeconds;
    [ObservableProperty] private bool alwaysOnTop;
    [ObservableProperty] private bool rememberWindowBounds;
    [ObservableProperty] private bool hardwareDecoding;
    [ObservableProperty] private bool preferDiscreteGpu;

    private PlayModeOption? selectedPlayMode;

    /// <summary>下拉框选中项；在枚举与选项对象间转换，供 XAML 直接绑定。</summary>
    public PlayModeOption? SelectedPlayMode
    {
        get => selectedPlayMode;
        set
        {
            if (SetProperty(ref selectedPlayMode, value) && value is not null)
            {
                PlayMode = value.Mode;
            }
        }
    }

    public IReadOnlyList<PlayModeOption> PlayModeOptions { get; } = new[]
    {
        new PlayModeOption(RandomPlayMode.Sequential, "顺序播放"),
        new PlayModeOption(RandomPlayMode.ListLoop, "列表循环"),
        new PlayModeOption(RandomPlayMode.SingleLoop, "单曲循环"),
        new PlayModeOption(RandomPlayMode.Shuffle, "随机播放"),
        new PlayModeOption(RandomPlayMode.ShuffleLoop, "随机循环")
    };

    public RandomPlayerSettingsViewModel(
        IRandomPlayerSettingsService settings,
        PlayerSettingsContext playerSettings,
        IMessenger? messenger = null)
    {
        _settings = settings;
        _playerSettings = playerSettings;
        _messenger = messenger ?? WeakReferenceMessenger.Default;
        LoadFromSettings(settings.Current);
        // 单击暂停的实际开关由 Screenbox 的手势设置承载，保持回显一致。
        SingleClickToPause = playerSettings.GestureTap == PlaybackActionKind.PlayPause;
    }

    private void LoadFromSettings(RandomPlayerSettings s)
    {
        VideoDirectory = s.VideoDirectory;
        IncludeSubfolders = s.IncludeSubfolders;
        PlayMode = s.PlayMode;
        selectedPlayMode = PlayModeOptions.FirstOrDefault(o => o.Mode == s.PlayMode);
        OnPropertyChanged(nameof(SelectedPlayMode));
        AutoPlayLastDirectory = s.AutoPlayLastDirectory;
        Volume = s.Volume;
        PlaybackRate = s.PlaybackRate;
        IsMuted = s.IsMuted;
        SingleClickToPause = s.SingleClickToPause;
        DoubleClickToFullscreen = s.DoubleClickToFullscreen;
        AutoHideControls = s.AutoHideControls;
        HideDelaySeconds = s.HideDelaySeconds;
        AlwaysOnTop = s.AlwaysOnTop;
        RememberWindowBounds = s.RememberWindowBounds;
        HardwareDecoding = s.HardwareDecoding;
        PreferDiscreteGpu = s.PreferDiscreteGpu;
    }

    /// <summary>浏览按钮：由页面层注入的文件夹选择器。</summary>
    public event System.Func<Task<string?>>? RequestPickFolder;

    [RelayCommand]
    private async Task BrowseFolderAsync()
    {
        if (RequestPickFolder is null) return;
        string? path = await RequestPickFolder();
        if (!string.IsNullOrWhiteSpace(path))
        {
            VideoDirectory = path;
        }
    }

    [RelayCommand]
    private async Task ApplyAsync()
    {
        var s = _settings.Current.Clone();
        s.VideoDirectory = VideoDirectory;
        s.IncludeSubfolders = IncludeSubfolders;
        s.PlayMode = PlayMode;
        s.AutoPlayLastDirectory = AutoPlayLastDirectory;
        s.Volume = Volume;
        s.PlaybackRate = PlaybackRate;
        s.IsMuted = IsMuted;
        s.SingleClickToPause = SingleClickToPause;
        s.DoubleClickToFullscreen = DoubleClickToFullscreen;
        s.AutoHideControls = AutoHideControls;
        s.HideDelaySeconds = HideDelaySeconds;
        s.AlwaysOnTop = AlwaysOnTop;
        s.RememberWindowBounds = RememberWindowBounds;
        s.HardwareDecoding = HardwareDecoding;
        s.PreferDiscreteGpu = PreferDiscreteGpu;
        await _settings.UpdateAsync(s);

        // 单击暂停/继续与双击全屏直接复用 Screenbox 的手势与原生处理。
        _playerSettings.GestureTap = SingleClickToPause
            ? PlaybackActionKind.PlayPause
            : PlaybackActionKind.None;

        // 立即生效：循环模式、控制栏延迟、窗口置顶。
        _messenger.Send(new ChangePlayModeMessage(PlayMode));
        _messenger.Send(new Screenbox.Core.Messages.OverrideControlsHideDelayMessage(HideDelaySeconds));
        _messenger.Send(new ApplyWindowPreferencesMessage(AlwaysOnTop));
    }

    [RelayCommand]
    private void Cancel()
    {
        LoadFromSettings(_settings.Current);
    }
}
