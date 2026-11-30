using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Av.TextBox.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDatePicker 的 StyledProperty / DirectProperty / 属性访问器声明。
/// <para>详细规格见 <c>Av.DatePicker.md</c> §2（14 个日期语义属性 + 7 个派生属性）。</para>
/// </summary>
public partial class AvDatePicker
{
    #region Styled Properties — 日期语义核心（8 项）

    /// <summary>当前选中日期（UTC 0:00:00 标准化），受控属性，双向绑定。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> SelectedDateProperty =
        AvaloniaProperty.Register<AvDatePicker, DateTime?>(nameof(SelectedDate));

    /// <summary>日历面板显示月（取年月部分），受控属性。默认 <see cref="DateTime.Today"/>。</summary>
    public static readonly StyledProperty<DateTime> DisplayMonthProperty =
        AvaloniaProperty.Register<AvDatePicker, DateTime>(nameof(DisplayMonth), DateTime.Today);

    /// <summary>面板视图模式（Date / Week / Month / Year）。默认 <see cref="DatePickerMode.Date"/>。</summary>
    public static readonly StyledProperty<DatePickerMode> DisplayModeProperty =
        AvaloniaProperty.Register<AvDatePicker, DatePickerMode>(nameof(DisplayMode), DatePickerMode.Date);

    /// <summary>显示/解析格式字符串（C# <see cref="DateTime"/>.<c>ToString</c> / <c>ParseExact</c>）。默认 <c>"yyyy-MM-dd"</c>。</summary>
    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<AvDatePicker, string>(nameof(Format), "yyyy-MM-dd");

    /// <summary>最小可选日期（含），<c>null</c> 表示无下界。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MinDateProperty =
        AvaloniaProperty.Register<AvDatePicker, DateTime?>(nameof(MinDate));

    /// <summary>最大可选日期（含），<c>null</c> 表示无上界。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MaxDateProperty =
        AvaloniaProperty.Register<AvDatePicker, DateTime?>(nameof(MaxDate));

    /// <summary>不可选日期集合（用于节假日、已订满等场景）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<DateTime>?> DisabledDatesProperty =
        AvaloniaProperty.Register<AvDatePicker, IList<DateTime>?>(nameof(DisabledDates));

    /// <summary>预置快捷入口集合（<see cref="DatePickerShortcut"/> 枚举值或自定义 <see cref="Models.IDatePickerShortcutItem"/>）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<object>?> ShortcutsProperty =
        AvaloniaProperty.Register<AvDatePicker, IList<object>?>(nameof(Shortcuts));

    #endregion

    #region Styled Properties — 面板配置（5 项）

    /// <summary>周首日。默认 <see cref="FirstDayOfWeek.Auto"/>。</summary>
    public static readonly StyledProperty<FirstDayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<AvDatePicker, FirstDayOfWeek>(nameof(FirstDayOfWeek), FirstDayOfWeek.Auto);

    /// <summary>是否显示"今天"按钮 + 今日单元格高亮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowTodayProperty =
        AvaloniaProperty.Register<AvDatePicker, bool>(nameof(ShowToday), true);

    /// <summary>占位提示文字。代理至内部 <c>AvTextBox.Placeholder</c>。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvDatePicker, string?>(nameof(Placeholder));

    /// <summary>是否显示"清空"按钮。代理至内部 <c>AvTextBox.IsClearable</c>。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsClearableProperty =
        AvaloniaProperty.Register<AvDatePicker, bool>(nameof(IsClearable));

    /// <summary>弹出层是否打开（受控/非受控）。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<AvDatePicker, bool>(nameof(IsDropDownOpen));

    #endregion

    #region Styled Properties — 复用 AvTextBox（3 项）

    /// <summary>尺寸变体。复用 <see cref="TextBoxSize"/>。默认 MD。</summary>
    public static readonly StyledProperty<TextBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvDatePicker, TextBoxSize>(nameof(Size), TextBoxSize.MD);

    /// <summary>视觉样式变体。复用 <see cref="TextBoxVariant"/>。默认 Outline。</summary>
    public static readonly StyledProperty<TextBoxVariant> VariantProperty =
        AvaloniaProperty.Register<AvDatePicker, TextBoxVariant>(nameof(Variant), TextBoxVariant.Outline);

    /// <summary>是否处于错误态，触发 <c>:error</c> 伪类 + 同步至内部 <c>AvTextBox.HasError</c>。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvDatePicker, bool>(nameof(HasError));

    /// <summary>错误提示信息，同步至内部 <c>AvTextBox.ErrorMessage</c>。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvDatePicker, string?>(nameof(ErrorMessage));

    #endregion

    #region Styled Properties — 画刷（1 项）

    /// <summary>"今日"高亮画刷（覆盖主题）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IBrush?> TodayHighlightBrushProperty =
        AvaloniaProperty.Register<AvDatePicker, IBrush?>(nameof(TodayHighlightBrush));

    #endregion

    #region Direct (Read-only) Properties — 7 项派生

    private bool _isToday;
    /// <summary><c>SelectedDate == DateTime.Today</c>（按 Date 部分比较）。</summary>
    public static readonly DirectProperty<AvDatePicker, bool> IsTodayProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, bool>(
            nameof(IsToday),
            o => o._isToday);

    private bool _isAtMinDate;
    /// <summary><c>SelectedDate == MinDate</c>（且 MinDate 非 null）。</summary>
    public static readonly DirectProperty<AvDatePicker, bool> IsAtMinDateProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, bool>(
            nameof(IsAtMinDate),
            o => o._isAtMinDate);

    private bool _isAtMaxDate;
    /// <summary><c>SelectedDate == MaxDate</c>（且 MaxDate 非 null）。</summary>
    public static readonly DirectProperty<AvDatePicker, bool> IsAtMaxDateProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, bool>(
            nameof(IsAtMaxDate),
            o => o._isAtMaxDate);

    private bool _isValid = true;
    /// <summary><c>SelectedDate == null</c> 或 <c>MinDate ≤ SelectedDate ≤ MaxDate</c> 且 <c>!DisabledDates.Contains(SelectedDate)</c>。</summary>
    public static readonly DirectProperty<AvDatePicker, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, bool>(
            nameof(IsValid),
            o => o._isValid);

    private string _displayText = string.Empty;
    /// <summary>格式化后的字符串，<c>SelectedDate?.ToString(Format) ?? string.Empty</c>。</summary>
    public static readonly DirectProperty<AvDatePicker, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, string>(
            nameof(DisplayText),
            o => o._displayText);

    private DateTime? _committedDate;
    /// <summary>上次"提交"的日期（失焦 / 关闭面板时更新），用于 Esc 还原。</summary>
    public static readonly DirectProperty<AvDatePicker, DateTime?> CommittedDateProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, DateTime?>(
            nameof(CommittedDate),
            o => o._committedDate);

    private bool _effectiveIsEnabled = true;
    /// <summary><c>IsEnabled &amp;&amp; !IsReadOnly</c>（DatePicker 始终 IsReadOnly=true，故实际为 IsEnabled）。</summary>
    public static readonly DirectProperty<AvDatePicker, bool> EffectiveIsEnabledProperty =
        AvaloniaProperty.RegisterDirect<AvDatePicker, bool>(
            nameof(EffectiveIsEnabled),
            o => o._effectiveIsEnabled);

    #endregion

    #region 属性访问器 — StyledProperty 14 项

    /// <inheritdoc cref="SelectedDateProperty"/>
    public DateTime? SelectedDate
    {
        get => GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    /// <inheritdoc cref="DisplayMonthProperty"/>
    public DateTime DisplayMonth
    {
        get => GetValue(DisplayMonthProperty);
        set => SetValue(DisplayMonthProperty, value);
    }

    /// <inheritdoc cref="DisplayModeProperty"/>
    public DatePickerMode DisplayMode
    {
        get => GetValue(DisplayModeProperty);
        set => SetValue(DisplayModeProperty, value);
    }

    /// <inheritdoc cref="FormatProperty"/>
    public string Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <inheritdoc cref="MinDateProperty"/>
    public DateTime? MinDate
    {
        get => GetValue(MinDateProperty);
        set => SetValue(MinDateProperty, value);
    }

    /// <inheritdoc cref="MaxDateProperty"/>
    public DateTime? MaxDate
    {
        get => GetValue(MaxDateProperty);
        set => SetValue(MaxDateProperty, value);
    }

    /// <inheritdoc cref="DisabledDatesProperty"/>
    public IList<DateTime>? DisabledDates
    {
        get => GetValue(DisabledDatesProperty);
        set => SetValue(DisabledDatesProperty, value);
    }

    /// <inheritdoc cref="ShortcutsProperty"/>
    public IList<object>? Shortcuts
    {
        get => GetValue(ShortcutsProperty);
        set => SetValue(ShortcutsProperty, value);
    }

    /// <inheritdoc cref="FirstDayOfWeekProperty"/>
    public FirstDayOfWeek FirstDayOfWeek
    {
        get => GetValue(FirstDayOfWeekProperty);
        set => SetValue(FirstDayOfWeekProperty, value);
    }

    /// <inheritdoc cref="ShowTodayProperty"/>
    public bool ShowToday
    {
        get => GetValue(ShowTodayProperty);
        set => SetValue(ShowTodayProperty, value);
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

    /// <inheritdoc cref="TodayHighlightBrushProperty"/>
    public IBrush? TodayHighlightBrush
    {
        get => GetValue(TodayHighlightBrushProperty);
        set => SetValue(TodayHighlightBrushProperty, value);
    }

    #endregion

    #region 属性访问器 — DirectProperty 只读 7 项

    /// <inheritdoc cref="IsTodayProperty"/>
    public bool IsToday => _isToday;

    /// <inheritdoc cref="IsAtMinDateProperty"/>
    public bool IsAtMinDate => _isAtMinDate;

    /// <inheritdoc cref="IsAtMaxDateProperty"/>
    public bool IsAtMaxDate => _isAtMaxDate;

    /// <inheritdoc cref="IsValidProperty"/>
    public bool IsValid => _isValid;

    /// <inheritdoc cref="DisplayTextProperty"/>
    public string DisplayText => _displayText;

    /// <inheritdoc cref="CommittedDateProperty"/>
    public DateTime? CommittedDate => _committedDate;

    /// <inheritdoc cref="EffectiveIsEnabledProperty"/>
    public bool EffectiveIsEnabled => _effectiveIsEnabled;

    #endregion
}
