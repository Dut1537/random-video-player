namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 随机视频播放器的五种循环方式。
/// <para>
/// 这些值映射到 Screenbox 现有的 <see cref="Windows.Media.MediaPlaybackAutoRepeatMode"/>
/// 与 <see cref="Screenbox.Core.Contexts.PlayQueueContext.ShuffleMode"/> 组合，
/// 因此播放引擎无需改动，只在设置层做一次转换。
/// </para>
/// </summary>
public enum RandomPlayMode
{
    /// <summary>顺序播放：按列表顺序播放，全部播完后停止。</summary>
    Sequential = 0,

    /// <summary>列表循环：按列表顺序播放，播完最后一项后回到第一项。</summary>
    ListLoop = 1,

    /// <summary>单曲循环：当前视频反复播放。</summary>
    SingleLoop = 2,

    /// <summary>随机播放：加载时洗牌，全部播完后停止。</summary>
    Shuffle = 3,

    /// <summary>随机循环：加载时洗牌，每轮播完后重新洗牌继续播放。</summary>
    ShuffleLoop = 4,
}
