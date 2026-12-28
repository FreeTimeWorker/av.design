using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Av.Tabs.Enums;
using Av.Tabs.Models;
using Av.Theme.Runtime;
using Av.Theme.Tokens;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabs：标签页主控件，继承自 <see cref="ItemsControl"/>，命名空间 Av.Tabs.Controls。
/// <para>管理标签集合（<c>ItemsSource</c> / XAML 直接声明）、选中状态（<c>SelectedIndex</c> / <c>SelectedItem</c>）、
/// 4 种位置（Top/Right/Bottom/Left）、3 种变体（Line/Card/Segment）、3 档尺寸（SM/MD/LG），
/// 并内置指示条滑动动画、键盘导航、可关闭标签、添加按钮与延迟加载（Av.Tabs.md §1）。</para>
/// <para>实现文件按 partial 拆分：Properties（属性联动）/ Selection（选中与键盘）/ Containers（项容器）/
/// InkBar（指示条动画）/ Events（路由事件）。</para>
/// </summary>
public partial class AvTabs : ItemsControl
{
    #region Styled Properties

    /// <summary>
    /// 数据源为对象时，反射读取该属性名作为标签 Header 文本；未设置时用 ToString()。
    /// </summary>
    public static readonly StyledProperty<string?> HeaderPathProperty =
        AvaloniaProperty.Register<AvTabs, string?>(nameof(HeaderPath));

    /// <summary>
    /// 当前选中项索引；-1 表示无选中。越界值忽略（回滚）；项增删后自动钳制。
    /// </summary>
    public static readonly StyledProperty<int> SelectedIndexProperty =
        AvaloniaProperty.Register<AvTabs, int>(nameof(SelectedIndex), -1, defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// 标签位置：Top / Right / Bottom / Left，联动指示条方位与键盘方向。
    /// </summary>
    public static readonly StyledProperty<TabsPosition> PositionProperty =
        AvaloniaProperty.Register<AvTabs, TabsPosition>(nameof(Position), TabsPosition.Top);

    /// <summary>
    /// 视觉变体：Line（指示条）/ Card（卡片）/ Segment（胶囊）。
    /// </summary>
    public static readonly StyledProperty<TabsVariant> VariantProperty =
        AvaloniaProperty.Register<AvTabs, TabsVariant>(nameof(Variant), TabsVariant.Line);

    /// <summary>
    /// 是否允许关闭标签（显示 × 按钮）。单项可被 AvTabItem.IsClosable 覆盖。
    /// </summary>
    public static readonly StyledProperty<bool> ClosableProperty =
        AvaloniaProperty.Register<AvTabs, bool>(nameof(Closable));

    /// <summary>
    /// 是否显示添加按钮（+），点击触发 AddRequested 事件。
    /// </summary>
    public static readonly StyledProperty<bool> AddButtonProperty =
        AvaloniaProperty.Register<AvTabs, bool>(nameof(AddButton));

    /// <summary>
    /// 延迟加载：标签内容首次选中时才实例化。
    /// </summary>
    public static readonly StyledProperty<bool> LazyLoadProperty =
        AvaloniaProperty.Register<AvTabs, bool>(nameof(LazyLoad));

    /// <summary>
    /// 标签溢出时是否横向滚动；true 时启用 ScrollViewer 并自动滚动选中项到可视区。
    /// </summary>
    public static readonly StyledProperty<bool> IsScrollableProperty =
        AvaloniaProperty.Register<AvTabs, bool>(nameof(IsScrollable));

    /// <summary>
    /// 尺寸档位：SM / MD / LG，联动项高度/字号/最小宽度/指示条厚度/胶囊高度。
    /// </summary>
    public static readonly StyledProperty<TabsSize> SizeProperty =
        AvaloniaProperty.Register<AvTabs, TabsSize>(nameof(Size), TabsSize.MD);

    #endregion

    #region Direct Properties

    private object? _selectedItem;

    /// <summary>
    /// 当前选中项对象（派生：SelectedIndex >= 0 ? Items[i] : null）。
    /// </summary>
    public static readonly DirectProperty<AvTabs, object?> SelectedItemProperty =
        AvaloniaProperty.RegisterDirect<AvTabs, object?>(
            nameof(SelectedItem),
            o => o._selectedItem,
            (o, v) => o.SetSelectedItem(v));

    #endregion

    #region 模板 PART 字段

    private Grid? _partRoot;
    private Border? _partTabArea;
    private ScrollViewer? _partScrollViewer;
    private Border? _partTabList;
    private ItemsPresenter? _partItemsPresenter;
    private Border? _partInkBar;
    private Button? _partAddButton;
    private ContentPresenter? _partContent;

    #endregion

    #region Static Ctor — 属性联动注册

    static AvTabs()
    {
        SelectedIndexProperty.Changed.AddClassHandler<AvTabs>(OnSelectedIndexChanged);
        PositionProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnPositionChanged());
        VariantProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnVariantChanged());
        SizeProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnSizeChanged());
        ClosableProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnClosableChanged());
        AddButtonProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnAddButtonChanged());
        IsScrollableProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnIsScrollableChanged());
        LazyLoadProperty.Changed.AddClassHandler<AvTabs>((o, _) => o.OnLazyLoadChanged());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvTabs"/> 实例：禁用自身焦点、刷新伪类，并订阅条目集合与布局更新事件。
    /// </summary>
    public AvTabs()
    {
        // 焦点落在标签项上（Av.Tabs.md §6.1）
        Focusable = false;
        AutomationProperties.SetName(this, "标签页");

        UpdatePseudoClasses();

        // 项增删 → 钳制选中 + 刷新各项状态 + 重定位指示条
        Items.CollectionChanged += OnItemsCollectionChanged;

        // 布局完成 → 补定位指示条（项刚生成 / 窗口尺寸变化）
        LayoutUpdated += OnLayoutUpdated;

        // 主题热切换 / MotionScale 变化（ReducedMotion）：
        // 订阅随可视树挂载/卸载（OnAttachedToVisualTree / OnDetachedFromVisualTree），避免单例事件泄漏
    }

    #endregion

    #region OnApplyTemplate

    /// <summary>
    /// 应用控件模板：解绑旧模板事件，定位各部件并订阅按钮与滚动事件，最后同步布局与指示条。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 解绑旧模板事件（主题热切换重建模板时）
        UnsubscribeTemplateEvents();

        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Grid>(TabsParts.Root);
        _partTabArea = e.NameScope.Find<Border>(TabsParts.TabArea);
        _partScrollViewer = e.NameScope.Find<ScrollViewer>(TabsParts.ScrollViewer);
        _partTabList = e.NameScope.Find<Border>(TabsParts.TabList);
        _partItemsPresenter = e.NameScope.Find<ItemsPresenter>(TabsParts.ItemsPresenter);
        _partInkBar = e.NameScope.Find<Border>(TabsParts.InkBar);
        _partAddButton = e.NameScope.Find<Button>(TabsParts.AddButton);
        _partContent = e.NameScope.Find<ContentPresenter>(TabsParts.Content);

        if (_partAddButton is not null)
        {
            _partAddButton.Click += OnAddButtonClick;
            AutomationProperties.SetName(_partAddButton, "添加标签页");
            AutomationProperties.SetHelpText(_partAddButton, "添加新标签页");
            _partAddButton.Focusable = true;
        }

        if (_partScrollViewer is not null)
        {
            _partScrollViewer.ScrollChanged += OnScrollChanged;
        }

        ApplyScrollBarVisibility();
        ApplyItemsPanel();
        ApplyPositionGrid();

        // 首次布局：直跳定位，不播放滑动动画（Av.Tabs.md §12.4）
        _firstInkBarLayout = true;

        SyncItemStates();
        UpdateContent(ContainerFromIndex(SelectedIndex) as AvTabItem);
        ScheduleInkBarUpdate(false);

        // 容器尚未生成时（模板先于 Items 物化），等布局完成后补同步
        Dispatcher.UIThread.Post(() =>
        {
            if (_partInkBar is null) return; // 已卸载或模板重建
            SyncItemStates();
            UpdateContent(ContainerFromIndex(SelectedIndex) as AvTabItem);
            ScheduleInkBarUpdate(_firstInkBarLayout ? false : true);
        }, DispatcherPriority.Background);
    }

    private void UnsubscribeTemplateEvents()
    {
        if (_partAddButton is not null)
        {
            _partAddButton.Click -= OnAddButtonClick;
        }
        if (_partScrollViewer is not null)
        {
            _partScrollViewer.ScrollChanged -= OnScrollChanged;
        }
        _partRoot = null;
        _partTabArea = null;
        _partScrollViewer = null;
        _partTabList = null;
        _partItemsPresenter = null;
        _partInkBar = null;
        _partAddButton = null;
        _partContent = null;
    }

    /// <summary>
    /// 维护 PART_Root 网格的行/列定义以匹配位置。
    /// <para>模板 RowDefinitions/ColumnDefinitions 静态为 Auto,*（适配 Top：标签行 Auto、内容行 *）。
    /// Bottom 时 TabArea 被位置样式移入 Row1，若行定义仍为 Auto,* 则落入 star 行被拉伸填满窗口
    /// （2026-09-03 实测：Bottom 下标签区高 352/400，选中指示条与文字相隔整条空白）；
    /// Right 时同理 TabArea 落 Column1。故 Bottom 需行反转为 *,Auto，Right 需列反转为 *,Auto，
    /// Top/Left 轴由样式 setter 的 Row/ColumnSpan 配合 Auto 轴天然成立。</para>
    /// </summary>
    private void ApplyPositionGrid()
    {
        if (_partRoot is null || _partRoot.RowDefinitions.Count < 2 || _partRoot.ColumnDefinitions.Count < 2)
        {
            return;
        }

        var starThenAutoRows = Position == TabsPosition.Bottom;
        if (IsFirstRowStar(_partRoot) != starThenAutoRows)
        {
            _partRoot.RowDefinitions.Clear();
            AddRow(_partRoot, starThenAutoRows ? GridLength.Star : GridLength.Auto);
            AddRow(_partRoot, starThenAutoRows ? GridLength.Auto : GridLength.Star);
        }

        var starThenAutoCols = Position == TabsPosition.Right;
        if (IsFirstColumnStar(_partRoot) != starThenAutoCols)
        {
            _partRoot.ColumnDefinitions.Clear();
            AddColumn(_partRoot, starThenAutoCols ? GridLength.Star : GridLength.Auto);
            AddColumn(_partRoot, starThenAutoCols ? GridLength.Auto : GridLength.Star);
        }
    }

    private static bool IsFirstRowStar(Grid grid) => grid.RowDefinitions[0].Height == GridLength.Star;

    private static bool IsFirstColumnStar(Grid grid) => grid.ColumnDefinitions[0].Width == GridLength.Star;

    private static void AddRow(Grid grid, GridLength height)
    {
        var definition = new RowDefinition { Height = height };
        grid.RowDefinitions.Add(definition);
    }

    private static void AddColumn(Grid grid, GridLength width)
    {
        var definition = new ColumnDefinition { Width = width };
        grid.ColumnDefinitions.Add(definition);
    }

    /// <summary>
    /// 维护 ItemsPresenter 面板方向：Top/Bottom → 横向，Left/Right → 纵向。
    /// <para>样式 Setter 设置 ItemsPanel 存在时序竞态：ItemsPresenter 的面板在模板应用时
    /// 按属性当前值创建，创建后不随 ItemsPanel 变化重建（样式 Setter 晚于模板应用即失效），
    /// 因此方向由代码在模板应用与位置变化时强制注入，与 Av.Steps 的 ItemsHost 维护方式一致。
    /// 设置 ItemsPanel 会触发 ItemsPresenter.ResetState，下一布局周期按新面板重建标签项。</para>
    /// </summary>
    private void ApplyItemsPanel()
    {
        if (_partItemsPresenter is null) return;

        var horizontal = Position is TabsPosition.Top or TabsPosition.Bottom;
        _partItemsPresenter.ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical,
        });
    }

    #endregion

    #region 生命周期（ThemeManager 订阅随可视树挂载/卸载，避免单例事件泄漏）

    /// <summary>
    /// 挂载到可视树时订阅主题变化事件，用于响应主题切换与动效缩放变化。
    /// </summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ThemeManager.Instance.ThemeChanged += OnThemeManagerThemeChanged;
    }

    /// <summary>
    /// 从可视树卸载时取消订阅主题变化事件，避免单例事件泄漏。
    /// </summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ThemeManager.Instance.ThemeChanged -= OnThemeManagerThemeChanged;
    }

    private void OnThemeManagerThemeChanged(object? sender, ThemeDefinition? theme)
    {
        // MotionScale == 0（ReducedMotion）：立即完成当前动画并落位（Av.Tabs.md §12.6）
        if (ThemeManager.Instance.MotionScale == 0)
        {
            CompleteInkBarAnimationNow();
            return;
        }
        // 主题热切换令牌变化：重新读取后重放当前位移动画
        ScheduleInkBarUpdate(true);
    }

    #endregion

    #region 滚动条可见性

    /// <summary>
    /// 按 IsScrollable 与 Position 设置 ScrollViewer 滚动条可见性。
    /// </summary>
    private void ApplyScrollBarVisibility()
    {
        if (_partScrollViewer is null) return;

        var horizontal = Position is TabsPosition.Top or TabsPosition.Bottom;
        var enabled = IsScrollable;

        if (horizontal)
        {
            _partScrollViewer.HorizontalScrollBarVisibility = enabled ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            _partScrollViewer.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        }
        else
        {
            _partScrollViewer.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _partScrollViewer.VerticalScrollBarVisibility = enabled ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        }
    }

    #endregion

    #region 添加按钮

    private void OnAddButtonClick(object? sender, RoutedEventArgs e)
    {
        // 添加按钮只负责通知，不自动添加标签（Av.Tabs.md §14.2）
        RaiseEvent(new RoutedEventArgs(AddRequestedEvent, this));
    }

    #endregion

    #region 滚动跟随

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        // 指示条位于滚动内容内部，随内容同步平移；仅需按最新坐标直跳刷新（不额外动画）
        ScheduleInkBarUpdate(false);
    }

    #endregion
}
