using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 视频目录扫描：按常见视频扩展名识别，可选递归，忽略隐藏/系统文件。
/// </summary>
public interface IVideoDirectoryScanner
{
    /// <summary>
    /// 扫描目录，返回其中的视频文件。目录不存在 / 不可访问时返回空列表而不抛异常。
    /// </summary>
    Task<IReadOnlyList<StorageFile>> ScanAsync(
        StorageFolder folder,
        bool includeSubfolders,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 尝试按路径获取文件夹。路径为空、非法或不存在时返回 null。
    /// </summary>
    Task<StorageFolder?> TryGetFolderAsync(string path);
}
