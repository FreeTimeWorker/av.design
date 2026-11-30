using System;
using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Styling;
using Av.Tabs.Events;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabs 选中管理：SelectedIndex / SelectedItem 双向同步、键盘导航、关闭流程与相邻选中、
/// 内容区维护（LazyLoad 延迟加载 + 淡入淡出）（Av.Tabs.md §8 / §13.2 / §14）。
/// </summary>
public partial class AvTabs
{
    #region 选中同步

    /// <summary>越界回滚时抑制递归（SetCurrentValue 会再次触发 Changed）。</summary>
    private bool _suppressSelectionSync;

    private static void OnSelectedIndexChanged(AvTabs tabs, AvaloniaPropertyChangedEventArgs e)
    {
        if (tabs._suppressSelectionSync) return;

        var newIndex = e.NewValue as int? ?? -1;
        var count = tabs.Items.Count;

        // XAML 声明式场景：SelectedIndex 属性先于子元素设置（Items 尚空）。
        // 此时仅暂存非负值，选中管道延迟到 OnItemsCollectionChanged 执行，
        // 避免 Items 就绪后 SelectedIndex 停留在 -1 导致内容区空白（Av.Tabs.md §13.2）。
        // -1（合法无选中）仍走正常管道（Items 清空/关闭唯一标签时重置选中）。
        if (count == 0)
        {
            if (newIndex >= 0) return; // 暂存，等待 Items 就绪
            if (newIndex < -1)
            {
                tabs._suppressSelectionSync = true;
                tabs.SetCurrentValue(SelectedIndexProperty, e.OldValue as int? ?? -1);
                tabs._suppressSelectionSync = false;
                return;
            }
            tabs.OnSelectionChangedInternal(e.OldValue as int? ?? -1, newIndex);
            return;
        }

        // 越界值忽略（回滚），不抛异常（Av.Tabs.md §13.2）
        if (newIndex < -1 || newIndex >= count)
        {
            tabs._suppressSelectionSync = true;
            tabs.SetCurrentValue(SelectedIndexProperty, e.OldValue as int? ?? -1);
            tabs._suppressSelectionSync = false;
            return;
        }

        tabs.OnSelectionChangedInternal(e.OldValue as int? ?? -1, newIndex);
    }

    /// <summary>
    /// 选中索引变化后的统一处理：刷新 SelectedItem（Direct）、各项 IsSelected、
    /// 内容区、指示条并抛出 SelectionChanged（Av.Tabs.md §13.2）。
    /// </summary>
    private void OnSelectionChangedInternal(int oldIndex, int newIndex)
    {
        var oldItem = oldIndex >= 0 && oldIndex < Items.Count ? Items[oldIndex] : null;
        var newItem = newIndex >= 0 && newIndex < Items.Count ? Items[newIndex] : null;

        // SelectedItem 派生属性同步
        if (!ReferenceEquals(_selectedItem, newItem))
        {
            var old = _selectedItem;
            _selectedItem = newItem;
            RaisePropertyChanged(SelectedItemProperty, old, _selectedItem);
        }

        SyncItemStates();
        UpdateContent(ContainerFromIndex(newIndex) as AvTabItem);
        ScheduleInkBarUpdate(true);

        // SelectionChanged（Bubble）
        var removed = oldItem is null ? Array.Empty<object>() : new[] { oldItem };
        var added = newItem is null ? Array.Empty<object>() : new[] { newItem };
        RaiseEvent(new SelectionChangedEventArgs(SelectionChangedEvent, removed, added));

        // 焦点跟随选中项（Av.Tabs.md §8 / §9）
        if (newIndex >= 0 && ContainerFromIndex(newIndex) is AvTabItem item)
        {
            item.Focus();
            if (IsScrollable)
            {
                item.BringIntoView();
            }
        }
    }

    /// <summary>
    /// SelectedItem（DirectProperty）写入：反向查找 Items 索引 → 写回 SelectedIndex（未找到 → -1）。
    /// </summary>
    private void SetSelectedItem(object? value)
    {
        var index = -1;
        if (value is not null)
        {
            for (var i = 0; i < Items.Count; i++)
            {
                if (Equals(Items[i], value))
                {
                    index = i;
                    break;
                }
            }
        }
        SetCurrentValue(SelectedIndexProperty, index);
    }

    #endregion

    #region Items 集合变化

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshEffectiveClosableForAll();

        if (Items.Count == 0)
        {
            if (SelectedIndex != -1)
            {
                SetCurrentValue(SelectedIndexProperty, -1); // 触发完整选中管道
            }
            else
            {
                // 兜底：清空可能残留的派生选中项
                SyncSelectionDerivedAfterItemsChanged();
            }
            SyncItemStates();
            UpdateContent(null);
            ScheduleInkBarUpdate(false);
            return;
        }

        // 越界钳制（项增删后自动钳制，Av.Tabs.md §13.2）
        if (SelectedIndex >= Items.Count)
        {
            SetCurrentValue(SelectedIndexProperty, Items.Count - 1);
        }
        else if (SelectedIndex < -1)
        {
            SetCurrentValue(SelectedIndexProperty, -1);
        }
        else
        {
            SyncItemStates();
            // 同索引换对象（如关闭选中项左侧的标签）：刷新派生 SelectedItem、内容与事件
            SyncSelectionDerivedAfterItemsChanged();
            // 项增删 → 重算当前选中项位置（动画）（Av.Tabs.md §12.5）
            ScheduleInkBarUpdate(true);
        }
    }

    /// <summary>
    /// SelectedIndex 未变化但 Items 内容变化时，刷新派生 SelectedItem / 内容区并补发 SelectionChanged。
    /// </summary>
    private void SyncSelectionDerivedAfterItemsChanged()
    {
        var current = SelectedIndex >= 0 && SelectedIndex < Items.Count ? Items[SelectedIndex] : null;
        if (ReferenceEquals(_selectedItem, current)) return;

        var old = _selectedItem;
        _selectedItem = current;
        RaisePropertyChanged(SelectedItemProperty, old, _selectedItem);

        UpdateContent(ContainerFromIndex(SelectedIndex) as AvTabItem);
        ScheduleInkBarUpdate(true);

        var removed = old is null ? Array.Empty<object>() : new[] { old };
        var added = current is null ? Array.Empty<object>() : new[] { current };
        RaiseEvent(new SelectionChangedEventArgs(SelectionChangedEvent, removed, added));
    }

    #endregion

    #region 键盘导航（Av.Tabs.md §8）

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Ctrl+Tab / Ctrl+Shift+Tab 循环
        if (e.Key == Key.Tab && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            var dir = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1;
            SelectCircular(dir);
            e.Handled = true;
            return;
        }

        // 方向键按 Position 决定横/纵（到头停止，不循环）
        var horizontal = Position is Enums.TabsPosition.Top or Enums.TabsPosition.Bottom;
        var delta = 0;
        if (horizontal && e.Key == Key.Right) delta = 1;
        else if (horizontal && e.Key == Key.Left) delta = -1;
        else if (!horizontal && e.Key == Key.Down) delta = 1;
        else if (!horizontal && e.Key == Key.Up) delta = -1;

        if (delta != 0)
        {
            MoveSelection(delta);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Home)
        {
            SelectFirstNonDisabled();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.End)
        {
            SelectLastNonDisabled();
            e.Handled = true;
            return;
        }

        // Enter / Space：在聚焦项上确认选中
        if (e.Key == Key.Enter || e.Key == Key.Space)
        {
            if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is AvTabItem focused)
            {
                OnItemSelectRequested(focused);
                e.Handled = true;
            }
            return;
        }

        // Delete：Closable 且当前项可关闭且未禁用 → 关闭流程
        if (e.Key == Key.Delete)
        {
            if (Closable && ContainerFromIndex(SelectedIndex) is AvTabItem current)
            {
                CloseTab(current);
                e.Handled = true;
            }
        }
    }

    /// <summary>
    /// 顺序移动选中（跳过禁用项；到头停止，不循环）。
    /// </summary>
    private void MoveSelection(int delta)
    {
        var count = Items.Count;
        if (count == 0) return;

        var i = SelectedIndex;
        if (i < 0) i = delta > 0 ? -1 : count; // 无选中时从边界外开始

        while (true)
        {
            i += delta;
            if (i < 0 || i >= count) return; // 到头停止
            if (ContainerFromIndex(i) is AvTabItem item && !item.IsDisabled)
            {
                SetCurrentValue(SelectedIndexProperty, i);
                return;
            }
        }
    }

    private void SelectFirstNonDisabled()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is AvTabItem item && !item.IsDisabled)
            {
                SetCurrentValue(SelectedIndexProperty, i);
                return;
            }
        }
    }

    private void SelectLastNonDisabled()
    {
        for (var i = Items.Count - 1; i >= 0; i--)
        {
            if (ContainerFromIndex(i) is AvTabItem item && !item.IsDisabled)
            {
                SetCurrentValue(SelectedIndexProperty, i);
                return;
            }
        }
    }

    /// <summary>
    /// Ctrl+Tab 循环选中（最后一项后回到第一项）。
    /// </summary>
    private void SelectCircular(int dir)
    {
        var count = Items.Count;
        if (count <= 1) return;

        var i = SelectedIndex;
        if (i < 0) i = dir > 0 ? -1 : count;

        for (var step = 0; step < count; step++)
        {
            i = (i + dir + count) % count;
            if (ContainerFromIndex(i) is AvTabItem item && !item.IsDisabled)
            {
                SetCurrentValue(SelectedIndexProperty, i);
                return;
            }
        }
    }

    /// <summary>
    /// 项容器点击选中请求（跳过禁用）。
    /// </summary>
    private void OnItemSelectRequested(AvTabItem item)
    {
        if (item.IsDisabled) return;
        var index = IndexFromContainer(item);
        if (index >= 0)
        {
            SetCurrentValue(SelectedIndexProperty, index);
        }
    }

    #endregion

    #region 关闭流程（Av.Tabs.md §14.1）

    /// <summary>
    /// 关闭单个标签：校验 → TabClosed（可取消）→ 移除 → 相邻选中。
    /// </summary>
    private void CloseTab(AvTabItem item)
    {
        var index = IndexFromContainer(item);
        if (index < 0) return;
        if (!EffectiveClosable(item)) return;

        // 此时 SelectedIndex 尚未变化（事件时序见 Av.Tabs.md §4）
        var args = new TabClosedEventArgs(TabClosedEvent, this, item, index);
        RaiseEvent(args);
        if (args.Cancel) return;

        RemoveTabAt(index);
    }

    /// <summary>
    /// 移除指定索引的标签：ItemsSource 为可变 IList → 从数据源移除；
    /// 无 ItemsSource → 从 Items 移除；只读集合（IList 但 RemoveAt 不支持 / 非 IList）→ 仅隐藏容器兜底。
    /// </summary>
    private void RemoveTabAt(int index)
    {
        if (ItemsSource is IList list && index < list.Count)
        {
            try
            {
                // 从数据源移除 → Items.CollectionChanged 驱动容器移除与钳制
                list.RemoveAt(index);
                SelectAdjacentAfterRemoval(index);
                return;
            }
            catch (NotSupportedException)
            {
                // 只读 IList（如 ReadOnlyCollection）：走下方容器移除兜底
            }
            catch (InvalidOperationException)
            {
            }
        }

        try
        {
            Items.RemoveAt(index);
            SelectAdjacentAfterRemoval(index);
        }
        catch (InvalidOperationException)
        {
            // 只读 ItemsSource（非 IList）：无法从 Items 移除，隐藏容器兜底（Av.Tabs.md §14.1）
            if (ContainerFromIndex(index) is AvTabItem container)
            {
                container.IsVisible = false;
            }
        }
        catch (NotSupportedException)
        {
            if (ContainerFromIndex(index) is AvTabItem container)
            {
                container.IsVisible = false;
            }
        }
    }

    /// <summary>
    /// 自动选中相邻标签：优先右侧相邻，其次左侧，无剩余 → SelectedIndex = -1（Av.Tabs.md §14.1）。
    /// 仅当被关闭的正是当前选中项（或无选中）时切换相邻选中；
    /// 关闭非选中项时保持当前选中（其索引语义已由钳制 / SyncSelectionDerivedAfterItemsChanged 处理）。
    /// </summary>
    private void SelectAdjacentAfterRemoval(int removedIndex)
    {
        var count = Items.Count;

        // 关闭的是非选中项 → 保持当前选中不动
        if (SelectedIndex != -1 && SelectedIndex != removedIndex)
        {
            return;
        }

        if (count == 0)
        {
            SetCurrentValue(SelectedIndexProperty, -1);
            UpdateContent(null);
            FocusTabArea();
            return;
        }

        var newIndex = removedIndex < count ? removedIndex : removedIndex - 1;
        SetCurrentValue(SelectedIndexProperty, newIndex);
    }

    /// <summary>
    /// 有效可关闭判断（Av.Tabs.md §13.3）：Closable &amp;&amp; IsClosable &amp;&amp; !IsDisabled。
    /// </summary>
    private bool EffectiveClosable(AvTabItem item)
        => Closable && item is not null && !item.IsDisabled && item.IsClosable;

    private void RefreshEffectiveClosableForAll()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is AvTabItem item)
            {
                item.SetEffectiveClosable(EffectiveClosable(item));
            }
        }
    }

    /// <summary>
    /// 关闭后已无标签：焦点回到 TabArea（Av.Tabs.md §9.4 兜底）。
    /// </summary>
    private void FocusTabArea()
    {
        if (_partTabArea is not null)
        {
            _partTabArea.Focusable = true;
            _partTabArea.Focus();
        }
    }

    #endregion

    #region 内容区维护（LazyLoad + 淡入淡出，Av.Tabs.md §14.3）

    private CancellationTokenSource? _contentFadeCts;

    /// <summary>
    /// 将选中项内容挂载到 PART_Content。LazyLoad=true 时首次选中才挂载并缓存（再次切回不重建）。
    /// </summary>
    private void UpdateContent(AvTabItem? item)
    {
        if (_partContent is null) return;

        if (item is null || SelectedIndex < 0)
        {
            _partContent.Content = null;
            _partContent.ContentTemplate = null;
            return;
        }

        if (LazyLoad && !item.IsContentRealized)
        {
            // 首次选中才实例化，并标记缓存
            item.IsContentRealized = true;
        }

        // LazyLoad 缓存语义：Content 始终持有在容器上，重新挂载同一实例即"不重建"；
        // 数据对象场景由 ContentPresenter 按 DataTemplate 延迟实例化。
        _partContent.Content = item.Content;
        _partContent.ContentTemplate = item.ContentTemplate ?? ItemTemplate;

        PlayContentFade();
    }

    /// <summary>
    /// 内容区切换淡入淡出（Av.Duration.Tabs.Content.Fade / Av.Easing.Tabs.Content.Fade；
    /// MotionScale == 0 时直接显示）。
    /// </summary>
    private void PlayContentFade()
    {
        if (_partContent is null) return;

        var motionScale = Av.Theme.Runtime.ThemeManager.Instance.MotionScale;
        if (motionScale == 0)
        {
            CancelContentFade();
            _partContent.Opacity = 1;
            return;
        }

        var duration = GetDuration("Av.Duration.Tabs.Content.Fade", 150) * motionScale;
        var easing = GetEasing("Av.Easing.Tabs.Content.Fade", "CubicEaseOut");

        CancelContentFade();
        var cts = new CancellationTokenSource();
        _contentFadeCts = cts;
        _ = RunOpacityAnimationAsync(_partContent, 0, 1, duration, easing, cts.Token);
    }

    private void CancelContentFade()
    {
        _contentFadeCts?.Cancel();
        _contentFadeCts?.Dispose();
        _contentFadeCts = null;
    }

    private static async System.Threading.Tasks.Task RunOpacityAnimationAsync(
        Animatable target, double from, double to, TimeSpan duration, Easing easing, CancellationToken ct)
    {
        try
        {
            // 注：Avalonia.Animation.Animation 必须全限定（命名空间 Av.Animation 与类型同名会遮蔽简单名）
            var animation = new Avalonia.Animation.Animation
            {
                Duration = duration,
                Easing = easing,
                FillMode = FillMode.Forward
            };
            animation.Children.Add(new KeyFrame
            {
                KeyTime = TimeSpan.Zero,
                Setters = { new Setter(Visual.OpacityProperty, from) }
            });
            animation.Children.Add(new KeyFrame
            {
                KeyTime = duration,
                Setters = { new Setter(Visual.OpacityProperty, to) }
            });
            await animation.RunAsync(target, ct);
            if (!ct.IsCancellationRequested)
            {
                target.SetCurrentValue(Visual.OpacityProperty, to);
            }
        }
        catch (OperationCanceledException)
        {
            // 动画被新动画取代或组件卸载
        }
    }

    #endregion

    #region 令牌读取（时长 / 缓动）

    /// <summary>
    /// 从资源链（控件 → 主题资源）读取令牌，找不到返回 null。
    /// </summary>
    private object? TryGetToken(string key)
    {
        if (Resources is { } resources && resources.TryGetResource(key, null, out var value))
        {
            return value;
        }
        return null;
    }

    /// <summary>
    /// 读取 Av.Duration.* 令牌（TimeSpan），失败时使用默认毫秒数。
    /// </summary>
    private TimeSpan GetDuration(string key, double fallbackMs)
    {
        if (TryGetToken(key) is TimeSpan ts) return ts;
        if (TryGetToken(key) is string s && TimeSpan.TryParse(s, out var parsed)) return parsed;
        if (TryGetToken(key) is double d) return TimeSpan.FromMilliseconds(d);
        if (TryGetToken(key) is int ms) return TimeSpan.FromMilliseconds(ms);
        return TimeSpan.FromMilliseconds(fallbackMs);
    }

    /// <summary>
    /// 读取 Av.Easing.* 令牌（字符串名或 Easing 实例），失败时使用默认缓动名。
    /// </summary>
    private Easing GetEasing(string key, string fallbackName)
    {
        if (TryGetToken(key) is Easing easing) return easing;
        if (TryGetToken(key) is string name && !string.IsNullOrEmpty(name))
        {
            try
            {
                return Easing.Parse(name);
            }
            catch
            {
                // 非法缓动名 → 回退
            }
        }
        try
        {
            return Easing.Parse(fallbackName);
        }
        catch
        {
            return new CubicEaseOut();
        }
    }

    #endregion
}
