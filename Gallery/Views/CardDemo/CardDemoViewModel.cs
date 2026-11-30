using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.CardDemo;

/// <summary>
/// Card Demo 业务对象（区 7 模板定制 / 区 8 网格卡片，文档 §15）。
/// </summary>
public class OrderSummary
{
    public string? OrderNo { get; set; }

    public string? Status { get; set; }

    public double Amount { get; set; }

    public string? CreatedAt { get; set; }
}

/// <summary>
/// AvCard 卡片 Demo ViewModel（文档 §15，共 10 区，100% 覆盖全部公开属性）。
/// 双构造函数：parameterless（设计期）+ Services.NavigationService（运行时注入，参照 StepsDemoViewModel 模式）。
/// </summary>
public partial class CardDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public CardDemoViewModel() { }

    public CardDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    #region 区 4：可折叠（非受控）事件日志

    [ObservableProperty]
    private string _collapseLog = "点击头部折叠/展开，Collapsed / Expanded 事件日志实时追加…";

    /// <summary>由视图代码后置在 Collapsed / Expanded 事件中调用（参照 StepsDemoView 的 DataContextChanged 挂钩模式）。</summary>
    public void AppendCollapseLog(string message)
    {
        CollapseLog += message + "\n";
    }

    #endregion

    #region 区 5：受控折叠（IsCollapsed TwoWay 双向绑定，外部按钮与卡片头部双驱动）

    [ObservableProperty]
    private bool _panelCollapsed;

    [ObservableProperty]
    private string _controlledStateText = "当前：已展开";

    partial void OnPanelCollapsedChanged(bool value)
    {
        ControlledStateText = value ? "当前：已折叠" : "当前：已展开";
    }

    [RelayCommand]
    private void CollapsePanel()
    {
        PanelCollapsed = true;
    }

    [RelayCommand]
    private void ExpandPanel()
    {
        PanelCollapsed = false;
    }

    [RelayCommand]
    private void TogglePanel()
    {
        PanelCollapsed = !PanelCollapsed;
    }

    #endregion

    #region 区 7 / 区 8：模板定制与网格卡片数据对象

    /// <summary>区 7 模板定制：HeaderTemplate / ContentTemplate / FooterTemplate 共用数据对象。</summary>
    public OrderSummary Order { get; } = new()
    {
        OrderNo = "#20260812001",
        Status = "已发货",
        Amount = 1299.00,
        CreatedAt = "2026-08-12 10:24",
    };

    /// <summary>区 8 网格卡片布局：多卡片数据源。</summary>
    public OrderSummary[] Orders { get; } =
    {
        new() { OrderNo = "#20260812002", Status = "待付款", Amount = 59.90, CreatedAt = "2026-08-12 11:02" },
        new() { OrderNo = "#20260812003", Status = "已签收", Amount = 399.00, CreatedAt = "2026-08-11 20:15" },
        new() { OrderNo = "#20260812004", Status = "配送中", Amount = 88.00, CreatedAt = "2026-08-12 09:30" },
    };

    #endregion
}
