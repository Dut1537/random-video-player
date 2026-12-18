using Windows.Media;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 通知 UI：循环方式已切换，携带用于 OSD 显示的中文文案。
/// </summary>
public sealed record RandomPlayModeAppliedMessage(RandomPlayMode Mode, string DisplayName);

/// <summary>
/// 请求协调器把引擎的 RepeatMode / ShuffleMode 更新为指定组合。
/// </summary>
public sealed record SetRandomPlayEngineModeMessage(MediaPlaybackAutoRepeatMode Repeat, bool Shuffle);
