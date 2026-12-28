using System;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Slider.Enums;
using Av.Slider.Events;

namespace Av.Slider.Controls;

/// <summary>
/// AvSlider：Av UI 设计系统的单值滑块控件。
/// <para>
/// 骨架实现（Task B6.2）：基于 <see cref="TemplatedControl"/>（<b>不</b>继承自 <c>RangeBase</c>，
/// 避免 WPF/UWP RangeBase 概念混淆，API 面更小且更专注）。<br/>
/// 提供 <see cref="Value"/> / <see cref="Min"/> / <see cref="Max"/> / <see cref="Step"/> / <see cref="IsSnapToTick"/> /
/// <see cref="TickFrequency"/> / <see cref="Ticks"/> / <see cref="TickPlacement"/> / <see cref="Orientation"/> /
/// <see cref="Size"/> / <see cref="Variant"/> / <see cref="IsReadOnly"/> / <see cref="Header"/> / <see cref="IsTooltipVisible"/> /
/// <see cref="TooltipFormat"/> / <see cref="HasError"/> / <see cref="ErrorMessage"/> 等滑块语义属性；<br/>
/// 派生只读属性 <see cref="IsAtMin"/> / <see cref="IsAtMax"/> / <see cref="CommittedValue"/> / <see cref="IsDragging"/>。<br/>
/// 4 个 Direct 路由事件：<see cref="ValueChanged"/> / <see cref="ValueCommitted"/> / <see cref="MinReached"/> / <see cref="MaxReached"/>。<br/>
/// 2 个 Bubbling 拖拽事件：<see cref="DragStarted"/> / <see cref="DragCompleted"/>。<br/>
/// 模板部件 <c>PART_Root</c> / <c>PART_Track</c> / <c>PART_Thumb</c> / <c>PART_Tooltip</c>。<br/>
/// 14 个伪类（<c>:size-*</c> / <c>:variant-*</c> / <c>:orientation-*</c> / <c>:tick-*</c> / <c>:focus</c> / <c>:hover</c> / <c>:pressed</c> /
/// <c>:at-min</c> / <c>:at-max</c> / <c>:dragging</c> / <c>:readonly</c> / <c>:disabled</c> / <c>:error</c> / <c>:tooltip-visible</c>）。
/// </para>
/// <para><b>取值管道</b>：Clamp(Min/Max) → Snap-to-Tick(可选) → Step 对齐(可选) → ValueChanged 事件。
/// <b>提交管道</b>：DragCompleted / LostFocus / Enter / Escape → ValueCommitted 事件。</para>
/// </summary>
public partial class AvSlider : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvSlider()
    {
        // Value / Min / Max / Step 变化 → 重算 + 触发派生属性通知
        ValueProperty.Changed.AddClassHandler<AvSlider>((o, e) => o.OnValueOrBoundaryChanged(e));
        MinProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.RefreshBoundaryDerived(); o.RefreshTickBar(); });
        MaxProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.RefreshBoundaryDerived(); o.RefreshTickBar(); });
        StepProperty.Changed.AddClassHandler<AvSlider>((o, _) => { /* 仅影响增量；Value 不变 */ });
        IsSnapToTickProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.UpdatePseudoClasses());
        TickFrequencyProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        TickPlacementProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        TicksProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.RefreshTickBar());

        // 枚举属性变化 → 伪类刷新（含 TickBar 重算）
        SizeProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        VariantProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.UpdatePseudoClasses());
        OrientationProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        HasErrorProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.UpdatePseudoClasses());
        IsReadOnlyProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.UpdatePseudoClasses());
        IsEnabledProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.UpdatePseudoClasses());
        IsTooltipVisibleProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.UpdatePseudoClasses());

        // 无障碍默认名称与状态随标题/数值同步
        HeaderProperty.Changed.AddClassHandler<AvSlider>((o, _) => o.SyncAutomationName());
        ValueProperty.Changed.AddClassHandler<AvSlider>((o, _) => { o.SyncAutomationName(); o.SyncAutomationStatus(); });
    }

    #endregion

    #region Fields

    /// <summary>模板部件引用（由 OnApplyTemplate 赋值）。注：<c>PART_Track</c> 模板中是 <see cref="Border"/>，非 <see cref="TemplatedControl"/> 体系自带的 <c>Primitives.Track</c>。</summary>
    private Border? _partTrack;
    private Thumb? _partThumb;
    private Border? _partTooltip;
    private TextBlock? _partTooltipText;
    private Canvas? _partTrackPanel;
    private Border? _partTrackFill;
    private Canvas? _partTickBar;

    /// <summary>最近一次成功提交（DragCompleted / LostFocus / Enter）的 Value。Escape 还原用。</summary>
    private double _committedValue;

    /// <summary>拖拽进行中标志（DragStarted → DragCompleted 之间）。</summary>
    private bool _isDragging;

    /// <summary>Esc 按下时是否阻止 KeyDown 事件冒泡。</summary>
    private bool _suppressKeyDown;

    /// <summary>由 SetValueCore 暂存,OnValueOrBoundaryChanged 触发 ValueChanged 事件时用其作为 Source。</summary>
    private SliderValueChangeSource? _pendingChangeSource;

    #endregion

    #region Ctor

    /// <summary>创建 AvSlider 实例。</summary>
    public AvSlider()
    {
        Focusable = true;
        IsTabStop = true;
        UpdatePseudoClasses();
        _committedValue = Value;
        SyncAutomationName();
        SyncAutomationStatus();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private void SyncAutomationName()
    {
        var current = AutomationProperties.GetName(this);
        if (!string.IsNullOrEmpty(current) && current != _autoAutomationName) return;

        var next = BuildAutomationName();
        _autoAutomationName = next;
        if (current != next) AutomationProperties.SetName(this, next);
    }

    private string BuildAutomationName()
    {
        if (!string.IsNullOrWhiteSpace(Header)) return Header!.Trim();
        if (!string.IsNullOrWhiteSpace(Name)) return Name!;
        return $"滑块 {FormatValue(Value)}";
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = $"当前值 {FormatValue(Value)}";
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    private static string FormatValue(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    #endregion

    #region 核心联动：Value / Min / Max 变化

    private void OnValueOrBoundaryChanged(AvaloniaPropertyChangedEventArgs e)
    {
        // 通知派生属性
        RefreshBoundaryDerived();

        // 触发 ValueChanged 事件
        var oldV = e.OldValue is double od ? od : 0d;
        var newV = e.NewValue is double nd ? nd : 0d;
        if (Math.Abs(oldV - newV) < double.Epsilon) return;

        var source = _pendingChangeSource ?? SliderValueChangeSource.Unknown;
        RaiseEvent(new SliderValueChangeEventArgs(
            ValueChangedEvent,
            this,
            oldV,
            newV,
            source,
            isUserInitiated: source != SliderValueChangeSource.Unknown));
        _pendingChangeSource = null;

        // 触界 → 触发 MinReached / MaxReached
        if (Math.Abs(newV - Min) < double.Epsilon && Math.Abs(oldV - Min) >= double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MinReachedEvent, this));
        }
        if (Math.Abs(newV - Max) < double.Epsilon && Math.Abs(oldV - Max) >= double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MaxReachedEvent, this));
        }

        // Value 改变 → 重算 Thumb / Fill / Tooltip 位置
        UpdateLayoutPositions();
    }

    private void RefreshBoundaryDerived()
    {
        var oldAtMin = IsAtMin;
        var oldAtMax = IsAtMax;
        var newAtMin = Math.Abs(Value - Min) < double.Epsilon;
        var newAtMax = Math.Abs(Value - Max) < double.Epsilon;
        if (oldAtMin != newAtMin) RaisePropertyChanged(IsAtMinProperty, oldAtMin, newAtMin);
        if (oldAtMax != newAtMax) RaisePropertyChanged(IsAtMaxProperty, oldAtMax, newAtMax);
        UpdatePseudoClasses();
    }

    #endregion

    #region 派生属性刷新

    private void RefreshIsDragging()
    {
        if (_isDragging == _isDraggingCache) return;
        var old = _isDraggingCache;
        _isDraggingCache = _isDragging;
        RaisePropertyChanged(IsDraggingProperty, old, _isDraggingCache);
        UpdatePseudoClasses();
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] VariantClasses = { ":variant-solid", ":variant-outline", ":variant-soft" };
    private static readonly string[] OrientationClasses = { ":orientation-horizontal", ":orientation-vertical" };
    private static readonly string[] TickClasses = { ":tick-none", ":tick-top-left", ":tick-bottom-right", ":tick-outside", ":tick-inside" };

    /// <summary>内部辅助：判断当前是否应用了指定伪类（供测试使用，避免暴露 protected PseudoClasses）。</summary>
    internal bool HasPseudoClass(string name) => PseudoClasses.Contains(name);

    private void UpdatePseudoClasses()
    {
        // 尺寸
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":size-sm", Size == SliderSize.SM);
        PseudoClasses.Set(":size-md", Size == SliderSize.MD);
        PseudoClasses.Set(":size-lg", Size == SliderSize.LG);

        // 变体
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":variant-solid", Variant == SliderVariant.Solid);
        PseudoClasses.Set(":variant-outline", Variant == SliderVariant.Outline);
        PseudoClasses.Set(":variant-soft", Variant == SliderVariant.Soft);

        // 朝向
        foreach (var c in OrientationClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":orientation-horizontal", Orientation == SliderOrientation.Horizontal);
        PseudoClasses.Set(":orientation-vertical", Orientation == SliderOrientation.Vertical);

        // Tick 位置
        foreach (var c in TickClasses) PseudoClasses.Remove(c);
        switch (TickPlacement)
        {
            case SliderTickPlacement.None:
                PseudoClasses.Set(":tick-none", true);
                break;
            case SliderTickPlacement.TopLeft:
                PseudoClasses.Set(":tick-top-left", true);
                break;
            case SliderTickPlacement.BottomRight:
                PseudoClasses.Set(":tick-bottom-right", true);
                break;
            case SliderTickPlacement.Outside:
                PseudoClasses.Set(":tick-outside", true);
                break;
            case SliderTickPlacement.Inside:
                PseudoClasses.Set(":tick-inside", true);
                break;
        }

        // 状态
        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":readonly", IsReadOnly);
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":at-min", IsAtMin);
        PseudoClasses.Set(":at-max", IsAtMax);
        PseudoClasses.Set(":dragging", _isDragging);
        PseudoClasses.Set(":tooltip-visible", IsTooltipVisible);
        PseudoClasses.Set(":snap-to-tick", IsSnapToTick);
    }

    #endregion
}
