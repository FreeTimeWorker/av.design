using System;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.NumberInput.Enums;
using Av.NumberInput.Events;
using Av.TextBox.Enums;

namespace Av.NumberInput.Controls;

/// <summary>
/// AvNumberInput 的 StyledProperty / DirectProperty / 事件声明。
/// <para>详细说明见 <c>Av.NumberInput.md</c> §20 完整 API 速查表。</para>
/// </summary>
public partial class AvNumberInput
{
    #region Styled Properties — 核心 8 项

    /// <summary>当前数值。默认 0。</summary>
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<AvNumberInput, double>(nameof(Value), 0d);

    /// <summary>下界（含），<c>null</c> 表示无下界。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<double?> MinProperty =
        AvaloniaProperty.Register<AvNumberInput, double?>(nameof(Min));

    /// <summary>上界（含），<c>null</c> 表示无上界。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<double?> MaxProperty =
        AvaloniaProperty.Register<AvNumberInput, double?>(nameof(Max));

    /// <summary>步长，方向键 / Stepper 按钮 / 滚轮的增减单位。默认 1。必须 <c>&gt; 0</c>。</summary>
    public static readonly StyledProperty<double> StepProperty =
        AvaloniaProperty.Register<AvNumberInput, double>(nameof(Step), 1d);

    /// <summary>小数位数。<c>-1</c> = 常规格式 <c>"G"</c>，<c>0</c> = 无小数，<c>N</c> = N 位小数。默认 -1。</summary>
    public static readonly StyledProperty<int> PrecisionProperty =
        AvaloniaProperty.Register<AvNumberInput, int>(nameof(Precision), -1);

    /// <summary>自定义格式化器：<c>double → string</c>。默认 <c>null</c>，使用 <see cref="GetFormatString"/> 推导。</summary>
    public static readonly StyledProperty<Func<double, string>?> FormatterProperty =
        AvaloniaProperty.Register<AvNumberInput, Func<double, string>?>(nameof(Formatter));

    /// <summary>自定义解析器：<c>string → double?</c>。返回 <c>null</c> 表示解析失败。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<Func<string, double?>?> ParserProperty =
        AvaloniaProperty.Register<AvNumberInput, Func<string, double?>?>(nameof(Parser));

    /// <summary>是否显示 Stepper 按钮组。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowStepperProperty =
        AvaloniaProperty.Register<AvNumberInput, bool>(nameof(ShowStepper), true);

    #endregion

    #region Styled Properties — 复用 AvTextBox 枚举（不重新定义 NumberInputSize/Variant）

    /// <summary>尺寸变体。复用 <see cref="TextBoxSize"/>。默认 MD。</summary>
    public static readonly StyledProperty<TextBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvNumberInput, TextBoxSize>(nameof(Size), TextBoxSize.MD);

    /// <summary>视觉样式变体。复用 <see cref="TextBoxVariant"/>。默认 Outline。</summary>
    public static readonly StyledProperty<TextBoxVariant> VariantProperty =
        AvaloniaProperty.Register<AvNumberInput, TextBoxVariant>(nameof(Variant), TextBoxVariant.Outline);

    #endregion

    #region Styled Properties — 代理到内部 AvTextBox（4 项）

    /// <summary>是否只读。代理到 <c>PART_TextBox.IsReadOnly</c>。</summary>
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<AvNumberInput, bool>(nameof(IsReadOnly));

    /// <summary>是否显示一键清空按钮。代理到 <c>PART_TextBox.IsClearable</c>。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsClearableProperty =
        AvaloniaProperty.Register<AvNumberInput, bool>(nameof(IsClearable));

    /// <summary>占位提示文字。代理到 <c>PART_TextBox.Placeholder</c>。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvNumberInput, string?>(nameof(Placeholder));

    /// <summary>输入防抖延迟（毫秒）；0 表示无防抖。代理到 <c>PART_TextBox.DebounceDelay</c>。</summary>
    public static readonly StyledProperty<int> DebounceDelayProperty =
        AvaloniaProperty.Register<AvNumberInput, int>(nameof(DebounceDelay), 0);

    #endregion

    #region Styled Properties — 错误态（2 项，包装 PART_TextBox）

    /// <summary>是否处于错误态。包装 <c>PART_TextBox.HasError</c> + 自身伪类。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvNumberInput, bool>(nameof(HasError));

    /// <summary>错误提示信息，包装 <c>PART_TextBox.ErrorMessage</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvNumberInput, string?>(nameof(ErrorMessage));

    #endregion

    #region Styled Properties — 前缀/后缀（代理到 AvTextBox）

    /// <summary>前缀内容（如货币符号 ¥、$）。代理到 <c>PART_TextBox.Prefix</c>。</summary>
    public static readonly StyledProperty<object?> PrefixProperty =
        AvaloniaProperty.Register<AvNumberInput, object?>(nameof(Prefix));

    /// <summary>后缀内容（如单位 kg、%）。代理到 <c>PART_TextBox.Suffix</c>。</summary>
    public static readonly StyledProperty<object?> SuffixProperty =
        AvaloniaProperty.Register<AvNumberInput, object?>(nameof(Suffix));

    #endregion

    #region Direct (Read-only) Properties — 6 项派生属性

    /// <summary><c>Value == Min</c>（含 <c>Min == null</c> 时为 <c>false</c>）。</summary>
    public static readonly DirectProperty<AvNumberInput, bool> IsAtMinProperty =
        AvaloniaProperty.RegisterDirect<AvNumberInput, bool>(
            nameof(IsAtMin),
            o => o.IsAtMin);

    /// <summary><c>Value == Max</c>（含 <c>Max == null</c> 时为 <c>false</c>）。</summary>
    public static readonly DirectProperty<AvNumberInput, bool> IsAtMaxProperty =
        AvaloniaProperty.RegisterDirect<AvNumberInput, bool>(
            nameof(IsAtMax),
            o => o.IsAtMax);

    private bool _isFocused;
    /// <summary>内部 <c>AvTextBox.HasFocus</c> 代理（DirectProperty，<c>new</c> 关键字以区分 <c>InputElement.IsFocused</c>）。</summary>
    public static readonly new DirectProperty<AvNumberInput, bool> IsFocusedProperty =
        AvaloniaProperty.RegisterDirect<AvNumberInput, bool>(
            nameof(IsFocused),
            o => o._isFocused);

    private string _displayText = "0";
    /// <summary>当前 <see cref="Value"/> 经 <see cref="Formatter"/> / <see cref="GetFormatString"/> 格式化后的展示文本。</summary>
    public static readonly DirectProperty<AvNumberInput, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvNumberInput, string>(
            nameof(DisplayText),
            o => o._displayText);

    private double _committedValueCache;
    /// <summary>最近一次成功提交（失焦/Enter）的 <see cref="Value"/>，<c>Esc</c> 还原用。</summary>
    public static readonly DirectProperty<AvNumberInput, double> CommittedValueProperty =
        AvaloniaProperty.RegisterDirect<AvNumberInput, double>(
            nameof(CommittedValue),
            o => o._committedValueCache);

    private bool _effectiveIsEnabled = true;
    /// <summary><c>IsEnabled &amp;&amp; !IsReadOnly</c>，外部用于判断"此刻是否真可输入"。</summary>
    public static readonly DirectProperty<AvNumberInput, bool> EffectiveIsEnabledProperty =
        AvaloniaProperty.RegisterDirect<AvNumberInput, bool>(
            nameof(EffectiveIsEnabled),
            o => o._effectiveIsEnabled);

    #endregion

    #region Routed Events — 5 项

    /// <summary><see cref="Value"/> 变化时触发，Direct 路由。注：基类 <c>InputElement</c> 无同名事件，<c>TextBox.TextChanged</c> 同名但属 <c>AvTextBox</c>，本类通过 <c>new</c> 隐藏避免类型冲突。</summary>
    public static readonly RoutedEvent<ValueChangedEventArgs> ValueChangedEvent =
        RoutedEvent.Register<AvNumberInput, ValueChangedEventArgs>(
            nameof(ValueChanged), RoutingStrategies.Direct);

    /// <summary>值变化事件（含 OldValue / NewValue / Source / IsUserInitiated）。</summary>
    public event EventHandler<ValueChangedEventArgs>? ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    /// <summary>失焦 / Enter 提交时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<ValueChangedEventArgs> ValueCommittedEvent =
        RoutedEvent.Register<AvNumberInput, ValueChangedEventArgs>(
            nameof(ValueCommitted), RoutingStrategies.Direct);

    /// <summary>值提交事件（失焦 / Enter）。</summary>
    public event EventHandler<ValueChangedEventArgs>? ValueCommitted
    {
        add => AddHandler(ValueCommittedEvent, value);
        remove => RemoveHandler(ValueCommittedEvent, value);
    }

    /// <summary>触底 <see cref="Min"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MinReachedEvent =
        RoutedEvent.Register<AvNumberInput, RoutedEventArgs>(
            nameof(MinReached), RoutingStrategies.Direct);

    /// <summary>触底 Min 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MinReached
    {
        add => AddHandler(MinReachedEvent, value);
        remove => RemoveHandler(MinReachedEvent, value);
    }

    /// <summary>触顶 <see cref="Max"/> 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaxReachedEvent =
        RoutedEvent.Register<AvNumberInput, RoutedEventArgs>(
            nameof(MaxReached), RoutingStrategies.Direct);

    /// <summary>触顶 Max 事件。</summary>
    public event EventHandler<RoutedEventArgs>? MaxReached
    {
        add => AddHandler(MaxReachedEvent, value);
        remove => RemoveHandler(MaxReachedEvent, value);
    }

    /// <summary>Stepper 按钮点击 / long-press 时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<StepperClickEventArgs> StepperClickEvent =
        RoutedEvent.Register<AvNumberInput, StepperClickEventArgs>(
            nameof(StepperClick), RoutingStrategies.Direct);

    /// <summary>Stepper 按钮事件（单击 + long-press 重复）。</summary>
    public event EventHandler<StepperClickEventArgs>? StepperClick
    {
        add => AddHandler(StepperClickEvent, value);
        remove => RemoveHandler(StepperClickEvent, value);
    }

    #endregion

    #region 属性访问器 — 核心 8 项

    /// <inheritdoc cref="ValueProperty"/>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <inheritdoc cref="MinProperty"/>
    public double? Min
    {
        get => GetValue(MinProperty);
        set => SetValue(MinProperty, value);
    }

    /// <inheritdoc cref="MaxProperty"/>
    public double? Max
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

    /// <inheritdoc cref="PrecisionProperty"/>
    public int Precision
    {
        get => GetValue(PrecisionProperty);
        set => SetValue(PrecisionProperty, value);
    }

    /// <inheritdoc cref="FormatterProperty"/>
    public Func<double, string>? Formatter
    {
        get => GetValue(FormatterProperty);
        set => SetValue(FormatterProperty, value);
    }

    /// <inheritdoc cref="ParserProperty"/>
    public Func<string, double?>? Parser
    {
        get => GetValue(ParserProperty);
        set => SetValue(ParserProperty, value);
    }

    /// <inheritdoc cref="ShowStepperProperty"/>
    public bool ShowStepper
    {
        get => GetValue(ShowStepperProperty);
        set => SetValue(ShowStepperProperty, value);
    }

    #endregion

    #region 属性访问器 — 复用枚举

    /// <inheritdoc cref="SizeProperty"/>
    public TextBoxSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="VariantProperty"/>
    public TextBoxVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    #endregion

    #region 属性访问器 — 代理/包装/继承

    /// <inheritdoc cref="IsReadOnlyProperty"/>
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <inheritdoc cref="IsClearableProperty"/>
    public bool IsClearable
    {
        get => GetValue(IsClearableProperty);
        set => SetValue(IsClearableProperty, value);
    }

    /// <inheritdoc cref="PlaceholderProperty"/>
    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <inheritdoc cref="DebounceDelayProperty"/>
    public int DebounceDelay
    {
        get => GetValue(DebounceDelayProperty);
        set => SetValue(DebounceDelayProperty, value);
    }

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

    #region 属性访问器 — 前缀/后缀

    /// <inheritdoc cref="PrefixProperty"/>
    public object? Prefix
    {
        get => GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <inheritdoc cref="SuffixProperty"/>
    public object? Suffix
    {
        get => GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    #endregion

    #region 属性访问器 — DirectProperty 只读

    /// <inheritdoc cref="IsAtMinProperty"/>
    public bool IsAtMin => Min is double mn && Math.Abs(Value - mn) < double.Epsilon;

    /// <inheritdoc cref="IsAtMaxProperty"/>
    public bool IsAtMax => Max is double mx && Math.Abs(Value - mx) < double.Epsilon;

    /// <inheritdoc cref="IsFocusedProperty"/>
    public new bool IsFocused => _isFocused;

    /// <inheritdoc cref="DisplayTextProperty"/>
    public string DisplayText => _displayText;

    /// <inheritdoc cref="CommittedValueProperty"/>
    public double CommittedValue => _committedValueCache;

    /// <inheritdoc cref="EffectiveIsEnabledProperty"/>
    public bool EffectiveIsEnabled => _effectiveIsEnabled;

    #endregion
}
