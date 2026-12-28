using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Av.DatePicker.Events;

namespace Av.DatePicker.Controls;

/// <summary>
/// 日历面板中的日期单元格按钮，支持动态伪类设置。
/// </summary>
public class CalendarDayButton : Button
{
    #region Styled Properties

    /// <summary>
    /// 是否为选中状态
    /// </summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsSelected));

    /// <summary>
    /// 是否为选中状态。
    /// </summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// 是否为今天
    /// </summary>
    public static readonly StyledProperty<bool> IsTodayProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsToday));

    /// <summary>
    /// 是否为今天。
    /// </summary>
    public bool IsToday
    {
        get => GetValue(IsTodayProperty);
        set => SetValue(IsTodayProperty, value);
    }

    /// <summary>
    /// 是否为当月日期
    /// </summary>
    public static readonly StyledProperty<bool> IsCurrentMonthProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsCurrentMonth), true);

    /// <summary>
    /// 是否为当月日期。
    /// </summary>
    public bool IsCurrentMonth
    {
        get => GetValue(IsCurrentMonthProperty);
        set => SetValue(IsCurrentMonthProperty, value);
    }

    /// <summary>
    /// 是否禁用
    /// </summary>
    public static readonly StyledProperty<bool> IsDateDisabledProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsDateDisabled));

    /// <summary>
    /// 该日期是否禁用。
    /// </summary>
    public bool IsDateDisabled
    {
        get => GetValue(IsDateDisabledProperty);
        set => SetValue(IsDateDisabledProperty, value);
    }

    /// <summary>
    /// 单元格类型（day/week/month-year）
    /// </summary>
    public static readonly StyledProperty<string> CellTypeProperty =
        AvaloniaProperty.Register<CalendarDayButton, string>(nameof(CellType), "day");

    /// <summary>
    /// 单元格类型（如 day、week、month-year），默认 <c>day</c>。
    /// </summary>
    public string CellType
    {
        get => GetValue(CellTypeProperty);
        set => SetValue(CellTypeProperty, value);
    }

    /// <summary>
    /// 是否在范围内
    /// </summary>
    public static readonly StyledProperty<bool> IsInRangeProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsInRange));

    /// <summary>
    /// 是否位于选定范围内。
    /// </summary>
    public bool IsInRange
    {
        get => GetValue(IsInRangeProperty);
        set => SetValue(IsInRangeProperty, value);
    }

    /// <summary>
    /// 是否为范围起始
    /// </summary>
    public static readonly StyledProperty<bool> IsRangeStartProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsRangeStart));

    /// <summary>
    /// 是否为范围起始。
    /// </summary>
    public bool IsRangeStart
    {
        get => GetValue(IsRangeStartProperty);
        set => SetValue(IsRangeStartProperty, value);
    }

    /// <summary>
    /// 是否为范围结束
    /// </summary>
    public static readonly StyledProperty<bool> IsRangeEndProperty =
        AvaloniaProperty.Register<CalendarDayButton, bool>(nameof(IsRangeEnd));

    /// <summary>
    /// 是否为范围结束。
    /// </summary>
    public bool IsRangeEnd
    {
        get => GetValue(IsRangeEndProperty);
        set => SetValue(IsRangeEndProperty, value);
    }

    /// <summary>
    /// 关联的日期
    /// </summary>
    public static readonly StyledProperty<System.DateTime?> DateProperty =
        AvaloniaProperty.Register<CalendarDayButton, System.DateTime?>(nameof(Date));

    /// <summary>
    /// 关联的日期。
    /// </summary>
    public System.DateTime? Date
    {
        get => GetValue(DateProperty);
        set => SetValue(DateProperty, value);
    }

    #endregion

    static CalendarDayButton()
    {
        IsSelectedProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsSelectedChanged);
        IsTodayProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsTodayChanged);
        IsCurrentMonthProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsCurrentMonthChanged);
        IsDateDisabledProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsDateDisabledChanged);
        CellTypeProperty.Changed.AddClassHandler<CalendarDayButton>(OnCellTypeChanged);
        IsInRangeProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsInRangeChanged);
        IsRangeStartProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsRangeStartChanged);
        IsRangeEndProperty.Changed.AddClassHandler<CalendarDayButton>(OnIsRangeEndChanged);
    }

    private static void OnIsSelectedChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private static void OnIsTodayChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private static void OnIsCurrentMonthChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private static void OnIsDateDisabledChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private static void OnCellTypeChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdateCellTypeClass();
    }

    private static void OnIsInRangeChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private static void OnIsRangeStartChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private static void OnIsRangeEndChanged(CalendarDayButton control, AvaloniaPropertyChangedEventArgs e)
    {
        control.UpdatePseudoClasses();
    }

    private void UpdateCellTypeClass()
    {
        Classes.Remove("day-btn");
        Classes.Remove("week-btn");
        Classes.Remove("month-year-btn");

        var type = CellType;
        if (!string.IsNullOrEmpty(type))
        {
            Classes.Add($"{type}-btn");
        }
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":is-selected", IsSelected);
        PseudoClasses.Set(":is-today", IsToday);
        PseudoClasses.Set(":other-month", !IsCurrentMonth);
        PseudoClasses.Set(":is-disabled", IsDateDisabled);
        PseudoClasses.Set(":in-range", IsInRange);
        PseudoClasses.Set(":range-start", IsRangeStart);
        PseudoClasses.Set(":range-end", IsRangeEnd);
    }

    /// <summary>
    /// 应用控件模板：刷新单元格类型样式类与伪类。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        UpdateCellTypeClass();
        UpdatePseudoClasses();
    }

    /// <summary>
    /// 处理指针进入：存在日期时通知父级日历面板触发悬停日期变化事件。
    /// </summary>
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        // 触发悬停事件（由父控件 AvCalendarPanel 处理）
        if (Date.HasValue && Parent is AvCalendarPanel panel)
        {
            panel.RaiseEvent(new DateChangedEventArgs(
                AvCalendarPanel.HoverDateChangedEvent,
                panel,
                null,
                Date.Value,
                DateChangeSource.UserClick,
                isUserInitiated: true));
        }
    }

    /// <summary>
    /// 处理指针离开：通知父级日历面板清除悬停日期。
    /// </summary>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        // 清除悬停日期
        if (Parent is AvCalendarPanel panel)
        {
            panel.RaiseEvent(new DateChangedEventArgs(
                AvCalendarPanel.HoverDateChangedEvent,
                panel,
                Date,
                null,
                DateChangeSource.UserClick,
                isUserInitiated: true));
        }
    }
}
