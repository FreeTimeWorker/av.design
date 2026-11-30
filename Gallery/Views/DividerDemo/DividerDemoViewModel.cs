using CommunityToolkit.Mvvm.ComponentModel;

namespace AvGallery.Views.DividerDemo;

/// <summary>
/// Divider 分割线 Demo ViewModel（文档 §14，共 8 区）。
/// 8 区均为静态展示（属性全覆盖见 DividerDemoView.axaml），故无交互状态；
/// 双构造函数：parameterless（设计期）+ Services.NavigationService（运行时注入，参照 SkeletonDemoViewModel 模式）。
/// </summary>
public partial class DividerDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public DividerDemoViewModel() { }

    public DividerDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }
}
