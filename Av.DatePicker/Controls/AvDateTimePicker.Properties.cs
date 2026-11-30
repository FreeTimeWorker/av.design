using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.Primitives;
using Av.DatePicker.Enums;
using Av.TextBox.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDateTimePicker 的 StyledProperty / DirectProperty / 属性访问器声明。
/// </summary>
public partial class AvDateTimePicker
{
    #region Styled Properties — 日期时间核心（3 项）

    /// <summary>当前选中日期时间，受控属性，双向绑定。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> SelectedDateTimeProperty =
        AvaloniaProperty.Register<AvDateTimePicker, DateTime?>(nameof(SelectedDateTime));

    /// <summary>日期显示格式。默认 <c>"yyyy-MM-dd"</c>。</summary>
    public static readonly StyledProperty<string> DateFormatProperty =
        AvaloniaProperty.Register<AvDateTimePicker, string>(nameof(DateFormat), "yyyy-MM-dd");

    /// <summary>时间显示格式。默认 <c>"HH:mm"</c>。</summary>
    public static readonly StyledProperty<string> TimeFormatProperty =
        AvaloniaProperty.Register<AvDateTimePicker, string>(nameof(TimeFormat), "HH:mm");

    #endregion

    #region Styled Properties — 日期相关（代理到 AvCalendarPanel）

    /// <summary>日历面板显示月。默认 <see cref="DateTime.Today"/>。</summary>
    public static readonly StyledProperty<DateTime> DisplayMonthProperty =
        AvaloniaProperty.Register<AvDateTimePicker, DateTime>(nameof(DisplayMonth), DateTime.Today);

    /// <summary>面板视图模式。默认 <see cref="DatePickerMode.Date"/>。</summary>
    public static readonly StyledProperty<DatePickerMode> DisplayModeProperty =
        AvaloniaProperty.Register<AvDateTimePicker, DatePickerMode>(nameof(DisplayMode), DatePickerMode.Date);

    /// <summary>最小可选日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MinDateProperty =
        AvaloniaProperty.Register<AvDateTimePicker, DateTime?>(nameof(MinDate));

    /// <summary>最大可选日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MaxDateProperty =
        AvaloniaProperty.Register<AvDateTimePicker, DateTime?>(nameof(MaxDate));

    /// <summary>禁用日期集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<DateTime>?> DisabledDatesProperty =
        AvaloniaProperty.Register<AvDateTimePicker, IList<DateTime>?>(nameof(DisabledDates));

    /// <summary>周首日。默认 <see cref="FirstDayOfWeek.Auto"/>。</summary>
    public static readonly StyledProperty<FirstDayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<AvDateTimePicker, FirstDayOfWeek>(nameof(FirstDayOfWeek), FirstDayOfWeek.Auto);

    /// <summary>是否显示"今天"按钮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowTodayProperty =
        AvaloniaProperty.Register<AvDateTimePicker, bool>(nameof(ShowToday), true);

    /// <summary>日期快捷选项。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<object>?> DateShortcutsProperty =
        AvaloniaProperty.Register<AvDateTimePicker, IList<object>?>(nameof(DateShortcuts));

    #endregion

    #region Styled Properties — 时间相关（代理到 AvTimePanel）

    /// <summary>分钟步长。默认 1。</summary>
    public static readonly StyledProperty<int> MinuteStepProperty =
        AvaloniaProperty.Register<AvDateTimePicker, int>(nameof(MinuteStep), 1);

    /// <summary>秒步长。默认 1。</summary>
    public static readonly StyledProperty<int> SecondStepProperty =
        AvaloniaProperty.Register<AvDateTimePicker, int>(nameof(SecondStep), 1);

    /// <summary>是否使用 12 小时制。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> Use12HoursProperty =
        AvaloniaProperty.Register<AvDateTimePicker, bool>(nameof(Use12Hours));

    /// <summary>最小可选时间。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<TimeSpan?> MinTimeProperty =
        AvaloniaProperty.Register<AvDateTimePicker, TimeSpan?>(nameof(MinTime));

    /// <summary>最大可选时间。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<TimeSpan?> MaxTimeProperty =
        AvaloniaProperty.Register<AvDateTimePicker, TimeSpan?>(nameof(MaxTime));

    /// <summary>禁用时间集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<TimeSpan>?> DisabledTimesProperty =
        AvaloniaProperty.Register<AvDateTimePicker, IList<TimeSpan>?>(nameof(DisabledTimes));

    /// <summary>时间快捷选项。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<object>?> TimeShortcutsProperty =
        AvaloniaProperty.Register<AvDateTimePicker, IList<object>?>(nameof(TimeShortcuts));

    #endregion

    #region Styled Properties — 视觉属性（代理到 AvTextBox）

    /// <summary>占位提示文字。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvDateTimePicker, string?>(nameof(Placeholder));

    /// <summary>是否显示清空按钮。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsClearableProperty =
        AvaloniaProperty.Register<AvDateTimePicker, bool>(nameof(IsClearable));

    /// <summary>尺寸变体。默认 MD。</summary>
    public static readonly StyledProperty<TextBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvDateTimePicker, TextBoxSize>(nameof(Size), TextBoxSize.MD);

    /// <summary>视觉样式变体。默认 Outline。</summary>
    public static readonly StyledProperty<TextBoxVariant> VariantProperty =
        AvaloniaProperty.Register<AvDateTimePicker, TextBoxVariant>(nameof(Variant), TextBoxVariant.Outline);

    /// <summary>是否处于错误态。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvDateTimePicker, bool>(nameof(HasError));

    /// <summary>错误提示信息。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvDateTimePicker, string?>(nameof(ErrorMessage));

    #endregion

    #region Styled Properties — Popup

    /// <summary>弹出层是否打开。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<AvDateTimePicker, bool>(nameof(IsDropDownOpen));

    #endregion

    #region Direct (Read-only) Properties

    private string _displayText = string.Empty;
    /// <summary>格式化后的日期时间字符串。</summary>
    public static readonly DirectProperty<AvDateTimePicker, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvDateTimePicker, string>(
            nameof(DisplayText),
            o => o._displayText);

    private DateTime? _committedDateTime;
    /// <summary>上次"提交"的日期时间。</summary>
    public static readonly DirectProperty<AvDateTimePicker, DateTime?> CommittedDateTimeProperty =
        AvaloniaProperty.RegisterDirect<AvDateTimePicker, DateTime?>(
            nameof(CommittedDateTime),
            o => o._committedDateTime);

    private bool _effectiveIsEnabled = true;
    /// <summary>有效启用状态。</summary>
    public static readonly DirectProperty<AvDateTimePicker, bool> EffectiveIsEnabledProperty =
        AvaloniaProperty.RegisterDirect<AvDateTimePicker, bool>(
            nameof(EffectiveIsEnabled),
            o => o._effectiveIsEnabled);

    #endregion

    #region 属性访问器 — 日期时间核心

    /// <inheritdoc cref="SelectedDateTimeProperty"/>
    public DateTime? SelectedDateTime
    {
        get => GetValue(SelectedDateTimeProperty);
        set => SetValue(SelectedDateTimeProperty, value);
    }

    /// <inheritdoc cref="DateFormatProperty"/>
    public string DateFormat
    {
        get => GetValue(DateFormatProperty);
        set => SetValue(DateFormatProperty, value);
    }

    /// <inheritdoc cref="TimeFormatProperty"/>
    public string TimeFormat
    {
        get => GetValue(TimeFormatProperty);
        set => SetValue(TimeFormatProperty, value);
    }

    #endregion

    #region 属性访问器 — 日期相关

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

    /// <inheritdoc cref="DateShortcutsProperty"/>
    public IList<object>? DateShortcuts
    {
        get => GetValue(DateShortcutsProperty);
        set => SetValue(DateShortcutsProperty, value);
    }

    #endregion

    #region 属性访问器 — 时间相关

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

    /// <inheritdoc cref="TimeShortcutsProperty"/>
    public IList<object>? TimeShortcuts
    {
        get => GetValue(TimeShortcutsProperty);
        set => SetValue(TimeShortcutsProperty, value);
    }

    #endregion

    #region 属性访问器 — 视觉属性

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

    /// <inheritdoc cref="IsDropDownOpenProperty"/>
    public bool IsDropDownOpen
    {
        get => GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    #endregion

    #region 属性访问器 — 只读派生

    /// <inheritdoc cref="DisplayTextProperty"/>
    public string DisplayText => _displayText;

    /// <inheritdoc cref="CommittedDateTimeProperty"/>
    public DateTime? CommittedDateTime => _committedDateTime;

    /// <inheritdoc cref="EffectiveIsEnabledProperty"/>
    public bool EffectiveIsEnabled => _effectiveIsEnabled;

    /// <summary>SelectedDateTime 的日期部分。</summary>
    public DateTime? SelectedDate => SelectedDateTime?.Date;

    /// <summary>SelectedDateTime 的时间部分。</summary>
    public TimeSpan? SelectedTime => SelectedDateTime?.TimeOfDay;

    #endregion
}