using System;
using System.Collections.Generic;
using System.Diagnostics;
using Avalonia;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Av.NavMenu.Services;

namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenu 选中逻辑 + OpenKeys 同步 + 事件触发部分（§12.4 / §12.5）。
/// </summary>
public partial class AvNavMenu
{
    #region 选中（SelectedKey）

    /// <summary>
    /// SelectedKey 变化处理（外部赋值 / 内部写回统一入口）。
    /// 覆盖边界规则 ①②③（§12.5）。
    /// </summary>
    private void OnSelectedKeyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_applyingSelection) return; // 内部回退（如置 null）时的递归防护

        _applyingSelection = true;
        try
        {
            var oldValue = (string?)e.OldValue;
            var newValue = (string?)e.NewValue;
            var source = _pendingSelectionSource;
            _pendingSelectionSource = NavMenuSelectionSource.Programmatic;

            // 取消选中（newValue == null）
            if (newValue == null)
            {
                UpdateSelectedItem(null);
                SyncSelectedVisual(null);
                if (!string.Equals(oldValue, newValue))
                {
                    RaiseSelectionChanged(oldValue, null, null, NavMenuSelectionSource.Programmatic);
                }
                return;
            }

            // 数据源尚未就绪（XAML 中 SelectedKey 先于 ItemsSource 设置）：
            // 暂不解析，待 RebuildItems → ReapplySelection 统一处理，避免误回退。
            if (ItemsSource == null)
            {
                UpdateSelectedItem(null);
                SyncSelectedVisual(null);
                return;
            }

            // 可见（在扁平列表中）→ 直接选中（禁用项除外）
            var visible = MenuFlattener.FindByKey(_flat, newValue);
            if (visible != null)
            {
                if (visible.Item.IsDisabled)
                {
                    RollbackDisabledSelection(oldValue, visible.Item);
                    return;
                }

                UpdateSelectedItem(visible.Item);
                SyncSelectedVisual(visible.Item);
                if (!string.Equals(oldValue, newValue))
                {
                    RaiseSelectionChanged(oldValue, newValue, visible.Item, source);
                }
                return;
            }

            // 不可见：定位原始节点
            var node = MenuFlattener.FindNode(ItemsSource, newValue);

            // 边界②：键不存在 → 回退 null
            if (node == null)
            {
                SetCurrentValue(SelectedKeyProperty, null);
                // _applyingSelection 屏蔽了递归回调，null 分支不会执行 → 显式清空 SelectedItem/视觉态
                UpdateSelectedItem(null);
                SyncSelectedVisual(null);
                RaiseSelectionChanged(oldValue, null, null, NavMenuSelectionSource.Programmatic);
                return;
            }

            // 边界⑤：禁用项不可被选中（与用户点击路径 SelectItem 的拒绝规则一致）
            if (node.IsDisabled)
            {
                RollbackDisabledSelection(oldValue, node);
                return;
            }

            // 边界②：存在但被折叠，AutoExpandParent=true → 自动展开祖先后再选中
            if (AutoExpandParent)
            {
                var ancestors = MenuFlattener.ResolveAncestorKeys(ItemsSource, newValue);
                if (ancestors.Count == 0)
                {
                    // 祖先链不可达（目标被隐藏）→ 回退 null
                    SetCurrentValue(SelectedKeyProperty, null);
                    UpdateSelectedItem(null);
                    SyncSelectedVisual(null);
                    RaiseSelectionChanged(oldValue, null, null, NavMenuSelectionSource.Programmatic);
                    return;
                }

                MergeOpenKeys(ancestors);
                visible = MenuFlattener.FindByKey(_flat, newValue);
                UpdateSelectedItem(visible?.Item);
                SyncSelectedVisual(visible?.Item);
                RaiseSelectionChanged(oldValue, newValue, visible?.Item, source);
                return;
            }

            // 边界③：AutoExpandParent=false 且程序化选中不可见项 → 保持 SelectedKey 不变，仅警告
            Debug.WriteLine($"[AvNavMenu] 不可见项 '{newValue}' 不可被程序化选中（AutoExpandParent=false）。");
            UpdateSelectedItem(null);
            SyncSelectedVisual(null);
        }
        finally
        {
            _applyingSelection = false;
        }
    }

    /// <summary>
    /// 数据源重建后重新校验当前 SelectedKey（不改变值时不上抛事件）。
    /// </summary>
    private void ReapplySelection()
    {
        var key = SelectedKey;
        if (key == null)
        {
            UpdateSelectedItem(null);
            SyncSelectedVisual(null);
            return;
        }

        var visible = MenuFlattener.FindByKey(_flat, key);
        if (visible != null && !visible.Item.IsDisabled)
        {
            UpdateSelectedItem(visible.Item);
            SyncSelectedVisual(visible.Item);
            return;
        }

        var node = MenuFlattener.FindNode(ItemsSource, key);
        if (node == null || node.IsDisabled)
        {
            // 键已失效 / 该项已被禁用 → 回退为无选中（不改变值时不上抛事件的口径保持不变）
            if (node is { IsDisabled: true })
            {
                Debug.WriteLine($"[AvNavMenu] 选中项 '{key}' 已禁用，回退为 null。");
                UpdateSelectedItem(null);
                SyncSelectedVisual(null);
            }
            SetCurrentValue(SelectedKeyProperty, null);
            RaiseSelectionChanged(key, null, null, NavMenuSelectionSource.Programmatic);
            return;
        }

        if (AutoExpandParent)
        {
            var ancestors = MenuFlattener.ResolveAncestorKeys(ItemsSource, key);
            if (ancestors.Count == 0)
            {
                SetCurrentValue(SelectedKeyProperty, null);
                RaiseSelectionChanged(key, null, null, NavMenuSelectionSource.Programmatic);
                return;
            }
            MergeOpenKeys(ancestors);
            visible = MenuFlattener.FindByKey(_flat, key);
            UpdateSelectedItem(visible?.Item);
            SyncSelectedVisual(visible?.Item);
        }
        else
        {
            Debug.WriteLine($"[AvNavMenu] 不可见项 '{key}' 不可被程序化选中（AutoExpandParent=false）。");
            UpdateSelectedItem(null);
            SyncSelectedVisual(null);
        }
    }

    /// <summary>
    /// 程序化选中被拒绝（目标项 <c>IsDisabled</c>）：把 SelectedKey 回退到改动前的值，
    /// 并把 SelectedItem 与 :selected 视觉态同步回原来的选中项（禁用项不进入选中态）。
    /// </summary>
    /// <remarks>回退发生在 <c>_applyingSelection</c> 保护的区间内，递归回调已被屏蔽，故需显式同步选中项与视觉态；
    /// 净选中值没有变化，因此<b>不</b>上抛 SelectionChanged。</remarks>
    private void RollbackDisabledSelection(string? oldValue, IHierarchicalMenuItem disabledItem)
    {
        Debug.WriteLine($"[AvNavMenu] 禁用项 '{disabledItem.Key}' 不可被程序化选中，已回退为 '{oldValue ?? "<null>"}'。");

        SetCurrentValue(SelectedKeyProperty, oldValue);
        var oldItem = oldValue == null
            ? null
            : MenuFlattener.FindByKey(_flat, oldValue)?.Item ?? MenuFlattener.FindNode(ItemsSource, oldValue);
        UpdateSelectedItem(oldItem);
        SyncSelectedVisual(oldItem);
    }

    /// <summary>把选中态同步到全部项控件（:selected 伪类）。</summary>
    private void SyncSelectedVisual(IHierarchicalMenuItem? item)
    {
        foreach (var control in EnumerateItems())
        {
            control.SetSelected(item != null && ReferenceEquals(control.Item, item));
        }
    }

    /// <summary>
    /// 用户选中入口（点击 / 键盘确认）。禁用项一律拒绝（§12.5 ⑤）；
    /// 写入 SelectedKey（TwoWay 写回绑定源）+ 执行命令。
    /// </summary>
    internal void SelectItem(IHierarchicalMenuItem item, NavMenuSelectionSource source)
    {
        if (item.IsDisabled) return;

        // 命令执行（参数 = CommandParameter ?? 项自身）；不因选中失败而跳过
        ExecuteItemCommand(item);

        var newKey = item.Key;
        var oldKey = SelectedKey;
        if (string.Equals(oldKey, newKey, StringComparison.Ordinal))
        {
            // 重复点击同一项：不再触发选中事件，命令已执行
            return;
        }

        _pendingSelectionSource = source;
        SetCurrentValue(SelectedKeyProperty, newKey);
    }

    /// <summary>执行项命令（Command null 时静默跳过）。</summary>
    internal void ExecuteItemCommand(IHierarchicalMenuItem item)
    {
        if (item.Command == null) return;
        var parameter = item.CommandParameter ?? item;
        if (item.Command.CanExecute(parameter))
        {
            item.Command.Execute(parameter);
        }
    }

    #endregion

    #region 展开集合（OpenKeys）

    /// <summary>
    /// 外部 → 内部：绑定源修改 OpenKeys。全量替换 _openKeys，
    /// 与旧集合 diff 后触发一次 OpenKeysChanged，再重新展平（§12.4）。
    /// </summary>
    private void OnOpenKeysChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_isSyncingOpenKeys) return; // 内部写回已处理

        var newSet = e.NewValue as IReadOnlySet<string> ?? CoerceOpenKeys(this, (IEnumerable<string>?)e.NewValue) as IReadOnlySet<string>;
        if (newSet == null) newSet = new HashSet<string>(StringComparer.Ordinal);

        var added = new List<string>();
        var removed = new List<string>();
        foreach (var key in newSet)
        {
            if (!_openKeys.Contains(key)) added.Add(key);
        }
        foreach (var key in _openKeys)
        {
            if (!newSet.Contains(key)) removed.Add(key);
        }

        _openKeys.Clear();
        _openKeys.UnionWith(newSet);

        RaiseOpenKeysChanged(added, removed);
        RefreshAfterOpenKeysChange(animate: false);
    }

    /// <summary>
    /// 内部 → 外部：用户展开/折叠（含折叠子孙清理）。计算 diff → SetCurrentValue 写回（TwoWay）→
    /// 触发 OpenKeysChanged → 重新展平。animate=true 时受影响项执行 Height 动画。
    /// </summary>
    private void UpdateOpenKeysInternal(Action<HashSet<string>> mutate, bool animate)
    {
        var oldSet = new HashSet<string>(_openKeys);
        mutate(_openKeys);

        if (_openKeys.SetEquals(oldSet)) return; // 无实际变化（如折叠已折叠项）

        var added = new List<string>();
        var removed = new List<string>();
        foreach (var key in _openKeys)
        {
            if (!oldSet.Contains(key)) added.Add(key);
        }
        foreach (var key in oldSet)
        {
            if (!_openKeys.Contains(key)) removed.Add(key);
        }

        _isSyncingOpenKeys = true;
        try
        {
            SetCurrentValue(OpenKeysProperty, _openKeys.ToList());
        }
        finally
        {
            _isSyncingOpenKeys = false;
        }

        RaiseOpenKeysChanged(added, removed);
        RefreshAfterOpenKeysChange(animate);
    }

    /// <summary>
    /// AutoExpandParent 合并：祖先 Key 并入 _openKeys（不覆盖用户已展开项），再写回。
    /// </summary>
    private void MergeOpenKeys(IReadOnlySet<string> ancestors)
    {
        if (ancestors.Count == 0) return;

        var added = new List<string>();
        foreach (var key in ancestors)
        {
            if (_openKeys.Add(key)) added.Add(key);
        }
        if (added.Count == 0) return;

        _isSyncingOpenKeys = true;
        try
        {
            SetCurrentValue(OpenKeysProperty, _openKeys.ToList());
        }
        finally
        {
            _isSyncingOpenKeys = false;
        }

        RaiseOpenKeysChanged(added, Array.Empty<string>());
        RefreshAfterOpenKeysChange(animate: false);
    }

    /// <summary>OpenKeys 变化后的统一刷新：同步项展开态 → 重展平 → 更新 HasItems。</summary>
    private void RefreshAfterOpenKeysChange(bool animate)
    {
        SyncItemOpenStates(animate);
        RefreshFlat();
        UpdateHasItems();
    }

    private void SyncItemOpenStates(bool animate)
    {
        foreach (var control in EnumerateItems())
        {
            control.SetOpen(_openKeys.Contains(control.Key), animate);
        }
    }

    /// <summary>展开集合是否包含指定 Key。</summary>
    internal bool OpenKeysContains(string key)
        => key != null && _openKeys.Contains(key);

    /// <summary>移除指定键及其全部子孙键（折叠项自动清理，§12.4 要点 2）。</summary>
    private void RemoveWithDescendants(HashSet<string> set, string key)
    {
        set.Remove(key);

        var flatAll = MenuFlattener.FlattenAll(ItemsSource);
        if (flatAll.Count == 0) return;

        int index = -1;
        for (int i = 0; i < flatAll.Count; i++)
        {
            if (string.Equals(flatAll[i].Key, key, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }
        if (index < 0) return;

        // 前序遍历性质：子孙是紧随其后的深度更大的连续段
        var baseDepth = flatAll[index].Depth;
        for (int i = index + 1; i < flatAll.Count; i++)
        {
            if (flatAll[i].Depth <= baseDepth) break;
            set.Remove(flatAll[i].Key);
        }
    }

    /// <summary>清理已失效的 OpenKeys（数据源变更后）。</summary>
    private void CleanupInvalidOpenKeys()
    {
        var invalid = new List<string>();
        foreach (var key in _openKeys)
        {
            if (MenuFlattener.FindNode(ItemsSource, key) == null)
            {
                invalid.Add(key);
            }
        }
        if (invalid.Count == 0) return;

        foreach (var key in invalid) _openKeys.Remove(key);

        _isSyncingOpenKeys = true;
        try
        {
            SetCurrentValue(OpenKeysProperty, _openKeys.ToList());
        }
        finally
        {
            _isSyncingOpenKeys = false;
        }

        RaiseOpenKeysChanged(Array.Empty<string>(), invalid);
        RefreshAfterOpenKeysChange(animate: false);
    }

    #endregion

    #region 用户交互（点击 / 悬停 / 折叠开关）

    /// <summary>
    /// 项点击入口（§13.1 / §13.2 / §Q3）：
    /// - Inline 且未折叠：有子级 → 切换展开/折叠（不执行命令）；叶子 → 选中 + 命令。
    /// - Vertical / 折叠态：有子级 → 打开飞出（带命令时同时选中执行，见 §Q3）；叶子 → 选中 + 命令。
    /// </summary>
    internal void HandleItemPressed(AvNavMenuItem itemControl)
    {
        var item = itemControl.Item;
        if (item == null || item.IsDisabled) return;

        if (item.HasChildren())
        {
            if (Mode == NavMenuMode.Inline && !IsCollapsed)
            {
                // 内联：点击父项切换展开/折叠（Ant 默认行为）
                ToggleOpenItem(itemControl);
                return;
            }

            // Vertical / 折叠态
            OpenPopup(itemControl);
            if (item.Command != null)
            {
                SelectItem(item, NavMenuSelectionSource.User);
                ClosePopupContaining(itemControl);
            }
            return;
        }

        SelectItem(item, NavMenuSelectionSource.User);
        ClosePopupContaining(itemControl);
    }

    /// <summary>若项控件位于飞出面板中，关闭整条飞出链（选中后收起，Ant 同款行为）。</summary>
    private void ClosePopupContaining(AvNavMenuItem itemControl)
    {
        foreach (var state in _popupStack)
        {
            if (state.Items.Contains(itemControl))
            {
                CloseAllPopups();
                return;
            }
        }
    }

    /// <summary>Inline 模式展开/折叠切换（用户交互，带动画）。</summary>
    internal void ToggleOpenItem(AvNavMenuItem itemControl)
    {
        var item = itemControl.Item;
        if (item == null || !item.HasChildren()) return;

        if (itemControl.IsOpen)
        {
            // 折叠：移除该键 + 全部子孙键（§12.4 要点 2）
            UpdateOpenKeysInternal(set => RemoveWithDescendants(set, item.Key), animate: true);
        }
        else
        {
            UpdateOpenKeysInternal(set => set.Add(item.Key), animate: true);
        }
    }

    /// <summary>折叠开关点击：切换 IsCollapsed（TwoWay 写回）。</summary>
    private void ToggleCollapsed()
    {
        SetCurrentValue(IsCollapsedProperty, !IsCollapsed);
    }

    private void OnIsCollapsedChanged()
    {
        UpdatePseudoClasses();
        PropagateCollapsed();
        UpdateCollapseIcon();
        UpdateCollapseToggleAutomation();
        UpdateWidth();
        // 折叠切换关闭全部飞出面板（焦点留在折叠开关按钮上，不恢复到底部锚点）
        CloseAllPopups(restoreFocus: false);
        // 清空内部焦点缓存（§9.6）
        _focusedKey = null;
        _focusIndex = -1;
        RaiseMenuCollapsedChanged();
    }

    private void OnModeChanged()
    {
        UpdatePseudoClasses();
        PropagateMode();
        CloseAllPopups(restoreFocus: false);
        // Vertical → Inline 时已展开项补建内联子级（项自身处理）
        SyncItemOpenStates(animate: false);
    }

    #endregion
}
