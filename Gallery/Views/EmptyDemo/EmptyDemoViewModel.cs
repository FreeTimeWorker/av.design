using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.EmptyDemo;

/// <summary>
/// EmptyDemo 视图模型：演示 AvEmpty 空状态控件的 5 个 Demo 区。
/// </summary>
public partial class EmptyDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public EmptyDemoViewModel() { }

    public EmptyDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    /// <summary>区 4：自定义内容 Slot 中的操作反馈文案。</summary>
    [ObservableProperty]
    private string _actionStatus = "";

    /// <summary>区 4：「刷新」按钮触发次数（演示占位）。</summary>
    [ObservableProperty]
    private int _refreshCount;

    /// <summary>区 4：「新建」按钮触发次数（演示占位）。</summary>
    [ObservableProperty]
    private int _createCount;

    /// <summary>区 4：「刷新」操作（演示占位，不真正加载数据）。</summary>
    [RelayCommand]
    private void Refresh()
    {
        RefreshCount++;
        ActionStatus = $"已触发「刷新」操作 {RefreshCount} 次（演示占位）";
    }

    /// <summary>区 4：「新建」操作（演示占位，不真正创建数据）。</summary>
    [RelayCommand]
    private void Create()
    {
        CreateCount++;
        ActionStatus = $"已触发「新建」操作 {CreateCount} 次（演示占位）";
    }
}
