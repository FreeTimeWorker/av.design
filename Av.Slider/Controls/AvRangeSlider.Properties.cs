using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Slider.Enums;
using Av.Slider.Events;

namespace Av.Slider.Controls;

/// <summary>
/// AvRangeSlider 的 StyledProperty / DirectProperty / 事件声明。
/// <para>详细说明见 <c>Av.RangeSlider.md</c> §20 完整 API 速查表。</para>
/// </summary>
public partial class AvRangeSlider
{
    #region Styled Properties — 范围核心 4 项

    /// <summary>当前下界值。默认 0。</summary>
    public static readonly StyledProperty<double> LowerValueProperty =
        AvaloniaProperty.Register<AvRangeSlider, double>(nameof(LowerValue), 0d);

    /// <summary>当前上界值。默认 1。</summary>
    public static readonly StyledProperty<double> UpperValueProperty =
        AvaloniaProperty.Register<AvRangeSlider, double>(nameof(UpperValue), 1d);

    /// <summary>全局下界（含）。默认 <c>0</c>。必须 ≤ <see cref="Max"/>。</summary>
    public static readonly StyledProperty<double> MinProperty =
        AvaloniaProperty.Register<AvRangeSlider, double>(nameof(Min), 0d);

    /// <summary>全局上界（含）。默认 <c>100</c>。必须 ≥ <see cref="Min"/>。</summary>
    public static readonly StyledProperty<double> MaxProperty =
        AvaloniaProperty.Register<AvRangeSlider, double>(nameof(Max), 100d);

    #endregion

    #region Styled Properties — 范围约束 4 项

    /// <summary>步长，方向键 / 拖拽的增减单位。默认 1。必须 <c>&gt; 0</c>（≤ 0 抛 <see cref="ArgumentException"/>）。</summary>
    public static readonly StyledProperty<double> StepProperty =
        AvaloniaProperty.Register<AvRangeSlider, double>(nameof(Step), 1d, validate: IsValidStep);

    /// <summary>Step 校验：必须 &gt; 0，否则 Avalonia 抛 <see cref="ArgumentException"/>。</summary>
    private static bool IsValidStep(double value) => value > 0;

    /// <summary>最小范围（<c>UpperValue - LowerValue</c> 下限），<c>null</c> 表示无下限。默认 <c>null</c>。与 <see cref="AllowOverlap"/> 互斥：<c>AllowOverlap=true</c> 时忽略。</summary>
    public static readonly StyledProperty<double?> MinRangeProperty =
        AvaloniaProperty.Register<AvRangeSlider, double?>(nameof(MinRange));

    /// <summary>最大范围（<c>UpperValue - LowerValue</c> 上限），<c>null</c> 表示无上限。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<double?> MaxRangeProperty =
        AvaloniaProperty.Register<AvRangeSlider, double?>(nameof(MaxRange));

    /// <summary>是否允许 Lower 与 Upper 重叠。默认 <c>false</c>。<c>true</c> 时 <see cref="MinRange"/> / <see cref="MaxRange"/> 失效。</summary>
    public static readonly StyledProperty<bool> AllowOverlapProperty =
        AvaloniaProperty.Register<AvRangeSlider, bool>(nameof(AllowOverlap), false);

    #endregion

    #region Styled Properties — Tick 3 项（与 AvSlider 同义，独立定义）

    /// <summary>是否启用 Snap-to-Tick。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsSnapToTickProperty =
        AvaloniaProperty.Register<AvRangeSlider, bool>(nameof(IsSnapToTick), false);

    /// <summary>Tick 频率。默认 <c>0</c>（不生成自动刻度）。&gt; 0 时沿轨道等距生成刻度。</summary>
    public static readonly StyledProperty<double> TickFrequencyProperty =
        AvaloniaProperty.Register<AvRangeSlider, double>(nameof(TickFrequency), 0d);

    /// <summary>显式 Tick 位置集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IEnumerable<double>?> TicksProperty =
        AvaloniaProperty.Register<AvRangeSlider, IEnumerable<double>?>(nameof(Ticks));

    /// <summary>Tick 显示位置。默认 <see cref="SliderTickPlacement.BottomRight"/>。</summary>
    public static readonly StyledProperty<SliderTickPlacement> TickPlacementProperty =
        AvaloniaProperty.Register<AvRangeSlider, SliderTickPlacement>(nameof(TickPlacement), SliderTickPlacement.BottomRight);

    #endregion

    #region Styled Properties — 朝向 / 尺寸 / 变体

    /// <summary>轴向。默认 <see cref="SliderOrientation.Horizontal"/>。</summary>
    public static readonly StyledProperty<SliderOrientation> OrientationProperty =
        AvaloniaProperty.Register<AvRangeSlider, SliderOrientation>(nameof(Orientation), SliderOrientation.Horizontal);

    /// <summary>尺寸变体。默认 <see cref="SliderSize.MD"/>。</summary>
    public static readonly StyledProperty<SliderSize> SizeProperty =
        AvaloniaProperty.Register<AvRangeSlider, SliderSize>(nameof(Size), SliderSize.MD);

    /// <summary>视觉样式变体。默认 <see cref="SliderVariant.Solid"/>。</summary>
    public static readonly StyledProperty<SliderVariant> VariantProperty =
        AvaloniaProperty.Register<AvRangeSlider, SliderVariant>(nameof(Variant), SliderVariant.Solid);

    #endregion

    #region Styled Properties — 状态 4 项

    /// <summary>是否只读。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<AvRangeSlider, bool>(nameof(IsReadOnly), false);

    /// <summary>表头文本（可选，<c>null</c> 表示不显示）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<AvRangeSlider, string?>(nameof(Header));

    /// <summary>是否显示 Tooltip。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> IsTooltipVisibleProperty =
        AvaloniaProperty.Register<AvRangeSlider, bool>(nameof(IsTooltipVisible), true);

    /// <summary>Tooltip 格式化字符串。默认 <c>null</c>，显示 <c>Value.ToString(CultureInfo.InvariantCulture)</c>。</summary>
    public static readonly StyledProperty<string?> TooltipFormatProperty =
        AvaloniaProperty.Register<AvRangeSlider, string?>(nameof(TooltipFormat), null);

    #endregion

    #region Styled Properties — 错误态 2 项

    /// <summary>是否处于错误态。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvRangeSlider, bool>(nameof(HasError), false);

    /// <summary>错误提示信息。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvRangeSlider, string?>(nameof(ErrorMessage));

    #endregion

    #region Direct (Read-only) Properties — 6 项派生属性

    /// <summary>是否触达 <see cref="MinRange"/>（即 <c>UpperValue - LowerValue == MinRange</c>）。</summary>
    public static readonly DirectProperty<AvRangeSlider, bool> IsAtMinRangeProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, bool>(
            nameof(IsAtMinRange),
            o => o.IsAtMinRange);

    /// <summary>是否触达 <see cref="MaxRange"/>。</summary>
    public static readonly DirectProperty<AvRangeSlider, bool> IsAtMaxRangeProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, bool>(
            nameof(IsAtMaxRange),
            o => o.IsAtMaxRange);

    /// <summary>Lower 与 Upper 是否重叠（<c>AllowOverlap=true</c> 时可触发）。</summary>
    public static readonly DirectProperty<AvRangeSlider, bool> IsOverlapProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, bool>(
            nameof(IsOverlap),
            o => o.IsOverlap);

    private double _committedLowerCache;
    /// <summary>最近一次成功提交的 <see cref="LowerValue"/>，<c>Escape</c> 还原用。</summary>
    public static readonly DirectProperty<AvRangeSlider, double> CommittedLowerValueProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, double>(
            nameof(CommittedLowerValue),
            o => o._committedLowerCache);

    private double _committedUpperCache;
    /// <summary>最近一次成功提交的 <see cref="UpperValue"/>，<c>Escape</c> 还原用。</summary>
    public static readonly DirectProperty<AvRangeSlider, double> CommittedUpperValueProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, double>(
            nameof(CommittedUpperValue),
            o => o._committedUpperCache);

    private double _effectiveRangeCache;
    /// <summary>当前范围宽度 <c>UpperValue - LowerValue</c>（绝对值）。</summary>
    public static readonly DirectProperty<AvRangeSlider, double> EffectiveRangeProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, double>(
            nameof(EffectiveRange),
            o => o._effectiveRangeCache);

    private bool _isLowerDraggingCache;
    /// <summary>LowerThumb 是否正在拖拽。</summary>
    public static readonly DirectProperty<AvRangeSlider, bool> IsLowerDraggingProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, bool>(
            nameof(IsLowerDragging),
            o => o._isLowerDraggingCache);

    private bool _isUpperDraggingCache;
    /// <summary>UpperThumb 是否正在拖拽。</summary>
    public static readonly DirectProperty<AvRangeSlider, bool> IsUpperDraggingProperty =
        AvaloniaProperty.RegisterDirect<AvRangeSlider, bool>(
            nameof(IsUpperDragging),
            o => o._isUpperDraggingCache);

    #endregion

    #region Routed Events — 11 项

    /// <summary>Lower / Upper 任一变化时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RangeValueChangeEventArgs> RangeChangedEvent =
        RoutedEvent.Register<AvRangeSlider, RangeValueChangeEventArgs>(
            nameof(RangeChanged), RoutingStrategies.Direct);

    /// <summary>范围变化事件（含 Old/New Lower+Upper / ChangedThumb / ChangeSource）。</summary>
    public event EventHandler<RangeValueChangeEventArgs>? RangeChanged
    {
        add => AddHandler(RangeChangedEvent, value);
        remove => RemoveHandler(RangeChangedEvent, value);
    }

    /// <summary>范围提交时触发（DragCompleted / LostFocus / Enter / Escape），Direct 路由。</summary>
    public static readonly RoutedEvent<RangeValueChangeEventArgs> RangeCommittedEvent =
        RoutedEvent.Register<AvRangeSlider, RangeValueChangeEventArgs>(
            nameof(RangeCommitted), RoutingStrategies.Direct);

    /// <summary>范围提交事件。</summary>
    public event EventHandler<RangeValueChangeEventArgs>? RangeCommitted
    {
        add => AddHandler(RangeCommittedEvent, value);
        remove => RemoveHandler(RangeCommittedEvent, value);
    }

    /// <summary>LowerThumb 拖拽开始，Bubbling 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> LowerDragStartedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(LowerDragStarted), RoutingStrategies.Bubble);

    /// <summary>LowerThumb 拖拽开始事件。</summary>
    public event EventHandler<RoutedEventArgs>? LowerDragStarted
    {
        add => AddHandler(LowerDragStartedEvent, value);
        remove => RemoveHandler(LowerDragStartedEvent, value);
    }

    /// <summary>LowerThumb 拖拽结束，Bubbling 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> LowerDragCompletedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(LowerDragCompleted), RoutingStrategies.Bubble);

    /// <summary>LowerThumb 拖拽结束事件。</summary>
    public event EventHandler<RoutedEventArgs>? LowerDragCompleted
    {
        add => AddHandler(LowerDragCompletedEvent, value);
        remove => RemoveHandler(LowerDragCompletedEvent, value);
    }

    /// <summary>UpperThumb 拖拽开始，Bubbling 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> UpperDragStartedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(UpperDragStarted), RoutingStrategies.Bubble);

    /// <summary>UpperThumb 拖拽开始事件。</summary>
    public event EventHandler<RoutedEventArgs>? UpperDragStarted
    {
        add => AddHandler(UpperDragStartedEvent, value);
        remove => RemoveHandler(UpperDragStartedEvent, value);
    }

    /// <summary>UpperThumb 拖拽结束，Bubbling 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> UpperDragCompletedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(UpperDragCompleted), RoutingStrategies.Bubble);

    /// <summary>UpperThumb 拖拽结束事件。</summary>
    public event EventHandler<RoutedEventArgs>? UpperDragCompleted
    {
        add => AddHandler(UpperDragCompletedEvent, value);
        remove => RemoveHandler(UpperDragCompletedEvent, value);
    }

    /// <summary>触达 <see cref="MinRange"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinRangeReachedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(MinRangeReached), RoutingStrategies.Direct);

    /// <summary>触达 MinRange 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinRangeReached
    {
        add => AddHandler(MinRangeReachedEvent, value);
        remove => RemoveHandler(MinRangeReachedEvent, value);
    }

    /// <summary>触达 <see cref="MaxRange"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxRangeReachedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(MaxRangeReached), RoutingStrategies.Direct);

    /// <summary>触达 MaxRange 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxRangeReached
    {
        add => AddHandler(MaxRangeReachedEvent, value);
        remove => RemoveHandler(MaxRangeReachedEvent, value);
    }

    /// <summary>触达 <see cref="Min"/> 时触发（Lower == Min），Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinReachedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(MinReached), RoutingStrategies.Direct);

    /// <summary>触达 Min 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinReached
    {
        add => AddHandler(MinReachedEvent, value);
        remove => RemoveHandler(MinReachedEvent, value);
    }

    /// <summary>触达 <see cref="Max"/> 时触发（Upper == Max），Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxReachedEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(MaxReached), RoutingStrategies.Direct);

    /// <summary>触达 Max 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxReached
    {
        add => AddHandler(MaxReachedEvent, value);
        remove => RemoveHandler(MaxReachedEvent, value);
    }

    /// <summary>Lower 与 Upper 重叠时触发（<see cref="AllowOverlap"/>=<c>true</c> 时），Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> RangeOverlapEvent =
        RoutedEvent.Register<AvRangeSlider, RoutedEventArgs>(
            nameof(RangeOverlap), RoutingStrategies.Direct);

    /// <summary>范围重叠事件。</summary>
    public event EventHandler<RoutedEventArgs>? RangeOverlap
    {
        add => AddHandler(RangeOverlapEvent, value);
        remove => RemoveHandler(RangeOverlapEvent, value);
    }

    #endregion

    #region 属性访问器 — 范围核心 4 项

    /// <inheritdoc cref="LowerValueProperty"/>
    public double LowerValue
    {
        get => GetValue(LowerValueProperty);
        set
        {
            // 走 Snap 管道（Clamp + Step + Snap-to-Tick）
            var snapped = SnapToAllowed(value);
            SetValue(LowerValueProperty, snapped);
        }
    }

    /// <inheritdoc cref="UpperValueProperty"/>
    public double UpperValue
    {
        get => GetValue(UpperValueProperty);
        set
        {
            var snapped = SnapToAllowed(value);
            SetValue(UpperValueProperty, snapped);
        }
    }

    /// <inheritdoc cref="MinProperty"/>
    public double Min
    {
        get => GetValue(MinProperty);
        set => SetValue(MinProperty, value);
    }

    /// <inheritdoc cref="MaxProperty"/>
    public double Max
    {
        get => GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    #endregion

    #region 属性访问器 — 范围约束 4 项

    /// <inheritdoc cref="StepProperty"/>
    public double Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <inheritdoc cref="MinRangeProperty"/>
    public double? MinRange
    {
        get => GetValue(MinRangeProperty);
        set => SetValue(MinRangeProperty, value);
    }

    /// <inheritdoc cref="MaxRangeProperty"/>
    public double? MaxRange
    {
        get => GetValue(MaxRangeProperty);
        set => SetValue(MaxRangeProperty, value);
    }

    /// <inheritdoc cref="AllowOverlapProperty"/>
    public bool AllowOverlap
    {
        get => GetValue(AllowOverlapProperty);
        set => SetValue(AllowOverlapProperty, value);
    }

    #endregion

    #region 属性访问器 — Tick 4 项

    /// <inheritdoc cref="IsSnapToTickProperty"/>
    public bool IsSnapToTick
    {
        get => GetValue(IsSnapToTickProperty);
        set => SetValue(IsSnapToTickProperty, value);
    }

    /// <inheritdoc cref="TickFrequencyProperty"/>
    public double TickFrequency
    {
        get => GetValue(TickFrequencyProperty);
        set => SetValue(TickFrequencyProperty, value);
    }

    /// <inheritdoc cref="TicksProperty"/>
    public IEnumerable<double>? Ticks
    {
        get => GetValue(TicksProperty);
        set => SetValue(TicksProperty, value);
    }

    /// <inheritdoc cref="TickPlacementProperty"/>
    public SliderTickPlacement TickPlacement
    {
        get => GetValue(TickPlacementProperty);
        set => SetValue(TickPlacementProperty, value);
    }

    #endregion

    #region 属性访问器 — 朝向 / 尺寸 / 变体

    /// <inheritdoc cref="OrientationProperty"/>
    public SliderOrientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public SliderSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="VariantProperty"/>
    public SliderVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    #endregion

    #region 属性访问器 — 状态 4 项

    /// <inheritdoc cref="IsReadOnlyProperty"/>
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <inheritdoc cref="HeaderProperty"/>
    public string? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc cref="IsTooltipVisibleProperty"/>
    public bool IsTooltipVisible
    {
        get => GetValue(IsTooltipVisibleProperty);
        set => SetValue(IsTooltipVisibleProperty, value);
    }

    /// <inheritdoc cref="TooltipFormatProperty"/>
    public string? TooltipFormat
    {
        get => GetValue(TooltipFormatProperty);
        set => SetValue(TooltipFormatProperty, value);
    }

    #endregion

    #region 属性访问器 — 错误态 2 项

    /// <inheritdoc cref="HasErrorProperty"/>
    public bool HasError
    {
        get => GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    /// <inheritdoc cref="ErrorMessageProperty"/>
    public string? ErrorMessage
    {
        get => GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    #endregion

    #region 属性访问器 — DirectProperty 只读

    /// <inheritdoc cref="AvSlider.IsAtMinProperty"/>（基于 LowerValue == Min）
    public bool IsAtMin => Math.Abs(LowerValue - Min) < double.Epsilon;

    /// <inheritdoc cref="AvSlider.IsAtMaxProperty"/>（基于 UpperValue == Max）
    public bool IsAtMax => Math.Abs(UpperValue - Max) < double.Epsilon;

    /// <inheritdoc cref="IsAtMinRangeProperty"/>
    public bool IsAtMinRange => MinRange is double minR && Math.Abs(Math.Abs(UpperValue - LowerValue) - minR) < double.Epsilon;

    /// <inheritdoc cref="IsAtMaxRangeProperty"/>
    public bool IsAtMaxRange => MaxRange is double maxR && Math.Abs(Math.Abs(UpperValue - LowerValue) - maxR) < double.Epsilon;

    /// <inheritdoc cref="IsOverlapProperty"/>
    public bool IsOverlap => AllowOverlap && UpperValue < LowerValue;

    /// <inheritdoc cref="CommittedLowerValueProperty"/>
    public double CommittedLowerValue => _committedLowerCache;

    /// <inheritdoc cref="CommittedUpperValueProperty"/>
    public double CommittedUpperValue => _committedUpperCache;

    /// <inheritdoc cref="EffectiveRangeProperty"/>
    public double EffectiveRange => _effectiveRangeCache;

    /// <inheritdoc cref="IsLowerDraggingProperty"/>
    public bool IsLowerDragging => _isLowerDraggingCache;

    /// <inheritdoc cref="IsUpperDraggingProperty"/>
    public bool IsUpperDragging => _isUpperDraggingCache;

    #endregion
}
