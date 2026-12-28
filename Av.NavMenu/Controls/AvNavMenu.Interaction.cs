using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Animation;
using Av.Animation.Core.Model;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.NavMenu.Services;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenu 交互部分：OnApplyTemplate / PART 挂载 / 项工厂 / 键盘协议 / 飞出面板管理。
/// </summary>
public partial class AvNavMenu
{
    #region 模板与项工厂

    private Border? _root;
    private ContentPresenter? _headerPresenter;
    private ScrollViewer? _scrollViewer;
    private StackPanel? _itemsHost;
    private Button? _collapseToggle;
    private Path? _collapseIcon;

    /// <summary>
    /// 应用控件模板：定位根容器、头部、滚动区、条目宿主与折叠按钮，并重建菜单项。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _root = e.NameScope.Get<Border>(NavMenuParts.Root);
        _headerPresenter = e.NameScope.Get<ContentPresenter>(NavMenuParts.HeaderPresenter);
        _scrollViewer = e.NameScope.Get<ScrollViewer>(NavMenuParts.ScrollViewer);
        _itemsHost = e.NameScope.Get<StackPanel>(NavMenuParts.ItemsHost);

        if (_collapseToggle != null)
        {
            _collapseToggle.Click -= OnCollapseToggleClick;
        }
        _collapseToggle = e.NameScope.Get<Button>(NavMenuParts.CollapseToggle);
        _collapseToggle.Click += OnCollapseToggleClick;

        // 折叠图标：按状态切换几何 Data（无控件 RenderTransform，见 UpdateCollapseIcon）
        _collapseIcon = e.NameScope.Get<Path>(NavMenuParts.CollapseIcon);

        UpdateCollapseToggleAutomation();
        RebuildItems();
        UpdateCollapseIcon();
        UpdateWidth();
    }

    private void OnCollapseToggleClick(object? sender, RoutedEventArgs e) => ToggleCollapsed();

    private void UpdateCollapseToggleAutomation()
    {
        if (_collapseToggle == null) return;
        var name = IsCollapsed ? "展开导航菜单" : "折叠导航菜单";
        AutomationProperties.SetName(_collapseToggle, name);
        AutomationProperties.SetHelpText(_collapseToggle, IsCollapsed ? "当前已折叠，点击展开" : "当前已展开，点击折叠");
        AutomationProperties.SetItemStatus(_collapseToggle, IsCollapsed ? "已折叠" : "已展开");
        _collapseToggle.Focusable = true;
        _collapseToggle.IsTabStop = true;
    }

    /// <summary>
    /// 折叠开关图标随 IsCollapsed 切换几何（展开态 ◀ = 点击收起 / 折叠态 ▶ = 点击展开）。
    /// 用**几何数据级 180°**（NavMenuExpandIconGeometry 为 CollapseIcon 绕 (6,6) 预烘焙旋转）而非控件
    /// RenderTransform：实测 Avalonia 12 中渲染不套用 RenderTransformOrigin(0.5,0.5)，旋转绕元素原点 (0,0)
    /// 生效 → 图标被画到自身盒子左上之外，再被 Button（ClipToBounds=true）裁掉左半（用户反馈"图标被截断、
    /// 不在最中间"）。切 Data 后图标恒居中于 Path 盒子，与行内展开箭头（UpdateArrow）同一机制。
    /// </summary>
    private void UpdateCollapseIcon()
    {
        if (_collapseIcon == null) return;

        var key = IsCollapsed ? "NavMenuExpandIconGeometry" : "NavMenuCollapseIconGeometry";
        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is Geometry geometry)
        {
            _collapseIcon.Data = geometry;
        }
    }

    /// <summary>
    /// 创建项控件（顶层 / 内联子级 / 飞出面板共用工厂）。
    /// 预置展开态（openKeys）与全部视觉属性；注册到 Key → 控件映射。
    /// </summary>
    internal AvNavMenuItem CreateItemControl(IHierarchicalMenuItem model, int depth)
    {
        var control = new AvNavMenuItem
        {
            Item = model,
            Depth = depth,
            Owner = this,
            Mode = Mode,
            IsContainerCollapsed = IsCollapsed,
        };
        ApplyVisualProps(control);

        RegisterItem(control);

        // 预置展开态：初始 / 程序化渲染不带动画
        control.SetOpen(_openKeys.Contains(model.Key), animate: false);
        return control;
    }

    internal void RegisterItem(AvNavMenuItem control)
    {
        if (control.Key != null && !_keyToItem.ContainsKey(control.Key))
        {
            _keyToItem[control.Key] = control;
        }
    }

    internal void UnregisterItem(AvNavMenuItem control)
    {
        if (control.Key != null && ReferenceEquals(_keyToItem.GetValueOrDefault(control.Key), control))
        {
            _keyToItem.Remove(control.Key);
        }
    }

    #endregion

    #region 扁平化重建

    private void OnItemsSourceChanged()
    {
        RebuildItems();
    }

    /// <summary>
    /// 全量重建顶层项（ItemsSource 变更 / 模板应用）。随后清理失效 OpenKeys 并重新校验选中。
    /// </summary>
    private void RebuildItems()
    {
        foreach (var root in _rootItems)
        {
            root.Detach();
        }
        _rootItems.Clear();
        _keyToItem.Clear();

        if (_itemsHost != null)
        {
            _itemsHost.Children.Clear();

            if (ItemsSource != null)
            {
                foreach (var model in ItemsSource)
                {
                    var control = CreateItemControl(model, 0);
                    _rootItems.Add(control);
                    _itemsHost.Children.Add(control);
                }
            }
        }

        RefreshFlat();
        UpdateHasItems();
        CleanupInvalidOpenKeys();
        ReapplySelection();
        UpdatePseudoClasses();
    }

    private void RefreshFlat()
    {
        _flat = MenuFlattener.Flatten(ItemsSource, _openKeys);

        // 焦点缓存校正（§9.6：控件卸载 / 重建时清除内部焦点缓存）
        if (_focusedKey != null && MenuFlattener.FindByKey(_flat, _focusedKey) == null)
        {
            _focusedKey = null;
            _focusIndex = -1;
        }
        else
        {
            _focusIndex = _focusedKey != null ? IndexOfKey(_focusedKey) : -1;
        }
    }

    /// <summary>数据模型结构变化（Children 增删 / IsVisible / 属性变化）→ 重展平 + 选中校验。</summary>
    internal void NotifyStructureChanged()
    {
        RefreshFlat();
        UpdateHasItems();
        CleanupInvalidOpenKeys();
        ReapplySelection();
    }

    /// <summary>展开动画完成后的焦点候选刷新（展开后的子项可聚焦，§9③）。</summary>
    internal void RefreshFocusCandidates()
    {
        // 无需额外处理：_flat 已随 openKeys 更新，键盘导航即可落到新子项
    }

    private int IndexOfKey(string key)
    {
        for (int i = 0; i < _flat.Count; i++)
        {
            if (string.Equals(_flat[i].Key, key, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    #endregion

    #region 键盘协议（§8）

    private void OnMenuKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;

        // 飞出链打开：焦点在面板内时按键由面板自身处理（Tunnel，§9.4）；
        // 焦点在链外（悬停打开不抢占焦点，见 SchedulePopupOpen）仍响应 Esc/← 关闭、
        // ↓/→/Enter 进入面板首项——保持"打开即聚焦首项"时代一致的键盘可达性（§8 折叠态）。
        if (_popupStack.Count > 0)
        {
            if (e.Key is Key.Escape or Key.Left)
            {
                CloseAllPopups();
                e.Handled = true;
                return;
            }

            if (e.Key is Key.Down or Key.Right or Key.Enter)
            {
                var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
                if (focused is null || !IsDescendantOfPopup(focused))
                {
                    FocusPopupFirst(_popupStack.Peek());
                    e.Handled = true;
                }
            }
            return;
        }

        switch (e.Key)
        {
            case Key.Up:
                MoveFlatFocus(-1);
                e.Handled = true;
                break;
            case Key.Down:
                MoveFlatFocus(+1);
                e.Handled = true;
                break;
            case Key.Home:
                MoveFlatToBoundary(-1);
                e.Handled = true;
                break;
            case Key.End:
                MoveFlatToBoundary(+1);
                e.Handled = true;
                break;
            case Key.Right:
                HandleFlatRightKey();
                e.Handled = true;
                break;
            case Key.Left:
                HandleFlatLeftKey();
                e.Handled = true;
                break;
            case Key.Enter:
            case Key.Space:
                ActivateFocusedItem();
                e.Handled = true;
                break;
            case Key.Escape:
                // 内联模式无弹出；折叠态/垂直态弹出由面板自身处理
                break;
        }
    }

    private FlatMenuItem? CurrentFocusedEntry()
        => _focusIndex >= 0 && _focusIndex < _flat.Count ? _flat[_focusIndex] : null;

    /// <summary>可见扁平列表（折叠态下仅顶层项参与键盘导航，§8 折叠态）。</summary>
    private IReadOnlyList<FlatMenuItem> KeyboardFlat()
        => IsCollapsed ? _flat.Where(f => f.Depth == 0).ToList() : _flat;

    private void MoveFlatFocus(int delta)
    {
        var flat = KeyboardFlat();
        if (flat.Count == 0) return;

        var idx = _focusIndex;
        if (idx < 0 || idx >= _flat.Count) idx = delta > 0 ? -1 : flat.Count;
        else idx = IndexOfFlat(flat, CurrentFocusedEntry()!);

        var next = idx + delta;
        while (next >= 0 && next < flat.Count && flat[next].Item.IsDisabled)
        {
            next += delta;
        }
        if (next < 0 || next >= flat.Count) return; // 边界钳制

        FocusFlatEntry(flat[next]);
    }

    private void MoveFlatToBoundary(int direction)
    {
        var flat = KeyboardFlat();
        if (flat.Count == 0) return;

        int index = direction > 0 ? flat.Count - 1 : 0;
        while (index >= 0 && index < flat.Count && flat[index].Item.IsDisabled)
        {
            index -= direction;
        }
        if (index < 0 || index >= flat.Count) return;
        FocusFlatEntry(flat[index]);
    }

    private void HandleFlatRightKey()
    {
        var entry = CurrentFocusedEntry();
        if (entry == null || !entry.HasChildren) return;

        if (entry.IsOpen)
        {
            FocusFirstChild(entry);
            return;
        }

        if (Mode == NavMenuMode.Inline && !IsCollapsed)
        {
            var control = FindItemControl(entry.Key);
            if (control != null)
            {
                ToggleOpenItem(control);
                // 展开后焦点进入第一个子项
                var refreshed = MenuFlattener.FindByKey(_flat, entry.Key);
                if (refreshed != null) FocusFirstChild(refreshed);
            }
        }
        else
        {
            // Vertical / 折叠态：→ 打开飞出（焦点移入面板首个可聚焦项）
            var control = FindItemControl(entry.Key);
            if (control != null) OpenPopup(control);
        }
    }

    private void HandleFlatLeftKey()
    {
        var entry = CurrentFocusedEntry();
        if (entry == null) return;

        if (entry.HasChildren && entry.IsOpen)
        {
            // 已展开 → 折叠
            var control = FindItemControl(entry.Key);
            if (control != null) ToggleOpenItem(control);
        }
        else if (entry.Parent != null)
        {
            // 未展开且有父级 → 焦点移回父级
            FocusItemByKey(entry.Parent.Key);
        }
    }

    private void ActivateFocusedItem()
    {
        var entry = CurrentFocusedEntry();
        if (entry == null || entry.Item.IsDisabled) return;
        SelectItem(entry.Item, NavMenuSelectionSource.Keyboard);
    }

    private void FocusFirstChild(FlatMenuItem parent)
    {
        var index = IndexOfFlat(_flat, parent);
        for (int i = index + 1; i < _flat.Count; i++)
        {
            if (_flat[i].Depth <= parent.Depth) break;
            if (_flat[i].Item.IsDisabled) continue;
            FocusFlatEntry(_flat[i]);
            return;
        }
    }

    private static int IndexOfFlat(IReadOnlyList<FlatMenuItem> flat, FlatMenuItem entry)
    {
        for (int i = 0; i < flat.Count; i++)
        {
            if (ReferenceEquals(flat[i], entry)) return i;
        }
        return -1;
    }

    private void FocusFlatEntry(FlatMenuItem entry)
    {
        var control = FindItemControl(entry.Key);
        if (control == null) return;

        FocusControl(control);
        _focusedKey = control.Key;
        _focusIndex = IndexOfKey(control.Key);
    }

    internal void FocusItemByKey(string key)
    {
        var control = FindItemControl(key);
        if (control == null) return;

        FocusControl(control);
        _focusedKey = control.Key;
        _focusIndex = IndexOfKey(control.Key);
    }

    private void FocusControl(AvNavMenuItem control)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        topLevel?.FocusManager?.Focus(control, NavigationMethod.Directional, KeyModifiers.None);
        control.BringIntoView();
    }

    /// <summary>Tab 进入菜单：焦点落在当前选中项；无选中项落在第一项（§9.1）。</summary>
    private void OnMenuGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source != this) return; // 焦点已在内部项上，不干预

        Dispatcher.UIThread.Post(() =>
        {
            if (!IsEffectivelyVisible) return;

            var key = SelectedKey;
            if (key != null && FindItemControl(key) != null)
            {
                FocusItemByKey(key);
                return;
            }

            // 第一个可聚焦可见项
            var flat = KeyboardFlat();
            for (int i = 0; i < flat.Count; i++)
            {
                if (flat[i].Item.IsDisabled) continue;
                FocusFlatEntry(flat[i]);
                return;
            }
        });
    }

    #endregion

    #region 飞出面板管理（Vertical / 折叠态）

    /// <summary>飞出链（内层在上）。</summary>
    private readonly Stack<PopupState> _popupStack = new();

    private DispatcherTimer? _openTimer;
    private DispatcherTimer? _closeTimer;

    /// <summary>待打开锚点：进入后未及悬停延迟便离开 → 取消打开定时器（防"幽灵展开"）。</summary>
    private AvNavMenuItem? _openScheduledFor;

    private TimeSpan HoverDelay => GetHoverDelay();

    private TimeSpan GetHoverDelay()
    {
        // 悬停延迟 = Av.Duration.NavMenu.Hover（ReducedMotion 时归零，§13.4）
        if (AnimationBootstrap.IsInitialized)
        {
            try
            {
                return AnimationBootstrap.DurationProvider.Get("NavMenu.Hover", TransitionKind.Opacity);
            }
            catch
            {
                // 回退资源
            }
        }
        // TryFindResource 实例成员遮蔽扩展方法，改用显式静态调用
        if (ResourceNodeExtensions.TryFindResource(this, "Av.Duration.NavMenu.Hover", out var value) && value is TimeSpan ts) return ts;
        return TimeSpan.FromMilliseconds(100);
    }

    internal void SchedulePopupOpen(AvNavMenuItem itemControl)
    {
        if (itemControl?.Item?.HasChildren() != true || itemControl.Item.IsDisabled) return;

        // 该项的飞出面板已在本链内（任意层级锚点，含其级联）→ 保持现状：既不重复打开
        // （重建面板会闪烁），也要取消可能挂起的关闭定时器——否则指针从面板/级联移回锚点后，
        // 关闭延迟一到面板仍会被关掉（闪关）。旧实现只比对"最深锚点"：指针回到根锚点被判"未打开"
        // → 安排重开 → 整链闪关再重建，锚点图标/高亮来回切换（用户 2026-09-18 反馈的核心症状）。
        if (_popupStack.Any(state => ReferenceEquals(state.Anchor, itemControl)))
        {
            CancelTimers();
            return;
        }

        CancelTimers();
        var delay = HoverDelay;
        _openTimer = new DispatcherTimer { Interval = delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1) };
        _openScheduledFor = itemControl; // 记录待打开锚点：离开该锚点（打开定时器尚未触发）时取消
        _openTimer.Tick += (_, _) =>
        {
            _openTimer?.Stop();
            _openScheduledFor = null;
            // 悬停打开不抢占焦点（焦点环留给键盘，与 Av.TopMenu §9.3 同一取舍）：
            // 否则面板首项一打开即带 :focus 描边，锚点高亮随焦点进出反复闪动。
            // 键盘（↓/→/Enter）或点击打开才移入焦点。
            OpenPopupCore(itemControl, focusFirst: false);
        };
        _openTimer.Start();
    }

    internal void SchedulePopupClose(AvNavMenuItem itemControl)
    {
        // 退出的项正是"待打开锚点"（进入后未及延迟便离开）→ 取消打开定时器，
        // 防止面板在指针离开后仍打开（幽灵展开 + 图标/箭头误切换）。与链是否已开无关。
        if (ReferenceEquals(_openScheduledFor, itemControl))
        {
            CancelTimers();
        }

        if (_popupStack.Count == 0) return;

        // 仅当退出的项是整条链的根锚点（栈底一级项）时安排关闭——面板内项由面板自身的 PointerExited 覆盖
        var bottom = BottomAnchor();
        if (bottom == null || !ReferenceEquals(bottom, itemControl)) return;

        // 退出与进入事件可能交错（如从锚点移入面板瞬间）：指针仍在链上时先不安排关闭；
        // 遗漏的进入事件由关闭定时器 tick 前的复查兜底。
        if (IsPointerOverPopupChain())
        {
            CancelTimers();
            return;
        }

        CancelTimers();
        var delay = HoverDelay;
        _closeTimer = new DispatcherTimer { Interval = delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1) };
        _closeTimer.Tick += (_, _) => ExecuteHoverClose();
        _closeTimer.Start();
    }

    /// <summary>
    /// 悬停关闭执行（关闭定时器 tick 入口）。关闭前复查指针是否仍在「锚点 + 面板」区域：
    /// Enter/Exit 事件因面板开合、焦点迁移等错过配对时会残留一条"指针已离开"的关闭定时器，
    /// 此时指针实际仍在链上，直接关闭即闪关（悬停飞出"看不到子菜单"的旧症状之一）。
    /// </summary>
    private void ExecuteHoverClose()
    {
        _closeTimer?.Stop();
        if (IsPointerOverPopupChain()) return; // 指针仍在锚点/面板链上 → 保持打开
        CloseAllPopups();
    }

    /// <summary>指针是否仍落在飞出链上（根锚点项或任一面板内容区域）。</summary>
    private bool IsPointerOverPopupChain()
    {
        if (_popupStack.Count == 0) return false;
        var bottom = BottomAnchor();
        if (bottom != null && bottom.IsPointerOver) return true;
        foreach (var state in _popupStack)
        {
            if (state.Border.IsPointerOver) return true;
        }
        return false;
    }

    /// <summary>整条链的根锚点（栈底一级项）。</summary>
    private AvNavMenuItem? BottomAnchor()
        => _popupStack.Count > 0 ? _popupStack.Reverse().FirstOrDefault()?.Anchor : null;

    /// <summary>焦点是否位于飞出链内（面板内容上）。</summary>
    private bool IsFocusInsidePopupChain()
    {
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        return focused is not null && IsDescendantOfPopup(focused);
    }

    private void CancelTimers()
    {
        _openTimer?.Stop();
        _openTimer = null;
        _closeTimer?.Stop();
        _closeTimer = null;
        _openScheduledFor = null;
    }

    /// <summary>
    /// 打开飞出面板（点击 / 键盘入口：焦点移入面板首项，§9.4）。
    /// </summary>
    internal void OpenPopup(AvNavMenuItem anchor) => OpenPopupCore(anchor, focusFirst: true);

    /// <summary>
    /// 打开飞出面板（§13.2）：Placement=RightEdgeAlignedTop（级联面板对齐）、
    /// MaxHeight 绑定令牌、阴影令牌、焦点追踪；悬停入口不抢占焦点（focusFirst=false）。
    /// 打开时写回 OpenKeys（Vertical 展开协议）并触发 SubMenuExpanded。
    /// </summary>
    private void OpenPopupCore(AvNavMenuItem anchor, bool focusFirst)
    {
        var item = anchor.Item;
        if (item == null || !item.HasChildren() || item.IsDisabled) return;
        if (_popupStack.Count > 0 && _popupStack.Peek().Anchor == anchor) return; // 已打开

        // 关闭冲突面板：锚点是链内锚点/面板成员 → 只关其更内层；否则整链关闭后新建
        CloseConflictingPopups(anchor);
        if (_popupStack.Count > 0 && _popupStack.Peek().Anchor == anchor) return; // 关闭后锚点面板已是顶层 → 已打开

        // Vertical 展开协议：锚点 Key 并入 OpenKeys（§12.4 方向表）
        if (!_openKeys.Contains(item.Key))
        {
            UpdateOpenKeysInternal(set => set.Add(item.Key), animate: false);
        }

        anchor.SetOpen(true, animate: false);

        var items = new List<AvNavMenuItem>();
        var inner = new StackPanel();
        var scroller = new ScrollViewer
        {
            Content = inner,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var border = new Border
        {
            Classes = { "navmenu-popup" },
            Child = scroller,
        };
        // 面板外观（背景/边框/圆角/阴影/MaxHeight/内边距/MinWidth）由主题样式 Border.navmenu-popup 提供

        foreach (var child in item.Children ?? Enumerable.Empty<IHierarchicalMenuItem>())
        {
            var control = CreateItemControl(child, 0);
            // 面板内项恒为"级联承载者"（Mode=Vertical）：嵌套父项的子级由下一级飞出面板承载，
            // 绝不在面板里内联展开——否则面板行下会再长出内联子树（与级联面板同时出现）。
            control.Mode = NavMenuMode.Vertical;
            control.IsContainerCollapsed = false; // 面板内始终显示完整行
            items.Add(control);
            inner.Children.Add(control);
        }

        var popup = new Popup
        {
            Placement = PlacementMode.RightEdgeAlignedTop,
            PlacementTarget = anchor,
            // 悬停飞出不得启用 Light Dismiss：其覆盖层铺满整个窗口并拦截命中——面板一打开，
            // 锚点即被覆盖层抢走指针（PointerExited）→ 安排关闭 → 覆盖层消失 → 锚点重获悬停 → 重开，
            // 形成与鼠标无关的「开→关→开」自持振荡：面板闪开闪合、锚点图标/悬停高亮不停切换
            // （用户 2026-09-18 反馈）。开合完全由「锚点 + 面板」区域的连续悬停 + 失焦 + Esc 驱动。
            IsLightDismissEnabled = false,
            OverlayDismissEventPassThrough = false,
            Child = border,
        };

        // 逻辑父级挂到菜单：无逻辑父级的 Popup 内容不会挂入窗口 overlay 宿主，
        // 表现为「IsOpen 已置位、锚点保持展开，但面板始终不可见」（与 Av.TopMenu/Dropdown/Tooltip 同款做法）。
        ((ISetLogicalParent)popup).SetParent(this);

        // 悬停保持：进入面板取消关闭，离开面板按根锚点延迟关闭整条链（§13.2）
        border.PointerEntered += (_, _) => CancelTimers();
        border.PointerExited += (_, _) =>
        {
            var bottom = BottomAnchor();
            if (_popupStack.Count > 0 && bottom != null)
            {
                SchedulePopupClose(bottom);
            }
        };

        // 焦点追踪（§9.4/§9.5）：面板内失焦 → 关闭；聚焦 → 取消关闭
        border.LostFocus += (_, _) =>
        {
            if (_popupStack.Count == 0) return;
            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
            if (focused is not null && IsDescendantOfPopup(focused))
            {
                return; // 焦点仍在面板链内
            }
            CloseAllPopups();
        };
        border.GotFocus += (_, _) => CancelTimers();

        // 面板键盘协议
        var state = new PopupState(popup, border, anchor, items);
        border.AddHandler(KeyDownEvent, (_, args) => OnPopupKeyDown(state, args), RoutingStrategies.Tunnel);

        // 外部关闭（失焦 / 程序化 IsOpen=false）也要清理栈内状态与展开集合
        popup.Closed += (_, _) => CleanupPopupState(state);

        _popupStack.Push(state);
        popup.IsOpen = true;

        RaiseSubMenuExpanded(item);

        // 键盘 / 点击打开 → 焦点移入面板首个可聚焦项；悬停打开不抢占焦点（§9.4）
        if (focusFirst)
        {
            FocusPopupFirst(state);
        }
    }

    private bool IsDescendantOfPopup(IInputElement element)
    {
        if (element is not Visual visual) return false;
        foreach (var state in _popupStack)
        {
            if (state.Border.IsVisualAncestorOf(visual)) return true;
        }
        return false;
    }

    /// <summary>
    /// 关闭冲突面板（单一链，§12.4）：
    /// - 锚点是链内某个面板的锚点（含其更内层）→ 仅关闭其更内层面板；
    /// - 锚点是某面板的内容成员（面板内悬停子父项触发级联）→ 仅关闭其所在面板的更内层，
    ///   父面板保持展开（旧实现只认"面板锚点"为链内成员：面板内子父项被误判成另一个根项 →
    ///   整链折叠后新建，二级面板消失 + 锚点图标/箭头来回切换，级联无法叠加）；
    /// - 否则（切换到另一个一级项）→ 整链关闭。
    /// </summary>
    private void CloseConflictingPopups(AvNavMenuItem anchor)
    {
        if (_popupStack.Count == 0) return;

        var bottomFirst = _popupStack.Reverse().ToList(); // 栈底在前
        int containerIndex = -1;
        for (int i = 0; i < bottomFirst.Count; i++)
        {
            var state = bottomFirst[i];
            if (ReferenceEquals(state.Anchor, anchor) || state.Items.Contains(anchor))
            {
                containerIndex = i;
                break;
            }
        }

        if (containerIndex >= 0)
        {
            // 关闭锚点所在层之上的（更内层）面板；锚点自身层（含更下层）保持打开
            int openCount = _popupStack.Count - (containerIndex + 1);
            for (int j = 0; j < openCount; j++) CloseInnerPopup();
            return;
        }

        // 锚点不在当前链内（切换到另一个一级项）→ 整链关闭
        CloseAllPopups();
    }

    private void FocusPopupFirst(PopupState state)
    {
        for (int i = 0; i < state.Items.Count; i++)
        {
            if (state.Items[i].Item?.IsDisabled == true) continue;
            state.FocusIndex = i;
            FocusControl(state.Items[i]);
            return;
        }
    }

    /// <summary>
    /// 关闭最内层飞出面板。IsOpen=false 触发 Popup.Closed → CleanupPopupState 完成
    /// 状态清理；随后按 §9.4 恢复焦点到父级锚点。
    /// </summary>
    private void CloseInnerPopup()
    {
        if (_popupStack.Count == 0) return;

        // 焦点的"是否在链内"必须在关闭前判定：关闭后面板内容脱离可视树，焦点元素可能已被重置
        var restoreFocus = IsFocusInsidePopupChain();

        var state = _popupStack.Peek();
        state.Popup.IsOpen = false;
        CleanupPopupState(state); // 幂等：即使 Closed 事件异步，也立即完成清理

        // 恢复焦点到父级锚点（§9.4）。焦点本就在链外（纯悬停交互）时不恢复——
        // 凭空恢复会让锚点冒出一个 :focus 焦点环（用户反馈"图标一直在闪"的同款观感）。
        if (!restoreFocus) return;

        if (_popupStack.Count > 0)
        {
            FocusControl(_popupStack.Peek().Anchor);
        }
        else if (state.Anchor.IsEffectivelyVisible)
        {
            FocusControl(state.Anchor);
        }
    }

    /// <summary>
    /// 清理指定面板（及更内层面板）的栈内状态：卸载项控件、解除逻辑父级、同步展开集合、触发事件。
    /// 幂等（Contains 防重入），供 Popup.Closed 与 CloseInnerPopup / CloseAllPopups 共用。
    /// </summary>
    private void CleanupPopupState(PopupState state)
    {
        if (!_popupStack.Contains(state)) return;

        while (_popupStack.Count > 0)
        {
            var top = _popupStack.Pop();
            foreach (var control in top.Items)
            {
                control.Detach();
            }
            top.Items.Clear();
            // 解除弹层与菜单的逻辑父子关系（与打开时 SetParent 配对，防止宿主/资源链悬空）
            ((ISetLogicalParent)top.Popup).SetParent(null);
            if (ReferenceEquals(top, state)) break;
        }

        // 锚点收起（折叠态下同步展开集合：移除锚点键及其子孙）
        var anchor = state.Anchor;
        // 飞出面板的折叠事件由容器统一触发（项自身在"无内联内容可折叠"分支不再重复触发，见 CollapseChildren）
        anchor.SetOpen(false, animate: false);
        if (anchor.Item != null && _openKeys.Contains(anchor.Key))
        {
            UpdateOpenKeysInternal(set => RemoveWithDescendants(set, anchor.Key), animate: false);
        }
        if (anchor.Item != null)
        {
            RaiseSubMenuCollapsed(anchor.Item);
        }

        CancelTimers();
    }

    /// <summary>
    /// 关闭整条飞出链。默认恢复焦点到底部锚点（键盘 Esc/← 关闭后回到父项，§9.4），
    /// 但仅当焦点原本就在链内时才执行——悬停打开的链不持焦点，凭空恢复会让锚点出现焦点环。
    /// </summary>
    private void CloseAllPopups(bool restoreFocus = true)
    {
        var bottom = BottomAnchor();
        var shouldRestore = restoreFocus && bottom != null && IsFocusInsidePopupChain();

        while (_popupStack.Count > 0)
        {
            var state = _popupStack.Peek();
            state.Popup.IsOpen = false;
            CleanupPopupState(state); // 显式清理，不依赖 Closed 事件时序
        }

        if (shouldRestore && bottom!.IsEffectivelyVisible)
        {
            FocusControl(bottom);
        }
    }

    private void OnPopupKeyDown(PopupState state, KeyEventArgs e)
    {
        if (e.Handled) return;
        var items = state.Items;

        switch (e.Key)
        {
            case Key.Up:
                MovePopupFocus(state, -1);
                e.Handled = true;
                break;
            case Key.Down:
                MovePopupFocus(state, +1);
                e.Handled = true;
                break;
            case Key.Home:
                MovePopupToBoundary(state, -1);
                e.Handled = true;
                break;
            case Key.End:
                MovePopupToBoundary(state, +1);
                e.Handled = true;
                break;
            case Key.Right:
            {
                var control = CurrentPopupItem(state);
                if (control?.Item?.HasChildren() == true)
                {
                    OpenPopup(control); // 级联飞出
                }
                e.Handled = true;
                break;
            }
            case Key.Left:
            case Key.Escape:
                CloseInnerPopup();
                e.Handled = true;
                break;
            case Key.Enter:
            case Key.Space:
            {
                var control = CurrentPopupItem(state);
                var item = control?.Item;
                if (item == null || item.IsDisabled) break;
                if (item.HasChildren())
                {
                    OpenPopup(control!); // 父项：打开级联
                }
                else
                {
                    SelectItem(item, NavMenuSelectionSource.Keyboard);
                    ClosePopupContaining(control!); // 选中后收起飞出链
                }
                e.Handled = true;
                break;
            }
        }
    }

    private AvNavMenuItem? CurrentPopupItem(PopupState state)
        => state.FocusIndex >= 0 && state.FocusIndex < state.Items.Count ? state.Items[state.FocusIndex] : null;

    private void MovePopupFocus(PopupState state, int delta)
    {
        var items = state.Items;
        if (items.Count == 0) return;

        var next = state.FocusIndex + delta;
        while (next >= 0 && next < items.Count && items[next].Item?.IsDisabled == true)
        {
            next += delta;
        }
        if (next < 0 || next >= items.Count) return;

        state.FocusIndex = next;
        FocusControl(items[next]);
    }

    private void MovePopupToBoundary(PopupState state, int direction)
    {
        var items = state.Items;
        if (items.Count == 0) return;

        int index = direction > 0 ? items.Count - 1 : 0;
        while (index >= 0 && index < items.Count && items[index].Item?.IsDisabled == true)
        {
            index -= direction;
        }
        if (index < 0 || index >= items.Count) return;

        state.FocusIndex = index;
        FocusControl(items[index]);
    }

    private sealed class PopupState
    {
        public PopupState(Popup popup, Border border, AvNavMenuItem anchor, List<AvNavMenuItem> items)
        {
            Popup = popup;
            Border = border;
            Anchor = anchor;
            Items = items;
        }

        public Popup Popup { get; }
        public Border Border { get; }
        public AvNavMenuItem Anchor { get; }
        public List<AvNavMenuItem> Items { get; }
        public int FocusIndex { get; set; } = -1;
    }

    #endregion
}
