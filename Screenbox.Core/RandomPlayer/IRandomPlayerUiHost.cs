using System.Threading.Tasks;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// UI 宿主接口，由页面层实现。core 层通过该接口触发需要 UI 上下文的操作，
/// 从而不直接依赖任何 Page / Control 类型。
/// </summary>
public interface IRandomPlayerUiHost
{
    /// <summary>导航到设置页的"随机播放"分组。</summary>
    void ShowSettings();

    /// <summary>切换播放列表显示状态。</summary>
    void TogglePlaylist();

    /// <summary>弹出文件夹选择框，返回选中的文件夹路径；取消返回 null。</summary>
    Task<string?> PickFolderPathAsync();

    /// <summary>显示一条 OSD / 通知提示。</summary>
    void ShowNotice(string message, bool isError = false);

    /// <summary>设置窗口置顶。</summary>
    void SetAlwaysOnTop(bool enabled);
}
