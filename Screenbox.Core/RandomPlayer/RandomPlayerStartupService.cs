using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Screenbox.Core.Helpers;
using Screenbox.Core.Services;
using Windows.Storage;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 启动引导实现。只处理本地目录/文件；网络 URL 交回原版逻辑，符合需求边界场景要求。
/// </summary>
public sealed class RandomPlayerStartupService : IRandomPlayerStartupService
{
    private readonly IRandomPlayerSettingsService _settings;
    private readonly RandomPlaybackService _playback;
    private readonly IVideoDirectoryScanner _scanner;
    private readonly IFilesService _filesService;
    private readonly ILogger<RandomPlayerStartupService> _logger;

    public RandomPlayerStartupService(
        IRandomPlayerSettingsService settings,
        RandomPlaybackService playback,
        IVideoDirectoryScanner scanner,
        IFilesService filesService,
        ILogger<RandomPlayerStartupService> logger)
    {
        _settings = settings;
        _playback = playback;
        _scanner = scanner;
        _filesService = filesService;
        _logger = logger;
    }

    public async Task<RandomStartupResult> BootstrapAsync(IReadOnlyList<string> commandLineArgs)
    {
        await _settings.LoadAsync();

        // 1) 命令行参数优先
        if (commandLineArgs.Count > 0)
        {
            return await HandleCommandLineAsync(commandLineArgs);
        }

        // 2) 设置了"启动时自动播放上次目录"且目录有效
        if (_settings.Current.AutoPlayLastDirectory &&
            !string.IsNullOrWhiteSpace(_settings.Current.VideoDirectory))
        {
            bool played = await _playback.PlayFolderAsync(_settings.Current.VideoDirectory);
            return played
                ? new RandomStartupResult(RandomStartupOutcome.Playing)
                : new RandomStartupResult(RandomStartupOutcome.NoVideoFound, "没有找到视频文件");
        }

        // 3) 首次启动（无参数、无历史）：交给 UI 弹文件夹选择框
        return new RandomStartupResult(RandomStartupOutcome.NeedPickFolder);
    }

    /// <summary>
    /// 用户在文件夹选择框确定后调用：记住目录并随机播放。
    /// </summary>
    public async Task<RandomStartupResult> PickAndPlayFolderAsync()
    {
        StorageFolder? folder;
        try
        {
            folder = await _filesService.PickFolderAsync();
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "Folder picker was cancelled or failed.");
            return new RandomStartupResult(RandomStartupOutcome.Cancelled);
        }

        if (folder is null)
        {
            return new RandomStartupResult(RandomStartupOutcome.Cancelled);
        }

        var settings = _settings.Current.Clone();
        settings.VideoDirectory = folder.Path;
        await _settings.UpdateAsync(settings);

        bool played = await _playback.PlayFolderAsync(folder.Path);
        return played
            ? new RandomStartupResult(RandomStartupOutcome.Playing)
            : new RandomStartupResult(RandomStartupOutcome.NoVideoFound, "没有找到视频文件");
    }

    private async Task<RandomStartupResult> HandleCommandLineAsync(IReadOnlyList<string> args)
    {
        // 网络 URL：回退到原版播放器逻辑
        if (args.Count == 1 && Uri.TryCreate(args[0], UriKind.Absolute, out Uri? uri) &&
            !uri.IsFile && !string.IsNullOrEmpty(uri.Scheme))
        {
            _logger.LogInformation("Network URL detected, delegating to original player logic.");
            return new RandomStartupResult(RandomStartupOutcome.DelegatedToOriginal);
        }

        // 目录参数：优先当作文件夹处理
        if (args.Count == 1 && Directory.Exists(args[0]))
        {
            var settings = _settings.Current.Clone();
            settings.VideoDirectory = args[0];
            await _settings.UpdateAsync(settings);

            bool played = await _playback.PlayFolderAsync(args[0]);
            return played
                ? new RandomStartupResult(RandomStartupOutcome.Playing)
                : new RandomStartupResult(RandomStartupOutcome.NoVideoFound, "没有找到视频文件");
        }

        // 文件参数：解析为 StorageFile 后洗牌播放
        var files = new List<StorageFile>();
        foreach (string arg in args)
        {
            try
            {
                StorageFile? file = await _filesService.TryGetFileFromPathAsync(arg);
                if (file is not null && file.IsSupportedVideo())
                {
                    files.Add(file);
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "Skipping invalid command line item: {Arg}", arg);
            }
        }

        if (files.Count == 0)
        {
            return new RandomStartupResult(RandomStartupOutcome.NoVideoFound, "没有找到视频文件");
        }

        bool playedFiles = await _playback.PlayFilesAsync(files);
        return playedFiles
            ? new RandomStartupResult(RandomStartupOutcome.Playing)
            : new RandomStartupResult(RandomStartupOutcome.NoVideoFound, "没有找到视频文件");
    }
}
