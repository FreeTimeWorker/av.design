using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Av.CheckBox.Enums;
using Av.CheckBox.Events;
using Av.CheckBox.Models;

namespace Av.CheckBox.Controls;

/// <summary>
/// AvCheckBoxGroup：Av UI 设计系统的复选框组容器。
/// <para>骨架实现（Task B2.2）：继承 <see cref="ItemsControl"/>，通过 <c>ItemsSource</c> 生成
/// <see cref="AvCheckBox"/> 子项，并把子项选中态汇总同步到 <see cref="SelectedValues"/>；
/// 支持字符串/对象数据源 + <c>LabelPath</c>/<c>ValuePath</c>/<c>DisabledPath</c> 路径映射；
/// <c>SelectAll</c> 三态反映"是否全选"并支持外部写入批量切换；
/// 通过伪类 <c>:orientation-*</c> / <c>:grid</c> / <c>:error</c> 驱动主题样式；
/// 模板视觉（面板切换、子项 ContainerStyle）稍后（B2.3）补齐。</para>
/// </summary>
public partial class AvCheckBoxGroup : ItemsControl
{
    #region Styled Properties

    /// <summary>当前选中值集合，双向绑定；元素与子 <c>AvCheckBox.Value</c> 匹配。</summary>
    public static readonly StyledProperty<IList?> SelectedValuesProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, IList?>(
            nameof(SelectedValues),
            defaultBindingMode: BindingMode.TwoWay,
            coerce: CoerceSelectedValues);

    /// <summary>排列方向。默认 <see cref="Orientation.Horizontal"/>。</summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, Orientation>(
            nameof(Orientation),
            Orientation.Horizontal);

    /// <summary>列数：<c>0</c> 表示自动流式布局；<c>&gt;0</c> 时启用 <c>UniformGrid</c> 固定列数。</summary>
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, int>(nameof(Columns), 0);

    /// <summary>子项水平间距。</summary>
    public static readonly StyledProperty<double> ItemSpacingProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, double>(nameof(ItemSpacing), 12d);

    /// <summary>子项行间距（<c>Columns &gt; 0</c> 或换行时生效）。</summary>
    public static readonly StyledProperty<double> RowSpacingProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, double>(nameof(RowSpacing), 8d);

    /// <summary>统一子项尺寸；若子项显式设置 <c>Size</c> 则以子项为准。</summary>
    public static readonly StyledProperty<CheckBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, CheckBoxSize>(nameof(Size), CheckBoxSize.MD);

    /// <summary>组级错误态，触发 <c>:error</c> 伪类；由 FormItem 校验状态传入。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, bool>(nameof(HasError));

    /// <summary>组级错误提示信息。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, string?>(nameof(ErrorMessage));

    /// <summary>当 <c>ItemsSource</c> 为对象集合时，取该属性作为子项 <c>Label</c> 文本。</summary>
    public static readonly StyledProperty<string?> LabelPathProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, string?>(nameof(LabelPath));

    /// <summary>当 <c>ItemsSource</c> 为对象集合时，取该属性作为子项 <c>Value</c> 键。</summary>
    public static readonly StyledProperty<string?> ValuePathProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, string?>(nameof(ValuePath));

    /// <summary>当 <c>ItemsSource</c> 为对象集合时，取该属性判定是否禁用某子项。</summary>
    public static readonly StyledProperty<string?> DisabledPathProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, string?>(nameof(DisabledPath));

    /// <summary>
    /// 反映"是否全选"三态：<c>true</c> 全选 / <c>false</c> 全不选 / <c>null</c> 部分选中；
    /// 写入 <c>true</c>/<c>false</c> 可批量切换。
    /// </summary>
    public static readonly StyledProperty<bool?> SelectAllProperty =
        AvaloniaProperty.Register<AvCheckBoxGroup, bool?>(
            nameof(SelectAll),
            defaultBindingMode: BindingMode.TwoWay);

    #endregion

    #region Direct (Read-only) Properties

    private int _checkedCount;
    /// <summary>当前选中子项数量。</summary>
    public static readonly DirectProperty<AvCheckBoxGroup, int> CheckedCountProperty =
        AvaloniaProperty.RegisterDirect<AvCheckBoxGroup, int>(
            nameof(CheckedCount),
            o => o._checkedCount);

    private int _totalCount;
    /// <summary>子项总数量。</summary>
    public static readonly DirectProperty<AvCheckBoxGroup, int> TotalCountProperty =
        AvaloniaProperty.RegisterDirect<AvCheckBoxGroup, int>(
            nameof(TotalCount),
            o => o._totalCount);

    /// <summary>子项数据源自然禁用态（组级 IsEnabled 组合用，§3）。</summary>
    private readonly Dictionary<AvCheckBox, bool> _naturalEnabled = new();

    #endregion

    #region Routed Events

    /// <summary><c>SelectedValues</c> 变更后触发，附加/移除的值集。</summary>
    public static readonly RoutedEvent<CheckBoxGroupSelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<AvCheckBoxGroup, CheckBoxGroupSelectionChangedEventArgs>(
            nameof(SelectionChanged), RoutingStrategies.Bubble);

    /// <summary><c>SelectAll</c> 三态发生变化时触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> SelectAllChangedEvent =
        RoutedEvent.Register<AvCheckBoxGroup, RoutedEventArgs>(
            nameof(SelectAllChanged), RoutingStrategies.Bubble);

    /// <summary>选中值集合变更事件。</summary>
    public event EventHandler<CheckBoxGroupSelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>全选态变更事件。</summary>
    public event EventHandler<RoutedEventArgs>? SelectAllChanged
    {
        add => AddHandler(SelectAllChangedEvent, value);
        remove => RemoveHandler(SelectAllChangedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动

    static AvCheckBoxGroup()
    {
        SelectedValuesProperty.Changed.AddClassHandler<AvCheckBoxGroup>((o, e) => o.OnSelectedValuesChanged(e));
        SelectAllProperty.Changed.AddClassHandler<AvCheckBoxGroup>((o, e) => o.OnSelectAllChangedInternal(e));

        OrientationProperty.Changed.AddClassHandler<AvCheckBoxGroup>((o, _) => o.UpdatePseudoClasses());
        ColumnsProperty.Changed.AddClassHandler<AvCheckBoxGroup>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvCheckBoxGroup>((o, _) => o.UpdatePseudoClasses());
        // 组级 IsEnabled 传导：false 时所有子项强制禁用（§3）
        IsEnabledProperty.Changed.AddClassHandler<AvCheckBoxGroup>((o, _) => o.SyncChildrenEnabledState());
    }

    #endregion

    #region Ctor

    /// <summary>创建 AvCheckBoxGroup 实例。</summary>
    public AvCheckBoxGroup()
    {
        // 确保 SelectedValues 有默认非空集合
        if (SelectedValues is null)
        {
            SetCurrentValue(SelectedValuesProperty, new AvaloniaList<object?>());
        }

        UpdatePseudoClasses();
    }

    private static IList? CoerceSelectedValues(AvaloniaObject sender, IList? value)
    {
        return value ?? new AvaloniaList<object?>();
    }

    #endregion

    #region 容器生成（骨架版 — 生成 AvCheckBox 并映射数据源）

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return new AvCheckBox();
    }

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not AvCheckBox;
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);

        if (container is not AvCheckBox cb) return;

        // 数据源 → 子项映射
        PopulateChildFromItem(cb, item);

        // 尺寸继承（若子项未显式设置）
        if (!cb.IsSet(AvCheckBox.SizeProperty))
        {
            cb.SetCurrentValue(AvCheckBox.SizeProperty, Size);
        }

        // 订阅子项状态变化
        cb.CheckStateChanged -= OnChildIsCheckedChanged;
        cb.CheckStateChanged += OnChildIsCheckedChanged;

        // 初始化：若 SelectedValues 包含该子项 Value，则勾选
        SyncChildFromSelectedValues(cb);

        // 组级 IsEnabled 传导：记录数据源自然态，与组禁用态组合（§3）
        _naturalEnabled[cb] = cb.IsEnabled;
        cb.IsEnabled = IsEnabled && cb.IsEnabled;

        // 计数重算（容器生成后 TotalCount/CheckedCount 需同步）
        RecalculateCounts();
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        base.ClearContainerForItemOverride(container);
        if (container is AvCheckBox cb)
        {
            cb.CheckStateChanged -= OnChildIsCheckedChanged;
            _naturalEnabled.Remove(cb);
            RecalculateCounts();
        }
    }

    private void PopulateChildFromItem(AvCheckBox cb, object? item)
    {
        switch (item)
        {
            case null:
                cb.Label = null;
                cb.Value = null;
                break;

            case AvCheckBox:
                // 直接使用用户提供的 AvCheckBox 实例；容器即数据项
                return;

            case CheckBoxOption opt:
                cb.Label = opt.Label;
                cb.Value = opt.Value;
                cb.IsEnabled = !opt.IsDisabled;
                break;

            case string s:
                cb.Label = s;
                cb.Value = s;
                break;

            default:
                {
                    // 对象 + Path 映射
                    var label = GetPathValue(item, LabelPath) as string ?? item.ToString();
                    var value = GetPathValue(item, ValuePath) ?? item;
                    var disabled = GetPathValue(item, DisabledPath) is bool b && b;

                    cb.Label = label;
                    cb.Value = value;
                    cb.IsEnabled = !disabled;
                    break;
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

    #endregion

    #region SelectedValues ↔ Children 双向同步

    private bool _isSyncing;

    private void OnChildIsCheckedChanged(object? sender, CheckStateChangedEventArgs e)
    {
        if (_isSyncing) return;
        if (sender is not AvCheckBox cb) return;

        var values = EnsureSelectedValues();
        var value = cb.Value;

        _isSyncing = true;
        try
        {
            var added = new List<object?>();
            var removed = new List<object?>();

            if (cb.IsChecked == true)
            {
                if (!ContainsValue(values, value))
                {
                    values.Add(value);
                    added.Add(value);
                }
            }
            else
            {
                var idx = IndexOfValue(values, value);
                if (idx >= 0)
                {
                    values.RemoveAt(idx);
                    removed.Add(value);
                }
            }

            RecalculateCounts();
            RecalculateSelectAll();

            if (added.Count > 0 || removed.Count > 0)
            {
                var current = values.Cast<object?>().ToList();
                RaiseEvent(new CheckBoxGroupSelectionChangedEventArgs(
                    SelectionChangedEvent, this, added, removed, current));
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void OnSelectedValuesChanged(AvaloniaPropertyChangedEventArgs e)
    {
        // 取消订阅旧集合
        if (e.OldValue is INotifyCollectionChanged oldNcc)
        {
            oldNcc.CollectionChanged -= OnSelectedValuesCollectionChanged;
        }

        if (e.NewValue is INotifyCollectionChanged newNcc)
        {
            newNcc.CollectionChanged += OnSelectedValuesCollectionChanged;
        }

        SyncAllChildrenFromSelectedValues();
    }

    private void OnSelectedValuesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isSyncing) return;
        SyncAllChildrenFromSelectedValues();
    }

    private void SyncAllChildrenFromSelectedValues()
    {
        if (_isSyncing) return;

        _isSyncing = true;
        try
        {
            foreach (var container in GetRealizedContainers())
            {
                if (container is AvCheckBox cb)
                {
                    SyncChildFromSelectedValues(cb);
                }
            }

            RecalculateCounts();
            RecalculateSelectAll();
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void SyncChildFromSelectedValues(AvCheckBox cb)
    {
        var values = SelectedValues;
        var shouldCheck = values != null && ContainsValue(values, cb.Value);
        if (cb.IsChecked != shouldCheck)
        {
            cb.SetCurrentValue(ToggleButton.IsCheckedProperty, shouldCheck);
        }
    }

    private IList EnsureSelectedValues()
    {
        var v = SelectedValues;
        if (v is null)
        {
            v = new AvaloniaList<object?>();
            SetCurrentValue(SelectedValuesProperty, v);
        }
        return v;
    }

    private static bool ContainsValue(IList list, object? value)
    {
        return IndexOfValue(list, value) >= 0;
    }

    private static int IndexOfValue(IList list, object? value)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (Equals(list[i], value)) return i;
        }
        return -1;
    }

    #endregion

    #region SelectAll 三态联动

    private bool _syncingSelectAll;

    private void OnSelectAllChangedInternal(AvaloniaPropertyChangedEventArgs e)
    {
        if (_syncingSelectAll) return;

        // 外部写入 true/false → 批量切换所有非禁用子项
        var target = e.NewValue as bool?;
        if (target is null) return; // null 表示"部分选中"派生态，无需批量切换

        _syncingSelectAll = true;
        _isSyncing = true;
        try
        {
            var values = EnsureSelectedValues();
            var added = new List<object?>();
            var removed = new List<object?>();

            foreach (var container in GetRealizedContainers())
            {
                if (container is not AvCheckBox cb) continue;
                if (!cb.IsEnabled) continue;

                var wantChecked = target == true;
                if (cb.IsChecked != wantChecked)
                {
                    cb.SetCurrentValue(ToggleButton.IsCheckedProperty, wantChecked);
                    if (wantChecked)
                    {
                        if (!ContainsValue(values, cb.Value))
                        {
                            values.Add(cb.Value);
                            added.Add(cb.Value);
                        }
                    }
                    else
                    {
                        var idx = IndexOfValue(values, cb.Value);
                        if (idx >= 0)
                        {
                            values.RemoveAt(idx);
                            removed.Add(cb.Value);
                        }
                    }
                }
            }

            RecalculateCounts();

            if (added.Count > 0 || removed.Count > 0)
            {
                var current = values.Cast<object?>().ToList();
                RaiseEvent(new CheckBoxGroupSelectionChangedEventArgs(
                    SelectionChangedEvent, this, added, removed, current));
            }
        }
        finally
        {
            _isSyncing = false;
            _syncingSelectAll = false;
        }

        RaiseEvent(new RoutedEventArgs(SelectAllChangedEvent, this));
    }

    private void RecalculateSelectAll()
    {
        if (_syncingSelectAll) return;

        var total = 0;
        var checkedCount = 0;
        foreach (var container in GetRealizedContainers())
        {
            if (container is not AvCheckBox cb) continue;
            total++;
            if (cb.IsChecked == true) checkedCount++;
        }

        bool? newState = total == 0
            ? false
            : checkedCount == 0
                ? false
                : checkedCount == total
                    ? true
                    : (bool?)null;

        if (SelectAll != newState)
        {
            _syncingSelectAll = true;
            try
            {
                SetCurrentValue(SelectAllProperty, newState);
            }
            finally
            {
                _syncingSelectAll = false;
            }
            RaiseEvent(new RoutedEventArgs(SelectAllChangedEvent, this));
        }
    }

    /// <summary>组级 IsEnabled 传导：false 时所有子项强制禁用；恢复 true 时回到数据源自然态（§3）。</summary>
    private void SyncChildrenEnabledState()
    {
        var enabled = IsEnabled;
        foreach (var container in GetRealizedContainers())
        {
            if (container is AvCheckBox cb && _naturalEnabled.TryGetValue(cb, out var natural))
            {
                cb.IsEnabled = enabled && natural;
            }
        }
    }

    private void RecalculateCounts()
    {
        // TotalCount 以数据项为准：PrepareContainerForItemOverride 中调用时当前容器
        // 尚未加入 realized 集合，按容器计数会少 1（文档 §3 "子项总数量" 语义为数据项数）
        var total = Items?.Count ?? 0;
        var checkedCount = 0;
        foreach (var container in GetRealizedContainers())
        {
            if (container is not AvCheckBox cb) continue;
            if (cb.IsChecked == true) checkedCount++;
        }

        if (_totalCount != total)
        {
            var old = _totalCount;
            _totalCount = total;
            RaisePropertyChanged(TotalCountProperty, old, _totalCount);
        }

        if (_checkedCount != checkedCount)
        {
            var old = _checkedCount;
            _checkedCount = checkedCount;
            RaisePropertyChanged(CheckedCountProperty, old, _checkedCount);
        }
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] OrientationClasses =
        { ":orientation-horizontal", ":orientation-vertical" };

    private void UpdatePseudoClasses()
    {
        foreach (var c in OrientationClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":orientation-horizontal", Orientation == Orientation.Horizontal);
        PseudoClasses.Set(":orientation-vertical", Orientation == Orientation.Vertical);
        PseudoClasses.Set(":grid", Columns > 0);
        PseudoClasses.Set(":error", HasError);
    }

    #endregion
}
