using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Animation;
using Av.Animation.Core.Model;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.NavMenu.Services;
using Av.TopMenu.Enums;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenu 交互部分：OnApplyTemplate / PART 挂载 / 项工厂 / 键盘协议 / 弹出面板管理。
/// </summary>
public partial class AvTopMenu
{
    #region 模板与项工厂

    private Border? _root;
    private StackPanel? _itemsHost;

    /// <summary>
    /// 应用控件模板：定位根容器与条目宿主，重建菜单项并恢复预置展开链。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _root = e.NameScope.Get<Border>(TopMenuParts.Root);
        _itemsHost = e.NameScope.Get<StackPanel>(TopMenuParts.ItemsHost);

        RebuildItems();

        // 初始 OpenKeys（XAML 预置 / 外部绑定）→ 程序化重建弹出链
        if (_openKeys.Count > 0)
        {
            RebuildPopupChainFromOpenKeys();
        }
    }

    /// <summary>
    /// 创建项控件（一级项 / 弹出面板子级项共用工厂）。
    /// 预置展开态（openKeys）并注册到 Key → 控件映射。
    /// </summary>
    internal AvTopMenuItem CreateItemControl(IHierarchicalMenuItem model, int depth, bool isRoot)
    {
        var control = new AvTopMenuItem
        {
            Item = model,
            Depth = depth,
            IsRoot = isRoot,
            Owner = this,
        };
        RegisterItem(control);
        control.SetOpen(_openKeys.Contains(model.Key), animate: false);
        return control;
    }

    internal void RegisterItem(AvTopMenuItem control)
    {
        if (control.Key != null && !_keyToItem.ContainsKey(control.Key))
        {
            _keyToItem[control.Key] = control;
        }
    }

    internal void UnregisterItem(AvTopMenuItem control)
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
    /// 全量重建一级项（ItemsSource 变更 / 模板应用）。随后清理失效 OpenKeys、关闭弹出链并重新校验选中。
    /// </summary>
    private void RebuildItems()
    {
        foreach (var root in _rootItems)
        {
            root.Detach();
        }
        _rootItems.Clear();
        _keyToItem.Clear();
        CloseAllPopups(restoreFocus: false);
        _rootFocusIndex = -1;

        if (_itemsHost != null)
        {
            _itemsHost.Children.Clear();

            if (ItemsSource != null)
            {
                foreach (var model in ItemsSource)
                {
                    if (!model.IsVisible) continue;
                    var control = CreateItemControl(model, 0, isRoot: true);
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
    }

    /// <summary>数据模型结构变化（Children 增删 / IsVisible / 属性变化）→ 重展平 + 选中校验。</summary>
    internal void NotifyStructureChanged()
    {
        RefreshFlat();
        UpdateHasItems();
        CleanupInvalidOpenKeys();
        ReapplySelection();
    }

    /// <summary>
    /// 项自身视觉状态变化（IsDisabled / IsVisible）：若该项位于打开的弹出面板中，原地重建面板内容；
    /// 随后刷新扁平列表与选中校验。
    /// </summary>
    internal void NotifyItemVisualChanged(AvTopMenuItem itemControl)
    {
        foreach (var state in _popupStack)
        {
            if (state.Items.Contains(itemControl))
            {
                RebuildPopupItems(state);
                break;
            }
        }
        NotifyStructureChanged();
    }

    /// <summary>项的子级集合变化：若该项的弹出面板正打开，原地重建面板内容（文档 Q6）。</summary>
    internal void OnItemChildrenChanged(AvTopMenuItem itemControl)
    {
        foreach (var state in _popupStack)
        {
            if (ReferenceEquals(state.Anchor, itemControl))
            {
                RebuildPopupItems(state);
                break;
            }
        }
        NotifyStructureChanged();
    }

    /// <summary>重建指定弹出面板的内容（运行时增删 Children / IsVisible 变化时使用）。</summary>
    private void RebuildPopupItems(PopupState state)
    {
        foreach (var control in state.Items)
        {
            control.Detach();
        }
        state.Items.Clear();
        state.ItemsPanel.Children.Clear();

        var item = state.Anchor.Item;
        if (item == null) return;

        foreach (var child in item.Children ?? Enumerable.Empty<IHierarchicalMenuItem>())
        {
            if (!child.IsVisible) continue;
            var control = CreateItemControl(child, state.Anchor.Depth + 1, isRoot: false);
            state.Items.Add(control);
            state.ItemsPanel.Children.Add(control);
        }
        state.FocusIndex = -1;
    }

    private int IndexOfKey(string key)
    {
        for (int i = 0; i < _flat.Count; i++)
        {
            if (string.Equals(_flat[i].Key, key, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    /// <summary>遍历当前已构建的项控件（一级项 + 弹出面板内子级项）。</summary>
    private IEnumerable<AvTopMenuItem> EnumerateItems()
    {
        foreach (var root in _rootItems)
        {
            yield return root;
        }
        foreach (var state in _popupStack)
        {
            foreach (var item in state.Items)
            {
                yield return item;
            }
        }
    }

    #endregion

    #region 键盘协议（§8）

    private void OnMenuKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;

        // 弹出链打开时：面板内焦点自行处理按键；根级仍可响应 Esc/← 关闭（§8.3）。
        if (_popupStack.Count > 0)
        {
            if (e.Key is Key.Escape or Key.Left)
            {
                CloseAllPopups();
                e.Handled = true;
                return;
            }

            // 悬停/点击打开的弹出链不抢占焦点（焦点仍在链外/根级）：↓/→/Enter 进入最内层面板首项，
            // 键盘协议与历史"打开即聚焦首项"行为对齐（§9.3）。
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
            case Key.Left:
                MoveRootFocus(-1);
                e.Handled = true;
                break;
            case Key.Right:
                HandleRootRight();
                e.Handled = true;
                break;
            case Key.Down:
                OpenRootSubMenu();
                e.Handled = true;
                break;
            case Key.Enter:
                ActivateRoot();
                e.Handled = true;
                break;
            case Key.Home:
                MoveRootToBoundary(-1);
                e.Handled = true;
                break;
            case Key.End:
                MoveRootToBoundary(+1);
                e.Handled = true;
                break;
        }
    }

    private AvTopMenuItem? CurrentRoot()
        => _rootFocusIndex >= 0 && _rootFocusIndex < _rootItems.Count ? _rootItems[_rootFocusIndex] : null;

    private void MoveRootFocus(int delta)
    {
        var roots = _rootItems;
        if (roots.Count == 0) return;

        var idx = _rootFocusIndex;
        if (idx < 0 || idx >= roots.Count)
        {
            // 焦点不在根级（如刚从弹出返回）：从当前选中项或边界开始
            idx = SelectedKey != null ? FindRootIndex(SelectedKey) : (delta > 0 ? -1 : roots.Count);
            if (idx < 0) idx = delta > 0 ? -1 : roots.Count;
        }

        var next = idx + delta;
        while (next >= 0 && next < roots.Count && (roots[next].Item?.IsDisabled == true || !roots[next].IsVisible))
        {
            next += delta;
        }
        if (next < 0 || next >= roots.Count) return; // 边界钳制

        FocusRoot(roots[next], next);
    }

    private void MoveRootToBoundary(int direction)
    {
        var roots = _rootItems;
        if (roots.Count == 0) return;

        int index = direction > 0 ? roots.Count - 1 : 0;
        while (index >= 0 && index < roots.Count && (roots[index].Item?.IsDisabled == true || !roots[index].IsVisible))
        {
            index -= direction;
        }
        if (index < 0 || index >= roots.Count) return;

        FocusRoot(roots[index], index);
    }

    private void HandleRootRight()
    {
        var entry = CurrentRoot();
        if (entry == null || entry.Item == null || entry.Item.IsDisabled) return;

        if (entry.Item.HasChildren())
        {
            OpenPopup(entry);
        }
        else
        {
            MoveRootFocus(+1);
        }
    }

    private void OpenRootSubMenu()
    {
        var entry = CurrentRoot();
        if (entry?.Item?.HasChildren() != true || entry.Item.IsDisabled) return;
        OpenPopup(entry);
    }

    private void ActivateRoot()
    {
        var entry = CurrentRoot();
        if (entry == null || entry.Item == null || entry.Item.IsDisabled) return;

        if (entry.Item.HasChildren())
        {
            OpenPopup(entry);
        }
        else
        {
            SelectItem(entry.Item, NavMenuSelectionSource.Keyboard);
        }
    }

    private void FocusRoot(AvTopMenuItem control, int index)
    {
        FocusControl(control);
        _rootFocusIndex = index;
    }

    private int FindRootIndex(string key)
    {
        for (int i = 0; i < _rootItems.Count; i++)
        {
            if (string.Equals(_rootItems[i].Key, key, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private void FocusControl(AvTopMenuItem control)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        topLevel?.FocusManager?.Focus(control, NavigationMethod.Directional, KeyModifiers.None);
        control.BringIntoView();

        // 指针点击聚焦时同步根级焦点索引，保证后续 ←→ 导航起点正确（§8）
        if (control.IsRoot)
        {
            int idx = FindRootIndex(control.Key);
            if (idx >= 0) _rootFocusIndex = idx;
        }
    }

    /// <summary>Tab 进入菜单：焦点落在当前选中项；无选中项落在第一项（§9.1）。</summary>
    private void OnMenuGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (e.Source != this) return; // 焦点已在内部项上，不干预

        Dispatcher.UIThread.Post(() =>
        {
            if (!IsEffectivelyVisible) return;

            var key = SelectedKey;
            if (key != null)
            {
                int idx = FindRootIndex(key);
                if (idx >= 0)
                {
                    FocusRoot(_rootItems[idx], idx);
                    return;
                }
            }

            for (int i = 0; i < _rootItems.Count; i++)
            {
                if (_rootItems[i].Item?.IsDisabled == true || !_rootItems[i].IsVisible) continue;
                FocusRoot(_rootItems[i], i);
                return;
            }
        });
    }

    #endregion

    #region 弹出面板管理（§12）

    /// <summary>弹出链（内层在上）。</summary>
    private readonly Stack<PopupState> _popupStack = new();

    private DispatcherTimer? _openTimer;
    private DispatcherTimer? _closeTimer;

    /// <summary>打开定时器对应的待打开锚点（指针在延迟窗口内离开时据此取消）。</summary>
    private AvTopMenuItem? _openScheduledFor;

    private TimeSpan GetHoverDelay()
    {
        // 悬停延迟 = Av.Duration.TopMenu.Hover（ReducedMotion 时归零，§12.5）
        if (AnimationBootstrap.IsInitialized)
        {
            try
            {
                return AnimationBootstrap.DurationProvider.Get("TopMenu.Hover", TransitionKind.Opacity);
            }
            catch
            {
                // 回退资源
            }
        }
        // TryFindResource 实例成员遮蔽扩展方法，改用显式静态调用
        if (ResourceNodeExtensions.TryFindResource(this, "Av.Duration.TopMenu.Hover", out var value) && value is TimeSpan ts) return ts;
        return TimeSpan.FromMilliseconds(80);
    }

    internal void SchedulePopupOpen(AvTopMenuItem itemControl)
    {
        if (Trigger != TopMenuTrigger.Hover) return; // 仅 Hover 模式由悬停触发
        if (itemControl?.Item?.HasChildren() != true || itemControl.Item.IsDisabled) return;

        // 该项的弹出面板已在该链内打开（栈顶或更下层锚点，含其级联）：
        // 指针回到已展开的锚点 → 保持现状——既不能重复打开（重建面板会闪烁），
        // 也要取消可能挂起的关闭定时器（否则指针从面板/级联移回锚点后 80ms 面板仍会被关掉）。
        // 旧实现只比对栈顶：指针从级联内容回到根锚点时栈顶是级联项，会误判"未打开"→
        // 安排重开 → CloseConflictingPopups 折叠整链再重开，造成弹出闪烁 + 展开箭头来回切换。
        if (_popupStack.Any(state => ReferenceEquals(state.Anchor, itemControl)))
        {
            CancelTimers();
            return;
        }

        CancelTimers();
        var delay = GetHoverDelay();
        _openTimer = new DispatcherTimer { Interval = delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1) };
        _openScheduledFor = itemControl; // 记录待打开锚点：离开该锚点（打开定时器尚未触发）时取消，避免幽灵展开
        _openTimer.Tick += (_, _) =>
        {
            _openTimer?.Stop();
            _openScheduledFor = null;
            // 指针悬停打开不抢占焦点（焦点环留给键盘；§9.3）——否则面板首项被自动聚焦，
            // 一打开就带出 :focus 描边框（用户 2026-09-03 反馈首项"黑色边框"多余）。
            // 键盘（↓/→/Enter，见 OnMenuKeyDown）或点击面板项时再移入焦点。
            OpenPopup(itemControl, focusFirst: false);
        };
        _openTimer.Start();
    }

    internal void SchedulePopupClose(AvTopMenuItem itemControl)
    {
        if (Trigger != TopMenuTrigger.Hover) return; // Click 模式由 Light Dismiss / 点击关闭

        // 退出的项就是"待打开锚点"（进入后未及延迟便离开）→ 取消打开定时器，
        // 防止面板在指针离开后仍打开（幽灵展开 + 箭头误切换）。与弹出链是否已开无关。
        if (ReferenceEquals(_openScheduledFor, itemControl))
        {
            CancelTimers();
        }

        // 弹出链未打开时无关闭可言（打开定时器已在上方处理）
        if (_popupStack.Count == 0) return;

        // 仅当退出的项是整条链的根锚点（栈底一级项）时安排关闭——面板内项由面板自身的 PointerExited 覆盖
        var bottom = BottomAnchor();
        if (bottom == null || !ReferenceEquals(bottom, itemControl)) return;

        // 退出事件与进入事件可能交错（如从锚点移入面板瞬间），
        // 指针仍在链上时先不安排关闭；遗漏的进入事件由关闭定时器 tick 前的复查兜底。
        if (IsPointerOverPopupChain())
        {
            CancelTimers();
            return;
        }

        CancelTimers();
        var delay = GetHoverDelay();
        _closeTimer = new DispatcherTimer { Interval = delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(1) };
        _closeTimer.Tick += (_, _) => ExecuteHoverClose();
        _closeTimer.Start();
    }

    /// <summary>
    /// 悬停关闭执行（关闭定时器 tick 入口）。关闭前复查指针是否仍在菜单链上
    /// （锚点或其弹出面板内容）：Enter/Exit 事件若因面板开合、焦点迁移等错过配对，
    /// 可能残留一条"指针已离开"的关闭定时器；此时指针实际仍在链上，
    /// 直接关闭会造成展开面板闪关——展开箭头随之反复切换。指针在链上则保持打开。
    /// </summary>
    private void ExecuteHoverClose()
    {
        _closeTimer?.Stop();
        if (IsPointerOverPopupChain()) return; // 指针仍在锚点/面板链上 → 保持打开
        CloseAllPopups();
    }

    /// <summary>指针是否仍落在弹出链上（根锚点项或任一弹出面板内容区域）。</summary>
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

    private void CancelTimers()
    {
        _openTimer?.Stop();
        _openTimer = null;
        _closeTimer?.Stop();
        _closeTimer = null;
        _openScheduledFor = null;
    }

    /// <summary>整条链的根锚点（栈底一级项）。</summary>
    private AvTopMenuItem? BottomAnchor()
        => _popupStack.Count > 0 ? _popupStack.Reverse().FirstOrDefault()?.Anchor : null;

    /// <summary>
    /// 打开弹出面板（§12.4）：根级 Placement=BottomEdgeAlignedLeft（下拉）、级联 RightEdgeAlignedTop（右飞）；
    /// MaxHeight 绑定令牌、阴影令牌、IsLightDismissEnabled + 焦点追踪。
    /// 打开时写回 OpenKeys 并触发 SubMenuOpened。
    /// </summary>
    internal void OpenPopup(AvTopMenuItem anchor) => OpenPopup(anchor, focusFirst: true);

    private void OpenPopup(AvTopMenuItem anchor, bool focusFirst)
    {
        var item = anchor.Item;
        if (item == null || !item.HasChildren() || item.IsDisabled) return;
        if (_popupStack.Count > 0 && ReferenceEquals(_popupStack.Peek().Anchor, anchor)) return; // 已打开

        // 关闭冲突面板：锚点是链内成员 → 只关其更内层；否则整链关闭后新建（§12.1 单一链）
        CloseConflictingPopups(anchor);
        if (_popupStack.Count > 0 && ReferenceEquals(_popupStack.Peek().Anchor, anchor)) return; // 关闭后锚点面板已是顶层 → 已打开

        // 展开协议：锚点 Key 并入 OpenKeys（祖先必然已打开）
        if (!_openKeys.Contains(item.Key))
        {
            UpdateOpenKeysInternal(set => set.Add(item.Key));
        }

        anchor.SetOpen(true, animate: false);

        // 构建面板内容
        var items = new List<AvTopMenuItem>();
        var inner = new StackPanel();
        var scroller = new ScrollViewer
        {
            Content = inner,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        };
        var border = new Border
        {
            Classes = { "topmenu-popup" },
            Child = scroller,
        };
        // 面板外观（背景/边框/圆角/阴影/MaxHeight/MinWidth/内边距）由主题样式 Border.topmenu-popup 提供

        foreach (var child in item.Children ?? Enumerable.Empty<IHierarchicalMenuItem>())
        {
            if (!child.IsVisible) continue;
            var control = CreateItemControl(child, anchor.Depth + 1, isRoot: false);
            items.Add(control);
            inner.Children.Add(control);
        }

        var popup = new Popup
        {
            Placement = anchor.IsRoot ? PlacementMode.BottomEdgeAlignedLeft : PlacementMode.RightEdgeAlignedTop,
            PlacementTarget = anchor,
            // Light Dismiss 覆盖层会铺满整个窗口并拦截命中——悬停模式下它会抢走锚点/菜单栏上的指针
            // （覆盖层一出现锚点即 PointerExited），导致「打开 → 锚点失悬停 → 关闭 → 覆盖层消失 →
            // 锚点重获悬停 → 重开」的自持振荡（面板闪开闪合、展开箭头不停切换）。
            // 悬停模式面板的开合完全由「锚点 + 面板」区域的连续悬停驱动（§12.2），不依赖点击外部关闭，
            // 因此不启用 Light Dismiss；Click 模式保留（点击外部关闭，§12.3）。
            IsLightDismissEnabled = Trigger == TopMenuTrigger.Click,
            OverlayDismissEventPassThrough = false,
            Child = border,
        };

        // 逻辑父级挂到菜单宿主（§12.4）：弹层内容挂载与主题继承依赖此链接——无逻辑父级的
        // Popup 内容不会挂入窗口 overlay 宿主（headless 对照实验实证），表现为
        // 「IsOpen 已置位、锚点箭头保持展开、面板始终不可见」（2026-09-03 实机）。
        // 与 Dropdown/Tooltip 同款做法（Avalonia 内置 ToolTip.Open 一致）。
        ((ISetLogicalParent)popup).SetParent(this);

        // 悬停保持（§12.2）：进入面板取消关闭；离开面板延迟关闭整条链（仅 Hover 模式，SchedulePopupClose 内部拦截）
        border.PointerEntered += (_, _) => CancelTimers();
        border.PointerExited += (_, _) =>
        {
            if (_popupStack.Count > 0 && BottomAnchor() != null)
            {
                SchedulePopupClose(BottomAnchor()!);
            }
        };

        // 焦点追踪（§9.6）：面板失焦且焦点不在链内 → 关闭；聚焦 → 取消关闭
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
        var state = new PopupState(popup, border, anchor, items, inner);
        border.AddHandler(KeyDownEvent, (_, args) => OnPopupKeyDown(state, args), RoutingStrategies.Tunnel);

        // 外部关闭（Light Dismiss / 失焦）也要清理栈内状态与展开集合
        popup.Closed += (_, _) => CleanupPopupState(state);

        _popupStack.Push(state);

        // 先置 IsOpen 让弹层内容挂载，再启动淡入（内容挂载后才有时钟驱动动画；
        // 挂载前启动会导致动画在无时钟状态下立即结束/悬挂——面板停在 Opacity=0 或跳过淡入）
        popup.IsOpen = true;

        // 淡入动画（ReducedMotion 时跳变，§12.5）
        AnimatePopupIn(border);

        RaiseSubMenuOpened(item);

        // 焦点移入面板首个可聚焦项（§9.3）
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
    /// 关闭冲突面板（§12.1 单一链）：
    /// - 锚点是已展开弹出（含其更内层）的锚点 → 仅关闭其更内层；
    /// - 锚点是某打开面板的内容成员（面板内悬停子父项触发级联）→ 仅关闭其所在面板的更内层，
    ///   父面板保持展开（旧实现只认"弹出锚点"为链内成员，面板内子父项被误判为"另一个根项"→
    ///   整链折叠后新建：二级面板消失 + 箭头来回切换，级联无法叠加）；
    /// - 否则（切换到另一个一级项）→ 整链关闭。
    /// </summary>
    private void CloseConflictingPopups(AvTopMenuItem anchor)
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
    /// 关闭最内层弹出面板。IsOpen=false 触发 Popup.Closed → CleanupPopupState 完成状态清理；
    /// 随后按 §9.4 恢复焦点：外层弹出仍开 → 外层锚点；否则 → 当前锚点。
    /// </summary>
    private void CloseInnerPopup()
    {
        if (_popupStack.Count == 0) return;
        var state = _popupStack.Peek();
        state.Popup.IsOpen = false;
        CleanupPopupState(state); // 幂等：即使 Closed 事件异步，也立即完成清理

        // 恢复焦点（§9.4）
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
    /// 清理指定面板（及更内层面板）的栈内状态：卸载项控件、同步展开集合、触发事件。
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

        var anchor = state.Anchor;
        anchor.SetOpen(false, animate: false);

        // 收起时同步展开集合：移除锚点键及其子孙（§12.4；程序化重建时抑制，避免与新集合冲突）
        if (anchor.Item != null && !_suppressOpenKeyCleanup && _openKeys.Contains(anchor.Key))
        {
            UpdateOpenKeysInternal(set => RemoveWithDescendants(set, anchor.Key));
        }
        if (anchor.Item != null)
        {
            RaiseSubMenuClosed(anchor.Item);
        }

        CancelTimers();
    }

    private void CloseAllPopups(bool restoreFocus = true)
    {
        var bottom = BottomAnchor();
        while (_popupStack.Count > 0)
        {
            var state = _popupStack.Peek();
            state.Popup.IsOpen = false;
            CleanupPopupState(state); // 显式清理，不依赖 Closed 事件时序
        }

        if (restoreFocus && bottom != null && bottom.IsEffectivelyVisible)
        {
            FocusControl(bottom);
        }
    }

    /// <summary>程序化重建弹出链（外部 OpenKeys / AutoExpandParent / 初始预置）：无动画、不抢占焦点。</summary>
    private void RebuildPopupChainFromOpenKeys()
    {
        _suppressOpenKeyCleanup = true;
        try
        {
            CloseAllPopups(restoreFocus: false);

            var root = _rootItems.FirstOrDefault(r => _openKeys.Contains(r.Key));
            if (root == null) return;

            var current = root;
            OpenPopup(current, focusFirst: false);

            // 沿打开的子孙下行（单一链路径）
            while (current.Item != null && current.Item.HasChildren() && _openKeys.Contains(current.Key))
            {
                AvTopMenuItem? next = null;
                foreach (var child in current.Item.Children ?? Enumerable.Empty<IHierarchicalMenuItem>())
                {
                    if (!child.IsVisible) continue;
                    if (_openKeys.Contains(child.Key))
                    {
                        next = FindItemControl(child.Key);
                        if (next != null) break;
                    }
                }
                if (next == null) break;
                OpenPopup(next, focusFirst: false);
                current = next;
            }
        }
        finally
        {
            _suppressOpenKeyCleanup = false;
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

    private AvTopMenuItem? CurrentPopupItem(PopupState state)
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

    #endregion

    #region 令牌读取与动画

    /// <summary>悬停/背景过渡时长（项箭头旋转过渡共用，§5.5）。</summary>
    internal TimeSpan GetHoverDuration() => GetDuration("Av.Duration.TopMenu.Hover", TimeSpan.FromMilliseconds(80));

    /// <summary>读取动画时长令牌。优先使用动画系统的 DurationProvider（自动应用 MotionScale，ReducedMotion 时返回 0）；其次读资源；最后回退。</summary>
    private TimeSpan GetDuration(string key, TimeSpan fallback)
    {
        if (AnimationBootstrap.IsInitialized)
        {
            try
            {
                var durationKey = key.StartsWith("Av.Duration.", StringComparison.OrdinalIgnoreCase)
                    ? key.Substring("Av.Duration.".Length)
                    : key;
                return AnimationBootstrap.DurationProvider.Get(durationKey, TransitionKind.TranslateY);
            }
            catch
            {
                // 忽略 provider 异常，走资源回退
            }
        }

        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is TimeSpan ts) return ts;
        if (ResourceNodeExtensions.TryFindResource(this, key, out var raw) && raw is string s && TimeSpan.TryParse(s, out var parsed)) return parsed;
        return fallback;
    }

    private Easing GetEasing(string key, Easing fallback)
    {
        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is string name)
        {
            switch (name)
            {
                case "Decelerate":
                    return new CubicEaseOut();
                case "Accelerate":
                    return new CubicEaseIn();
                case "Linear":
                    return new LinearEasing();
            }
            try
            {
                return Easing.Parse(name);
            }
            catch
            {
                // 未知缓动名 → 回退
            }
        }
        return fallback;
    }

    /// <summary>弹出面板淡入（Av.Duration.TopMenu.Open / Av.Easing.TopMenu.Open；ReducedMotion 时跳变，§12.5）。</summary>
    private async void AnimatePopupIn(Border border)
    {
        var duration = GetDuration("Av.Duration.TopMenu.Open", TimeSpan.FromMilliseconds(150));
        if (duration <= TimeSpan.Zero)
        {
            border.Opacity = 1;
            return;
        }

        border.Opacity = 0;
        var easing = GetEasing("Av.Easing.TopMenu.Open", new CubicEaseOut());

        // 注意：外层命名空间 Av 包含 Av.Animation，简单名 "Animation" 会绑定到命名空间，
        // 故此处用全限定名引用 Avalonia.Animation.Animation。
        var animation = new Avalonia.Animation.Animation
        {
            Duration = duration,
            Easing = easing,
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(Visual.OpacityProperty, 0d) },
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(Visual.OpacityProperty, 1d) },
                },
            }
        };

        try
        {
            await animation.RunAsync(border);
        }
        catch
        {
            // 控件卸载 / 动画中途取消等场景：静默跳过
        }
        border.Opacity = 1;
    }

    #endregion

    #region PopupState

    private sealed class PopupState
    {
        public PopupState(Popup popup, Border border, AvTopMenuItem anchor, List<AvTopMenuItem> items, StackPanel itemsPanel)
        {
            Popup = popup;
            Border = border;
            Anchor = anchor;
            Items = items;
            ItemsPanel = itemsPanel;
        }

        public Popup Popup { get; }
        public Border Border { get; }
        public AvTopMenuItem Anchor { get; }
        public List<AvTopMenuItem> Items { get; }
        public StackPanel ItemsPanel { get; }
        public int FocusIndex { get; set; } = -1;
    }

    #endregion
}
