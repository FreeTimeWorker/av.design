using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.LoadingDemo;

/// <summary>
/// LoadingDemo 视图模型：演示 AvLoading 加载指示器控件的 5 个 Demo 区。
/// </summary>
public partial class LoadingDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public LoadingDemoViewModel() { }

    public LoadingDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    /// <summary>区 1：旋转开关，控制所有 AvLoading 实例的旋转启停。</summary>
    [ObservableProperty]
    private bool _isSpinning = true;

    /// <summary>区 5：模拟列表加载状态；true 显示 Skeleton 占位，false 显示实际内容。</summary>
    [ObservableProperty]
    private bool _isLoading = true;

    /// <summary>区 5：加载完成（显示实际内容），与 IsLoading 相反。</summary>
    public bool HasLoadedData => !IsLoading;

    partial void OnIsLoadingChanged(bool value)
    {
        OnPropertyChanged(nameof(HasLoadedData));
    }

    /// <summary>区 5：「重新加载」模拟延迟加载流程：Skeleton 占位 → 1.5s 后切换为实际内容。</summary>
    [RelayCommand]
    private async Task StartLoad()
    {
        IsLoading = true;
        await Task.Delay(1500);
        IsLoading = false;
    }
}
