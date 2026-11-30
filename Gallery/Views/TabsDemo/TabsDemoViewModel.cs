using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Av.Tabs.Enums;

namespace AvGallery.Views.TabsDemo;

/// <summary>
/// TabsDemo 视图模型：12 个 Demo 区覆盖 AvTabs 全部公开属性（Av.Tabs.md §18）。
/// </summary>
public partial class TabsDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    /// <summary>无参构造（设计器 / 直接实例化）。</summary>
    public TabsDemoViewModel() { }

    /// <summary>注入导航服务（路由注册使用）。</summary>
    public TabsDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
    }

    #region 区 1：基础用法

    public ObservableCollection<string> BasicItems { get; } = new() { "首页", "组件", "主题", "指南" };

    /// <summary>受控 SelectedIndex（TwoWay）。</summary>
    [ObservableProperty]
    private int _basicSelectedIndex = 0;

    #endregion

    #region 区 2：变体切换（Line / Card / Segment）

    [ObservableProperty]
    private bool _isVariantLine = true;

    [ObservableProperty]
    private bool _isVariantCard;

    [ObservableProperty]
    private bool _isVariantSegment;

    public TabsVariant CurrentVariant =>
        IsVariantLine ? TabsVariant.Line : IsVariantCard ? TabsVariant.Card : TabsVariant.Segment;

    partial void OnIsVariantLineChanged(bool value)
    {
        if (value) { IsVariantCard = false; IsVariantSegment = false; }
        OnPropertyChanged(nameof(CurrentVariant));
    }

    partial void OnIsVariantCardChanged(bool value)
    {
        if (value) { IsVariantLine = false; IsVariantSegment = false; }
        OnPropertyChanged(nameof(CurrentVariant));
    }

    partial void OnIsVariantSegmentChanged(bool value)
    {
        if (value) { IsVariantLine = false; IsVariantCard = false; }
        OnPropertyChanged(nameof(CurrentVariant));
    }

    #endregion

    #region 区 3：位置四向（Top / Right / Bottom / Left）

    [ObservableProperty]
    private bool _isPositionTop = true;

    [ObservableProperty]
    private bool _isPositionRight;

    [ObservableProperty]
    private bool _isPositionBottom;

    [ObservableProperty]
    private bool _isPositionLeft;

    public TabsPosition CurrentPosition =>
        IsPositionTop ? TabsPosition.Top
            : IsPositionRight ? TabsPosition.Right
            : IsPositionBottom ? TabsPosition.Bottom
            : TabsPosition.Left;

    partial void OnIsPositionTopChanged(bool value)
    {
        if (value) { IsPositionRight = false; IsPositionBottom = false; IsPositionLeft = false; }
        OnPropertyChanged(nameof(CurrentPosition));
    }

    partial void OnIsPositionRightChanged(bool value)
    {
        if (value) { IsPositionTop = false; IsPositionBottom = false; IsPositionLeft = false; }
        OnPropertyChanged(nameof(CurrentPosition));
    }

    partial void OnIsPositionBottomChanged(bool value)
    {
        if (value) { IsPositionTop = false; IsPositionRight = false; IsPositionLeft = false; }
        OnPropertyChanged(nameof(CurrentPosition));
    }

    partial void OnIsPositionLeftChanged(bool value)
    {
        if (value) { IsPositionTop = false; IsPositionRight = false; IsPositionBottom = false; }
        OnPropertyChanged(nameof(CurrentPosition));
    }

    #endregion

    #region 区 4：尺寸三档（SM / MD / LG）

    [ObservableProperty]
    private bool _isSizeSm;

    [ObservableProperty]
    private bool _isSizeMd = true;

    [ObservableProperty]
    private bool _isSizeLg;

    public TabsSize CurrentSize =>
        IsSizeSm ? TabsSize.SM : IsSizeLg ? TabsSize.LG : TabsSize.MD;

    partial void OnIsSizeSmChanged(bool value)
    {
        if (value) { IsSizeMd = false; IsSizeLg = false; }
        OnPropertyChanged(nameof(CurrentSize));
    }

    partial void OnIsSizeMdChanged(bool value)
    {
        if (value) { IsSizeSm = false; IsSizeLg = false; }
        OnPropertyChanged(nameof(CurrentSize));
    }

    partial void OnIsSizeLgChanged(bool value)
    {
        if (value) { IsSizeSm = false; IsSizeMd = false; }
        OnPropertyChanged(nameof(CurrentSize));
    }

    #endregion

    #region 区 5：可关闭标签

    public ObservableCollection<string> ClosableItems { get; } = new() { "标签 1", "标签 2", "标签 3", "标签 4" };

    [ObservableProperty]
    private string _closeLog = "（操作日志：点击 × 关闭标签，观察自动选中相邻标签）";

    /// <summary>由视图代码后台在 TabClosed / SelectionChanged 时调用，追加一行日志。</summary>
    public void LogClose(string line) => CloseLog += line + "\n";

    #endregion

    #region 区 6：添加按钮

    public ObservableCollection<string> AddableItems { get; } = new() { "页面 1", "页面 2" };

    private int _addCounter = 2;

    [ObservableProperty]
    private string _addLog = "点击 + 由业务侧追加标签（组件不自动添加）";

    /// <summary>由视图代码后台在 AddRequested 时调用：动态追加标签。</summary>
    public void AddTab()
    {
        _addCounter++;
        AddableItems.Add($"新页面 {_addCounter}");
        AddLog = $"已通过 AddRequested 追加「新页面 {_addCounter}」";
    }

    #endregion

    #region 区 7：延迟加载

    public ObservableCollection<string> LazyItems { get; } = new() { "Tab A", "Tab B", "Tab C" };

    [ObservableProperty]
    private int _lazySelectedIndex = -1;

    [ObservableProperty]
    private string _lazyLog = "LazyLoad=true：内容视觉树仅在首次选中时才实例化，之后切走切回不重建";

    /// <summary>由视图代码后台在 SelectionChanged 时调用，记录切换时机。</summary>
    public void LogLazy(string line) => LazyLog = line;

    #endregion

    #region 区 8：键盘交互

    public ObservableCollection<string> KeyboardItems { get; } = new() { "首页", "组件", "主题", "指南", "设置" };

    #endregion

    #region 区 10：受控绑定

    public ObservableCollection<string> ControlledItems { get; } = new() { "项目 A", "项目 B", "项目 C" };

    /// <summary>受控 SelectedIndex（TwoWay 绑定到 AvTabs）。</summary>
    [ObservableProperty]
    private int _controlledIndex = 1;

    /// <summary>受控 SelectedItem（TwoWay 绑定到 AvTabs）。</summary>
    [ObservableProperty]
    private string? _controlledItem = "项目 B";

    #endregion

    #region 区 11：滚动溢出

    public ObservableCollection<string> ScrollableItems { get; } = CreateScrollableItems();

    private static ObservableCollection<string> CreateScrollableItems()
    {
        var items = new ObservableCollection<string>();
        for (var i = 1; i <= 20; i++)
        {
            items.Add($"标签 {i}");
        }
        return items;
    }

    #endregion
}
