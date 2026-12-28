using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.NavMenu.Models;
using Av.NavMenu.Services;
using Av.TopMenu.Enums;

namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenu：顶部水平导航菜单控件（继承 TemplatedControl）。
/// 一级项水平排列，带子级的一级项通过 Popup 弹出面板展示子菜单（Trigger=Hover 悬停 / Trigger=Click 点击），
/// 子菜单支持多级级联。数据模型（<see cref="IHierarchicalMenuItem"/>）与扁平化服务（<see cref="MenuFlattener"/>）
/// 全部复用 Av.NavMenu 程序集。样式走 DynamicResource 支持主题热切换。
/// </summary>
public partial class AvTopMenu : TemplatedControl
{
    #region StyledProperty 声明

    /// <summary>层级菜单数据源（根集合）。为 null 或空时显示空容器（HasItems=false）。</summary>
    public static readonly StyledProperty<IEnumerable<IHierarchicalMenuItem>?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvTopMenu, IEnumerable<IHierarchicalMenuItem>?>(nameof(ItemsSource));

    /// <summary>当前选中项的唯一标识。指向不可见键时按 §12.5 边界规则回退。</summary>
    public static readonly StyledProperty<string?> SelectedKeyProperty =
        AvaloniaProperty.Register<AvTopMenu, string?>(nameof(SelectedKey), null, false, BindingMode.TwoWay);

    /// <summary>弹出链的 Key 集合（单一链：根 → 最深层路径）。内部维护 HashSet；用户展开/折叠时写回；外部变更时全量替换并重建弹出链。</summary>
    public static readonly StyledProperty<IEnumerable<string>?> OpenKeysProperty =
        AvaloniaProperty.Register<AvTopMenu, IEnumerable<string>?>(
            nameof(OpenKeys), null, false, BindingMode.TwoWay, null, CoerceOpenKeys);

    /// <summary>菜单明暗主题：Auto 跟随全局；Light/Dark 强制覆盖（仅作用于菜单自身表面）。类型复用 Av.NavMenu 的 NavigationThemeMode。</summary>
    /// <remarks>避坑：Avalonia 12 基类已占用 Control.Theme，故命名 ThemeMode（文档 §2.1）。</remarks>
    public static readonly StyledProperty<NavigationThemeMode> ThemeModeProperty =
        AvaloniaProperty.Register<AvTopMenu, NavigationThemeMode>(nameof(ThemeMode), NavigationThemeMode.Auto);

    /// <summary>一级菜单展开触发方式：Hover 悬停（默认）/ Click 点击。</summary>
    public static readonly StyledProperty<TopMenuTrigger> TriggerProperty =
        AvaloniaProperty.Register<AvTopMenu, TopMenuTrigger>(nameof(Trigger), TopMenuTrigger.Hover);

    /// <summary>程序化选中深层节点时是否自动打开其全部祖先的子菜单弹出（把祖先 Key 并入 OpenKeys 并重建弹出链）。</summary>
    public static readonly StyledProperty<bool> AutoExpandParentProperty =
        AvaloniaProperty.Register<AvTopMenu, bool>(nameof(AutoExpandParent), true);

    #endregion

    #region DirectProperty 声明

    /// <summary>ItemsSource 非空且含至少一个可见项。</summary>
    public static readonly DirectProperty<AvTopMenu, bool> HasItemsProperty =
        AvaloniaProperty.RegisterDirect<AvTopMenu, bool>(nameof(HasItems), o => o.HasItems);

    /// <summary>由 SelectedKey 反查到的原始数据项；无效键时为 null。</summary>
    public static readonly DirectProperty<AvTopMenu, IHierarchicalMenuItem?> SelectedItemProperty =
        AvaloniaProperty.RegisterDirect<AvTopMenu, IHierarchicalMenuItem?>(nameof(SelectedItem), o => o.SelectedItem);

    #endregion

    #region 路由事件声明

    /// <summary>选中项变化后触发（含初始化为 null 的场景）。事件参数复用 Av.NavMenu.Events。</summary>
    public static readonly RoutedEvent<NavMenuSelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<AvTopMenu, NavMenuSelectionChangedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Bubble);

    /// <summary>弹出链集合变化后触发。携带新增/移除的 Key 列表（程序化整集合替换时按 diff 计算）。</summary>
    public static readonly RoutedEvent<NavMenuOpenKeysChangedEventArgs> OpenKeysChangedEvent =
        RoutedEvent.Register<AvTopMenu, NavMenuOpenKeysChangedEventArgs>(nameof(OpenKeysChanged), RoutingStrategies.Bubble);

    /// <summary>某父项子菜单弹出打开后触发（含程序化打开）。</summary>
    public static readonly RoutedEvent<NavMenuSubMenuEventArgs> SubMenuOpenedEvent =
        RoutedEvent.Register<AvTopMenu, NavMenuSubMenuEventArgs>(nameof(SubMenuOpened), RoutingStrategies.Bubble);

    /// <summary>某父项子菜单弹出关闭后触发。</summary>
    public static readonly RoutedEvent<NavMenuSubMenuEventArgs> SubMenuClosedEvent =
        RoutedEvent.Register<AvTopMenu, NavMenuSubMenuEventArgs>(nameof(SubMenuClosed), RoutingStrategies.Bubble);

    #endregion

    static AvTopMenu()
    {
        ItemsSourceProperty.Changed.AddClassHandler<AvTopMenu>((o, _) => o.OnItemsSourceChanged());
        SelectedKeyProperty.Changed.AddClassHandler<AvTopMenu>((o, e) => o.OnSelectedKeyChanged(e));
        OpenKeysProperty.Changed.AddClassHandler<AvTopMenu>((o, e) => o.OnOpenKeysChanged(e));
        ThemeModeProperty.Changed.AddClassHandler<AvTopMenu>((o, _) => o.OnThemeModeChanged());
        TriggerProperty.Changed.AddClassHandler<AvTopMenu>((o, _) => o.UpdatePseudoClasses());
    }

    /// <summary>
    /// 初始化 <see cref="AvTopMenu"/> 实例，订阅主题变化与菜单键盘/焦点事件，并刷新主题模式与伪类。
    /// </summary>
    public AvTopMenu()
    {
        // 全局主题变体变化 → Auto 模式重新解析明暗
        ActualThemeVariantChanged += OnActualThemeVariantChanged;

        // 键盘协议：根级方向键导航不跳出菜单（事件从聚焦项冒泡）
        AddHandler(KeyDownEvent, OnMenuKeyDown, RoutingStrategies.Bubble);

        // 焦点链：Tab 进入菜单时落在当前选中项（§9.1）
        AddHandler(GotFocusEvent, OnMenuGotFocus, RoutingStrategies.Bubble);

        AutomationProperties.SetName(this, "顶部导航");
        ResolveThemeMode();
        UpdatePseudoClasses();
    }

    #region 路由事件访问器

    /// <inheritdoc cref="SelectionChangedEvent"/>
    public event EventHandler<NavMenuSelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <inheritdoc cref="OpenKeysChangedEvent"/>
    public event EventHandler<NavMenuOpenKeysChangedEventArgs>? OpenKeysChanged
    {
        add => AddHandler(OpenKeysChangedEvent, value);
        remove => RemoveHandler(OpenKeysChangedEvent, value);
    }

    /// <inheritdoc cref="SubMenuOpenedEvent"/>
    public event EventHandler<NavMenuSubMenuEventArgs>? SubMenuOpened
    {
        add => AddHandler(SubMenuOpenedEvent, value);
        remove => RemoveHandler(SubMenuOpenedEvent, value);
    }

    /// <inheritdoc cref="SubMenuClosedEvent"/>
    public event EventHandler<NavMenuSubMenuEventArgs>? SubMenuClosed
    {
        add => AddHandler(SubMenuClosedEvent, value);
        remove => RemoveHandler(SubMenuClosedEvent, value);
    }

    #endregion

    #region 内部状态

    /// <summary>弹出链 Key 集合的单一事实来源（单一链不变量，§12.1）。</summary>
    private readonly HashSet<string> _openKeys = new(StringComparer.Ordinal);

    /// <summary>Coerce 结果缓存：内容未变化时复用同一实例，保证 TwoWay 绑定收敛。</summary>
    private HashSet<string>? _openKeysCoerceCache;

    /// <summary>当前可见扁平列表（选中反查 / HasItems 判定，§11）。</summary>
    private IReadOnlyList<FlatMenuItem> _flat = Array.Empty<FlatMenuItem>();

    /// <summary>一级项控件列表。</summary>
    private readonly List<AvTopMenuItem> _rootItems = new();

    /// <summary>Key → 项控件映射（重复 Key 以首个为准）。</summary>
    private readonly Dictionary<string, AvTopMenuItem> _keyToItem = new(StringComparer.Ordinal);

    // TwoWay 回环防护（§11 复用 NavMenu §12.4 协议）
    private bool _isSyncingOpenKeys;
    private bool _applyingSelection;
    private bool _suppressOpenKeyCleanup;

    // 选中事件来源（内部写入前置位）
    private NavMenuSelectionSource _pendingSelectionSource = NavMenuSelectionSource.Programmatic;

    // DirectProperty 后备字段
    private bool _hasItems;
    private IHierarchicalMenuItem? _selectedItem;

    // 根级键盘焦点
    private int _rootFocusIndex = -1;

    // ThemeMode 解析结果
    private NavigationThemeMode _resolvedThemeMode = NavigationThemeMode.Auto;

    #endregion

    #region 伪类

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":trigger-hover", Trigger == TopMenuTrigger.Hover);
        PseudoClasses.Set(":trigger-click", Trigger == TopMenuTrigger.Click);
        PseudoClasses.Set(":theme-light", _resolvedThemeMode == NavigationThemeMode.Light);
        PseudoClasses.Set(":theme-dark", _resolvedThemeMode == NavigationThemeMode.Dark);
        PseudoClasses.Set(":has-items", _hasItems);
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

    private void RaiseOpenKeysChanged(IReadOnlyList<string> added, IReadOnlyList<string> removed)
    {
        if (added.Count == 0 && removed.Count == 0) return;
        RaiseEvent(new NavMenuOpenKeysChangedEventArgs(added, removed)
        {
            RoutedEvent = OpenKeysChangedEvent,
            Source = this,
        });
    }

    internal void RaiseSubMenuOpened(IHierarchicalMenuItem item)
    {
        RaiseEvent(new NavMenuSubMenuEventArgs(item.Key, item)
        {
            RoutedEvent = SubMenuOpenedEvent,
            Source = this,
        });
    }

    internal void RaiseSubMenuClosed(IHierarchicalMenuItem item)
    {
        RaiseEvent(new NavMenuSubMenuEventArgs(item.Key, item)
        {
            RoutedEvent = SubMenuClosedEvent,
            Source = this,
        });
    }

    #endregion

    #region OpenKeys 归一化（Coerce）

    /// <summary>
    /// OpenKeys 归一化：null→空集合；无效 Key（树中不存在）忽略；单一链约束——首个根级 Key 为链根，
    /// 仅保留其路径上的子孙 Key，其余根级 Key 忽略并输出 Debug 警告（§12.1 / Q3）。
    /// 内部写回与外部替换都经过此 Coerce（防 TwoWay 回环由 _isSyncingOpenKeys 承担）。
    /// </summary>
    private static IEnumerable<string>? CoerceOpenKeys(AvaloniaObject sender, IEnumerable<string>? value)
    {
        var owner = (AvTopMenu)sender;
        var set = new HashSet<string>(StringComparer.Ordinal);
        if (value == null) return set;

        string? chainRoot = null;
        HashSet<string>? descendants = null;
        foreach (var key in value)
        {
            if (key == null) continue;
            // 树尚未就绪时不拦截（ItemsSource 通常先于 OpenKeys 设置）
            if (owner.ItemsSource != null && MenuFlattener.FindNode(owner.ItemsSource, key) == null) continue;

            if (owner.ItemsSource != null && IsRootKey(owner, key))
            {
                if (chainRoot == null)
                {
                    chainRoot = key;
                    descendants = CollectDescendantKeys(owner, key);
                    set.Add(key);
                }
                else
                {
                    Debug.WriteLine($"[AvTopMenu] 单一弹出链约束：根级 Key '{key}' 被忽略（已存在链根 '{chainRoot}'）。");
                }
                continue;
            }

            // 非根级 Key：仅保留链根路径上的子孙（链根未确定时先放行，树就绪后由 OnOpenKeysChanged 收敛）
            if (chainRoot == null || (descendants != null && descendants.Contains(key)))
            {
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

    private static bool IsRootKey(AvTopMenu owner, string key)
    {
        foreach (var root in owner._rootItems)
        {
            if (string.Equals(root.Key, key, StringComparison.Ordinal)) return true;
        }
        return false;
    }

    /// <summary>收集指定根级 Key 的全部子孙 Key（前序遍历性质：紧随其后的深度更大连续段）。</summary>
    private static HashSet<string> CollectDescendantKeys(AvTopMenu owner, string rootKey)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        var flatAll = MenuFlattener.FlattenAll(owner.ItemsSource);
        if (flatAll.Count == 0) return result;

        int index = -1;
        for (int i = 0; i < flatAll.Count; i++)
        {
            if (string.Equals(flatAll[i].Key, rootKey, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }
        if (index < 0) return result;

        var baseDepth = flatAll[index].Depth;
        for (int i = index + 1; i < flatAll.Count; i++)
        {
            if (flatAll[i].Depth <= baseDepth) break;
            result.Add(flatAll[i].Key);
        }
        return result;
    }

    #endregion
}
