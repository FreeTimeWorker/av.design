using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenuItem：菜单项容器控件（呈现层），由 <see cref="AvNavMenu"/> 递归创建，
/// 负责渲染图标/标题/展开箭头并驱动伪类。模板内使用，可被主题选择器定位。
/// </summary>
public partial class AvNavMenuItem : TemplatedControl
{
    #region StyledProperty 声明

    /// <summary>数据项（IHierarchicalMenuItem）。</summary>
    public static readonly StyledProperty<IHierarchicalMenuItem?> ItemProperty =
        AvaloniaProperty.Register<AvNavMenuItem, IHierarchicalMenuItem?>(nameof(Item));

    /// <summary>层级深度（根为 0），决定缩进量。</summary>
    public static readonly StyledProperty<int> DepthProperty =
        AvaloniaProperty.Register<AvNavMenuItem, int>(nameof(Depth));

    /// <summary>子菜单是否展开（Inline 展开 / Vertical 飞出打开）。</summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AvNavMenuItem, bool>(nameof(IsOpen));

    /// <summary>是否选中（Key 与容器 SelectedKey 一致）。</summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<AvNavMenuItem, bool>(nameof(IsSelected));

    /// <summary>子菜单交互模式（由容器透传）。</summary>
    public static readonly StyledProperty<NavMenuMode> ModeProperty =
        AvaloniaProperty.Register<AvNavMenuItem, NavMenuMode>(nameof(Mode), NavMenuMode.Inline);

    /// <summary>容器折叠态（图标条，由容器透传）。</summary>
    public static readonly StyledProperty<bool> IsContainerCollapsedProperty =
        AvaloniaProperty.Register<AvNavMenuItem, bool>(nameof(IsContainerCollapsed));

    /// <summary>自定义图标模板（DataContext 为 Item.Icon）。</summary>
    public static readonly StyledProperty<IDataTemplate?> IconTemplateProperty =
        AvaloniaProperty.Register<AvNavMenuItem, IDataTemplate?>(nameof(IconTemplate));

    /// <summary>自定义整项内容模板（DataContext 为 IHierarchicalMenuItem，替代默认三件套）。</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<AvNavMenuItem, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>行高（null 表示跟随令牌 Av.Double.NavMenu.Item.Height）。</summary>
    public static readonly StyledProperty<double?> RowHeightProperty =
        AvaloniaProperty.Register<AvNavMenuItem, double?>(nameof(RowHeight));

    /// <summary>图标尺寸（null 表示跟随令牌 Av.Double.NavMenu.Item.IconSize）。</summary>
    public static readonly StyledProperty<double?> IconSizeProperty =
        AvaloniaProperty.Register<AvNavMenuItem, double?>(nameof(IconSize));

    /// <summary>每层缩进宽度（null 表示跟随令牌 Av.Double.NavMenu.Item.Indent）。</summary>
    public static readonly StyledProperty<double?> IndentWidthProperty =
        AvaloniaProperty.Register<AvNavMenuItem, double?>(nameof(IndentWidth));

    /// <summary>无图标项在折叠态是否以标题首字符充当图标（由容器透传）。</summary>
    public static readonly StyledProperty<bool> FallbackToTextIconProperty =
        AvaloniaProperty.Register<AvNavMenuItem, bool>(nameof(FallbackToTextIcon), true);

    #endregion

    #region 内部状态

    /// <summary>所属菜单（用于选中/展开/飞出回调；飞出面板中的项不在菜单可视树内，需直接回调）。</summary>
    internal AvNavMenu? Owner { get; set; }

    /// <summary>直接父级项（内联子级在构建时由宿主写入）。子级总高度变化时沿此链上溯校正祖先宿主高度（三级展开）。</summary>
    internal AvNavMenuItem? ParentItem { get; set; }

    /// <summary>已构建的子级控件（递归，仅 Inline 模式且展开时非空）。</summary>
    internal readonly List<AvNavMenuItem> ChildControls = new();

    // 模板 PART 缓存
    private Border? _itemRoot;
    private ContentPresenter? _iconPresenter;
    private ContentPresenter? _titlePresenter;
    private Path? _arrow;
    private Panel? _childrenHost;

    // 动画 / 输入状态
    private bool _isAnimatingOpen;

    // 展开高度测量重试（子项模板多帧就绪，见 ExpandChildren）
    private int _expandRetryCount;
    private const int MaxExpandRetries = 10;

    // 数据订阅
    private INotifyCollectionChanged? _subscribedChildren;

    #endregion

    static AvNavMenuItem()
    {
        ItemProperty.Changed.AddClassHandler<AvNavMenuItem>((o, e) => o.OnItemChanged(e));
        DepthProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdateIndent());
        IsOpenProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdateOpenPseudo());
        IsSelectedProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdatePseudoClasses());
        ModeProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.OnModeChanged());
        IsContainerCollapsedProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.OnContainerCollapsedChanged());
        IconTemplateProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdateIcon());
        ItemTemplateProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdateContent());
        IndentWidthProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdateIndent());
        FallbackToTextIconProperty.Changed.AddClassHandler<AvNavMenuItem>((o, _) => o.UpdateIcon());
    }

    /// <summary>
    /// 初始化 <see cref="AvNavMenuItem"/> 实例并刷新伪类。
    /// </summary>
    public AvNavMenuItem()
    {
        UpdatePseudoClasses();
    }

    #region 属性访问器

    /// <inheritdoc cref="ItemProperty"/>
    public IHierarchicalMenuItem? Item
    {
        get => GetValue(ItemProperty);
        set => SetValue(ItemProperty, value);
    }

    /// <inheritdoc cref="DepthProperty"/>
    public int Depth
    {
        get => GetValue(DepthProperty);
        set => SetValue(DepthProperty, value);
    }

    /// <inheritdoc cref="IsOpenProperty"/>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <inheritdoc cref="IsSelectedProperty"/>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <inheritdoc cref="ModeProperty"/>
    public NavMenuMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <inheritdoc cref="IsContainerCollapsedProperty"/>
    public bool IsContainerCollapsed
    {
        get => GetValue(IsContainerCollapsedProperty);
        set => SetValue(IsContainerCollapsedProperty, value);
    }

    /// <inheritdoc cref="IconTemplateProperty"/>
    public IDataTemplate? IconTemplate
    {
        get => GetValue(IconTemplateProperty);
        set => SetValue(IconTemplateProperty, value);
    }

    /// <inheritdoc cref="ItemTemplateProperty"/>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <inheritdoc cref="RowHeightProperty"/>
    public double? RowHeight
    {
        get => GetValue(RowHeightProperty);
        set => SetValue(RowHeightProperty, value);
    }

    /// <inheritdoc cref="IconSizeProperty"/>
    public double? IconSize
    {
        get => GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    /// <inheritdoc cref="IndentWidthProperty"/>
    public double? IndentWidth
    {
        get => GetValue(IndentWidthProperty);
        set => SetValue(IndentWidthProperty, value);
    }

    /// <inheritdoc cref="FallbackToTextIconProperty"/>
    public bool FallbackToTextIcon
    {
        get => GetValue(FallbackToTextIconProperty);
        set => SetValue(FallbackToTextIconProperty, value);
    }

    /// <summary>项的唯一标识（即数据 Key）。</summary>
    internal string Key => Item?.Key ?? string.Empty;

    /// <summary>展开动画进行中（§9③：动画期间子项不可聚焦）。</summary>
    internal bool IsAnimatingOpen => _isAnimatingOpen;

    #endregion

    #region 属性联动

    private void OnItemChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is IHierarchicalMenuItem oldItem)
        {
            if (oldItem is INotifyPropertyChanged oldNpc)
            {
                oldNpc.PropertyChanged -= OnItemPropertyChanged;
            }
        }
        UnsubscribeCurrentChildrenCollection();

        if (e.NewValue is IHierarchicalMenuItem newItem)
        {
            if (newItem is INotifyPropertyChanged newNpc)
            {
                newNpc.PropertyChanged += OnItemPropertyChanged;
            }
            SubscribeChildrenCollection(newItem.Children);
        }

        ClearChildren();
        UpdatePseudoClasses();
        UpdateIcon();
        UpdateContent();
        // 数据已就绪且处于展开态 → 补建子级（模板可能尚未应用，由 OnApplyTemplate 兜底）
        if (IsOpen) ExpandChildren(animate: false);
        Owner?.NotifyStructureChanged();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(IHierarchicalMenuItem.Title):
                UpdateContent();
                UpdateIcon(); // 折叠态文字兜底图标取标题首字符，标题变化需同步
                break;
            case nameof(IHierarchicalMenuItem.Icon):
                UpdateIcon();
                break;
            case nameof(IHierarchicalMenuItem.IsDisabled):
            case nameof(IHierarchicalMenuItem.IsVisible):
                UpdatePseudoClasses();
                Owner?.NotifyStructureChanged();
                break;
            case nameof(IHierarchicalMenuItem.Children):
                // 集合被整体替换：重订阅 + 重建子级 + 通知扁平化刷新
                UnsubscribeCurrentChildrenCollection();
                SubscribeChildrenCollection(Item?.Children);
                ClearChildren();
                if (IsOpen) ExpandChildren(animate: false);
                Owner?.NotifyStructureChanged();
                break;
        }
        SyncAutomationState();
    }

    private void OnChildrenCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 运行时增删：重建子级 + 通知容器重新扁平化
        ClearChildren();
        if (IsOpen) ExpandChildren(animate: false);
        Owner?.NotifyStructureChanged();
    }

    private void SubscribeChildrenCollection(IReadOnlyList<IHierarchicalMenuItem>? children)
    {
        if (children is INotifyCollectionChanged cc)
        {
            _subscribedChildren = cc;
            cc.CollectionChanged += OnChildrenCollectionChanged;
        }
        else
        {
            _subscribedChildren = null;
        }
    }

    private void UnsubscribeCurrentChildrenCollection()
    {
        if (_subscribedChildren != null)
        {
            _subscribedChildren.CollectionChanged -= OnChildrenCollectionChanged;
            _subscribedChildren = null;
        }
    }

    private void OnModeChanged()
    {
        UpdatePseudoClasses();
        // Vertical → Inline 切换时，已展开项需要补建内联子级
        if (IsOpen && Mode == NavMenuMode.Inline && !IsContainerCollapsed)
        {
            ExpandChildren(animate: false);
        }
        else if (Mode == NavMenuMode.Vertical || IsContainerCollapsed)
        {
            // 子级由飞出面板承载，隐藏内联宿主
            if (_childrenHost != null) _childrenHost.IsVisible = false;
        }
    }

    private void OnContainerCollapsedChanged()
    {
        UpdatePseudoClasses();
        // 折叠态图标策略（无图标项的文字兜底）随折叠态切换重建
        UpdateIcon();
        if (IsContainerCollapsed)
        {
            ClearChildren();
            if (_childrenHost != null) _childrenHost.IsVisible = false;
        }
        else if (IsOpen)
        {
            ExpandChildren(animate: false);
        }
    }

    private void UpdateOpenPseudo()
    {
        UpdatePseudoClasses();
        UpdateArrow();
    }

    #endregion

    #region 伪类

    private void UpdatePseudoClasses()
    {
        var item = Item;
        var hasChildren = item?.HasChildren() ?? false;
        PseudoClasses.Set(":selected", IsSelected);
        PseudoClasses.Set(":has-children", hasChildren);
        PseudoClasses.Set(":leaf", !hasChildren);
        PseudoClasses.Set(":open", IsOpen);
        PseudoClasses.Set(":disabled", item?.IsDisabled ?? false);
        PseudoClasses.Set(":collapsed", IsContainerCollapsed);
        PseudoClasses.Set(":mode-inline", Mode == NavMenuMode.Inline);
        PseudoClasses.Set(":mode-vertical", Mode == NavMenuMode.Vertical);
        SyncAutomationState();
    }

    #endregion

    #region 内部 API（供 AvNavMenu 调用）

    /// <summary>
    /// 设置展开态（容器统一入口）。展开/折叠动画仅在 animate=true（用户交互）时执行；
    /// 初始渲染 / 外部 OpenKeys 替换 / AutoExpandParent 合并均为程序化跳变。
    /// </summary>
    internal void SetOpen(bool open, bool animate)
    {
        if (IsOpen == open) return;
        IsOpen = open;                       // 属性变化 → 伪类 + 箭头
        if (open) ExpandChildren(animate);
        else CollapseChildren(animate);
    }

    /// <summary>同步选中态。</summary>
    internal void SetSelected(bool selected) => IsSelected = selected;

    /// <summary>
    /// 卸载：解除数据订阅、递归清理子级、断开 Owner 引用。
    /// </summary>
    internal void Detach()
    {
        if (Item is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged -= OnItemPropertyChanged;
        }
        UnsubscribeCurrentChildrenCollection();
        ClearChildren();
        Owner?.UnregisterItem(this);
        Owner = null;
        ParentItem = null;
    }

    #endregion
}
