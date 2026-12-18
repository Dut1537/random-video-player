using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Screenbox.Core.Services;
using Screenbox.Core.ViewModels;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace Screenbox.Pages;

/// <summary>
/// 随机播放器设置页。浏览按钮复用 <see cref="IFilesService.PickFolderAsync"/>。
/// </summary>
public sealed partial class RandomPlayerSettingsPage : Page
{
    private RandomPlayerSettingsViewModel ViewModel => (RandomPlayerSettingsViewModel)DataContext;

    public RandomPlayerSettingsPage()
    {
        InitializeComponent();
        DataContext = Ioc.Default.GetRequiredService<RandomPlayerSettingsViewModel>();
        ViewModel.RequestPickFolder += PickFolderAsync;
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        ViewModel.RequestPickFolder -= PickFolderAsync;
    }

    private async Task<string?> PickFolderAsync()
    {
        try
        {
            var filesService = Ioc.Default.GetRequiredService<IFilesService>();
            var folder = await filesService.PickFolderAsync();
            return folder?.Path;
        }
        catch
        {
            return null;
        }
    }
}
