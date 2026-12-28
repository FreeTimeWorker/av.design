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
/// AvRangeSlider：Av UI 设计系统的双值范围滑块控件。
/// <para>
/// 骨架实现（Task B6.2）：基于 <see cref="TemplatedControl"/>（<b>不</b>继承自 <see cref="AvSlider"/>，
/// 避免双 Value 语义与单 Value 冲突）。<br/>
/// 提供 <see cref="LowerValue"/> / <see cref="UpperValue"/> / <see cref="Min"/> / <see cref="Max"/> / <see cref="Step"/> /
/// <see cref="MinRange"/> / <see cref="MaxRange"/> / <see cref="AllowOverlap"/> 等范围语义属性；<br/>
/// 继承（独立定义）<see cref="IsSnapToTick"/> / <see cref="TickFrequency"/> / <see cref="Ticks"/> /
/// <see cref="TickPlacement"/> / <see cref="Orientation"/> / <see cref="Size"/> / <see cref="Variant"/> /
/// <see cref="IsReadOnly"/> / <see cref="Header"/> / <see cref="IsTooltipVisible"/> / <see cref="TooltipFormat"/> /
/// <see cref="HasError"/> / <see cref="ErrorMessage"/>。<br/>
/// 派生只读属性 <see cref="IsAtMinRange"/> / <see cref="IsAtMaxRange"/> / <see cref="IsOverlap"/> / <see cref="CommittedLowerValue"/> /
/// <see cref="CommittedUpperValue"/> / <see cref="EffectiveRange"/> / <see cref="IsLowerDragging"/> / <see cref="IsUpperDragging"/>。<br/>
/// 11 个路由事件：<see cref="RangeChanged"/> / <see cref="RangeCommitted"/> / <see cref="LowerDragStarted"/> /
/// <see cref="LowerDragCompleted"/> / <see cref="UpperDragStarted"/> / <see cref="UpperDragCompleted"/> /
/// <see cref="MinRangeReached"/> / <see cref="MaxRangeReached"/> / <see cref="MinReached"/> / <see cref="MaxReached"/> / <see cref="RangeOverlap"/>。<br/>
/// 模板部件 <c>PART_Root</c> / <c>PART_Track</c> / <c>PART_SelectedTrack</c> / <c>PART_LowerThumb</c> / <c>PART_UpperThumb</c> /
/// <c>PART_LowerTooltip</c> / <c>PART_UpperTooltip</c>。<br/>
/// 18 个伪类（14 共享 AvSlider + <c>:at-min-range</c> / <c>:at-max-range</c> / <c>:overlap</c> / <c>:lower-focused</c> / <c>:upper-focused</c>）。
/// </para>
/// <para><b>范围管道</b>：Clamp(Min/Max) → Snap-to-Tick(可选) → Step 对齐(可选) →
/// RangeOverlap 修正（<c>AllowOverlap=false</c> 时强制 <c>Upper - Lower ≥ MinRange</c>，<c>MaxRange</c> 上限约束）→
/// RangeChanged 事件。<br/>
/// <b>提交管道</b>：DragCompleted / LostFocus / Enter / Escape → RangeCommitted 事件。</para>
/// </summary>
public partial class AvRangeSlider : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvRangeSlider()
    {
        // Lower / Upper / Min / Max / Step 变化 → 重算 + 触发派生属性通知
        LowerValueProperty.Changed.AddClassHandler<AvRangeSlider>((o, e) => o.OnRangeBoundaryChanged(e, RangeThumb.Lower));
        UpperValueProperty.Changed.AddClassHandler<AvRangeSlider>((o, e) => o.OnRangeBoundaryChanged(e, RangeThumb.Upper));
        MinProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        MaxProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        MinRangeProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        MaxRangeProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        AllowOverlapProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        StepProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { /* 仅影响增量 */ });
        IsSnapToTickProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.UpdatePseudoClasses());
        TickFrequencyProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        TickPlacementProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        TicksProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshTickBar());
        MinProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.RefreshRangeDerived(); o.RefreshTickBar(); });
        MaxProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.RefreshRangeDerived(); o.RefreshTickBar(); });
        MinRangeProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        MaxRangeProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        AllowOverlapProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.RefreshRangeDerived());
        StepProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { /* 仅影响增量 */ });

        // 枚举属性变化 → 伪类刷新（含 TickBar 重算）
        SizeProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        VariantProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.UpdatePseudoClasses());
        OrientationProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.UpdatePseudoClasses(); o.RefreshTickBar(); });
        HasErrorProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.UpdatePseudoClasses());
        IsReadOnlyProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.UpdatePseudoClasses());
        IsEnabledProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.UpdatePseudoClasses());
        IsTooltipVisibleProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.UpdatePseudoClasses());

        // 无障碍默认名称与状态随标题/范围同步
        HeaderProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => o.SyncAutomationName());
        LowerValueProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.SyncAutomationName(); o.SyncAutomationStatus(); });
        UpperValueProperty.Changed.AddClassHandler<AvRangeSlider>((o, _) => { o.SyncAutomationName(); o.SyncAutomationStatus(); });
    }

    #endregion

    #region Fields

    /// <summary>模板部件引用（由 OnApplyTemplate 赋值）。注：<c>PART_Track</c> 模板中是 <see cref="Border"/>，非 <c>Primitives.Track</c>。</summary>
    private Border? _partTrack;
    private Border? _partSelectedTrack;
    private Thumb? _partLowerThumb;
    private Thumb? _partUpperThumb;
    private Border? _partLowerTooltip;
    private Border? _partUpperTooltip;
    private TextBlock? _partLowerTooltipText;
    private TextBlock? _partUpperTooltipText;
    private Canvas? _partTrackPanel;
    private Canvas? _partTickBar;

    /// <summary>最近一次成功提交的 LowerValue / UpperValue。Escape 还原用。</summary>
    private double _committedLower;
    private double _committedUpper;

    /// <summary>拖拽进行中标志（Lower / Upper 分别独立）。</summary>
    private bool _isLowerDragging;
    private bool _isUpperDragging;

    /// <summary>Esc 按下时是否阻止 KeyDown 事件冒泡。</summary>
    private bool _suppressKeyDown;

    /// <summary>由 SetValueCore 暂存,OnRangeBoundaryChanged 触发 RangeChanged 事件时用其作为 Source。</summary>
    private SliderValueChangeSource? _pendingChangeSource;

    /// <summary>上一次 IsOverlap 状态，用于检测边沿触发 RangeOverlap 事件。</summary>
    private bool _wasOverlap;

    #endregion

    #region Ctor

    /// <summary>创建 AvRangeSlider 实例。</summary>
    public AvRangeSlider()
    {
        Focusable = true;
        IsTabStop = true;
        _committedLower = LowerValue;
        _committedUpper = UpperValue;
        _committedLowerCache = LowerValue;
        _committedUpperCache = UpperValue;
        _effectiveRangeCache = Math.Abs(UpperValue - LowerValue);
        UpdatePseudoClasses();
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
        return $"范围滑块 {FormatValue(LowerValue)}-{FormatValue(UpperValue)}";
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = $"当前范围 {FormatValue(LowerValue)} - {FormatValue(UpperValue)}";
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    private static string FormatValue(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    #endregion

    #region 核心联动：Lower / Upper / Min / Max 变化

    private void OnRangeBoundaryChanged(AvaloniaPropertyChangedEventArgs e, RangeThumb changedThumb)
    {
        // 重算派生属性
        RefreshRangeDerived();

        var oldLower = e.OldValue is double ol ? ol : 0d;
        var newLower = e.NewValue is double nl ? nl : 0d;

        // Lower 变化时：OldUpper=UpperValue, NewUpper=UpperValue
        // Upper 变化时：OldLower=LowerValue, NewLower=LowerValue
        var oldUpper = UpperValue;
        var newUpper = UpperValue;
        if (changedThumb == RangeThumb.Upper)
        {
            oldLower = LowerValue;
            newLower = LowerValue;
            oldUpper = e.OldValue is double ou ? ou : 0d;
            newUpper = e.NewValue is double nu ? nu : 0d;
        }

        // 触发 RangeChanged 事件
        var hasLowerChange = Math.Abs(oldLower - newLower) >= double.Epsilon;
        var hasUpperChange = Math.Abs(oldUpper - newUpper) >= double.Epsilon;
        if (!hasLowerChange && !hasUpperChange) return;

        RaiseEvent(new RangeValueChangeEventArgs(
            RangeChangedEvent,
            this,
            oldLower,
            newLower,
            oldUpper,
            newUpper,
            changedThumb,
            _pendingChangeSource ?? SliderValueChangeSource.Unknown));
        _pendingChangeSource = null;

        // 触界 → 触发 MinReached / MaxReached（任一侧到达即触发）
        if (Math.Abs(newLower - Min) < double.Epsilon && Math.Abs(oldLower - Min) >= double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MinReachedEvent, this));
        }
        if (Math.Abs(newUpper - Max) < double.Epsilon && Math.Abs(oldUpper - Max) >= double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MaxReachedEvent, this));
        }

        // MinRange / MaxRange / Overlap 检测
        var effectiveRange = Math.Abs(newUpper - newLower);
        if (MinRange is double minR && Math.Abs(effectiveRange - minR) < double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MinRangeReachedEvent, this));
        }
        if (MaxRange is double maxR && Math.Abs(effectiveRange - maxR) < double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MaxRangeReachedEvent, this));
        }
        if (IsOverlap && !_wasOverlap)
        {
            RaiseEvent(new RoutedEventArgs(RangeOverlapEvent, this));
        }
        _wasOverlap = IsOverlap;

        // Lower / Upper 变化 → 重算所有 Thumb / SelectedTrack / Tooltip 位置
        UpdateLayoutPositions();
    }

    private void RefreshRangeDerived()
    {
        var oldAtMinRange = IsAtMinRange;
        var oldAtMaxRange = IsAtMaxRange;
        var newAtMinRange = MinRange is double minR && Math.Abs(Math.Abs(UpperValue - LowerValue) - minR) < double.Epsilon;
        var newAtMaxRange = MaxRange is double maxR && Math.Abs(Math.Abs(UpperValue - LowerValue) - maxR) < double.Epsilon;
        if (oldAtMinRange != newAtMinRange) RaisePropertyChanged(IsAtMinRangeProperty, oldAtMinRange, newAtMinRange);
        if (oldAtMaxRange != newAtMaxRange) RaisePropertyChanged(IsAtMaxRangeProperty, oldAtMaxRange, newAtMaxRange);

        // 更新 EffectiveRange
        var newEffective = Math.Abs(UpperValue - LowerValue);
        if (Math.Abs(newEffective - _effectiveRangeCache) >= double.Epsilon)
        {
            var oldE = _effectiveRangeCache;
            _effectiveRangeCache = newEffective;
            RaisePropertyChanged(EffectiveRangeProperty, oldE, _effectiveRangeCache);
        }

        UpdatePseudoClasses();
    }

    private void RefreshIsDraggingFlags()
    {
        if (_isLowerDragging != _isLowerDraggingCache)
        {
            var old = _isLowerDraggingCache;
            _isLowerDraggingCache = _isLowerDragging;
            RaisePropertyChanged(IsLowerDraggingProperty, old, _isLowerDraggingCache);
        }
        if (_isUpperDragging != _isUpperDraggingCache)
        {
            var old = _isUpperDraggingCache;
            _isUpperDraggingCache = _isUpperDragging;
            RaisePropertyChanged(IsUpperDraggingProperty, old, _isUpperDraggingCache);
        }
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
        PseudoClasses.Set(":at-min-range", IsAtMinRange);
        PseudoClasses.Set(":at-max-range", IsAtMaxRange);
        PseudoClasses.Set(":overlap", IsOverlap);
        PseudoClasses.Set(":lower-dragging", _isLowerDragging);
        PseudoClasses.Set(":upper-dragging", _isUpperDragging);
        PseudoClasses.Set(":tooltip-visible", IsTooltipVisible);
        PseudoClasses.Set(":snap-to-tick", IsSnapToTick);
    }

    #endregion
}
