using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Av.NavMenu.Models;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenuItem：菜单项容器控件（呈现层），由 <see cref="AvTopMenu"/> 创建，
/// 负责渲染图标/标题/展开箭头并驱动伪类。一级项（IsRoot=true）与弹出面板内子级项（IsRoot=false）复用同一控件。
/// </summary>
public partial class AvTopMenuItem : TemplatedControl
{
    #region StyledProperty 声明

    /// <summary>数据项（IHierarchicalMenuItem）。</summary>
    public static readonly StyledProperty<IHierarchicalMenuItem?> ItemProperty =
        AvaloniaProperty.Register<AvTopMenuItem, IHierarchicalMenuItem?>(nameof(Item));

    /// <summary>层级深度（根为 0），用于级联弹出定位语义。</summary>
    public static readonly StyledProperty<int> DepthProperty =
        AvaloniaProperty.Register<AvTopMenuItem, int>(nameof(Depth));

    /// <summary>是否一级项（水平菜单栏内；false = 弹出面板内子级项）。</summary>
    public static readonly StyledProperty<bool> IsRootProperty =
        AvaloniaProperty.Register<AvTopMenuItem, bool>(nameof(IsRoot));

    /// <summary>子菜单弹出是否打开中（:open 伪类 + 箭头旋转）。</summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AvTopMenuItem, bool>(nameof(IsOpen));

    /// <summary>是否选中（Key 与容器 SelectedKey 一致）。</summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<AvTopMenuItem, bool>(nameof(IsSelected));

    /// <summary>行高（null 表示跟随令牌 Av.Double.TopMenu.Item.Height）。</summary>
    public static readonly StyledProperty<double?> RowHeightProperty =
        AvaloniaProperty.Register<AvTopMenuItem, double?>(nameof(RowHeight));

    /// <summary>图标尺寸（null 表示跟随令牌 Av.Double.TopMenu.Item.IconSize）。</summary>
    public static readonly StyledProperty<double?> IconSizeProperty =
        AvaloniaProperty.Register<AvTopMenuItem, double?>(nameof(IconSize));

    #endregion

    #region 内部状态

    /// <summary>所属菜单（用于选中/展开/弹出回调；弹出面板中的项不在菜单可视树内，需直接回调）。</summary>
    internal AvTopMenu? Owner { get; set; }

    // 模板 PART 缓存
    private Border? _itemRoot;
    private ContentPresenter? _iconPresenter;
    private ContentPresenter? _titlePresenter;
    private Path? _arrow;

    // 数据订阅
    private INotifyCollectionChanged? _subscribedChildren;

    #endregion

    static AvTopMenuItem()
    {
        ItemProperty.Changed.AddClassHandler<AvTopMenuItem>((o, e) => o.OnItemChanged(e));
        DepthProperty.Changed.AddClassHandler<AvTopMenuItem>((o, _) => o.UpdatePseudoClasses());
        IsRootProperty.Changed.AddClassHandler<AvTopMenuItem>((o, _) => o.UpdatePseudoClasses());
        IsOpenProperty.Changed.AddClassHandler<AvTopMenuItem>((o, _) => o.OnOpenChanged());
        IsSelectedProperty.Changed.AddClassHandler<AvTopMenuItem>((o, _) => o.UpdatePseudoClasses());
        RowHeightProperty.Changed.AddClassHandler<AvTopMenuItem>((o, _) => o.UpdatePseudoClasses());
        IconSizeProperty.Changed.AddClassHandler<AvTopMenuItem>((o, _) => o.UpdatePseudoClasses());
    }

    /// <summary>
    /// 初始化 <see cref="AvTopMenuItem"/> 实例并刷新伪类。
    /// </summary>
    public AvTopMenuItem()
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

    /// <inheritdoc cref="IsRootProperty"/>
    public bool IsRoot
    {
        get => GetValue(IsRootProperty);
        set => SetValue(IsRootProperty, value);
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

    /// <summary>项的唯一标识（即数据 Key）。</summary>
    internal string Key => Item?.Key ?? string.Empty;

    #endregion

    #region 属性联动

    private void OnItemChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is IHierarchicalMenuItem oldItem && oldItem is INotifyPropertyChanged oldNpc)
        {
            oldNpc.PropertyChanged -= OnItemPropertyChanged;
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

        UpdatePseudoClasses();
        UpdateIcon();
        UpdateContent();
        Owner?.NotifyStructureChanged();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(IHierarchicalMenuItem.Title):
                UpdateContent();
                break;
            case nameof(IHierarchicalMenuItem.Icon):
                UpdateIcon();
                break;
            case nameof(IHierarchicalMenuItem.IsDisabled):
            case nameof(IHierarchicalMenuItem.IsVisible):
                // 可见性直接作用于控件；禁用/隐藏变化通知容器刷新（含打开面板的原地重建）
                IsVisible = Item?.IsVisible ?? true;
                UpdatePseudoClasses();
                Owner?.NotifyItemVisualChanged(this);
                break;
            case nameof(IHierarchicalMenuItem.Children):
                // 集合被整体替换：重订阅 + 通知容器（打开面板原地重建）
                UnsubscribeCurrentChildrenCollection();
                SubscribeChildrenCollection(Item?.Children);
                Owner?.OnItemChildrenChanged(this);
                break;
        }
        SyncAutomationState();
    }

    private void OnChildrenCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 运行时增删：通知容器（打开面板原地重建 + 扁平化刷新）
        Owner?.OnItemChildrenChanged(this);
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

    private void OnOpenChanged()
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
        PseudoClasses.Set(":root", IsRoot);
        PseudoClasses.Set(":sub", !IsRoot);
        PseudoClasses.Set(":selected", IsSelected);
        PseudoClasses.Set(":has-children", hasChildren);
        PseudoClasses.Set(":leaf", !hasChildren);
        PseudoClasses.Set(":open", IsOpen);
        PseudoClasses.Set(":disabled", item?.IsDisabled ?? false);
        SyncAutomationState();
    }

    #endregion

    #region 内部 API（供 AvTopMenu 调用）

    /// <summary>设置弹出打开态（容器统一入口；弹出面板打开/关闭由容器管理）。</summary>
    internal void SetOpen(bool open, bool animate)
    {
        if (IsOpen == open) return;
        IsOpen = open; // 属性变化 → 伪类 + 箭头
    }

    /// <summary>同步选中态。</summary>
    internal void SetSelected(bool selected) => IsSelected = selected;

    /// <summary>卸载：解除数据订阅、断开 Owner 引用。</summary>
    internal void Detach()
    {
        if (Item is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged -= OnItemPropertyChanged;
        }
        UnsubscribeCurrentChildrenCollection();
        Owner?.UnregisterItem(this);
        Owner = null;
    }

    #endregion
}
