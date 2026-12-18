using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Windows.Storage;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 基于本地 JSON 文件（randomplayer.json）的设置服务。
/// <para>
/// 之所以不用 UWP LocalSettings：需求明确要求设置持久化到 <c>randomplayer.json</c>，
/// 且需要能被用户直接查看/备份。文件写入 LocalFolder，无需额外权限。
/// </para>
/// </summary>
public sealed class RandomPlayerSettingsService : IRandomPlayerSettingsService
{
    private const string FileName = "randomplayer.json";

    private readonly ILogger<RandomPlayerSettingsService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private StorageFolder? _folder;

    public RandomPlayerSettings Current { get; private set; } = new();

    public RandomPlayerSettingsService(ILogger<RandomPlayerSettingsService> logger)
    {
        _logger = logger;
    }

    public async Task LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            StorageFolder folder = await GetFolderAsync();
            StorageFile? file = await folder.TryGetItemAsync(FileName) as StorageFile;
            if (file is null)
            {
                Current = new RandomPlayerSettings();
                return;
            }

            string json = await FileIO.ReadTextAsync(file);
            RandomPlayerSettings? loaded = JsonSerializer.Deserialize(json, RandomPlayerSettingsJsonContext.Default.RandomPlayerSettings);
            Current = loaded ?? new RandomPlayerSettings();
            Sanitize(Current);
        }
        catch (Exception ex)
        {
            // 文件损坏 / 权限异常都不应阻止程序启动。
            _logger.LogWarning(ex, "Failed to load {FileName}, using defaults.", FileName);
            Current = new RandomPlayerSettings();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await WriteCoreAsync(Current);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save {FileName}.", FileName);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UpdateAsync(RandomPlayerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Sanitize(settings);

        await _gate.WaitAsync();
        try
        {
            Current = settings;
            await WriteCoreAsync(Current);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update {FileName}.", FileName);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveWindowBoundsAsync(double width, double height, double left, double top)
    {
        await _gate.WaitAsync();
        try
        {
            if (!Current.RememberWindowBounds) return;
            Current.WindowWidth = width;
            Current.WindowHeight = height;
            Current.WindowLeft = left;
            Current.WindowTop = top;
            await WriteCoreAsync(Current);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save window bounds to {FileName}.", FileName);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task WriteCoreAsync(RandomPlayerSettings settings)
    {
        StorageFolder folder = await GetFolderAsync();
        string json = JsonSerializer.Serialize(settings, RandomPlayerSettingsJsonContext.Default.RandomPlayerSettings);
        StorageFile file = await folder.CreateFileAsync(FileName, CreationCollisionOption.ReplaceExisting);
        await FileIO.WriteTextAsync(file, json);
    }

    private async Task<StorageFolder> GetFolderAsync()
    {
        return _folder ??= ApplicationData.Current.LocalFolder;
    }

    /// <summary>把从文件读到的值夹到合法范围，避免脏数据导致运行时异常。</summary>
    private static void Sanitize(RandomPlayerSettings s)
    {
        s.Volume = Math.Clamp(s.Volume, 0, 100);
        s.PlaybackRate = Math.Clamp(s.PlaybackRate, 0.5, 2.0);
        if (s.PlaybackRate <= 0) s.PlaybackRate = 1.0;
        s.HideDelaySeconds = Math.Clamp(s.HideDelaySeconds, 1, 30);
        if (!Enum.IsDefined(typeof(RandomPlayMode), s.PlayMode))
        {
            s.PlayMode = RandomPlayMode.ShuffleLoop;
        }
    }
}
