namespace Screenbox.Core.RandomPlayer;

/// <summary>打开设置页并定位到"随机播放"分组。</summary>
public sealed record OpenRandomPlayerSettingsMessage;

/// <summary>弹出文件夹选择框并随机播放（Ctrl+O / 右键菜单）。</summary>
public sealed record PickRandomFolderMessage;

/// <summary>切换播放列表显示（F8）。</summary>
public sealed record TogglePlaylistMessage;

/// <summary>请求应用某种循环方式（右键菜单 / 设置页）。</summary>
public sealed record ChangePlayModeMessage(RandomPlayMode Mode);

/// <summary>请求提示"没有找到视频文件"等引导结果。</summary>
public sealed record RandomPlayerNoticeMessage(string Message, bool IsError = false);

/// <summary>设置变更后立即应用窗口首选项（置顶等）。</summary>
public sealed record ApplyWindowPreferencesMessage(bool AlwaysOnTop);
