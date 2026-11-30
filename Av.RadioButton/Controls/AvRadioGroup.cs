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
using Av.RadioButton.Enums;
using Av.RadioButton.Events;
using Av.RadioButton.Models;

namespace Av.RadioButton.Controls;

/// <summary>
/// AvRadioGroup：Av UI 设计系统的单选按钮组容器。
/// <para>骨架实现（Task B3.2）：继承 <c>Avalonia.Controls.ItemsControl</c>，通过 <c>ItemsSource</c> 生成
/// <see cref="AvRadioButton"/> 子项，并把"组内唯一被选中"状态汇总为强类型值 <see cref="SelectedValue"/>。
/// 支持字符串/对象数据源 + <c>LabelPath</c>/<c>ValuePath</c>/<c>DisabledPath</c> 路径映射；
/// <c>GroupName</c> 透传机制确保容器外互斥隔离；
/// <c>SelectedValue</c> ↔ 子项 <c>IsChecked</c> 双向同步（含 <c>_isSyncing</c> 递归保护）；
/// <c>SelectedItem</c> 从 <c>ItemsSource</c> 反查；<c>IsAnySelected</c> 派生自 <c>SelectedValue != null</c>；
/// <c>SelectionChanging</c> 拦截事件（Tunnel 路由）支持取消切换；
/// 通过伪类 <c>:variant-*</c> / <c>:orientation-*</c> / <c>:grid</c> / <c>:error</c> 驱动主题样式；
/// 模板视觉（Button 变体外框 / WrapPanel/UniformGrid 切换 / 子项 ContainerStyle）稍后（B3.3）补齐。</para>
/// </summary>
public partial class AvRadioGroup : Avalonia.Controls.ItemsControl
{
    #region Styled Properties

    /// <summary>当前选中值，双向绑定；与子 <c>AvRadioButton.Value</c> 匹配。</summary>
    public static readonly StyledProperty<object?> SelectedValueProperty =
        AvaloniaProperty.Register<AvRadioGroup, object?>(
            nameof(SelectedValue),
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// 透传给所有子 <c>AvRadioButton.GroupName</c>，确保容器外互斥隔离。
    /// <para>若容器自身 <c>GroupName</c> 为 <c>null</c>，则自动生成一个内部唯一 ID（运行时 GUID）作为默认值。</para>
    /// </summary>
    public static readonly StyledProperty<string?> GroupNameProperty =
        AvaloniaProperty.Register<AvRadioGroup, string?>(nameof(GroupName));

    /// <summary>排列方向。默认 <see cref="Orientation.Vertical"/>（单选更常用垂直）。</summary>
    public static readonly StyledProperty<Orientation> OrientationProperty =
        AvaloniaProperty.Register<AvRadioGroup, Orientation>(
            nameof(Orientation),
            Orientation.Vertical);

    /// <summary>列数：<c>0</c> 表示自动流式布局；<c>&gt;0</c> 时启用 <c>UniformGrid</c> 固定列数。</summary>
    public static readonly StyledProperty<int> ColumnsProperty =
        AvaloniaProperty.Register<AvRadioGroup, int>(nameof(Columns), 0);

    /// <summary>子项水平间距。</summary>
    public static readonly StyledProperty<double> ItemSpacingProperty =
        AvaloniaProperty.Register<AvRadioGroup, double>(nameof(ItemSpacing), 8d);

    /// <summary>子项行间距（<c>Columns &gt; 0</c> 或换行时生效）。</summary>
    public static readonly StyledProperty<double> RowSpacingProperty =
        AvaloniaProperty.Register<AvRadioGroup, double>(nameof(RowSpacing), 8d);

    /// <summary>统一子项尺寸；若子项显式设置 <c>Size</c> 则以子项为准。</summary>
    public static readonly StyledProperty<RadioButtonSize> SizeProperty =
        AvaloniaProperty.Register<AvRadioGroup, RadioButtonSize>(nameof(Size), RadioButtonSize.MD);

    /// <summary>视觉变体：<c>Line</c> 经典单选 / <c>Button</c> 分段选择器。默认 <c>Line</c>。</summary>
    public static readonly StyledProperty<RadioGroupVariant> VariantProperty =
        AvaloniaProperty.Register<AvRadioGroup, RadioGroupVariant>(
            nameof(Variant),
            RadioGroupVariant.Line);

    /// <summary>组级错误态，触发 <c>:error</c> 伪类；由 FormItem 校验状态传入。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvRadioGroup, bool>(nameof(HasError));

    /// <summary>组级错误提示信息。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvRadioGroup, string?>(nameof(ErrorMessage));

    /// <summary>当 <c>ItemsSource</c> 为对象集合时，取该属性作为子项 <c>Label</c> 文本。</summary>
    public static readonly StyledProperty<string?> LabelPathProperty =
        AvaloniaProperty.Register<AvRadioGroup, string?>(nameof(LabelPath));

    /// <summary>当 <c>ItemsSource</c> 为对象集合时，取该属性作为子项 <c>Value</c> 键。</summary>
    public static readonly StyledProperty<string?> ValuePathProperty =
        AvaloniaProperty.Register<AvRadioGroup, string?>(nameof(ValuePath));

    /// <summary>当 <c>ItemsSource</c> 为对象集合时，取该属性判定是否禁用某子项。</summary>
    public static readonly StyledProperty<string?> DisabledPathProperty =
        AvaloniaProperty.Register<AvRadioGroup, string?>(nameof(DisabledPath));

    #endregion

    #region Direct (Read-only) Properties

    private object? _selectedItem;
    /// <summary>当前选中项的原始对象（解析自 <c>ItemsSource</c>），与 <c>SelectedValue</c> 对应。</summary>
    public static readonly DirectProperty<AvRadioGroup, object?> SelectedItemProperty =
        AvaloniaProperty.RegisterDirect<AvRadioGroup, object?>(
            nameof(SelectedItem),
            o => o._selectedItem);

    private bool _isAnySelected;
    /// <summary>组内是否有任一子项被选中（用于"请选择"校验）。</summary>
    public static readonly DirectProperty<AvRadioGroup, bool> IsAnySelectedProperty =
        AvaloniaProperty.RegisterDirect<AvRadioGroup, bool>(
            nameof(IsAnySelected),
            o => o._isAnySelected);

    #endregion

    #region Routed Events

    /// <summary><c>SelectedValue</c> 变更后触发，附带旧/新值与对应原始数据项（Bubble 路由）。</summary>
    public static readonly RoutedEvent<RadioGroupSelectionChangedEventArgs> SelectionChangedEvent =
        RoutedEvent.Register<AvRadioGroup, RadioGroupSelectionChangedEventArgs>(
            nameof(SelectionChanged), RoutingStrategies.Bubble);

    /// <summary>
    /// 选中即将变更（Tunnel 路由，可取消）。
    /// <para>仅在用户交互触发的切换时触发；外部 <c>SelectedValue</c> 赋值不触发，避免绑定循环。</para>
    /// </summary>
    public static readonly RoutedEvent<RadioGroupSelectionChangingEventArgs> SelectionChangingEvent =
        RoutedEvent.Register<AvRadioGroup, RadioGroupSelectionChangingEventArgs>(
            nameof(SelectionChanging), RoutingStrategies.Tunnel);

    /// <summary>选中值变更事件。</summary>
    public event EventHandler<RadioGroupSelectionChangedEventArgs>? SelectionChanged
    {
        add => AddHandler(SelectionChangedEvent, value);
        remove => RemoveHandler(SelectionChangedEvent, value);
    }

    /// <summary>选中变更前拦截事件（可取消）。</summary>
    public event EventHandler<RadioGroupSelectionChangingEventArgs>? SelectionChanging
    {
        // 事件为 Tunnel 路由：默认 AddHandler 只挂 Direct|Bubble，须显式指定路由策略
        add => AddHandler(SelectionChangingEvent, value, RoutingStrategies.Tunnel);
        remove => RemoveHandler(SelectionChangingEvent, value);
    }

    #endregion

    #region 静态构造 / 字段

    /// <summary>
    /// 容器内部默认 GroupName：运行时生成的唯一 ID。
    /// <para>当容器自身 <c>GroupName</c> 为 <c>null</c> 时使用此值作为透传给子项的 GroupName，
    /// 确保容器外不会与其它 RadioButton 组发生互斥串扰。</para>
    /// </summary>
    private readonly string _defaultGroupName = "AvRadioGroup_" + Guid.NewGuid().ToString("N");

    static AvRadioGroup()
    {
        // SelectedValue 变更 → 同步所有子项 IsChecked
        SelectedValueProperty.Changed.AddClassHandler<AvRadioGroup>((o, e) => o.OnSelectedValueChanged(e));

        // GroupName 变更 → 透传至已生成的子项
        GroupNameProperty.Changed.AddClassHandler<AvRadioGroup>((o, e) => o.OnGroupNameChanged(e));

        // ItemsSource 集合变化时重新生成容器（ItemsControl 自身已处理 ItemsSource.Changed）

        // 伪类联动
        VariantProperty.Changed.AddClassHandler<AvRadioGroup>((o, _) => o.UpdatePseudoClasses());
        OrientationProperty.Changed.AddClassHandler<AvRadioGroup>((o, _) => o.UpdatePseudoClasses());
        ColumnsProperty.Changed.AddClassHandler<AvRadioGroup>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvRadioGroup>((o, _) => o.UpdatePseudoClasses());

        // 组级 IsEnabled 变更 → 强制应用到所有子项
        IsEnabledProperty.Changed.AddClassHandler<AvRadioGroup>((o, _) => o.SyncChildrenEnabledState());
    }

    #endregion

    #region Ctor

    /// <summary>创建 AvRadioGroup 实例。</summary>
    public AvRadioGroup()
    {
        UpdatePseudoClasses();
    }

    #endregion

    #region 容器生成

    /// <inheritdoc/>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return new AvRadioButton();
    }

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not AvRadioButton;
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);

        if (container is not AvRadioButton rb) return;

        // 数据源 → 子项映射
        PopulateChildFromItem(rb, item);

        // 尺寸继承（若子项未显式设置）
        if (!rb.IsSet(AvRadioButton.SizeProperty))
        {
            rb.SetCurrentValue(AvRadioButton.SizeProperty, Size);
        }

        // GroupName 透传：子项未显式设置时使用容器 GroupName（默认 = _defaultGroupName）。
        // 记录继承来源（不能依赖 IsSet：SetCurrentValue/SetValue 后 IsSet 恒为 true），
        // 供 OnGroupNameChanged 运行时变更仍可覆盖
        if (!rb.IsSet(Avalonia.Controls.RadioButton.GroupNameProperty))
        {
            rb.GroupName = GroupName ?? _defaultGroupName;
            _inheritedGroupNameChildren.Add(rb);
        }

        // 组级 IsEnabled 透传
        if (!IsEnabled)
        {
            rb.IsEnabled = false;
        }

        // 订阅子项状态变化
        rb.IsCheckedChanged -= OnChildIsCheckedChanged;
        rb.IsCheckedChanged += OnChildIsCheckedChanged;
        rb.Click -= OnChildClick;
        rb.Click += OnChildClick;

        // 初始化：若 SelectedValue 与该子项 Value 匹配，则勾选
        SyncChildFromSelectedValue(rb);
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        base.ClearContainerForItemOverride(container);
        if (container is AvRadioButton rb)
        {
            rb.IsCheckedChanged -= OnChildIsCheckedChanged;
            rb.Click -= OnChildClick;
            _inheritedGroupNameChildren.Remove(rb);
        }
    }

    /// <summary>
    /// 数据源 → 子项映射：null / AvRadioButton 直通 / RadioOption / string / 反射 LabelPath+ValuePath+DisabledPath。
    /// </summary>
    private void PopulateChildFromItem(AvRadioButton rb, object? item)
    {
        switch (item)
        {
            case null:
                rb.Label = null;
                rb.Value = null;
                rb.IsEnabled = IsEnabled;
                break;

            case AvRadioButton:
                // 直接使用用户提供的 AvRadioButton 实例；容器即数据项
                return;

            case RadioOption opt:
                rb.Label = opt.Label;
                rb.Value = opt.Value;
                rb.IsEnabled = IsEnabled && !opt.IsDisabled;
                break;

            case string s:
                rb.Label = s;
                rb.Value = s;
                rb.IsEnabled = IsEnabled;
                break;

            default:
                {
                    // 对象 + Path 映射
                    var label = GetPathValue(item, LabelPath) as string ?? item.ToString();
                    var value = GetPathValue(item, ValuePath) ?? item;
                    var disabled = GetPathValue(item, DisabledPath) is bool b && b;

                    rb.Label = label;
                    rb.Value = value;
                    rb.IsEnabled = IsEnabled && !disabled;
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

    #region SelectedValue ↔ Children 双向同步

    /// <summary>递归保护：避免 SelectedValue ↔ 子项 IsChecked 互改时无限递归。</summary>
    private bool _isSyncing;

    /// <summary>GroupName 由容器继承（非子项显式设置）的已实现容器。</summary>
    private readonly HashSet<AvRadioButton> _inheritedGroupNameChildren = new();

    /// <summary>SelectionChanging 被取消后待恢复的旧选中值（基类互斥在路由事件之后才取消旧项）。</summary>
    private object? _pendingRestoreValue;

    private void OnChildIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        if (sender is not AvRadioButton rb) return;

        // 取消恢复：SelectionChanging 取消后，基类 RadioButton 的互斥取消（运行于路由事件之后）
        // 会把旧选中项置 false —— 在此补勾回（此刻 _ignoreCheckedChanges 抑制重入，恢复不会被再次取消）
        if (_pendingRestoreValue is { } pending && rb.IsChecked != true && Equals(rb.Value, pending))
        {
            rb.IsChecked = true;
            _pendingRestoreValue = null;
            return;
        }

        // 正常选择流程：清除残留恢复标记
        _pendingRestoreValue = null;

        if (rb.IsChecked != true) return; // 单选：未选中不处理（用户点击已选中项保持选中）

        var oldValue = SelectedValue;
        var newValue = rb.Value;
        if (Equals(oldValue, newValue)) return; // 无变化，避免无效通知

        // Tunnel 路由：SelectionChanging 拦截，外部可 Cancel
        var changingArgs = new RadioGroupSelectionChangingEventArgs(
            SelectionChangingEvent, this, oldValue, newValue);
        RaiseEvent(changingArgs);
        if (changingArgs.Cancel)
        {
            // 取消 → 新项置回未选中；旧选中项由基类互斥随后取消，置待恢复标记补勾回
            rb.IsChecked = false;
            _pendingRestoreValue = oldValue;
            return;
        }

        _isSyncing = true;
        try
        {
            // 1. 同组其他子项置 false（基类 GroupName 互斥已保证，但显式置 false 提升响应确定性）
            foreach (var c in GetRealizedContainers())
            {
                if (c is AvRadioButton other && !ReferenceEquals(other, rb) && other.IsChecked == true)
                {
                    other.IsChecked = false;
                }
            }

            // 2. 通知容器 SelectedValue = 该子项 Value
            SetCurrentValue(SelectedValueProperty, newValue);
        }
        finally
        {
            _isSyncing = false;
        }

        // 3. 触发 SelectionChanged
        var oldItem = FindItemByValue(oldValue);
        var newItem = FindItemByValue(newValue);
        RaiseEvent(new RadioGroupSelectionChangedEventArgs(
            SelectionChangedEvent, this, oldValue, newValue, oldItem, newItem));

        // 4. 派生属性补算：OnSelectedValueChanged 被 _isSyncing 屏蔽，这里显式刷新 SelectedItem/IsAnySelected
        RecalculateSelectedItem();
    }

    /// <summary>子项 Click 事件：用户点击未选中项时基类 ToggleButton 会先翻 IsChecked=true，
    /// 随后触发 IsCheckedChanged 路径完成 SelectedValue 同步。这里无需额外处理。</summary>
    private void OnChildClick(object? sender, RoutedEventArgs e)
    {
        // 预留：未来可在此捕获点击坐标用于动画播放定位（B3.3 主题阶段再实现）
    }

    private void OnSelectedValueChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_isSyncing) return;
        SyncAllChildrenFromSelectedValue();
        RecalculateSelectedItem();
    }

    private void SyncAllChildrenFromSelectedValue()
    {
        _isSyncing = true;
        try
        {
            foreach (var container in GetRealizedContainers())
            {
                if (container is AvRadioButton rb)
                {
                    SyncChildFromSelectedValue(rb);
                }
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void SyncChildFromSelectedValue(AvRadioButton rb)
    {
        var target = SelectedValue;
        var shouldCheck = target != null && Equals(rb.Value, target);
        if (rb.IsChecked != shouldCheck)
        {
            // 复用 _isSyncing 保护：直接赋值即可（OnSelectedValueChanged 已 _isSyncing=true）
            rb.IsChecked = shouldCheck;
        }
    }

    #endregion

    #region SelectedItem 反查 + IsAnySelected 派生

    private void RecalculateSelectedItem()
    {
        var newItem = FindItemByValue(SelectedValue);

        if (!ReferenceEquals(_selectedItem, newItem))
        {
            var old = _selectedItem;
            _selectedItem = newItem;
            RaisePropertyChanged(SelectedItemProperty, old, _selectedItem);
        }

        var newIsAny = SelectedValue != null;
        if (_isAnySelected != newIsAny)
        {
            var old = _isAnySelected;
            _isAnySelected = newIsAny;
            RaisePropertyChanged(IsAnySelectedProperty, old, _isAnySelected);
        }
    }

    /// <summary>从 <c>ItemsSource</c> 中按 Value 反查原始数据项。</summary>
    private object? FindItemByValue(object? value)
    {
        if (value is null) return null;
        var src = ItemsSource;
        if (src is null) return null;

        foreach (var item in src)
        {
            if (item is null) continue;

            object? itemValue = item switch
            {
                RadioOption opt => opt.Value,
                string s => s,
                AvRadioButton rb => rb.Value,
                _ => ValuePath is null ? item : GetPathValue(item, ValuePath)
            };

            if (Equals(itemValue, value)) return item;
        }
        return null;
    }

    #endregion

    #region GroupName 透传

    private void OnGroupNameChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var newName = GroupName ?? _defaultGroupName;
        foreach (var rb in _inheritedGroupNameChildren)
        {
            rb.GroupName = newName;
        }
    }

    #endregion

    #region IsEnabled 透传

    private void SyncChildrenEnabledState()
    {
        var enabled = IsEnabled;
        foreach (var container in GetRealizedContainers())
        {
            if (container is AvRadioButton rb)
            {
                rb.IsEnabled = enabled;
            }
        }
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] VariantClasses = { ":variant-line", ":variant-button" };
    private static readonly string[] OrientationClasses =
        { ":orientation-horizontal", ":orientation-vertical" };

    private void UpdatePseudoClasses()
    {
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);
        foreach (var c in OrientationClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":variant-line", Variant == RadioGroupVariant.Line);
        PseudoClasses.Set(":variant-button", Variant == RadioGroupVariant.Button);

        PseudoClasses.Set(":orientation-horizontal", Orientation == Orientation.Horizontal);
        PseudoClasses.Set(":orientation-vertical", Orientation == Orientation.Vertical);

        PseudoClasses.Set(":grid", Columns > 0);
        PseudoClasses.Set(":error", HasError);
    }

    #endregion
}
