using System.Text.Json.Serialization;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 随机视频播放器的全部可持久化设置，对应磁盘上的 <c>randomplayer.json</c>。
/// 使用 System.Text.Json + source generation，避免 UWP 上的反射裁剪问题。
/// </summary>
public sealed class RandomPlayerSettings
{
    // ---- 随机播放 ----

    /// <summary>上次使用的视频目录路径。</summary>
    public string VideoDirectory { get; set; } = string.Empty;

    /// <summary>是否递归扫描子文件夹。</summary>
    public bool IncludeSubfolders { get; set; } = true;

    /// <summary>循环方式。</summary>
    public RandomPlayMode PlayMode { get; set; } = RandomPlayMode.ShuffleLoop;

    /// <summary>启动时自动播放上次目录。</summary>
    public bool AutoPlayLastDirectory { get; set; } = false;

    // ---- 播放 ----

    /// <summary>音量（0-100）。</summary>
    public int Volume { get; set; } = 100;

    /// <summary>倍速播放（0.5-2.0）。</summary>
    public double PlaybackRate { get; set; } = 1.0;

    /// <summary>是否静音。</summary>
    public bool IsMuted { get; set; } = false;

    // ---- 鼠标与浮层 ----

    /// <summary>单击左键暂停/继续。</summary>
    public bool SingleClickToPause { get; set; } = true;

    /// <summary>双击左键进入/退出全屏。</summary>
    public bool DoubleClickToFullscreen { get; set; } = true;

    /// <summary>鼠标静止后自动隐藏光标与控制栏。</summary>
    public bool AutoHideControls { get; set; } = true;

    /// <summary>自动隐藏延迟（秒，1-30）。</summary>
    public int HideDelaySeconds { get; set; } = 3;

    // ---- 窗口与解码 ----

    /// <summary>窗口置顶。</summary>
    public bool AlwaysOnTop { get; set; } = false;

    /// <summary>记住窗口位置与大小。</summary>
    public bool RememberWindowBounds { get; set; } = true;

    /// <summary>启用硬件解码（D3D11VA）。</summary>
    public bool HardwareDecoding { get; set; } = true;

    /// <summary>优先使用独立显卡。</summary>
    public bool PreferDiscreteGpu { get; set; } = false;

    // ---- 窗口几何（仅当 RememberWindowBounds 为 true 时写回） ----

    public double WindowWidth { get; set; } = 0;
    public double WindowHeight { get; set; } = 0;
    public double WindowLeft { get; set; } = 0;
    public double WindowTop { get; set; } = 0;

    /// <summary>创建一个各字段为默认值的副本。</summary>
    public RandomPlayerSettings Clone() => (RandomPlayerSettings)MemberwiseClone();
}

/// <summary>
/// System.Text.Json source generation 上下文，供设置序列化使用。
/// </summary>
[JsonSerializable(typeof(RandomPlayerSettings))]
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Default)]
public partial class RandomPlayerSettingsJsonContext : JsonSerializerContext
{
}
