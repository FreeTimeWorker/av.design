using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Breadcrumb.Enums;
using Av.Breadcrumb.Models;

namespace Av.Breadcrumb.Controls;

public partial class AvBreadcrumb
{
    #region 内部状态

    /// <summary>渲染序列（§6.4）：作为 <c>Items</c> 的呈现源，由 ItemsSource / MaxVisible / IsExpanded 驱动重建。</summary>
    private ObservableCollection<object?> _renderedItems = new();

    /// <summary>渲染位 → 数据源全量索引的映射（省略号位为 -1），用于 ItemClicked 的 Index 与 IsLast 注入。</summary>
    private readonly List<int> _renderedIndexMap = new();

    /// <summary>当前数据源快照（含 null 项）。</summary>
    private List<object?>? _sourceItems;

    /// <summary>数据源项数（用于 IsLast 判定）。</summary>
    private int _sourceCount;

    /// <summary>重建守卫：SetCurrentValue(ItemsSource) 触发的回环调用直接跳过。</summary>
    private bool _isSettingRenderedItems;

    #endregion

    #region 数据源订阅

    private void OnItemsSourceChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_isSettingRenderedItems) return;

        if (e.OldValue is INotifyCollectionChanged oldNcc)
        {
            oldNcc.CollectionChanged -= OnSourceCollectionChanged;
        }

        if (e.NewValue is INotifyCollectionChanged newNcc)
        {
            newNcc.CollectionChanged += OnSourceCollectionChanged;
        }

        _sourceItems = e.NewValue is IEnumerable en ? new List<object?>(en.Cast<object?>()) : null;
        OnCollapseInputChanged();
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isSettingRenderedItems) return;

        _sourceItems = sender is IEnumerable en ? new List<object?>(en.Cast<object?>()) : null;
        OnCollapseInputChanged();
    }

    #endregion

    #region 折叠逻辑（§6）

    /// <summary>
    /// ItemsSource / MaxVisible 等折叠输入变化：重置 <c>IsExpanded</c>（§6.3）并重建渲染序列。
    /// </summary>
    private void OnCollapseInputChanged()
    {
        SetIsExpanded(false);
        RebuildRenderedItems();
    }

    /// <summary>
    /// 重建渲染序列（§6.4）：
    /// <list type="bullet">
    /// <item><c>MaxVisible &lt;= 0</c> 或项数未超限或已展开 → 全量顺序渲染；</item>
    /// <item>否则折叠：首项恒显示 + 省略号 + 末尾 <c>effectiveMax - 2</c> 项（总槽位 = MaxVisible，§1 视觉概览 / §6.2 渲染序列）；<c>MaxVisible &lt; 3</c> 时钳制为 3。</item>
    /// </list>
    /// 折叠判定的「项数」为渲染项数——禁用项仍计入折叠计数（§6.1），避免用户视角位置跳动。
    /// </summary>
    private void RebuildRenderedItems()
    {
        var source = _sourceItems;
        var count = source?.Count ?? 0;
        _sourceCount = count;

        var collapsed = MaxVisible > 0 && count > MaxVisible;
        var effectiveMax = MaxVisible;
        if (collapsed && effectiveMax < 3) effectiveMax = 3; // §6.1 钳制：至少「首 + 省略号 + 尾」3 槽位

        var list = new List<object?>(count);
        _renderedIndexMap.Clear();

        if (!collapsed || IsExpanded)
        {
            // 全量渲染（未折叠 / 已展开）
            for (var i = 0; i < count; i++)
            {
                list.Add(source![i]);
                _renderedIndexMap.Add(i);
            }
        }
        else
        {
            // 折叠：首项 + 省略号标记 + 末尾 effectiveMax - 2 项。
            // 槽位数 = 1（首）+ 1（省略号）+ 尾 = effectiveMax，
            // 与文档 §1 视觉概览 / §6.2 渲染序列 / 钳制「3 槽位」说明一致
            // （§6.1 文字「末尾 MaxVisible-1 项」与各示例序列矛盾，以渲染序列为准）。
            list.Add(source![0]);
            _renderedIndexMap.Add(0);

            list.Add(new BreadcrumbCollapsedItem(EllipsisText));
            _renderedIndexMap.Add(-1);

            var tailCount = effectiveMax - 2;
            for (var i = count - tailCount; i < count; i++)
            {
                list.Add(source[i]);
                _renderedIndexMap.Add(i);
            }
        }

        SetHasMore(collapsed);

        // 以渲染序列替换 ItemsSource（守卫防回环）
        _renderedItems = new ObservableCollection<object?>(list);
        if (!_isSettingRenderedItems)
        {
            _isSettingRenderedItems = true;
            try
            {
                SetCurrentValue(ItemsControl.ItemsSourceProperty, _renderedItems);
            }
            finally
            {
                _isSettingRenderedItems = false;
            }
        }

        UpdatePseudoClasses();
    }

    /// <summary>
    /// 翻转 <c>IsExpanded</c>（点击省略号 / 折叠输入变化），重建渲染序列并维护焦点链（§11.3）。
    /// </summary>
    private void SetIsExpanded(bool value)
    {
        if (_isExpanded == value) return;

        var wasEllipsisFocused = IsEllipsisContainerFocused();
        var old = _isExpanded;
        _isExpanded = value;
        RaisePropertyChanged(IsExpandedProperty, old, value);

        RebuildRenderedItems();
        RestoreFocusAfterRebuild(wasEllipsisFocused);
    }

    private void SetHasMore(bool value)
    {
        if (_hasMore == value) return;

        var old = _hasMore;
        _hasMore = value;
        RaisePropertyChanged(HasMoreProperty, old, value);
    }

    #endregion

    #region 省略号点击（MVP：展开全部）

    private void OnChildEllipsisClicked(object? sender, RoutedEventArgs e)
    {
        // MVP 定案：点击省略号展开全部；CollapseBehavior.Dropdown 当前退化为 ExpandAll（§3 / §16）
        SetIsExpanded(true);
    }

    #endregion

    #region 容器生成与数据映射（§5）

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return new AvBreadcrumbItem();
    }

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not AvBreadcrumbItem;
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);

        if (container is AvBreadcrumbItem bc)
        {
            PopulateContainer(bc, item, index);
        }
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        base.ClearContainerForItemOverride(container);

        if (container is AvBreadcrumbItem bc)
        {
            bc.ClearValue(AvBreadcrumbItem.TextProperty);
            bc.ClearValue(AvBreadcrumbItem.IconProperty);
            bc.ClearValue(AvBreadcrumbItem.CommandProperty);
            bc.ClearValue(AvBreadcrumbItem.CommandParameterProperty);
            bc.ClearValue(AvBreadcrumbItem.IsCurrentProperty);
            bc.ClearValue(AvBreadcrumbItem.IsDisabledProperty);
            bc.ClearValue(AvBreadcrumbItem.IsLastProperty);
            bc.ClearValue(AvBreadcrumbItem.IsEllipsisProperty);
            bc.ClearValue(AvBreadcrumbItem.SeparatorProperty);
            bc.ClearValue(AvBreadcrumbItem.SeparatorTemplateProperty);

            bc.SourceItem = null;
            bc.SourceIndex = -1;
            bc.SourceCommandBroken = false;
        }
    }

    /// <summary>注入上下文并刷新一个已实现容器（Prepare / RefreshRealizedContainers 共用）。</summary>
    private void PopulateContainer(AvBreadcrumbItem bc, object? item, int index)
    {
        var isEllipsis = item is BreadcrumbCollapsedItem;
        var sourceIndex = index >= 0 && index < _renderedIndexMap.Count ? _renderedIndexMap[index] : -1;

        // 注入上下文（§2.3 注：Separator / SeparatorTemplate / IsLast 等由容器准备阶段注入）
        bc.SourceItem = isEllipsis ? null : item;
        bc.SourceIndex = sourceIndex;
        bc.ParentIsClickable = IsClickable;
        bc.ParentLastItemIsLink = LastItemIsLink;

        var data = ResolveItem(item, isEllipsis);

        bc.SetCurrentValue(AvBreadcrumbItem.IsEllipsisProperty, isEllipsis);
        bc.SetCurrentValue(AvBreadcrumbItem.IsLastProperty, sourceIndex >= 0 && sourceIndex == _sourceCount - 1);
        bc.SetCurrentValue(AvBreadcrumbItem.TextProperty, data.Text);
        bc.SetCurrentValue(AvBreadcrumbItem.IconProperty, data.Icon);
        bc.SetCurrentValue(AvBreadcrumbItem.CommandProperty, data.Command);
        bc.SetCurrentValue(AvBreadcrumbItem.CommandParameterProperty, data.CommandParameter);
        bc.SetCurrentValue(AvBreadcrumbItem.IsCurrentProperty, data.IsCurrent);
        bc.SetCurrentValue(AvBreadcrumbItem.IsDisabledProperty, data.IsDisabled);
        bc.SetCurrentValue(AvBreadcrumbItem.SeparatorProperty, Separator);
        bc.SetCurrentValue(AvBreadcrumbItem.SeparatorTemplateProperty, SeparatorTemplate);

        // 内容优先级（§2.3）：Content 显式/ItemTemplate 场景保留数据项；否则清空走 Text 渲染
        if (isEllipsis)
        {
            // 省略号项不受用户 ItemTemplate 影响（§6.3）
            bc.SetCurrentValue(ContentControl.ContentProperty, null);
            bc.SetCurrentValue(ContentControl.ContentTemplateProperty, null);
        }
        else if (ItemTemplate is null)
        {
            bc.SetCurrentValue(ContentControl.ContentProperty, null);
        }

        bc.UpdateItemState();
    }

    /// <summary>数据项 → 「文本/图标/命令/参数/当前页/禁用」六元组解析（§5.2 优先级）。</summary>
    private BreadcrumbItemData ResolveItem(object? item, bool isEllipsis)
    {
        if (isEllipsis)
        {
            return new BreadcrumbItemData(EllipsisText, null, null, null, false, false, false);
        }

        switch (item)
        {
            case null:
                return new BreadcrumbItemData(null, null, null, null, false, false, false);

            case BreadcrumbItem bi:
                return new BreadcrumbItemData(bi.Text, bi.Icon, bi.Command, bi.CommandParameter, bi.IsCurrent, bi.IsDisabled, false);

            case string s:
                return new BreadcrumbItemData(s, null, null, null, false, false, false);

            default:
                {
                    // 反射路径映射（§5.3，参照 AvCheckBoxGroup.GetPathValue 模式）
                    var text = GetPathValue(item, TextPath) as string;
                    if (string.IsNullOrEmpty(text)) text = item.ToString();

                    var icon = GetPathValue(item, IconPath);
                    var command = GetPathValue(item, CommandPath) as ICommand;
                    var parameter = GetPathValue(item, CommandParameterPath);
                    var isCurrent = GetPathValue(item, IsCurrentPath) is bool c && c;
                    var isDisabled = GetPathValue(item, IsDisabledPath) is bool d && d;

                    // §5.3：CommandPath 已设置但读取结果非 ICommand → 该项不可点击（配置错误兜底，静默）
                    var commandBroken = !string.IsNullOrWhiteSpace(CommandPath) && command is null;

                    return new BreadcrumbItemData(text, icon, command, parameter, isCurrent, isDisabled, commandBroken);
                }
        }
    }

    private static object? GetPathValue(object obj, string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;

        var prop = obj.GetType().GetProperty(
            path!,
            BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
        return prop?.GetValue(obj);
    }

    private readonly record struct BreadcrumbItemData(
        string? Text, object? Icon, ICommand? Command, object? CommandParameter,
        bool IsCurrent, bool IsDisabled, bool CommandBroken);

    #endregion

    #region 容器上下文刷新（Separator / IsClickable / LastItemIsLink 等属性变化时）

    /// <summary>遍历已实现容器重放注入逻辑（不重建集合）。</summary>
    private void RefreshRealizedContainers()
    {
        var containers = GetRealizedContainers().ToList();
        foreach (var container in containers)
        {
            if (container is not AvBreadcrumbItem bc) continue;

            var item = ItemFromContainer(bc);
            var index = IndexFromContainer(bc);
            PopulateContainer(bc, item, index);
        }
    }

    #endregion

    #region 焦点链维护（§11.3）

    /// <summary>当前焦点是否在某个属于本控件的省略号容器上。</summary>
    private bool IsEllipsisContainerFocused()
    {
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        return focused is AvBreadcrumbItem item
               && item.IsEllipsis
               && ReferenceEquals(this, ItemsControlFromItemContainer(item));
    }

    /// <summary>
    /// 重建后恢复焦点：省略号被移除 → 焦点落到原省略号位置对应的第一个展开项（渲染位 1），失败则归还控件自身；
    /// 其他被移除项 → 归还控件自身，避免焦点丢失。
    /// </summary>
    private void RestoreFocusAfterRebuild(bool wasEllipsisFocused)
    {
        if (wasEllipsisFocused)
        {
            // 容器在下一布局帧才生成，延迟到 Loaded 优先级尝试
            Dispatcher.UIThread.Post(() =>
            {
                if (ContainerFromIndex(1) is Control c && c.IsEffectivelyVisible && c.Focusable)
                {
                    if (!c.Focus()) Focus();
                }
                else
                {
                    Focus();
                }
            }, DispatcherPriority.Loaded);
            return;
        }

        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (focused is Visual fv
            && !ReferenceEquals(fv, this)
            && IsDescendantOfBreadcrumb(fv)
            && !fv.IsAttachedToVisualTree())
        {
            Focus();
        }
    }

    private bool IsDescendantOfBreadcrumb(Visual? v)
    {
        var current = v;
        while (current is not null)
        {
            if (ReferenceEquals(current, this)) return true;
            current = current.GetVisualParent();
        }

        return false;
    }

    #endregion

    #region 伪类（§9.1）

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":has-more", HasMore);
        PseudoClasses.Set(":collapsed", HasMore && !IsExpanded);
        PseudoClasses.Set(":expanded", IsExpanded);
        PseudoClasses.Set(":behavior-expandall", CollapseBehavior == BreadcrumbCollapseBehavior.ExpandAll);
        PseudoClasses.Set(":behavior-dropdown", CollapseBehavior == BreadcrumbCollapseBehavior.Dropdown);
    }

    #endregion
}
