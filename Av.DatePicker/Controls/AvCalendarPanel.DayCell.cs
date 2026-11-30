using System;
using System.Collections.Generic;
using System.Globalization;
using Av.DatePicker.Enums;

namespace Av.DatePicker.Controls;

/// <summary>
/// AvCalendarPanel 内部 DayCell 数据模型。
/// <para>每个单元格表示 6×7 网格（42 单元格）中的一个项目，根据 <see cref="AvCalendarPanel.DisplayMode"/> 渲染为日 / 周 / 月 / 年。</para>
/// </summary>
public sealed class DayCell
{
    /// <summary>单元格对应日期（始终为该日 00:00:00）；Month/Year 模式下为该月 1 号 / 该年 1 月 1 日。</summary>
    public DateTime Date { get; init; }

    /// <summary>显示文本（"5" / "1 月" / "2026"）。</summary>
    public string DisplayText { get; init; } = string.Empty;

    /// <summary>次要显示文本（仅 Week 模式使用，如 "7月第1周 · 第28周"）。</summary>
    public string? SecondaryText { get; init; }

    /// <summary>是否属于 <see cref="AvCalendarPanel.DisplayMonth"/> 所在的月份（仅 Date/Week 模式有意义）。</summary>
    public bool IsCurrentMonth { get; init; } = true;

    /// <summary>是否属于"今日"。</summary>
    public bool IsToday { get; init; }

    /// <summary>是否被选中（<c>AvCalendarPanel.SelectedDate == Date</c>）。</summary>
    public bool IsSelected { get; init; }

    /// <summary>是否被禁用（<c>MinDate/MaxDate/DisabledDates/IsSundayDisabled</c> 任意命中）。</summary>
    public bool IsDisabled { get; init; }

    /// <summary>是否为周末（仅 <c>IsWeekendHighlighted</c> 启用时为 true）。</summary>
    public bool IsWeekend { get; init; }

    /// <summary>单元格类型（决定模板内 ContentTemplate 选择）。</summary>
    public DayCellKind Kind { get; init; } = DayCellKind.Day;

    /// <summary>是否在已确认的范围内（RangeStartDate ≤ Date ≤ RangeEndDate）。</summary>
    public bool IsInRange { get; init; }

    /// <summary>是否在预览范围内（选择过程中，鼠标悬停预览）。</summary>
    public bool IsPreviewRange { get; init; }

    /// <summary>是否为范围的起始日期。</summary>
    public bool IsRangeStart { get; init; }

    /// <summary>是否为范围的结束日期。</summary>
    public bool IsRangeEnd { get; init; }

    /// <summary>是否为预览范围的起始日期。</summary>
    public bool IsPreviewStart { get; init; }

    /// <summary>是否为预览范围的结束日期。</summary>
    public bool IsPreviewEnd { get; init; }
}

/// <summary>
/// DayCell 类型（决定 ContentTemplate + 点击行为）。
/// </summary>
public enum DayCellKind
{
    /// <summary>日期单元格（DisplayMode=Date）。</summary>
    Day = 0,

    /// <summary>月份单元格（DisplayMode=Month）。</summary>
    Month = 1,

    /// <summary>年份单元格（DisplayMode=Year）。</summary>
    Year = 2,

    /// <summary>周单元格（DisplayMode=Week）。</summary>
    Week = 3,
}

/// <summary>
/// 6×7 网格 DayCell 生成器（Task C1.2 核心算法）。
/// <para>伪代码（详见 <c>Av.DatePicker.md</c> §13 算法）：</para>
/// <code>
/// switch (displayMode) {
///   case Date:
///     // 1. 取 DisplayMonth 第一天 weekday → 计算网格起点（前推 N 天到 FirstDayOfWeek）
///     // 2. 生成 42 个连续日期（startDate .. startDate+41）
///     // 3. 每个日期：IsCurrentMonth = (date.Month == displayMonth.Month)
///     // 4. IsToday = (date == DateTime.Today)
///     // 5. IsSelected = (date == SelectedDate)
///     // 6. IsDisabled = (date &lt; MinDate || date &gt; MaxDate || DisabledDates.Contains(date) || (IsSundayDisabled &amp;&amp; date 是周日))
///     // 7. IsWeekend = (date 是周六/日) &amp;&amp; IsWeekendHighlighted
///   case Week:
///     // 同 Date 但每行 7 个合成一个"周行"（v1.0 简化为 42 个日单元格 + WeekNumbers + IsCurrentMonth 沿用）—— 视图切换由 DisplayMode 驱动
///   case Month:
///     // 1. 取 DisplayMonth 所在年（DisplayMonth.Year）的 12 个月份
///     // 2. 每格: Date = new DateTime(year, month, 1); DisplayText = $"{month} 月"
///     // 3. IsToday = (Today.Year == year &amp;&amp; Today.Month == month)
///     // 4. IsSelected = (SelectedDate.Year == year &amp;&amp; SelectedDate.Month == month)
///     // 5. IsCurrentMonth = (date.Year == DisplayMonth.Year &amp;&amp; date.Month == DisplayMonth.Month)
///   case Year:
///     // 1. 取 DisplayMonth.Year 所在 decade（floor to 10）
///     // 2. 生成 12 个连续年份（decadeStart .. decadeStart+11）
///     // 3. 每格: Date = new DateTime(year, 1, 1); DisplayText = year.ToString()
///     // 4. IsToday = (Today.Year == year)
///     // 5. IsSelected = (SelectedDate.Year == year)
///     // 6. IsCurrentMonth = (year == DisplayMonth.Year)
/// }
/// </code>
/// </summary>
public static class DayCellGenerator
{
    /// <summary>根据显示参数生成 6×7 网格（42 单元格）。</summary>
    /// <param name="displayMonth">当前显示月（Date/Week/Month/Year 模式均以 DisplayMonth 为锚点）。</param>
    /// <param name="displayMode">视图模式。</param>
    /// <param name="selectedDate">当前选中日期（用于 IsSelected 标记）。</param>
    /// <param name="minDate">最小可选日期。</param>
    /// <param name="maxDate">最大可选日期。</param>
    /// <param name="disabledDates">禁用日期集合。</param>
    /// <param name="isSundayDisabled">是否禁用所有周日。</param>
    /// <param name="isWeekendHighlighted">是否高亮周末。</param>
    /// <param name="firstDayOfWeek">每周第一天（<c>Auto</c> 时按区域设置解析）。</param>
    /// <param name="rangeStartDate">范围起始日期（用于范围高亮）。</param>
    /// <param name="rangeEndDate">范围结束日期（用于范围高亮）。</param>
    /// <param name="hoverDate">鼠标悬停日期（用于范围预览）。</param>
    public static IList<DayCell> Generate(
        DateTime displayMonth,
        DatePickerMode displayMode,
        DateTime? selectedDate,
        DateTime? minDate,
        DateTime? maxDate,
        IList<DateTime>? disabledDates,
        bool isSundayDisabled,
        bool isWeekendHighlighted,
        FirstDayOfWeek firstDayOfWeek = FirstDayOfWeek.Auto,
        DateTime? rangeStartDate = null,
        DateTime? rangeEndDate = null,
        DateTime? hoverDate = null)
    {
        var result = new List<DayCell>(42);
        var today = DateTime.Today.Date;
        var resolvedFirstDow = ResolveFirstDayOfWeek(firstDayOfWeek);

        // 计算预览范围（选择过程中）
        DateTime? previewStart = null;
        DateTime? previewEnd = null;
        if (rangeStartDate.HasValue && hoverDate.HasValue && !rangeEndDate.HasValue)
        {
            // 有起始日期和悬停日期，但没有结束日期 → 显示预览范围
            var start = rangeStartDate.Value.Date;
            var end = hoverDate.Value.Date;
            if (start > end) (start, end) = (end, start);
            previewStart = start;
            previewEnd = end;
        }

        switch (displayMode)
        {
            case DatePickerMode.Date:
                AppendDayCells(result, displayMonth, today, selectedDate, minDate, maxDate, disabledDates, isSundayDisabled, isWeekendHighlighted, resolvedFirstDow, rangeStartDate, rangeEndDate, previewStart, previewEnd);
                break;
            case DatePickerMode.Week:
                AppendWeekCells(result, displayMonth, today, selectedDate, minDate, maxDate, resolvedFirstDow);
                break;
            case DatePickerMode.Month:
                AppendMonthCells(result, displayMonth, today, selectedDate, minDate, maxDate);
                break;
            case DatePickerMode.Year:
                AppendYearCells(result, displayMonth, today, selectedDate, minDate, maxDate);
                break;
        }
        return result;
    }

    /// <summary>Date/Week 模式：42 个连续日期（6 行 × 7 列）。</summary>
    private static void AppendDayCells(
        List<DayCell> result,
        DateTime displayMonth,
        DateTime today,
        DateTime? selectedDate,
        DateTime? minDate,
        DateTime? maxDate,
        IList<DateTime>? disabledDates,
        bool isSundayDisabled,
        bool isWeekendHighlighted,
        DayOfWeek firstDayOfWeek,
        DateTime? rangeStartDate = null,
        DateTime? rangeEndDate = null,
        DateTime? previewStart = null,
        DateTime? previewEnd = null)
    {
        var firstOfMonth = new DateTime(displayMonth.Year, displayMonth.Month, 1);
        // 计算网格起点：firstOfMonth 前推 N 天到 firstDayOfWeek
        int diff = ((int)firstOfMonth.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        var gridStart = firstOfMonth.AddDays(-diff);

        // 计算已确认范围
        var confirmedStart = rangeStartDate?.Date;
        var confirmedEnd = rangeEndDate?.Date;

        for (int i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            var dow = date.DayOfWeek;
            var isWeekend = isWeekendHighlighted && (dow == DayOfWeek.Saturday || dow == DayOfWeek.Sunday);
            var isSunday = dow == DayOfWeek.Sunday;
            var isDisabled = IsOutOfRange(date, minDate, maxDate)
                || (isSundayDisabled && isSunday)
                || ContainsDate(disabledDates, date);

            // 范围高亮计算
            var isInRange = false;
            var isRangeStart = false;
            var isRangeEnd = false;
            var isPreviewRange = false;
            var isPreviewStart = false;
            var isPreviewEnd = false;

            // 已确认的范围
            if (confirmedStart.HasValue && confirmedEnd.HasValue)
            {
                var start = confirmedStart.Value;
                var end = confirmedEnd.Value;
                if (start > end) (start, end) = (end, start);

                isInRange = date >= start && date <= end;
                isRangeStart = date == start;
                isRangeEnd = date == end;
            }

            // 预览范围（选择过程中）
            if (previewStart.HasValue && previewEnd.HasValue)
            {
                var ps = previewStart.Value;
                var pe = previewEnd.Value;

                isPreviewRange = date >= ps && date <= pe;
                isPreviewStart = date == ps;
                isPreviewEnd = date == pe;

                // 如果还没有确认范围，预览范围也显示为范围高亮
                if (!confirmedEnd.HasValue)
                {
                    isInRange = isPreviewRange;
                    isRangeStart = isPreviewStart;
                    isRangeEnd = isPreviewEnd;
                }
            }

            result.Add(new DayCell
            {
                Date = date,
                DisplayText = date.Day.ToString(CultureInfo.InvariantCulture),
                IsCurrentMonth = date.Month == firstOfMonth.Month && date.Year == firstOfMonth.Year,
                IsToday = date == today,
                IsSelected = selectedDate is DateTime sd && sd.Date == date,
                IsDisabled = isDisabled,
                IsWeekend = isWeekend,
                Kind = DayCellKind.Day,
                IsInRange = isInRange,
                IsPreviewRange = isPreviewRange,
                IsRangeStart = isRangeStart,
                IsRangeEnd = isRangeEnd,
                IsPreviewStart = isPreviewStart,
                IsPreviewEnd = isPreviewEnd,
            });
        }
    }

    /// <summary>Week 模式：6 行周数据，显示周范围。</summary>
    private static void AppendWeekCells(
        List<DayCell> result,
        DateTime displayMonth,
        DateTime today,
        DateTime? selectedDate,
        DateTime? minDate,
        DateTime? maxDate,
        DayOfWeek firstDayOfWeek)
    {
        var firstOfMonth = new DateTime(displayMonth.Year, displayMonth.Month, 1);
        // 计算网格起点：firstOfMonth 前推 N 天到 firstDayOfWeek
        int diff = ((int)firstOfMonth.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        var gridStart = firstOfMonth.AddDays(-diff);

        // 生成 6 行周数据
        for (int week = 0; week < 6; week++)
        {
            var weekStart = gridStart.AddDays(week * 7);
            var weekEnd = weekStart.AddDays(6);

            // 全年第几周（ISO 周号）
            int yearWeekNumber = ISOWeek.GetWeekOfYear(weekStart);

            // 计算月份中的周数（基于该周大部分天数所在的月份）
            int monthWeekNumber = GetMonthWeekNumber(weekStart, weekEnd, displayMonth);

            // 显示文本：周范围（主）+ 周数信息（次）
            // 格式：7/1-7/7
            string displayText = $"{weekStart.Month}/{weekStart.Day}-{weekEnd.Month}/{weekEnd.Day}";
            // 次要信息：7月第1周 · 第28周
            string secondaryText = $"{displayMonth.Month}月第{monthWeekNumber}周 · 第{yearWeekNumber}周";

            // 判断是否包含今日
            bool isToday = today >= weekStart && today <= weekEnd;

            // 判断是否被选中
            bool isSelected = selectedDate is DateTime sd && sd.Date >= weekStart && sd.Date <= weekEnd;

            // 判断是否禁用（整周都在禁用范围内）
            bool isDisabled = (minDate is DateTime mn && weekEnd < mn.Date)
                || (maxDate is DateTime mx && weekStart > mx.Date);

            result.Add(new DayCell
            {
                Date = weekStart,
                DisplayText = displayText,
                SecondaryText = secondaryText,
                IsCurrentMonth = weekStart.Month == displayMonth.Month || weekEnd.Month == displayMonth.Month,
                IsToday = isToday,
                IsSelected = isSelected,
                IsDisabled = isDisabled,
                IsWeekend = false,
                Kind = DayCellKind.Week,
            });
        }
    }

    /// <summary>计算月份中的周数（基于该周大部分天数所在的月份）。</summary>
    private static int GetMonthWeekNumber(DateTime weekStart, DateTime weekEnd, DateTime displayMonth)
    {
        // 计算该周有多少天属于当前显示月份
        int daysInMonth = 0;
        for (int i = 0; i < 7; i++)
        {
            var day = weekStart.AddDays(i);
            if (day.Month == displayMonth.Month && day.Year == displayMonth.Year)
            {
                daysInMonth++;
            }
        }

        // 如果大部分天数属于当前月份，计算月份中的周数
        if (daysInMonth >= 4)
        {
            // 计算该周在月份中的周序号
            var firstOfMonth = new DateTime(displayMonth.Year, displayMonth.Month, 1);
            int diffFromMonth = ((int)firstOfMonth.DayOfWeek - (int)weekStart.DayOfWeek + 7) % 7;
            var monthGridStart = firstOfMonth.AddDays(-diffFromMonth);
            int weekIndex = (weekStart - monthGridStart).Days / 7 + 1;
            return weekIndex;
        }

        // 否则返回基于周起始日的计算
        return ((weekStart.Day - 1) / 7) + 1;
    }

    /// <summary>Month 模式：12 个月份（3 列 × 4 行）。</summary>
    private static void AppendMonthCells(
        List<DayCell> result,
        DateTime displayMonth,
        DateTime today,
        DateTime? selectedDate,
        DateTime? minDate,
        DateTime? maxDate)
    {
        var year = displayMonth.Year;
        for (int m = 1; m <= 12; m++)
        {
            var date = new DateTime(year, m, 1);
            // 月份禁用：整月不可选（任意一天越界即整月禁用）
            var monthMin = new DateTime(year, m, 1);
            var monthMax = monthMin.AddMonths(1).AddDays(-1);
            var isDisabled = (minDate is DateTime mn && monthMax < mn.Date)
                || (maxDate is DateTime mx && monthMin > mx.Date);

            result.Add(new DayCell
            {
                Date = date,
                DisplayText = $"{m} 月",
                IsCurrentMonth = m == displayMonth.Month,
                IsToday = today.Year == year && today.Month == m,
                IsSelected = selectedDate is DateTime sd && sd.Year == year && sd.Month == m,
                IsDisabled = isDisabled,
                IsWeekend = false,
                Kind = DayCellKind.Month,
            });
        }
    }

    /// <summary>Year 模式：12 个年份（10 年 1 档，跨 decade 滚动）。</summary>
    private static void AppendYearCells(
        List<DayCell> result,
        DateTime displayMonth,
        DateTime today,
        DateTime? selectedDate,
        DateTime? minDate,
        DateTime? maxDate)
    {
        // decade 起点：floor(DisplayMonth.Year, 10)
        int decadeStart = (displayMonth.Year / 10) * 10;
        for (int i = 0; i < 12; i++)
        {
            var year = decadeStart + i;
            var yearStart = new DateTime(year, 1, 1);
            var yearEnd = new DateTime(year, 12, 31);
            var isDisabled = (minDate is DateTime mn && yearEnd < mn.Date)
                || (maxDate is DateTime mx && yearStart > mx.Date);

            result.Add(new DayCell
            {
                Date = yearStart,
                DisplayText = year.ToString(CultureInfo.InvariantCulture),
                IsCurrentMonth = year == displayMonth.Year,
                IsToday = today.Year == year,
                IsSelected = selectedDate is DateTime sd && sd.Year == year,
                IsDisabled = isDisabled,
                IsWeekend = false,
                Kind = DayCellKind.Year,
            });
        }
    }

    /// <summary>解析 FirstDayOfWeek = Auto 时的实际起始日（默认 CultureInfo.CurrentCulture，降级 Monday）。</summary>
    internal static DayOfWeek ResolveFirstDayOfWeek(FirstDayOfWeek mode = FirstDayOfWeek.Auto)
    {
        if (mode != FirstDayOfWeek.Auto)
        {
            return mode switch
            {
                FirstDayOfWeek.Sunday => DayOfWeek.Sunday,
                FirstDayOfWeek.Monday => DayOfWeek.Monday,
                FirstDayOfWeek.Saturday => DayOfWeek.Saturday,
                _ => DayOfWeek.Monday,
            };
        }
        try
        {
            return CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        }
        catch
        {
            return DayOfWeek.Monday;
        }
    }

    /// <summary>越界检测（date &lt; MinDate || date &gt; MaxDate）。</summary>
    private static bool IsOutOfRange(DateTime date, DateTime? minDate, DateTime? maxDate)
    {
        if (minDate is DateTime mn && date.Date < mn.Date) return true;
        if (maxDate is DateTime mx && date.Date > mx.Date) return true;
        return false;
    }

    /// <summary>禁用日期集合包含检测（按 Date 部分比较，O(n)；v1.0 不强制要求 O(1) HashSet 优化）。</summary>
    private static bool ContainsDate(IList<DateTime>? list, DateTime date)
    {
        if (list is null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Date == date.Date) return true;
        }
        return false;
    }
}
