using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Av.DatePicker.Enums;
using Av.DatePicker.Models;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvCalendarPanel 的 StyledProperty / DirectProperty 声明 + 公开访问器。
/// <para>详细规格见 <c>Av.DatePicker.md</c> §13.3（12 个公共属性）。</para>
/// </summary>
public partial class AvCalendarPanel
{
    #region Styled Properties — 12 项（与 §13.3 严格对齐）

    /// <summary>双向绑定的当前选中日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> SelectedDateProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime?>(nameof(SelectedDate));

    /// <summary>双向绑定的当前显示月（取年月部分）。默认 <see cref="DateTime.Today"/>。</summary>
    public static readonly StyledProperty<DateTime> DisplayMonthProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime>(nameof(DisplayMonth), DateTime.Today);

    /// <summary>视图模式（Date / Week / Month / Year）。默认 <see cref="DatePickerMode.Date"/>。</summary>
    public static readonly StyledProperty<DatePickerMode> DisplayModeProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DatePickerMode>(nameof(DisplayMode), DatePickerMode.Date);

    /// <summary>最小可选日期，<c>null</c> 表示无下界。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MinDateProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime?>(nameof(MinDate));

    /// <summary>最大可选日期，<c>null</c> 表示无上界。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MaxDateProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime?>(nameof(MaxDate));

    /// <summary>不可选日期集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<DateTime>?> DisabledDatesProperty =
        AvaloniaProperty.Register<AvCalendarPanel, IList<DateTime>?>(nameof(DisabledDates));

    /// <summary>周首日。默认 <see cref="FirstDayOfWeek.Auto"/>。</summary>
    public static readonly StyledProperty<FirstDayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<AvCalendarPanel, FirstDayOfWeek>(nameof(FirstDayOfWeek), FirstDayOfWeek.Auto);

    /// <summary>是否显示"今天"按钮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowTodayProperty =
        AvaloniaProperty.Register<AvCalendarPanel, bool>(nameof(ShowToday), true);

    /// <summary>是否禁用所有周日。默认 <c>false</c>（v1.0 决策默认不禁用）。</summary>
    public static readonly StyledProperty<bool> IsSundayDisabledProperty =
        AvaloniaProperty.Register<AvCalendarPanel, bool>(nameof(IsSundayDisabled), false);

    /// <summary>周末是否特殊样式（淡红色）。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> IsWeekendHighlightedProperty =
        AvaloniaProperty.Register<AvCalendarPanel, bool>(nameof(IsWeekendHighlighted), true);

    /// <summary>是否显示周序号列（ISO 周号）。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> ShowWeekNumbersProperty =
        AvaloniaProperty.Register<AvCalendarPanel, bool>(nameof(ShowWeekNumbers), false);

    /// <summary>是否显示周序号列（ISO 周号）。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsReadOnlyProperty =
        AvaloniaProperty.Register<AvCalendarPanel, bool>(nameof(IsReadOnly), false);

    /// <summary>快捷入口集合（内置 <see cref="DatePickerShortcut"/> 枚举值或自定义 <see cref="IDatePickerShortcutItem"/>）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<object>?> ShortcutsProperty =
        AvaloniaProperty.Register<AvCalendarPanel, IList<object>?>(nameof(Shortcuts));

    #endregion

    #region Styled Properties — 范围选择预览（用于 DateRangePicker）

    /// <summary>范围起始日期（用于范围预览高亮）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> RangeStartDateProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime?>(nameof(RangeStartDate));

    /// <summary>范围结束日期（用于范围预览高亮）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> RangeEndDateProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime?>(nameof(RangeEndDate));

    /// <summary>鼠标悬停日期（用于范围选择预览）。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> HoverDateProperty =
        AvaloniaProperty.Register<AvCalendarPanel, DateTime?>(nameof(HoverDate));

    #endregion

    #region Direct (Read-only) Properties — 4 项派生

    /// <summary><c>SelectedDate == DateTime.Today</c>（按 Date 部分比较）时为 <c>true</c>。</summary>
    public static readonly DirectProperty<AvCalendarPanel, bool> IsTodayProperty =
        AvaloniaProperty.RegisterDirect<AvCalendarPanel, bool>(
            nameof(IsToday),
            o => o.IsToday);

    /// <summary><c>SelectedDate == MinDate</c>（且 MinDate 非 null）时为 <c>true</c>。</summary>
    public static readonly DirectProperty<AvCalendarPanel, bool> IsAtMinDateProperty =
        AvaloniaProperty.RegisterDirect<AvCalendarPanel, bool>(
            nameof(IsAtMinDate),
            o => o.IsAtMinDate);

    /// <summary><c>SelectedDate == MaxDate</c>（且 MaxDate 非 null）时为 <c>true</c>。</summary>
    public static readonly DirectProperty<AvCalendarPanel, bool> IsAtMaxDateProperty =
        AvaloniaProperty.RegisterDirect<AvCalendarPanel, bool>(
            nameof(IsAtMaxDate),
            o => o.IsAtMaxDate);

    /// <summary><c>SelectedDate == null</c> 或 <c>MinDate ≤ SelectedDate ≤ MaxDate</c> 且 <c>!DisabledDates.Contains(SelectedDate)</c>。</summary>
    public static readonly DirectProperty<AvCalendarPanel, bool> IsValidProperty =
        AvaloniaProperty.RegisterDirect<AvCalendarPanel, bool>(
            nameof(IsValid),
            o => o.IsValid);

    /// <summary>日期单元格集合（用于模板绑定）。</summary>
    public static readonly DirectProperty<AvCalendarPanel, IReadOnlyList<DayCell>> DayCellsProperty =
        AvaloniaProperty.RegisterDirect<AvCalendarPanel, IReadOnlyList<DayCell>>(
            nameof(DayCells),
            o => o.DayCells);

    /// <summary>星期标签集合（用于模板绑定）。</summary>
    public static readonly DirectProperty<AvCalendarPanel, IReadOnlyList<string>> WeekdayLabelsProperty =
        AvaloniaProperty.RegisterDirect<AvCalendarPanel, IReadOnlyList<string>>(
            nameof(WeekdayLabels),
            o => o.WeekdayLabels);

    #endregion

    #region 属性访问器 — StyledProperty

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

    /// <inheritdoc cref="IsSundayDisabledProperty"/>
    public bool IsSundayDisabled
    {
        get => GetValue(IsSundayDisabledProperty);
        set => SetValue(IsSundayDisabledProperty, value);
    }

    /// <inheritdoc cref="IsWeekendHighlightedProperty"/>
    public bool IsWeekendHighlighted
    {
        get => GetValue(IsWeekendHighlightedProperty);
        set => SetValue(IsWeekendHighlightedProperty, value);
    }

    /// <inheritdoc cref="ShowWeekNumbersProperty"/>
    public bool ShowWeekNumbers
    {
        get => GetValue(ShowWeekNumbersProperty);
        set => SetValue(ShowWeekNumbersProperty, value);
    }

    /// <inheritdoc cref="IsReadOnlyProperty"/>
    public bool IsReadOnly
    {
        get => GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <inheritdoc cref="ShortcutsProperty"/>
    public IList<object>? Shortcuts
    {
        get => GetValue(ShortcutsProperty);
        set => SetValue(ShortcutsProperty, value);
    }

    #endregion

    #region 属性访问器 — 范围选择预览

    /// <inheritdoc cref="RangeStartDateProperty"/>
    public DateTime? RangeStartDate
    {
        get => GetValue(RangeStartDateProperty);
        set => SetValue(RangeStartDateProperty, value);
    }

    /// <inheritdoc cref="RangeEndDateProperty"/>
    public DateTime? RangeEndDate
    {
        get => GetValue(RangeEndDateProperty);
        set => SetValue(RangeEndDateProperty, value);
    }

    /// <inheritdoc cref="HoverDateProperty"/>
    public DateTime? HoverDate
    {
        get => GetValue(HoverDateProperty);
        set => SetValue(HoverDateProperty, value);
    }

    #endregion

    #region 属性访问器 — DirectProperty 只读派生

    /// <inheritdoc cref="IsTodayProperty"/>
    public bool IsToday =>
        SelectedDate is DateTime sd && sd.Date == DateTime.Today.Date;

    /// <inheritdoc cref="IsAtMinDateProperty"/>
    public bool IsAtMinDate =>
        MinDate is DateTime mn && SelectedDate is DateTime sd && sd.Date == mn.Date;

    /// <inheritdoc cref="IsAtMaxDateProperty"/>
    public bool IsAtMaxDate =>
        MaxDate is DateTime mx && SelectedDate is DateTime sd && sd.Date == mx.Date;

    /// <inheritdoc cref="IsValidProperty"/>
    public bool IsValid
    {
        get
        {
            if (SelectedDate is not DateTime sd) return true;
            if (MinDate is DateTime mn && sd.Date < mn.Date) return false;
            if (MaxDate is DateTime mx && sd.Date > mx.Date) return false;
            if (DisabledDates is not null)
            {
                foreach (var d in DisabledDates)
                {
                    if (d.Date == sd.Date) return false;
                }
            }
            return true;
        }
    }

    #endregion
}
