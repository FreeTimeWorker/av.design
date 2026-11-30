using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvMenuItemsControl：菜单递归 ItemsControl（见 Av.Dropdown.md §12）。
/// <para>职责：</para>
/// <para>① 呈现预处理：按 <see cref="Av.Dropdown.Models.IMenuItem.GroupName"/> 相邻分组自动插入分组头与组间分隔线（§12.2）；</para>
/// <para>② 内置默认 ItemTemplate：<see cref="Av.Dropdown.Models.IMenuItem"/> → <see cref="AvMenuItem"/> 包装、<see cref="GroupHeaderItem"/> → 分组头、其他对象 → ToString 兜底（§12.2.3）；</para>
/// <para>③ 键盘导航高亮上下文：↑↓/Home/End 在可交互项之间移动（跳过禁用与分隔线，不循环）；</para>
/// <para>④ 高亮项滚动跟随（超出 MaxHeight 时自动滚动可见）。</para>
/// </summary>
public class AvMenuItemsControl : ItemsControl
{
    #region 静态构造 — 拦截 ItemsSource 做呈现预处理

    static AvMenuItemsControl()
    {
        ItemsSourceProperty.Changed.AddClassHandler<AvMenuItemsControl>((o, e) => o.OnItemsSourceChanged(e));
        ItemTemplateProperty.Changed.AddClassHandler<AvMenuItemsControl>((o, _) => o.ApplyDefaultTemplate());
    }

    #endregion

    #region 构造

    /// <summary>创建 <see cref="AvMenuItemsControl"/> 实例。</summary>
    public AvMenuItemsControl()
    {
        ContainerPrepared += OnContainerPrepared;
        ContainerClearing += OnContainerClearing;
        AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
        ApplyDefaultTemplate();
    }

    #region 容器级点击激活（自定义 ItemTemplate / 纯文本项，§12.2.3）

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.Source is not Visual visual) return;

        // 从事件源沿视觉树向上找命中的项容器
        Control? current = visual as Control;
        while (current is not null)
        {
            // AvMenuItem 容器由自身处理（PointerPressed → Activate）
            if (current is AvMenuItem mi)
            {
                // 数据驱动模板项兜底：延迟挂接遗漏时先补挂接（解析 _root 供激活管线），
                // 再显式激活——事件已越过该项的冒泡位置，其自身处理器不会再收到本事件
                if (mi.Level is null)
                {
                    _menuItems.Add(mi);
                    mi.AttachLevel(this);
                    mi.Activate();
                }
                return;
            }
            if (IndexFromContainer(current) >= 0) break;
            current = current.GetVisualParent() as Control;
        }

        if (current is null) return;

        // 自定义模板 / 纯文本项：数据非分组头/分隔线 → 通知宿主激活（无命令/勾选，仅 ItemClicked + CloseOnSelect）
        var data = current.DataContext;
        if (data is GroupHeaderItem) return;
        if (data is AvMenuSeparator) return;

        LevelHost?.NotifyContainerActivated(this, data);
    }

    #endregion

    #endregion

    #region 呈现预处理（分组头 / 分隔线）

    private IEnumerable? _rawItemsSource;
    private bool _suppressTransform;
    private INotifyCollectionChanged? _subscribedCollection;

    /// <summary>原始 ItemsSource（未经分组预处理）。</summary>
    internal IEnumerable? RawItemsSource => _rawItemsSource;

    private void OnItemsSourceChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_suppressTransform) return;

        _rawItemsSource = e.NewValue as IEnumerable;
        RebuildPresentation();
    }

    private void RebuildPresentation()
    {
        UnsubscribeRawCollection();

        var list = _rawItemsSource is null ? null : BuildPresentation(_rawItemsSource);

        _suppressTransform = true;
        try
        {
            SetCurrentValue(ItemsSourceProperty, list);
        }
        finally
        {
            _suppressTransform = false;
        }

        SubscribeRawCollection();
    }

    /// <summary>按 §12.2 递归呈现规则生成呈现列表（分组头 + 组间分隔线 + 原项）。</summary>
    private static List<object?> BuildPresentation(IEnumerable source)
    {
        var result = new List<object?>();
        string? lastGroup = null;
        var hasLastGroup = false; // 区分「尚未出现任何分组」与「上一项属于空分组」

        foreach (var raw in source)
        {
            // 1. 分隔线：IMenuItem.IsSeparator == true 或 AvMenuSeparator 实例
            if (raw is AvMenuSeparator || (raw is IMenuItem { IsSeparator: true }))
            {
                result.Add(raw is AvMenuSeparator ? raw : new AvMenuSeparator());
                lastGroup = null;
                hasLastGroup = false;
                continue;
            }

            // 2. 非 IMenuItem 对象：原样加入（交给 ItemTemplate / ToString 兜底）
            if (raw is not IMenuItem item)
            {
                result.Add(raw);
                lastGroup = null;
                hasLastGroup = false;
                continue;
            }

            // 3. IMenuItem：分组头 + 组间分隔线
            var group = item.GroupName;
            if (group != lastGroup || !hasLastGroup)
            {
                if (hasLastGroup && lastGroup is not null)
                {
                    // 组间自动插入分隔线
                    result.Add(new AvMenuSeparator());
                }
                if (group is not null)
                {
                    result.Add(new GroupHeaderItem(group));
                }
                lastGroup = group;
                hasLastGroup = true;
            }

            result.Add(item);
        }

        return result;
    }

    private void SubscribeRawCollection()
    {
        if (_rawItemsSource is INotifyCollectionChanged ncc)
        {
            _subscribedCollection = ncc;
            ncc.CollectionChanged += OnRawCollectionChanged;
        }
    }

    private void UnsubscribeRawCollection()
    {
        if (_subscribedCollection is not null)
        {
            _subscribedCollection.CollectionChanged -= OnRawCollectionChanged;
            _subscribedCollection = null;
        }
    }

    private void OnRawCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // 数据增量变更 → 重建呈现列表（容器整体重建，高亮回到首项，符合 Q6 语义）
        RebuildPresentation();
    }

    #endregion

    #region 默认 ItemTemplate

    private static readonly DefaultMenuItemTemplate DefaultTemplate = new();

    private void ApplyDefaultTemplate()
    {
        if (ItemTemplate is null)
        {
            SetCurrentValue(ItemTemplateProperty, DefaultTemplate);
        }
    }

    /// <summary>内置默认项模板：IMenuItem → AvMenuItem 包装；GroupHeaderItem → 分组头；其他 → ToString 纯文本。</summary>
    private sealed class DefaultMenuItemTemplate : IDataTemplate
    {
        public Control? Build(object? param)
        {
            if (param is GroupHeaderItem group)
            {
                return new TextBlock
                {
                    Text = group.Header?.ToString() ?? string.Empty,
                    Classes = { "dropdown-group-header" },
                };
            }

            if (param is IMenuItem mi)
            {
                return BuildMenuItem(mi);
            }

            // 非 IMenuItem：ToString 兜底为纯文本项
            return new TextBlock
            {
                Text = param?.ToString() ?? string.Empty,
                Classes = { "dropdown-text-item" },
            };
        }

        public bool Match(object? data) => true;

        private static AvMenuItem BuildMenuItem(IMenuItem mi)
        {
            var item = new AvMenuItem();
            // 数据驱动包装：属性绑定到 IMenuItem 契约（IsChecked 双向，支持勾选写回）
            item.Bind(AvMenuItem.HeaderProperty, new Binding(nameof(IMenuItem.Header)));
            item.Bind(AvMenuItem.IconProperty, new Binding(nameof(IMenuItem.Icon)));
            item.Bind(AvMenuItem.CommandProperty, new Binding(nameof(IMenuItem.Command)));
            item.Bind(AvMenuItem.CommandParameterProperty, new Binding(nameof(IMenuItem.CommandParameter)));
            item.Bind(AvMenuItem.IsCheckedProperty, new Binding(nameof(IMenuItem.IsChecked)) { Mode = BindingMode.TwoWay });
            item.Bind(AvMenuItem.IsEnabledProperty, new Binding(nameof(IMenuItem.IsEnabled)));
            item.Bind(AvMenuItem.IsSeparatorProperty, new Binding(nameof(IMenuItem.IsSeparator)));
            item.Bind(AvMenuItem.InputGestureTextProperty, new Binding(nameof(IMenuItem.InputGestureText)));
            item.Bind(AvMenuItem.GroupNameProperty, new Binding(nameof(IMenuItem.GroupName)));
            item.Bind(AvMenuItem.ItemsSourceProperty, new Binding(nameof(IMenuItem.Children)));
            return item;
        }
    }

    #endregion

    #region 容器跟踪与高亮导航

    private readonly List<AvMenuItem> _menuItems = new();

    /// <summary>当前可见的 AvMenuItem 容器（按视觉顺序）。</summary>
    internal IReadOnlyList<AvMenuItem> MenuItems => _menuItems;

    /// <summary>当前键盘/悬停高亮项。</summary>
    internal AvMenuItem? HighlightedItem { get; private set; }

    /// <summary>本层所属的菜单宿主（根层为 AvDropdown，子层为 AvSubMenu）。</summary>
    internal IMenuLevelHost? LevelHost { get; set; }

    private void OnContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        if (e.Container is AvMenuItem mi)
        {
            _menuItems.Add(mi);
            mi.AttachLevel(this);
            return;
        }

        // Avalonia 12：带 ItemTemplate 的非 Control 数据项容器为 ContentPresenter，
        // 其模板产物（内置 DefaultMenuItemTemplate）是 AvMenuItem → 同样挂接层级（§12.2.3）。
        // 注意：容器准备时模板子控件可能尚未创建（measure 时才生成），延迟到下一帧补挂接。
        if (e.Container is ContentPresenter presenter)
        {
            Dispatcher.UIThread.Post(() =>
            {
                var templated = FindTemplatedMenuItem(presenter);
                if (templated is not null && !_menuItems.Contains(templated))
                {
                    _menuItems.Add(templated);
                    templated.AttachLevel(this);

                    // 挂接完成后若鼠标已在项上，手动补悬停高亮 + 启动子菜单展开计时器（§13.1）
                    if (templated.IsPointerOver && templated.IsEnabled && !templated.IsSeparator)
                    {
                        SetHighlight(templated, fromPointer: true);
                    }
                }

                // 数据驱动项延迟挂接完成后，补挂此前因容器未实现而失败的键盘首/尾项高亮（§8.2）
                if (_highlightPending)
                {
                    _highlightPending = false;
                    MoveToBoundary(_highlightPendingFirst);
                }
            }, DispatcherPriority.Loaded);
        }
    }

    private static AvMenuItem? FindTemplatedMenuItem(ContentPresenter presenter)
    {
        if (presenter.Child is AvMenuItem direct) return direct;
        return presenter.GetVisualDescendants().OfType<AvMenuItem>().FirstOrDefault();
    }

    private void OnContainerClearing(object? sender, ContainerClearingEventArgs e)
    {
        if (e.Container is AvMenuItem mi)
        {
            _menuItems.Remove(mi);
            mi.DetachLevel(this);
            if (HighlightedItem == mi)
            {
                HighlightedItem = null;
            }
            return;
        }

        if (e.Container is ContentPresenter presenter)
        {
            var data = presenter.DataContext;
            var templated = _menuItems.FirstOrDefault(m => ReferenceEquals(m.DataContext, data));
            if (templated is not null)
            {
                _menuItems.Remove(templated);
                templated.DetachLevel(this);
                if (HighlightedItem == templated)
                {
                    HighlightedItem = null;
                }
            }
        }
    }

    /// <summary>可导航项（跳过禁用与分隔线）。</summary>
    internal List<AvMenuItem> GetNavigableItems()
        => _menuItems.Where(m => m.IsEnabled && !m.IsSeparator).ToList();

    /// <summary>设置高亮项（fromPointer=true 表示由鼠标悬停驱动，子菜单项将延迟自动展开）。</summary>
    internal void SetHighlight(AvMenuItem? item, bool fromPointer = false)
    {
        if (HighlightedItem == item) return;

        if (HighlightedItem is not null)
        {
            HighlightedItem.SetIsHighlightedInternal(false, fromPointer: false);
        }

        HighlightedItem = item;
        if (item is not null)
        {
            item.SetIsHighlightedInternal(true, fromPointer);
            ScrollItemIntoView(item);
        }
    }

    /// <summary>高亮移动（delta=±1；到达首/尾边界时停在边界，不循环；跳过禁用与分隔线）。</summary>
    internal void MoveHighlight(int delta)
    {
        var navigable = GetNavigableItems();
        if (navigable.Count == 0) return;

        var current = HighlightedItem;
        var idx = current is null ? -1 : navigable.IndexOf(current);
        if (idx < 0)
        {
            SetHighlight(delta > 0 ? navigable[0] : navigable[^1]);
        }
        else
        {
            var next = Math.Clamp(idx + delta, 0, navigable.Count - 1);
            SetHighlight(navigable[next]);
        }
    }

    /// <summary>高亮跳到第一个 / 最后一个可交互项。</summary>
    internal void MoveToBoundary(bool first)
    {
        var navigable = GetNavigableItems();
        if (navigable.Count == 0)
        {
            // 容器尚未实现（数据驱动项延迟挂接中）→ 记录待补高亮，挂接完成时重试（§8.2）
            _highlightPending = true;
            _highlightPendingFirst = first;
            return;
        }
        _highlightPending = false;
        SetHighlight(first ? navigable[0] : navigable[^1]);
    }

    private bool _highlightPending;
    private bool _highlightPendingFirst = true;

    /// <summary>清除高亮（根面板关闭时调用）。</summary>
    internal void ClearHighlight()
    {
        SetHighlight(null);
    }

    /// <summary>键盘导航时保证高亮项在可视区内（§8.3 高亮可见性）。</summary>
    private void ScrollItemIntoView(AvMenuItem item)
    {
        var data = item.DataContext ?? item;
        Dispatcher.UIThread.Post(() =>
        {
            if (item.IsAttachedToVisualTree())
            {
                ScrollIntoView(data);
            }
        }, DispatcherPriority.Background);
    }

    #endregion

    #region 键盘导航（↑↓ Home End Enter Space →；← Esc Tab 由宿主处理）

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;

        switch (e.Key)
        {
            case Key.Down:
                MoveHighlight(+1);
                e.Handled = true;
                break;
            case Key.Up:
                MoveHighlight(-1);
                e.Handled = true;
                break;
            case Key.Home:
                MoveToBoundary(first: true);
                e.Handled = true;
                break;
            case Key.End:
                MoveToBoundary(first: false);
                e.Handled = true;
                break;
            case Key.Right:
                if (HighlightedItem is { HasItems: true })
                {
                    HighlightedItem.OpenSubMenuAndFocus();
                    e.Handled = true;
                }
                break;
            case Key.Enter:
            case Key.Space:
                if (HighlightedItem is not null)
                {
                    HighlightedItem.Activate();
                    e.Handled = true;
                }
                break;
            case Key.Left:
                if (LevelHost?.HandleLeftKey(this) == true)
                {
                    e.Handled = true;
                }
                break;
            case Key.Escape:
                if (LevelHost?.HandleEscapeKey(this) == true)
                {
                    e.Handled = true;
                }
                break;
            case Key.Tab:
                var shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
                if (LevelHost?.HandleTabKey(this, shift) == true)
                {
                    e.Handled = true;
                }
                break;
        }
    }

    #endregion
}

/// <summary>
/// 菜单层宿主接口：处理需要层级上下文的分层键（← / Esc / Tab）。
/// <para>根层由 <see cref="AvDropdown"/> 实现；子层由 <see cref="AvSubMenu"/> 实现。</para>
/// </summary>
internal interface IMenuLevelHost
{
    /// <summary>← 键：子层收起并回退父项；根层无操作。返回 true = 已处理。</summary>
    bool HandleLeftKey(AvMenuItemsControl level);

    /// <summary>Esc 键：子层收起最内层；根层按 CloseOnEscape 收整面板。返回 true = 已处理。</summary>
    bool HandleEscapeKey(AvMenuItemsControl level);

    /// <summary>Tab / Shift+Tab：收起整个菜单面板并把焦点移出菜单区域。返回 true = 已处理。</summary>
    bool HandleTabKey(AvMenuItemsControl level, bool shift);

    /// <summary>容器级点击激活（自定义 ItemTemplate / 纯文本项，非 AvMenuItem 容器，§12.2.3）。</summary>
    void NotifyContainerActivated(AvMenuItemsControl level, object? data);
}
