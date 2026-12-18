using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Screenbox.Core.Helpers;
using Windows.Storage;
using Windows.Storage.Search;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 使用 UWP QueryOptions 做增量扫描，避免一次性把整个目录树加载进内存。
/// </summary>
public sealed class VideoDirectoryScanner : IVideoDirectoryScanner
{
    // 只取视频；音频/播放列表不属于"随机视频播放器"的扫描范围。
    private static readonly string[] VideoExtensions = FilesHelpers.SupportedVideoFormats.ToArray();

    private readonly ILogger<VideoDirectoryScanner> _logger;

    public VideoDirectoryScanner(ILogger<VideoDirectoryScanner> logger)
    {
        _logger = logger;
    }

    public async Task<IReadOnlyList<StorageFile>> ScanAsync(
        StorageFolder folder,
        bool includeSubfolders,
        CancellationToken cancellationToken = default)
    {
        var results = new List<StorageFile>();
        try
        {
            var options = new QueryOptions(CommonFileQuery.OrderByName, VideoExtensions)
            {
                FolderDepth = includeSubfolders ? FolderDepth.Deep : FolderDepth.Shallow,
                // 隐藏文件与系统文件不进入结果，符合需求。
                ApplicationSearchFilter = "System.FileAttributes:-(System.FileAttributes.Folder | System.FileAttributes.Hidden | System.FileAttributes.System)"
            };

            StorageFileQueryResult query = folder.CreateFileQueryWithOptions(options);
            // 分批取，避免超大目录卡住 UI；同时支持中途取消。
            const uint batchSize = 500;
            uint start = 0;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                IReadOnlyList<StorageFile> batch = await query.GetFilesAsync(start, batchSize);
                if (batch.Count == 0) break;

                foreach (StorageFile file in batch)
                {
                    if (!IsHiddenOrSystem(file))
                    {
                        results.Add(file);
                    }
                }

                start += (uint)batch.Count;
                if (batch.Count < batchSize) break;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to scan folder {Path}.", folder?.Path);
        }

        return results;
    }

    public async Task<StorageFolder?> TryGetFolderAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;

        try
        {
            return await StorageFolder.GetFolderFromPathAsync(path);
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "Folder not found or inaccessible: {Path}", path);
            return null;
        }
    }

    private static bool IsHiddenOrSystem(IStorageItem item)
    {
        try
        {
            // 用数值位掩码判断，避开不同 SDK 投影下 FileAttributes 枚举成员名差异。
            // Hidden = 0x2, System = 0x4（与 Win32 FILE_ATTRIBUTE_* 一致）。
            int attributes = (int)item.Attributes;
            const int Hidden = 0x2;
            const int SystemFlag = 0x4;
            return (attributes & (Hidden | SystemFlag)) != 0;
        }
        catch
        {
            return false;
        }
    }
}
