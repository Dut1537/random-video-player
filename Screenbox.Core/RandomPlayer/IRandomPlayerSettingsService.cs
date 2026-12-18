using System.Threading.Tasks;

namespace Screenbox.Core.RandomPlayer;

/// <summary>
/// 随机播放器设置的读写与订阅。
/// </summary>
public interface IRandomPlayerSettingsService
{
    /// <summary>当前内存中的设置快照。任何时候都是非 null。</summary>
    RandomPlayerSettings Current { get; }

    /// <summary>从 randomplayer.json 加载；文件不存在或损坏时回退到默认值。</summary>
    Task LoadAsync();

    /// <summary>将当前设置原子写入 randomplayer.json。</summary>
    Task SaveAsync();

    /// <summary>用给定设置替换当前设置并立即保存。</summary>
    Task UpdateAsync(RandomPlayerSettings settings);

    /// <summary>只更新窗口几何并保存。</summary>
    Task SaveWindowBoundsAsync(double width, double height, double left, double top);
}
