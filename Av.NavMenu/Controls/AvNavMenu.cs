using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.NavMenu.Models;
using Av.NavMenu.Services;

namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenu：侧边栏多级导航菜单控件（继承 TemplatedControl）。
/// 接收层级数据源（<see cref="IHierarchicalMenuItem"/>），提供选中态、展开态、
/// 折叠（图标条）、Inline/Vertical 两种子菜单交互模式，全部样式走 DynamicResource 支持主题热切换。
/// </summary>
public partial class AvNavMenu : TemplatedControl
{
    #region StyledProperty 声明

    /// <summary>层级菜单数据源（根集合）。为 null 或空时显示空容器（HasItems=false）。</summary>
    public static readonly StyledProperty<IEnumerable<IHierarchicalMenuItem>?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvNavMenu, IEnumerable<IHierarchicalMenuItem>?>(nameof(ItemsSource));

    /// <summary>当前选中项的唯一标识。指向不存在的键时回退为 null（见 §12 边界规则）。</summary>
    public static readonly StyledProperty<string?> SelectedKeyProperty =
        AvaloniaProperty.Register<AvNavMenu, string?>(nameof(SelectedKey), null, false, BindingMode.TwoWay);

    /// <summary>展开节点的 Key 集合。内部维护 HashSet&lt;string&gt;；用户展开/折叠时写回；外部变更时全量替换并重新展平。</summary>
    public static readonly StyledProperty<IEnumerable<string>?> OpenKeysProperty =
        AvaloniaProperty.Register<AvNavMenu, IEnumerable<string>?>(
            nameof(OpenKeys), null, false, BindingMode.TwoWay, null, CoerceOpenKeys);

    /// <summary>是否折叠为图标条。切换触发 MenuCollapsedChanged。</summary>
    public static readonly StyledProperty<bool> IsCollapsedProperty =
        AvaloniaProperty.Register<AvNavMenu, bool>(nameof(IsCollapsed), false, false, BindingMode.TwoWay);

    /// <summary>子菜单交互模式：Inline 点击内联展开（Height 动画）/ Vertical 悬停飞出（Popup）。</summary>
    public static readonly StyledProperty<NavMenuMode> ModeProperty =
        AvaloniaProperty.Register<AvNavMenu, NavMenuMode>(nameof(Mode), NavMenuMode.Inline);

    /// <summary>菜单明暗主题：Auto 跟随全局；Light/Dark 强制覆盖（仅作用于菜单自身表面）。</summary>
    /// <remarks>避坑：Avalonia 12 基类已占用 Control.Theme，故命名 ThemeMode（§2.1）。</remarks>
    public static readonly StyledProperty<NavigationThemeMode> ThemeModeProperty =
        AvaloniaProperty.Register<AvNavMenu, NavigationThemeMode>(nameof(ThemeMode), NavigationThemeMode.Auto);

    /// <summary>折叠态宽度（图标条）。IsCollapsed=true 时通过 :collapsed 样式 Setter 应用。</summary>
    public static readonly StyledProperty<double> CollapsedWidthProperty =
        AvaloniaProperty.Register<AvNavMenu, double>(nameof(CollapsedWidth), 64);

    /// <summary>菜单项行高。null 表示跟随令牌 Av.Double.NavMenu.Item.Height(40)；显式设置则覆盖（透传给所有项）。</summary>
    public static readonly StyledProperty<double?> ItemHeightProperty =
        AvaloniaProperty.Register<AvNavMenu, double?>(nameof(ItemHeight));

    /// <summary>菜单项图标尺寸。null 表示跟随令牌 Av.Double.NavMenu.Item.IconSize(16)。</summary>
    public static readonly StyledProperty<double?> IconSizeProperty =
        AvaloniaProperty.Register<AvNavMenu, double?>(nameof(IconSize));

    /// <summary>子级每层缩进宽度（像素）。第 N 层项左侧缩进 IndentWidth × N。</summary>
    public static readonly StyledProperty<double> IndentWidthProperty =
        AvaloniaProperty.Register<AvNavMenu, double>(nameof(IndentWidth), 20);

    /// <summary>选中深层节点时是否自动展开其全部祖先（把祖先 Key 并入 OpenKeys）。</summary>
    public static readonly StyledProperty<bool> AutoExpandParentProperty =
        AvaloniaProperty.Register<AvNavMenu, bool>(nameof(AutoExpandParent), true);

    /// <summary>头部内容槽（Logo/标题/用户信息）。非空时显示，触发 :has-header 伪类。</summary>
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<AvNavMenu, object?>(nameof(Header));

    /// <summary>是否显示底部折叠/展开开关按钮（PART_CollapseToggle）。</summary>
    public static readonly StyledProperty<bool> ShowCollapseToggleProperty =
        AvaloniaProperty.Register<AvNavMenu, bool>(nameof(ShowCollapseToggle), true);

    /// <summary>自定义菜单项内容模板（替代默认「图标 + 标题 + 箭头」三件套）。DataContext 为 IHierarchicalMenuItem。</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<AvNavMenu, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>自定义图标渲染模板。DataContext 为 IHierarchicalMenuItem.Icon。</summary>
    public static readonly StyledProperty<IDataTemplate?> IconTemplateProperty =
        AvaloniaProperty.Register<AvNavMenu, IDataTemplate?>(nameof(IconTemplate));

    /// <summary>
    /// 无图标项在折叠态（图标条）是否以**标题首字符**充当放大图标。
    /// 折叠态标题不可见，未配置图标的项会整列空白、无法辨识（§13.3）；默认 true 用文字兜底，显式置 false 关闭。
    /// </summary>
    public static readonly StyledProperty<bool> FallbackToTextIconProperty =
        AvaloniaProperty.Register<AvNavMenu, bool>(nameof(FallbackToTextIcon), true);

    #endregion

    #region DirectProperty 声明

    /// <summary>ItemsSource 非空且含至少一个可见项。</summary>
    public static readonly DirectProperty<AvNavMenu, bool> HasItemsProperty =
        AvaloniaProperty.RegisterDirect<AvNavMenu, bool>(nameof(HasItems), o => o.HasItems);

    /// <summary>由 SelectedKey 反查到的原始数据项；无效键时为 null。</summary>
    public static readonly DirectProperty<AvNavMenu, IHierarchicalMenuItem?> SelectedItemProperty =
        AvaloniaProperty.RegisterDirect<AvNavMenu, IHierarchicalMenuItem?>(nameof(SelectedItem), o => o.SelectedItem);

    #endregion

    #region 路由事件声明

    /// <summary>选中项变化后触发（含初始化为 null 的场景）。</summary>
    public static readonly RoutedEvent<NavMenuSelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<AvNavMenu, NavMenuSelectionChangedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Bubble);

    /// <summary>IsCollapsed 切换后触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MenuCollapsedChangedEvent =
        RoutedEvent.Register<AvNavMenu, RoutedEventArgs>(nameof(MenuCollapsedChanged), RoutingStrategies.Bubble);

    /// <summary>展开集合变化后触发。携带新增/移除的 Key 列表（程序化整集合替换时按 diff 计算）。</summary>
    public static readonly RoutedEvent<NavMenuOpenKeysChangedEventArgs> OpenKeysChangedEvent =
        RoutedEvent.Register<AvNavMenu, NavMenuOpenKeysChangedEventArgs>(nameof(OpenKeysChanged), RoutingStrategies.Bubble);

    /// <summary>某父项子菜单展开后触发（Inline 展开动画开始 / Vertical 飞出打开）。</summary>
    public static readonly RoutedEvent<NavMenuSubMenuEventArgs> SubMenuExpandedEvent =
        RoutedEvent.Register<AvNavMenu, NavMenuSubMenuEventArgs>(nameof(SubMenuExpanded), RoutingStrategies.Bubble);

    /// <summary>某父项子菜单折叠后触发。</summary>
    public static readonly RoutedEvent<NavMenuSubMenuEventArgs> SubMenuCollapsedEvent =
        RoutedEvent.Register<AvNavMenu, NavMenuSubMenuEventArgs>(nameof(SubMenuCollapsed), RoutingStrategies.Bubble);

    #endregion

    static AvNavMenu()
    {
        ItemsSourceProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.OnItemsSourceChanged());
        SelectedKeyProperty.Changed.AddClassHandler<AvNavMenu>((o, e) => o.OnSelectedKeyChanged(e));
        OpenKeysProperty.Changed.AddClassHandler<AvNavMenu>((o, e) => o.OnOpenKeysChanged(e));
        IsCollapsedProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.OnIsCollapsedChanged());
        ModeProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.OnModeChanged());
        ThemeModeProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.OnThemeModeChanged());
        HeaderProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.UpdatePseudoClasses());
        ShowCollapseToggleProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.UpdatePseudoClasses());
        ItemHeightProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.PropagateVisualProps());
        IconSizeProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.PropagateVisualProps());
        IndentWidthProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.PropagateVisualProps());
        ItemTemplateProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.PropagateVisualProps());
        IconTemplateProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.PropagateVisualProps());
        FallbackToTextIconProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.PropagateVisualProps());
        CollapsedWidthProperty.Changed.AddClassHandler<AvNavMenu>((o, _) => o.UpdateWidth());
        WidthProperty.Changed.AddClassHandler<AvNavMenu>((o, e) => o.OnWidthChanged(e));
    }

    /// <summary>
    /// 初始化 <see cref="AvNavMenu"/> 实例，订阅主题变化与菜单键盘/焦点事件，并刷新主题模式与宽度。
    /// </summary>
    public AvNavMenu()
    {
        // 全局主题变体变化 → Auto 模式重新解析明暗
        ActualThemeVariantChanged += OnActualThemeVariantChanged;

        // 键盘协议：菜单内方向键导航不跳出菜单（事件从聚焦项冒泡）
        AddHandler(KeyDownEvent, OnMenuKeyDown, RoutingStrategies.Bubble);

        // 焦点链：Tab 进入菜单时落在当前选中项（§9.1）
        AddHandler(GotFocusEvent, OnMenuGotFocus, RoutingStrategies.Bubble);

        AutomationProperties.SetName(this, "导航菜单");
        ResolveThemeMode();
        UpdatePseudoClasses();
        UpdateWidth();
    }

    #region 路由事件访问器

    /// <inheritdoc cref="SelectionChangedEvent"/>
    public event EventHandler<NavMenuSelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <inheritdoc cref="MenuCollapsedChangedEvent"/>
    public event EventHandler<RoutedEventArgs>? MenuCollapsedChanged
    {
        add => AddHandler(MenuCollapsedChangedEvent, value);
        remove => RemoveHandler(MenuCollapsedChangedEvent, value);
    }

    /// <inheritdoc cref="OpenKeysChangedEvent"/>
    public event EventHandler<NavMenuOpenKeysChangedEventArgs>? OpenKeysChanged
    {
        add => AddHandler(OpenKeysChangedEvent, value);
        remove => RemoveHandler(OpenKeysChangedEvent, value);
    }

    /// <inheritdoc cref="SubMenuExpandedEvent"/>
    public event EventHandler<NavMenuSubMenuEventArgs>? SubMenuExpanded
    {
        add => AddHandler(SubMenuExpandedEvent, value);
        remove => RemoveHandler(SubMenuExpandedEvent, value);
    }

    /// <inheritdoc cref="SubMenuCollapsedEvent"/>
    public event EventHandler<NavMenuSubMenuEventArgs>? SubMenuCollapsed
    {
        add => AddHandler(SubMenuCollapsedEvent, value);
        remove => RemoveHandler(SubMenuCollapsedEvent, value);
    }

    #endregion

    #region 内部状态

    /// <summary>展开集合的单一事实来源（§12.4）。</summary>
    private readonly HashSet<string> _openKeys = new(StringComparer.Ordinal);

    /// <summary>Coerce 结果缓存：内容未变化时复用同一实例，保证 TwoWay 绑定收敛。</summary>
    private HashSet<string>? _openKeysCoerceCache;

    /// <summary>当前可见扁平列表（渲染/反查/键盘共用）。</summary>
    private IReadOnlyList<FlatMenuItem> _flat = Array.Empty<FlatMenuItem>();

    /// <summary>顶层项控件（递归子级挂在各项内）。</summary>
    private readonly List<AvNavMenuItem> _rootItems = new();

    /// <summary>Key → 项控件映射（重复 Key 以首个为准）。</summary>
    private readonly Dictionary<string, AvNavMenuItem> _keyToItem = new(StringComparer.Ordinal);

    // TwoWay 回环防护（§12.4）
    private bool _isSyncingOpenKeys;
    private bool _applyingSelection;

    // 选中事件来源（内部写入前置位）
    private NavMenuSelectionSource _pendingSelectionSource = NavMenuSelectionSource.Programmatic;

    // DirectProperty 后备字段
    private bool _hasItems;
    private IHierarchicalMenuItem? _selectedItem;

    // 键盘焦点
    private string? _focusedKey;
    private int _focusIndex = -1;

    // ThemeMode 解析结果
    private NavigationThemeMode _resolvedThemeMode = NavigationThemeMode.Auto;

    #endregion

    #region 伪类

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":mode-inline", Mode == NavMenuMode.Inline);
        PseudoClasses.Set(":mode-vertical", Mode == NavMenuMode.Vertical);
        PseudoClasses.Set(":collapsed", IsCollapsed);
        PseudoClasses.Set(":has-header", Header != null);
        PseudoClasses.Set(":has-items", _hasItems);
        PseudoClasses.Set(":show-collapse-toggle", ShowCollapseToggle);
        PseudoClasses.Set(":theme-light", _resolvedThemeMode == NavigationThemeMode.Light);
        PseudoClasses.Set(":theme-dark", _resolvedThemeMode == NavigationThemeMode.Dark);
    }

    private void OnThemeModeChanged()
    {
        ResolveThemeMode();
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs e)
    {
        if (ThemeMode == NavigationThemeMode.Auto)
        {
            ResolveThemeMode();
        }
    }

    /// <summary>
    /// ThemeMode 解析：Auto 跟随全局主题变体；Light/Dark 直接置位（§3.2）。
    /// </summary>
    private void ResolveThemeMode()
    {
        var mode = ThemeMode;
        if (mode == NavigationThemeMode.Auto)
        {
            var variant = ActualThemeVariant ?? ThemeVariant.Default;
            _resolvedThemeMode = variant == ThemeVariant.Dark ? NavigationThemeMode.Dark : NavigationThemeMode.Light;
        }
        else
        {
            _resolvedThemeMode = mode;
        }
        UpdatePseudoClasses();
    }

    #endregion

    #region DirectProperty 更新

    private void UpdateHasItems()
    {
        var value = _flat.Count > 0;
        if (value == _hasItems) return;
        var old = _hasItems;
        _hasItems = value;
        RaisePropertyChanged(HasItemsProperty, old, value);
        PseudoClasses.Set(":has-items", value);
    }

    private void UpdateSelectedItem(IHierarchicalMenuItem? value)
    {
        if (ReferenceEquals(_selectedItem, value)) return;
        var old = _selectedItem;
        _selectedItem = value;
        RaisePropertyChanged(SelectedItemProperty, old, value);
    }

    #endregion

    #region 事件触发

    private void RaiseSelectionChanged(string? oldKey, string? newKey, IHierarchicalMenuItem? selectedItem, NavMenuSelectionSource source)
    {
        RaiseEvent(new NavMenuSelectionChangedEventArgs(oldKey, newKey, selectedItem, source)
        {
            RoutedEvent = SelectionChangedEvent,
        });
    }

    private void RaiseMenuCollapsedChanged()
    {
        RaiseEvent(new RoutedEventArgs { RoutedEvent = MenuCollapsedChangedEvent, Source = this });
    }

    private void RaiseOpenKeysChanged(IReadOnlyList<string> added, IReadOnlyList<string> removed)
    {
        if (added.Count == 0 && removed.Count == 0) return;
        RaiseEvent(new NavMenuOpenKeysChangedEventArgs(added, removed)
        {
            RoutedEvent = OpenKeysChangedEvent,
            Source = this,
        });
    }

    internal void RaiseSubMenuExpanded(IHierarchicalMenuItem item)
    {
        RaiseEvent(new NavMenuSubMenuEventArgs(item.Key, item)
        {
            RoutedEvent = SubMenuExpandedEvent,
            Source = this,
        });
    }

    internal void RaiseSubMenuCollapsed(IHierarchicalMenuItem? item)
    {
        if (item == null) return;
        RaiseEvent(new NavMenuSubMenuEventArgs(item.Key, item)
        {
            RoutedEvent = SubMenuCollapsedEvent,
            Source = this,
        });
    }

    #endregion

    #region OpenKeys 归一化（Coerce）

    /// <summary>
    /// OpenKeys 归一化：null→空集合；无效 Key（树中不存在）忽略（§12.5 ⑥）。
    /// 内部写回与外部替换都经过此 Coerce（防 TwoWay 回环由 _isSyncingOpenKeys 承担）。
    /// </summary>
    private static IEnumerable<string>? CoerceOpenKeys(AvaloniaObject sender, IEnumerable<string>? value)
    {
        var owner = (AvNavMenu)sender;
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (value != null)
        {
            foreach (var key in value)
            {
                if (key == null) continue;
                // 树尚未就绪时不拦截（ItemsSource 通常先于 OpenKeys 设置）
                if (owner.ItemsSource != null && MenuFlattener.FindNode(owner.ItemsSource, key) == null) continue;
                set.Add(key);
            }
        }
        // 内容未变化时复用缓存实例：每次返回新实例会破坏 TwoWay 绑定
        // "同引用不重推"的收敛机制，导致目标↔源无限回环（StackOverflow）
        if (owner._openKeysCoerceCache is { } cache && cache.SetEquals(set))
        {
            return cache;
        }
        owner._openKeysCoerceCache = set;
        return set;
    }

    #endregion
}
