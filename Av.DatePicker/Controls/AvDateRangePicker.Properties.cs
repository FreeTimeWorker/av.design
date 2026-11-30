using System;
using System.Collections.Generic;
using Avalonia;
using Av.DatePicker.Enums;
using Av.DatePicker.Models;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvDateRangePicker 的 StyledProperty / DirectProperty / 属性访问器声明。
/// </summary>
public partial class AvDateRangePicker
{
    #region Styled Properties — 核心属性

    /// <summary>范围起始日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> StartDateProperty =
        AvaloniaProperty.Register<AvDateRangePicker, DateTime?>(nameof(StartDate));

    /// <summary>范围结束日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> EndDateProperty =
        AvaloniaProperty.Register<AvDateRangePicker, DateTime?>(nameof(EndDate));

    /// <summary>日期显示格式。默认 <c>"yyyy-MM-dd"</c>。</summary>
    public static readonly StyledProperty<string> FormatProperty =
        AvaloniaProperty.Register<AvDateRangePicker, string>(nameof(Format), "yyyy-MM-dd");

    /// <summary>范围分隔符。默认 <c>" ~ "</c>。</summary>
    public static readonly StyledProperty<string> SeparatorProperty =
        AvaloniaProperty.Register<AvDateRangePicker, string>(nameof(Separator), " ~ ");

    #endregion

    #region Styled Properties — 范围限制

    /// <summary>最小可选日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MinDateProperty =
        AvaloniaProperty.Register<AvDateRangePicker, DateTime?>(nameof(MinDate));

    /// <summary>最大可选日期。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<DateTime?> MaxDateProperty =
        AvaloniaProperty.Register<AvDateRangePicker, DateTime?>(nameof(MaxDate));

    /// <summary>最大选择天数限制。默认 <c>null</c>（不限制）。</summary>
    public static readonly StyledProperty<int?> MaxRangeDaysProperty =
        AvaloniaProperty.Register<AvDateRangePicker, int?>(nameof(MaxRangeDays));

    /// <summary>禁用日期集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<DateTime>?> DisabledDatesProperty =
        AvaloniaProperty.Register<AvDateRangePicker, IList<DateTime>?>(nameof(DisabledDates));

    #endregion

    #region Styled Properties — 日历属性

    /// <summary>周首日。默认 <see cref="FirstDayOfWeek.Auto"/>。</summary>
    public static readonly StyledProperty<FirstDayOfWeek> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<AvDateRangePicker, FirstDayOfWeek>(nameof(FirstDayOfWeek), FirstDayOfWeek.Auto);

    /// <summary>是否显示"今天"高亮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowTodayProperty =
        AvaloniaProperty.Register<AvDateRangePicker, bool>(nameof(ShowToday), true);

    /// <summary>快捷选项集合。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<IList<IDateRangeShortcutItem>?> ShortcutsProperty =
        AvaloniaProperty.Register<AvDateRangePicker, IList<IDateRangeShortcutItem>?>(nameof(Shortcuts));

    #endregion

    #region Styled Properties — 视觉属性

    /// <summary>占位提示文字。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvDateRangePicker, string?>(nameof(Placeholder));

    /// <summary>是否显示清空按钮。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsClearableProperty =
        AvaloniaProperty.Register<AvDateRangePicker, bool>(nameof(IsClearable));

    /// <summary>是否处于错误态。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvDateRangePicker, bool>(nameof(HasError));

    /// <summary>错误提示信息。默认 <c>null</c>。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvDateRangePicker, string?>(nameof(ErrorMessage));

    /// <summary>弹出层是否打开。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsDropDownOpenProperty =
        AvaloniaProperty.Register<AvDateRangePicker, bool>(nameof(IsDropDownOpen));

    #endregion

    #region Direct (Read-only) Properties

    private string _displayText = string.Empty;

    /// <summary>格式化后的日期范围字符串。</summary>
    public static readonly DirectProperty<AvDateRangePicker, string> DisplayTextProperty =
        AvaloniaProperty.RegisterDirect<AvDateRangePicker, string>(
            nameof(DisplayText),
            o => o._displayText);

    #endregion

    #region 属性访问器 — 核心

    /// <inheritdoc cref="StartDateProperty"/>
    public DateTime? StartDate
    {
        get => GetValue(StartDateProperty);
        set => SetValue(StartDateProperty, value);
    }

    /// <inheritdoc cref="EndDateProperty"/>
    public DateTime? EndDate
    {
        get => GetValue(EndDateProperty);
        set => SetValue(EndDateProperty, value);
    }

    /// <summary>
    /// 便捷属性：范围元组 (Start, End)。
    /// 设置时会自动处理 Start &lt; End 的交换。
    /// </summary>
    public (DateTime Start, DateTime End)? Range
    {
        get
        {
            if (StartDate is null || EndDate is null) return null;
            var start = StartDate.Value;
            var end = EndDate.Value;
            if (start > end) (start, end) = (end, start);
            return (start, end);
        }
        set
        {
            if (value is null)
            {
                StartDate = null;
                EndDate = null;
            }
            else
            {
                var (start, end) = value.Value;
                if (start > end) (start, end) = (end, start);
                StartDate = start;
                EndDate = end;
            }
        }
    }

    /// <inheritdoc cref="FormatProperty"/>
    public string Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <inheritdoc cref="SeparatorProperty"/>
    public string Separator
    {
        get => GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    #endregion

    #region 属性访问器 — 范围限制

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

    /// <inheritdoc cref="MaxRangeDaysProperty"/>
    public int? MaxRangeDays
    {
        get => GetValue(MaxRangeDaysProperty);
        set => SetValue(MaxRangeDaysProperty, value);
    }

    /// <inheritdoc cref="DisabledDatesProperty"/>
    public IList<DateTime>? DisabledDates
    {
        get => GetValue(DisabledDatesProperty);
        set => SetValue(DisabledDatesProperty, value);
    }

    #endregion

    #region 属性访问器 — 日历属性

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

    /// <inheritdoc cref="ShortcutsProperty"/>
    public IList<IDateRangeShortcutItem>? Shortcuts
    {
        get => GetValue(ShortcutsProperty);
        set => SetValue(ShortcutsProperty, value);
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

    /// <summary>选中范围的天数（含首尾）。</summary>
    public int? RangeDays
    {
        get
        {
            if (StartDate is null || EndDate is null) return null;
            return Math.Abs((EndDate.Value - StartDate.Value).Days) + 1;
        }
    }

    #endregion
}