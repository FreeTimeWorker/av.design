using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Av.DatePicker.Enums;
using Av.TextBox.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvTimePicker 的 StyledProperty / DirectProperty / 属性访问器声明。
/// <para>详细规格见 <c>Av.TimePicker.md</c> §2（12 个时间语义属性 + 复用属性）。</para>
/// </summary>
public partial class AvTimePicker
{
    #region Styled Properties — 时间语义核心（9 项）

    /// <summary>当前选中时间。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<TimeSpan?> SelectedTimeProperty =
        AvaloniaProperty.Register<AvTimePicker, TimeSpan?>(nameof(SelectedTime));

    /// <summary>显示/解析格式字符串。默认 <c>"HH:mm"</c>。</summary>
    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<AvTimePicker, string>(nameof(Format), "HH:mm");

    /// <summary>分钟列步长。默认 <c>1</c>。</summary>
    public static readonly StyledProperty<int> MinuteStepProperty =
        AvaloniaProperty.Register<AvTimePicker, int>(nameof(MinuteStep), 1);

    /// <summary>秒列步长。默认 <c>1</c>。</summary>
    public static readonly StyledProperty<int> SecondStepProperty =
        AvaloniaProperty.Register<AvTimePicker, int>(nameof(SecondStep), 1);

    /// <summary>是否使用 12 小时制。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> Use12HoursProperty =
        AvaloniaProperty.Register<AvTimePicker, bool>(nameof(Use12Hours), false);

    /// <summary>最小可选时间。默认 <c>null</c>（无下界）。</summary>
    public static readonly StyledProperty<TimeSpan?> MinTimeProperty =
        AvaloniaProperty.Register<AvTimePicker, TimeSpan?>(nameof(MinTime));

    /// <summary>最大可选时间。默认 <c>null</c>（无上界）。</summary>
    public static readonly StyledProperty<TimeSpan?> MaxTimeProperty =
        AvaloniaProperty.Register<AvTimePicker, TimeSpan?>(nameof(MaxTime));

    /// <summary>不可选时间集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<TimeSpan>?> DisabledTimesProperty =
        AvaloniaProperty.Register<AvTimePicker, IList<TimeSpan>?>(nameof(DisabledTimes));

    /// <summary>预置快捷入口集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<object>?> ShortcutsProperty =
        AvaloniaProperty.Register<AvTimePicker, IList<object>?>(nameof(Shortcuts));

    #endregion

    #region Styled Properties — 面板配置（3 项）

    /// <summary>占位提示文字。代理至内部 <c>AvTextBox.Placeholder</c>。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvTimePicker, string?>(nameof(Placeholder));

    /// <summary>是否显示"清空"按钮。代理至内部 <c>AvTextBox.IsClearable</c>。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsClearableProperty =
        AvaloniaProperty.Register<AvTimePicker, bool>(nameof(IsClearable));

    /// <summary>弹出层是否打开（受控/非受控）。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<AvTimePicker, bool>(nameof(IsDropDownOpen));

    #endregion

    #region Styled Properties — 复用 AvTextBox（4 项）

    /// <summary>尺寸变体。复用 <see cref="TextBoxSize"/>。默认 MD。</summary>
    public static readonly StyledProperty<TextBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvTimePicker, TextBoxSize>(nameof(Size), TextBoxSize.MD);

    /// <summary>视觉样式变体。复用 <see cref="TextBoxVariant"/>。默认 Outline。</summary>
    public static readonly StyledProperty<TextBoxVariant> VariantProperty =
        AvaloniaProperty.Register<AvTimePicker, TextBoxVariant>(nameof(Variant), TextBoxVariant.Outline);

    /// <summary>是否处于错误态，触发 <c>:error</c> 伪类 + 同步至内部 <c>AvTextBox.HasError</c>。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvTimePicker, bool>(nameof(HasError));

    /// <summary>错误提示信息，同步至内部 <c>AvTextBox.ErrorMessage</c>。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvTimePicker, string?>(nameof(ErrorMessage));

    #endregion

    #region Direct (Read-only) Properties — 5 项派生

    private bool _isAtMinTime;
    /// <summary><c>SelectedTime == MinTime</c>（且 MinTime 非 null）。</summary>
    public static readonly DirectProperty<AvTimePicker, bool> IsAtMinTimeProperty =
        AvaloniaProperty.RegisterDirect<AvTimePicker, bool>(
            nameof(IsAtMinTime),
            o => o._isAtMinTime);

    private bool _isAtMaxTime;
    /// <summary><c>SelectedTime == MaxTime</c>（且 MaxTime 非 null）。</summary>
    public static readonly DirectProperty<AvTimePicker, bool> IsAtMaxTimeProperty =
        AvaloniaProperty.RegisterDirect<AvTimePicker, bool>(
            nameof(IsAtMaxTime),
            o => o._isAtMaxTime);

    private bool _isValid = true;
    /// <summary><c>SelectedTime == null</c> 或 <c>MinTime ≤ SelectedTime ≤ MaxTime</c> 且 <c>!DisabledTimes.Contains(SelectedTime)</c>。</summary>
    public static readonly DirectProperty<AvTimePicker, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<AvTimePicker, bool>(
            nameof(IsValid),
            o => o._isValid);

    private string _displayText = string.Empty;
    /// <summary>格式化后的字符串。</summary>
    public static readonly DirectProperty<AvTimePicker, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvTimePicker, string>(
            nameof(DisplayText),
            o => o._displayText);

    private TimeSpan? _committedTime;
    /// <summary>上次"提交"的时间（失焦 / 关闭面板时更新），用于 Esc 还原。</summary>
    public static readonly DirectProperty<AvTimePicker, TimeSpan?> CommittedTimeProperty =
        AvaloniaProperty.RegisterDirect<AvTimePicker, TimeSpan?>(
            nameof(CommittedTime),
            o => o._committedTime);

    private bool _effectiveIsEnabled = true;
    /// <summary><c>IsEnabled</c>（TimePicker 始终 IsReadOnly=true，故实际为 IsEnabled）。</summary>
    public static readonly DirectProperty<AvTimePicker, bool> EffectiveIsEnabledProperty =
        AvaloniaProperty.RegisterDirect<AvTimePicker, bool>(
            nameof(EffectiveIsEnabled),
            o => o._effectiveIsEnabled);

    #endregion

    #region 属性访问器 — StyledProperty 12 项

    /// <inheritdoc cref="SelectedTimeProperty"/>
    public TimeSpan? SelectedTime
    {
        get => GetValue(SelectedTimeProperty);
        set => SetValue(SelectedTimeProperty, value);
    }

    /// <inheritdoc cref="FormatProperty"/>
    public string Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <inheritdoc cref="MinuteStepProperty"/>
    public int MinuteStep
    {
        get => GetValue(MinuteStepProperty);
        set => SetValue(MinuteStepProperty, value);
    }

    /// <inheritdoc cref="SecondStepProperty"/>
    public int SecondStep
    {
        get => GetValue(SecondStepProperty);
        set => SetValue(SecondStepProperty, value);
    }

    /// <inheritdoc cref="Use12HoursProperty"/>
    public bool Use12Hours
    {
        get => GetValue(Use12HoursProperty);
        set => SetValue(Use12HoursProperty, value);
    }

    /// <inheritdoc cref="MinTimeProperty"/>
    public TimeSpan? MinTime
    {
        get => GetValue(MinTimeProperty);
        set => SetValue(MinTimeProperty, value);
    }

    /// <inheritdoc cref="MaxTimeProperty"/>
    public TimeSpan? MaxTime
    {
        get => GetValue(MaxTimeProperty);
        set => SetValue(MaxTimeProperty, value);
    }

    /// <inheritdoc cref="DisabledTimesProperty"/>
    public IList<TimeSpan>? DisabledTimes
    {
        get => GetValue(DisabledTimesProperty);
        set => SetValue(DisabledTimesProperty, value);
    }

    /// <inheritdoc cref="ShortcutsProperty"/>
    public IList<object>? Shortcuts
    {
        get => GetValue(ShortcutsProperty);
        set => SetValue(ShortcutsProperty, value);
    }

    /// <inheritdoc cref="PlaceholderProperty"/>
    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <inheritdoc cref="IsClearableProperty"/>
    public bool IsClearable
    {
        get => GetValue(IsClearableProperty);
        set => SetValue(IsClearableProperty, value);
    }

    /// <inheritdoc cref="IsDropDownOpenProperty"/>
    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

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

    #region 属性访问器 — DirectProperty 只读 5 项

    /// <inheritdoc cref="IsAtMinTimeProperty"/>
    public bool IsAtMinTime => _isAtMinTime;

    /// <inheritdoc cref="IsAtMaxTimeProperty"/>
    public bool IsAtMaxTime => _isAtMaxTime;

    /// <inheritdoc cref="IsValidProperty"/>
    public bool IsValid => _isValid;

    /// <inheritdoc cref="DisplayTextProperty"/>
    public string DisplayText => _displayText;

    /// <inheritdoc cref="CommittedTimeProperty"/>
    public TimeSpan? CommittedTime => _committedTime;

    /// <inheritdoc cref="EffectiveIsEnabledProperty"/>
    public bool EffectiveIsEnabled => _effectiveIsEnabled;

    #endregion
}