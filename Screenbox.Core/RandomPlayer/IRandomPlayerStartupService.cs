using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.Storage;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 随机播放器启动引导。决定"启动时播什么"：命令行参数优先，其次自动播放上次目录，
/// 首次无参数无历史则请求 UI 弹出文件夹选择框。
/// </summary>
public interface IRandomPlayerStartupService
{
    /// <summary>
    /// 执行启动引导。
    /// </summary>
    /// <param name="commandLineArgs">命令行参数（目录路径 / 视频文件路径 / 网络 URL）。</param>
    /// <returns>引导结果，供 UI 决定是否弹框或提示。</returns>
    Task<RandomStartupResult> BootstrapAsync(IReadOnlyList<string> commandLineArgs);

    /// <summary>
    /// 弹出文件夹选择框，记住所选目录并随机播放（用户主动选择 / Ctrl+O 重选时使用）。
    /// </summary>
    Task<RandomStartupResult> PickAndPlayFolderAsync();
}

/// <summary>启动引导结果。</summary>
public enum RandomStartupOutcome
{
    /// <summary>已根据参数或历史记录开始播放。</summary>
    Playing,

    /// <summary>需要 UI 弹出文件夹选择框（首次启动或用户主动选择）。</summary>
    NeedPickFolder,

    /// <summary>命令行传入的是网络 URL，已回退到原版播放器逻辑。</summary>
    DelegatedToOriginal,

    /// <summary>指定的目录/文件里没有视频，应提示用户。</summary>
    NoVideoFound,

    /// <summary>选择框被取消，停留空闲界面。</summary>
    Cancelled
}

public sealed record RandomStartupResult(RandomStartupOutcome Outcome, string? Message = null);
