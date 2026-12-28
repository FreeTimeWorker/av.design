using System;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.NumberInput.Enums;
using Av.NumberInput.Events;
using Av.TextBox.Controls;
using Av.TextBox.Enums;

namespace Av.NumberInput.Controls;

/// <summary>
/// AvNumberInput：Av UI 设计系统的数字输入控件。
/// <para>
/// 骨架实现（Task B5.2）：基于 <see cref="TemplatedControl"/>（**不**继承自 <see cref="AvTextBox"/>，
/// 采用组合模式 —— 内部 <c>PART_TextBox</c> 为 <see cref="AvTextBox"/>）。<br/>
/// 复用 <see cref="TextBoxSize"/> / <see cref="TextBoxVariant"/> 枚举，<b>不</b>重新定义 <c>NumberInputSize</c> / <c>NumberInputVariant</c>。<br/>
/// 提供 <see cref="Value"/> / <see cref="Min"/> / <see cref="Max"/> / <see cref="Step"/> / <see cref="Precision"/> /
/// <see cref="Formatter"/> / <see cref="Parser"/> / <see cref="ShowStepper"/> 等数字语义属性；<br/>
/// 代理 <see cref="AvTextBox.Placeholder"/> / <see cref="IsReadOnly"/> / <see cref="IsClearable"/> / <see cref="DebounceDelay"/>；<br/>
/// 派生只读属性 <see cref="IsAtMin"/> / <see cref="IsAtMax"/> / <see cref="IsFocused"/> / <see cref="DisplayText"/> /
/// <see cref="CommittedValue"/> / <see cref="EffectiveIsEnabled"/>；<br/>
/// 路由事件 <see cref="ValueChanged"/> / <see cref="ValueCommitted"/> / <see cref="MinReached"/> / <see cref="MaxReached"/> / <see cref="StepperClick"/>。
/// </para>
/// <para><b>验证管道</b>：Parser → Clamp → Precision(Round) → Formatter（详见 <c>Av.NumberInput.md</c> §10）。</para>
/// </summary>
public partial class AvNumberInput : TemplatedControl
{
    #region Static Ctor — 属性联动注册

    static AvNumberInput()
    {
        // Value / Min / Max / Step / Precision 变化 → 重算 + 触发派生属性通知
        ValueProperty.Changed.AddClassHandler<AvNumberInput>((o, e) => o.OnValueOrBoundaryChanged(e));
        MinProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.RefreshBoundaryDerived());
        MaxProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.RefreshBoundaryDerived());
        PrecisionProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.RefreshDisplayText());
        FormatterProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.RefreshDisplayText());
        ParserProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => { /* 仅影响解析，DisplayText 不变 */ });

        // 枚举属性变化 → 伪类刷新
        SizeProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.UpdatePseudoClasses());
        VariantProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.UpdatePseudoClasses());
        ShowStepperProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        ErrorMessageProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.SyncToTextBox());
        IsReadOnlyProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); o.RefreshEffectiveIsEnabled(); });
        IsEnabledProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => { o.UpdatePseudoClasses(); o.RefreshEffectiveIsEnabled(); });

        // 代理属性变化 → 同步到内部 AvTextBox + 伪类刷新
        IsClearableProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => { o.SyncToTextBox(); o.UpdatePseudoClasses(); });
        PlaceholderProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => { o.SyncToTextBox(); o.SyncAutomationName(); });
        DebounceDelayProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.SyncToTextBox());
        PrefixProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.SyncToTextBox());
        SuffixProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.SyncToTextBox());

        // 继承 FlowDirection 变化 → 视觉镜像（Stepper 容器列号翻转）
        FlowDirectionProperty.Changed.AddClassHandler<AvNumberInput>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Fields

    /// <summary>内部 AvTextBox 引用，由 OnApplyTemplate 赋值。</summary>
    private AvTextBox? _partTextBox;

    /// <summary>Stepper 容器 / Up / Down / Separator PART 引用。</summary>
    private Panel? _partStepper;
    private global::Avalonia.Controls.Button? _partStepperUp;
    private global::Avalonia.Controls.Button? _partStepperDown;

    /// <summary>最近一次成功提交（失焦/Enter）的 Value。IsAtMin/Max 比较的"基准值"同 <see cref="Value"/>。</summary>
    private double _committedValue;

    /// <summary>long-press 计时器：500ms 延时 + 60ms 重复间隔。</summary>
    private DispatcherTimer? _longPressTimer;
    private StepperDirection _longPressDirection;
    private int _longPressRepeatCount;

    /// <summary>wheel 防抖定时器（80ms）。</summary>
    private DispatcherTimer? _wheelDebounceTimer;
    private int _wheelPendingDelta;

    /// <summary>最后一次有效的输入文本，用于回滚无效输入。</summary>
    private string _lastValidText = string.Empty;

    #endregion

    #region Ctor

    /// <summary>创建 AvNumberInput 实例。</summary>
    public AvNumberInput()
    {
        UpdatePseudoClasses();
        _committedValue = Value;
        _committedValueCache = Value;
        _effectiveIsEnabled = IsEnabled && !IsReadOnly;
        RefreshDisplayText();
        SyncAutomationName();
    }

    private string? _autoAutomationName;
    private string? _autoInnerAutomationName;

    private void SyncAutomationName()
    {
        var next = BuildAutomationName();
        ApplyAutoName(this, ref _autoAutomationName, next);
        if (_partTextBox is not null)
            ApplyAutoName(_partTextBox, ref _autoInnerAutomationName, next);
    }

    private static void ApplyAutoName(StyledElement target, ref string? autoSlot, string next)
    {
        var current = AutomationProperties.GetName(target);
        if (!string.IsNullOrEmpty(current) && current != autoSlot) return;
        autoSlot = next;
        if (current != next) AutomationProperties.SetName(target, next);
    }

    private string BuildAutomationName()
    {
        if (!string.IsNullOrWhiteSpace(Placeholder)) return Placeholder!.Trim();
        if (!string.IsNullOrWhiteSpace(Name)) return Name!;
        return "数字输入框";
    }

    #endregion

    #region 核心联动：Value / Min / Max 变化

    private void OnValueOrBoundaryChanged(AvaloniaPropertyChangedEventArgs e)
    {
        // 通知 5 个派生属性
        RefreshBoundaryDerived();
        RefreshDisplayText();

        // 触发 ValueChanged 事件
        var oldV = e.OldValue is double od ? od : 0d;
        var newV = e.NewValue is double nd ? nd : 0d;
        if (Math.Abs(oldV - newV) < double.Epsilon) return;

        RaiseEvent(new ValueChangedEventArgs(
            ValueChangedEvent,
            this,
            oldV,
            newV,
            ValueChangeSource.Unknown,  // 由具体交互路径（键盘/Stepper/Wheel）自行重派 Source
            isUserInitiated: false));

        // 触界 → 触发 MinReached / MaxReached
        if (Min is double mn && Math.Abs(newV - mn) < double.Epsilon && Math.Abs(oldV - mn) >= double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MinReachedEvent, this));
        }
        if (Max is double mx && Math.Abs(newV - mx) < double.Epsilon && Math.Abs(oldV - mx) >= double.Epsilon)
        {
            RaiseEvent(new RoutedEventArgs(MaxReachedEvent, this));
        }
    }

    private void RefreshBoundaryDerived()
    {
        var oldAtMin = IsAtMin;
        var oldAtMax = IsAtMax;
        var newAtMin = Min is double mn && Math.Abs(Value - mn) < double.Epsilon;
        var newAtMax = Max is double mx && Math.Abs(Value - mx) < double.Epsilon;
        if (oldAtMin != newAtMin) RaisePropertyChanged(IsAtMinProperty, oldAtMin, newAtMin);
        if (oldAtMax != newAtMax) RaisePropertyChanged(IsAtMaxProperty, oldAtMax, newAtMax);
        UpdatePseudoClasses();
    }

    #endregion

    #region 派生属性刷新

    private void RefreshDisplayText()
    {
        var newText = FormatValue(Value);
        if (_displayText == newText) return;
        var old = _displayText;
        _displayText = newText;
        RaisePropertyChanged(DisplayTextProperty, old, _displayText);
    }

    private void RefreshEffectiveIsEnabled()
    {
        var newVal = IsEnabled && !IsReadOnly;
        if (newVal == _effectiveIsEnabled) return;
        var old = _effectiveIsEnabled;
        _effectiveIsEnabled = newVal;
        RaisePropertyChanged(EffectiveIsEnabledProperty, old, _effectiveIsEnabled);
    }

    private void RefreshIsFocused()
    {
        var focused = _partTextBox is not null && _partTextBox.HasFocus;
        if (focused == _isFocused) return;
        var old = _isFocused;
        _isFocused = focused;
        RaisePropertyChanged(IsFocusedProperty, old, _isFocused);
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses =
        { ":size-xs", ":size-sm", ":size-md", ":size-lg" };

    private static readonly string[] VariantClasses =
        { ":variant-outline", ":variant-filled", ":variant-underline" };

    private void UpdatePseudoClasses()
    {
        // 先移除所有相关伪类
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);

        // 尺寸
        PseudoClasses.Set(":size-xs", Size == TextBoxSize.XS);
        PseudoClasses.Set(":size-sm", Size == TextBoxSize.SM);
        PseudoClasses.Set(":size-md", Size == TextBoxSize.MD);
        PseudoClasses.Set(":size-lg", Size == TextBoxSize.LG);

        // 变体
        PseudoClasses.Set(":variant-outline", Variant == TextBoxVariant.Outline);
        PseudoClasses.Set(":variant-filled", Variant == TextBoxVariant.Filled);
        PseudoClasses.Set(":variant-underline", Variant == TextBoxVariant.Underline);

        // 状态
        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":readonly", IsReadOnly);
        PseudoClasses.Set(":disabled", !IsEnabled);
        PseudoClasses.Set(":clearable", IsClearable);
        PseudoClasses.Set(":stepper-hidden", !ShowStepper);
        PseudoClasses.Set(":at-min", IsAtMin);
        PseudoClasses.Set(":at-max", IsAtMax);
    }

    #endregion
}
