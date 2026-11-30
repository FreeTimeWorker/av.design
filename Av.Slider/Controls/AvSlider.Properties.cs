using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Slider.Enums;
using Av.Slider.Events;

namespace Av.Slider.Controls;

/// <summary>
/// AvSlider 的 StyledProperty / DirectProperty / 事件声明。
/// <para>详细说明见 <c>Av.Slider.md</c> §20 完整 API 速查表。</para>
/// </summary>
public partial class AvSlider
{
    #region Styled Properties — 核心 8 项

    /// <summary>当前值。默认 0。</summary>
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<AvSlider, double>(nameof(Value), 0d);

    /// <summary>下界（含）。默认 <c>0</c>。必须 ≤ <see cref="Max"/>。</summary>
    public static readonly StyledProperty<double> MinProperty =
        AvaloniaProperty.Register<AvSlider, double>(nameof(Min), 0d);

    /// <summary>上界（含）。默认 <c>100</c>。必须 ≥ <see cref="Min"/>。</summary>
    public static readonly StyledProperty<double> MaxProperty =
        AvaloniaProperty.Register<AvSlider, double>(nameof(Max), 100d);

    /// <summary>步长，方向键 / 点击 Track 的增减单位。默认 1。必须 <c>&gt; 0</c>（≤ 0 抛 <see cref="ArgumentException"/>）。</summary>
    public static readonly StyledProperty<double> StepProperty =
        AvaloniaProperty.Register<AvSlider, double>(nameof(Step), 1d, validate: IsValidStep);

    /// <summary>Step 校验：必须 &gt; 0，否则 Avalonia 抛 <see cref="ArgumentException"/>。</summary>
    private static bool IsValidStep(double value) => value > 0;

    /// <summary>是否启用 Snap-to-Tick：将 <see cref="Value"/> 自动对齐到最近的 <see cref="TickFrequency"/> 或 <see cref="Ticks"/> 元素。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsSnapToTickProperty =
        AvaloniaProperty.Register<AvSlider, bool>(nameof(IsSnapToTick), false);

    /// <summary>Tick 频率，每隔 <c>TickFrequency</c> 单位渲染一个刻度。默认 <c>0</c>（不生成自动刻度）。&gt; 0 时沿轨道等距生成刻度；与 <see cref="Ticks"/> 互斥：<c>Ticks</c> 优先。</summary>
    public static readonly StyledProperty<double> TickFrequencyProperty =
        AvaloniaProperty.Register<AvSlider, double>(nameof(TickFrequency), 0d);

    /// <summary>显式 Tick 位置集合（覆盖 <see cref="TickFrequency"/> 生成的均匀刻度）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IEnumerable<double>?> TicksProperty =
        AvaloniaProperty.Register<AvSlider, IEnumerable<double>?>(nameof(Ticks));

    /// <summary>Tick 显示位置。默认 <see cref="SliderTickPlacement.BottomRight"/>。</summary>
    public static readonly StyledProperty<SliderTickPlacement> TickPlacementProperty =
        AvaloniaProperty.Register<AvSlider, SliderTickPlacement>(nameof(TickPlacement), SliderTickPlacement.BottomRight);

    #endregion

    #region Styled Properties — 朝向 / 尺寸 / 变体

    /// <summary>轴向。默认 <see cref="SliderOrientation.Horizontal"/>。</summary>
    public static readonly StyledProperty<SliderOrientation> OrientationProperty =
        AvaloniaProperty.Register<AvSlider, SliderOrientation>(nameof(Orientation), SliderOrientation.Horizontal);

    /// <summary>尺寸变体。默认 <see cref="SliderSize.MD"/>。</summary>
    public static readonly StyledProperty<SliderSize> SizeProperty =
        AvaloniaProperty.Register<AvSlider, SliderSize>(nameof(Size), SliderSize.MD);

    /// <summary>视觉样式变体。默认 <see cref="SliderVariant.Solid"/>。</summary>
    public static readonly StyledProperty<SliderVariant> VariantProperty =
        AvaloniaProperty.Register<AvSlider, SliderVariant>(nameof(Variant), SliderVariant.Solid);

    #endregion

    #region Styled Properties — 状态 4 项

    /// <summary>是否只读。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<AvSlider, bool>(nameof(IsReadOnly), false);

    /// <summary>表头文本（可选，<c>null</c> 表示不显示）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> HeaderProperty =
        AvaloniaProperty.Register<AvSlider, string?>(nameof(Header));

    /// <summary>是否显示 Tooltip（拖拽时 / Hover 时浮动提示）。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> IsTooltipVisibleProperty =
        AvaloniaProperty.Register<AvSlider, bool>(nameof(IsTooltipVisible), true);

    /// <summary>Tooltip 格式化字符串（<c>double → string</c>，参考 <c>string.Format</c> 占位符 <c>{0}</c>）。默认 <c>null</c>，显示 <c>Value.ToString(CultureInfo.InvariantCulture)</c>。</summary>
    public static readonly StyledProperty<string?> TooltipFormatProperty =
        AvaloniaProperty.Register<AvSlider, string?>(nameof(TooltipFormat), null);

    #endregion

    #region Styled Properties — 错误态 2 项

    /// <summary>是否处于错误态。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvSlider, bool>(nameof(HasError), false);

    /// <summary>错误提示信息。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvSlider, string?>(nameof(ErrorMessage));

    #endregion

    #region Direct (Read-only) Properties — 3 项派生属性

    /// <summary><c>Value == Min</c>（含 <c>Min == null</c> 时为 <c>false</c>）。</summary>
    public static readonly DirectProperty<AvSlider, bool> IsAtMinProperty =
        AvaloniaProperty.RegisterDirect<AvSlider, bool>(
            nameof(IsAtMin),
            o => o.IsAtMin);

    /// <summary><c>Value == Max</c>（含 <c>Max == null</c> 时为 <c>false</c>）。</summary>
    public static readonly DirectProperty<AvSlider, bool> IsAtMaxProperty =
        AvaloniaProperty.RegisterDirect<AvSlider, bool>(
            nameof(IsAtMax),
            o => o.IsAtMax);

    private double _committedValueCache;
    /// <summary>最近一次成功提交（DragCompleted / LostFocus / Enter）的 <see cref="Value"/>，<c>Escape</c> 还原用。</summary>
    public static readonly DirectProperty<AvSlider, double> CommittedValueProperty =
        AvaloniaProperty.RegisterDirect<AvSlider, double>(
            nameof(CommittedValue),
            o => o._committedValueCache);

    private bool _isDraggingCache;
    /// <summary>当前是否处于拖拽中（PointerPressed → PointerReleased 之间）。</summary>
    public static readonly DirectProperty<AvSlider, bool> IsDraggingProperty =
        AvaloniaProperty.RegisterDirect<AvSlider, bool>(
            nameof(IsDragging),
            o => o._isDraggingCache);

    #endregion

    #region Routed Events — 4 Direct + 2 Bubbling

    /// <summary><see cref="Value"/> 变化时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<SliderValueChangeEventArgs> ValueChangedEvent =
        RoutedEvent.Register<AvSlider, SliderValueChangeEventArgs>(
            nameof(ValueChanged), RoutingStrategies.Direct);

    /// <summary>值变化事件（含 OldValue / NewValue / Source）。</summary>
    public event EventHandler<SliderValueChangeEventArgs>? ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    /// <summary>值提交时触发（DragCompleted / LostFocus / Enter / Escape），Direct 路由。</summary>
    public static readonly RoutedEvent<SliderValueCommitEventArgs> ValueCommittedEvent =
        RoutedEvent.Register<AvSlider, SliderValueCommitEventArgs>(
            nameof(ValueCommitted), RoutingStrategies.Direct);

    /// <summary>值提交事件。</summary>
    public event EventHandler<SliderValueCommitEventArgs>? ValueCommitted
    {
        add => AddHandler(ValueCommittedEvent, value);
        remove => RemoveHandler(ValueCommittedEvent, value);
    }

    /// <summary>触底 <see cref="Min"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinReachedEvent =
        RoutedEvent.Register<AvSlider, RoutedEventArgs>(
            nameof(MinReached), RoutingStrategies.Direct);

    /// <summary>触底 Min 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinReached
    {
        add => AddHandler(MinReachedEvent, value);
        remove => RemoveHandler(MinReachedEvent, value);
    }

    /// <summary>触顶 <see cref="Max"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxReachedEvent =
        RoutedEvent.Register<AvSlider, RoutedEventArgs>(
            nameof(MaxReached), RoutingStrategies.Direct);

    /// <summary>触顶 Max 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxReached
    {
        add => AddHandler(MaxReachedEvent, value);
        remove => RemoveHandler(MaxReachedEvent, value);
    }

    /// <summary>拖拽开始时触发（PointerPressed on Thumb），Bubbling 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DragStartedEvent =
        RoutedEvent.Register<AvSlider, RoutedEventArgs>(
            nameof(DragStarted), RoutingStrategies.Bubble);

    /// <summary>拖拽开始事件。</summary>
    public event EventHandler<RoutedEventArgs>? DragStarted
    {
        add => AddHandler(DragStartedEvent, value);
        remove => RemoveHandler(DragStartedEvent, value);
    }

    /// <summary>拖拽结束时触发（PointerReleased on Thumb），Bubbling 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> DragCompletedEvent =
        RoutedEvent.Register<AvSlider, RoutedEventArgs>(
            nameof(DragCompleted), RoutingStrategies.Bubble);

    /// <summary>拖拽结束事件。</summary>
    public event EventHandler<RoutedEventArgs>? DragCompleted
    {
        add => AddHandler(DragCompletedEvent, value);
        remove => RemoveHandler(DragCompletedEvent, value);
    }

    #endregion

    #region 属性访问器 — 核心 8 项

    /// <inheritdoc cref="ValueProperty"/>
    public double Value
    {
        get => GetValue(ValueProperty);
        set
        {
            // 通过 setter 赋值时走 Snap 管道（Clamp + Step + Snap-to-Tick）
            var snapped = SnapToAllowed(value);
            SetValue(ValueProperty, snapped);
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

    /// <inheritdoc cref="StepProperty"/>
    public double Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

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

    /// <inheritdoc cref="IsAtMinProperty"/>
    public bool IsAtMin => Math.Abs(Value - Min) < double.Epsilon;

    /// <inheritdoc cref="IsAtMaxProperty"/>
    public bool IsAtMax => Math.Abs(Value - Max) < double.Epsilon;

    /// <inheritdoc cref="CommittedValueProperty"/>
    public double CommittedValue => _committedValueCache;

    /// <inheritdoc cref="IsDraggingProperty"/>
    public bool IsDragging => _isDraggingCache;

    #endregion
}
