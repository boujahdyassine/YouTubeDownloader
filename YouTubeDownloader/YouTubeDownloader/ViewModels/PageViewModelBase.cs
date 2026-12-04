using CommunityToolkit.Mvvm.ComponentModel;

namespace YouTubeDownloader.ViewModels;

public abstract partial class PageViewModelBase : ObservableObject
{
    public virtual Task OnNavigatedToAsync() => Task.CompletedTask;
}
