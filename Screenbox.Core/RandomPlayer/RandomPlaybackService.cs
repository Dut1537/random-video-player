using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Screenbox.Core.Helpers;
using Screenbox.Core.Messages;
using Screenbox.Core.Models;
using Screenbox.Core.Services;
using Windows.Media;
using Windows.Storage;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 随机播放业务编排：扫描目录 / 接收命令行文件 → 建队列 → 洗牌 → 套用循环模式 → 播放。
/// <para>
/// 分层约定：本服务不直接依赖任何 UI 类型（Page / Control / ViewModel），
/// 只通过 Messenger 发消息，由 <see cref="Coordinators.PlayQueueCoordinator"/> 消费，
/// 与 Screenbox 现有架构保持一致。
/// </para>
/// </summary>
public sealed class RandomPlaybackService
{
    private readonly IVideoDirectoryScanner _scanner;
    private readonly IQueueService _queueService;
    private readonly IRandomPlayerSettingsService _settings;
    private readonly IMessenger _messenger;
    private readonly ILogger<RandomPlaybackService> _logger;

    public RandomPlaybackService(
        IVideoDirectoryScanner scanner,
        IQueueService queueService,
        IRandomPlayerSettingsService settings,
        ILogger<RandomPlaybackService> logger,
        IMessenger? messenger = null)
    {
        _scanner = scanner;
        _queueService = queueService;
        _settings = settings;
        _logger = logger;
        _messenger = messenger ?? WeakReferenceMessenger.Default;
    }

    /// <summary>
    /// 把五种循环方式映射为 Screenbox 引擎的 (RepeatMode, ShuffleMode) 组合。
    /// </summary>
    public static (MediaPlaybackAutoRepeatMode Repeat, bool Shuffle) ToEngineMode(RandomPlayMode mode)
    {
        return mode switch
        {
            RandomPlayMode.Sequential => (MediaPlaybackAutoRepeatMode.None, false),
            RandomPlayMode.ListLoop => (MediaPlaybackAutoRepeatMode.List, false),
            RandomPlayMode.SingleLoop => (MediaPlaybackAutoRepeatMode.Track, false),
            RandomPlayMode.Shuffle => (MediaPlaybackAutoRepeatMode.None, true),
            RandomPlayMode.ShuffleLoop => (MediaPlaybackAutoRepeatMode.List, true),
            _ => (MediaPlaybackAutoRepeatMode.None, false)
        };
    }

    /// <summary>循环方式的中文 OSD 文案。</summary>
    public static string GetModeDisplayName(RandomPlayMode mode)
    {
        return mode switch
        {
            RandomPlayMode.Sequential => "顺序播放",
            RandomPlayMode.ListLoop => "列表循环",
            RandomPlayMode.SingleLoop => "单曲循环",
            RandomPlayMode.Shuffle => "随机播放",
            RandomPlayMode.ShuffleLoop => "随机循环",
            _ => "顺序播放"
        };
    }

    /// <summary>
    /// 从指定文件夹扫描并随机播放。空目录 / 不存在目录返回 false，由调用方提示用户。
    /// </summary>
    public async Task<bool> PlayFolderAsync(string path, CancellationToken cancellationToken = default)
    {
        StorageFolder? folder = await _scanner.TryGetFolderAsync(path);
        if (folder is null)
        {
            _logger.LogInformation("Folder does not exist: {Path}", path);
            return false;
        }

        IReadOnlyList<StorageFile> files = await _scanner.ScanAsync(folder, _settings.Current.IncludeSubfolders, cancellationToken);
        return await PlayFilesCoreAsync(files, cancellationToken);
    }

    /// <summary>命令行传入一个或多个文件：先洗牌再加载播放。</summary>
    public async Task<bool> PlayFilesAsync(IReadOnlyList<StorageFile> files, CancellationToken cancellationToken = default)
    {
        // 命令行传文件时只保留受支持的视频文件；网络 URL 由调用方回退到原版逻辑。
        var videos = files.Where(f => f.IsSupportedVideo()).ToList();
        return await PlayFilesCoreAsync(videos, cancellationToken);
    }

    /// <summary>执行洗牌并下发队列；返回是否有可播放文件。</summary>
    private async Task<bool> PlayFilesCoreAsync(IReadOnlyList<StorageFile> files, CancellationToken cancellationToken = default)
    {
        if (files.Count == 0)
        {
            _logger.LogInformation("No video files found, nothing to play.");
            return false;
        }

        QueueSession? session = await _queueService.TryParseQueueAsync(files, cancellationToken: cancellationToken);
        if (session is null || session.Items.Count == 0)
        {
            return false;
        }

        RandomPlayMode mode = _settings.Current.PlayMode;
        (MediaPlaybackAutoRepeatMode repeat, bool shuffle) = ToEngineMode(mode);

        if (shuffle)
        {
            session = _queueService.Shuffle(session);
        }

        // 先发循环模式，再发队列，保证播放开始时引擎配置已就绪。
        _messenger.Send(new RandomPlayModeAppliedMessage(mode, GetModeDisplayName(mode)));
        _messenger.Send(new SetQueueMessage(session, shouldPlay: true));
        return true;
    }

    /// <summary>
    /// 应用循环方式：如果涉及洗牌切换则重建队列，否则只更新引擎的 RepeatMode。
    /// </summary>
    public async Task ApplyPlayModeAsync(RandomPlayMode mode)
    {
        (MediaPlaybackAutoRepeatMode repeat, bool shuffle) = ToEngineMode(mode);
        _messenger.Send(new RandomPlayModeAppliedMessage(mode, GetModeDisplayName(mode)));
        _messenger.Send(new SetRandomPlayEngineModeMessage(repeat, shuffle));
        await Task.CompletedTask;
    }
}
