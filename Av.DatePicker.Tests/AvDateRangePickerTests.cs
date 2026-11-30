using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvDateRangePicker 测试：StartDate / EndDate / Range 便捷属性、DisplayText / RangeDays 派生、
/// StartDateChanged / EndDateChanged / RangeChanged 事件、快捷选择、Clear、下拉开关事件、伪类。
/// <para>注意：MaxRangeDays 钳制仅发生在内部 HandleDateSelected（需模板日历面板点击），headless 无模板时不可达，
/// 该行为在本测试套件中不覆盖（见测试环境限制说明）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDateRangePickerTests
{
    #region 默认值

    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var picker = new AvDateRangePicker();
        Assert.Null(picker.StartDate);
        Assert.Null(picker.EndDate);
        Assert.Equal("yyyy-MM-dd", picker.Format);
        Assert.Equal(" ~ ", picker.Separator);
        Assert.Null(picker.MinDate);
        Assert.Null(picker.MaxDate);
        Assert.Null(picker.MaxRangeDays);
        Assert.Null(picker.DisabledDates);
        Assert.Equal(FirstDayOfWeek.Auto, picker.FirstDayOfWeek);
        Assert.True(picker.ShowToday);
        Assert.Null(picker.Shortcuts);
        Assert.Null(picker.Placeholder);
        Assert.False(picker.IsClearable);
        Assert.False(picker.HasError);
        Assert.False(picker.IsDropDownOpen);

        Assert.Equal(string.Empty, picker.DisplayText);
        Assert.Null(picker.RangeDays);
        Assert.Null(picker.Range);
    }

    #endregion

    #region Range 便捷属性

    [AvaloniaFact]
    public void Range_Setter_Swaps_Out_Of_Order_Dates()
    {
        var picker = new AvDateRangePicker();
        picker.Range = (new DateTime(2026, 8, 20), new DateTime(2026, 8, 1));

        Assert.Equal(new DateTime(2026, 8, 1), picker.StartDate);
        Assert.Equal(new DateTime(2026, 8, 20), picker.EndDate);
        Assert.Equal(20, picker.RangeDays); // 含首尾
    }

    [AvaloniaFact]
    public void Range_Getter_Returns_Normalized_Tuple()
    {
        var picker = new AvDateRangePicker
        {
            StartDate = new DateTime(2026, 8, 20),
            EndDate = new DateTime(2026, 8, 1),
        };

        var range = picker.Range;
        Assert.NotNull(range);
        Assert.Equal(new DateTime(2026, 8, 1), range!.Value.Start);
        Assert.Equal(new DateTime(2026, 8, 20), range.Value.End);
    }

    [AvaloniaFact]
    public void Range_Setter_Null_Clears_Both()
    {
        var picker = new AvDateRangePicker { Range = (new DateTime(2026, 8, 1), new DateTime(2026, 8, 20)) };
        picker.Range = null;

        Assert.Null(picker.StartDate);
        Assert.Null(picker.EndDate);
    }

    #endregion

    #region DisplayText

    [AvaloniaFact]
    public void DisplayText_Empty_When_No_Selection()
    {
        var picker = new AvDateRangePicker();
        Assert.Equal(string.Empty, picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Start_Only_Shows_Start()
    {
        var picker = new AvDateRangePicker { StartDate = new DateTime(2026, 8, 1) };
        Assert.Equal("2026-08-01", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_End_Only_Shows_End()
    {
        var picker = new AvDateRangePicker { EndDate = new DateTime(2026, 8, 20) };
        Assert.Equal("2026-08-20", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Full_Range_Uses_Separator()
    {
        var picker = new AvDateRangePicker
        {
            StartDate = new DateTime(2026, 8, 1),
            EndDate = new DateTime(2026, 8, 20),
        };
        Assert.Equal("2026-08-01 ~ 2026-08-20", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Follows_Custom_Separator_And_Format()
    {
        var picker = new AvDateRangePicker
        {
            Format = "yyyy/MM/dd",
            Separator = " to ",
            StartDate = new DateTime(2026, 8, 1),
            EndDate = new DateTime(2026, 8, 20),
        };
        Assert.Equal("2026/08/01 to 2026/08/20", picker.DisplayText);
    }

    #endregion

    #region 事件

    [AvaloniaFact]
    public void StartDateChanged_Raised_With_Old_And_New()
    {
        var picker = new AvDateRangePicker();
        DateChangedEventArgs? captured = null;
        picker.StartDateChanged += (_, e) => captured = e;

        picker.StartDate = new DateTime(2026, 8, 1);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldDate);
        Assert.Equal(new DateTime(2026, 8, 1), captured.NewDate);
    }

    [AvaloniaFact]
    public void EndDateChanged_Raised_With_Old_And_New()
    {
        var picker = new AvDateRangePicker();
        DateChangedEventArgs? captured = null;
        picker.EndDateChanged += (_, e) => captured = e;

        picker.EndDate = new DateTime(2026, 8, 20);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldDate);
        Assert.Equal(new DateTime(2026, 8, 20), captured.NewDate);
    }

    [AvaloniaFact]
    public void RangeChanged_Raised_When_StartDate_Changes()
    {
        var picker = new AvDateRangePicker();
        DateRangeChangedEventArgs? captured = null;
        picker.RangeChanged += (_, e) => captured = e;

        picker.StartDate = new DateTime(2026, 8, 1);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldStartDate);
        Assert.Equal(new DateTime(2026, 8, 1), captured.NewStartDate);
        Assert.Null(captured.OldEndDate);
        Assert.Null(captured.NewEndDate);
    }

    [AvaloniaFact]
    public void RangeChanged_Raised_When_EndDate_Changes()
    {
        var picker = new AvDateRangePicker { StartDate = new DateTime(2026, 8, 1) };
        DateRangeChangedEventArgs? captured = null;
        picker.RangeChanged += (_, e) => captured = e;

        picker.EndDate = new DateTime(2026, 8, 20);

        Assert.NotNull(captured);
        Assert.Equal(new DateTime(2026, 8, 1), captured!.NewStartDate);
        Assert.Null(captured.OldEndDate);
        Assert.Equal(new DateTime(2026, 8, 20), captured.NewEndDate);
    }

    [AvaloniaFact]
    public void Setting_Same_StartDate_Does_Not_Raise_RangeChanged()
    {
        var picker = new AvDateRangePicker { StartDate = new DateTime(2026, 8, 1) };
        var count = 0;
        picker.RangeChanged += (_, _) => count++;

        picker.StartDate = new DateTime(2026, 8, 1);

        Assert.Equal(0, count);
    }

    #endregion

    #region 快捷选择

    [AvaloniaFact]
    public void ApplyShortcut_Today_Sets_Single_Day_Range()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.Today);

        Assert.Equal(DateTime.Today, picker.StartDate);
        Assert.Equal(DateTime.Today, picker.EndDate);
        Assert.Equal(1, picker.RangeDays);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Yesterday_Sets_Single_Day_Range()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.Yesterday);

        Assert.Equal(DateTime.Today.AddDays(-1), picker.StartDate);
        Assert.Equal(DateTime.Today.AddDays(-1), picker.EndDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_ThisWeek_Sets_Monday_To_Today()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.ThisWeek);

        // 与代码公式一致：today.AddDays(-(int)today.DayOfWeek + (今天为周日 ? -6 : 1))
        var today = DateTime.Today;
        var monday = today.AddDays(-(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1));
        Assert.Equal(monday, picker.StartDate);
        Assert.Equal(today, picker.EndDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_LastWeek_Sets_Full_Previous_Week()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.LastWeek);

        var today = DateTime.Today;
        var lastMonday = today.AddDays(-(int)today.DayOfWeek + (today.DayOfWeek == DayOfWeek.Sunday ? -6 : 1) - 7);
        Assert.Equal(lastMonday, picker.StartDate);
        Assert.Equal(lastMonday.AddDays(6), picker.EndDate);
        Assert.Equal(7, picker.RangeDays);
    }

    [AvaloniaFact]
    public void ApplyShortcut_ThisMonth_Sets_First_Of_Month_To_Today()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.ThisMonth);

        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        Assert.Equal(first, picker.StartDate);
        Assert.Equal(DateTime.Today, picker.EndDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_LastMonth_Sets_Full_Previous_Month()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.LastMonth);

        var first = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
        var last = first.AddMonths(1).AddDays(-1);
        Assert.Equal(first, picker.StartDate);
        Assert.Equal(last, picker.EndDate);
        Assert.Equal(DateTime.DaysInMonth(first.Year, first.Month), picker.RangeDays);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Last7Days_And_Last30Days()
    {
        var picker = new AvDateRangePicker();
        picker.ApplyShortcut(DateRangeShortcut.Last7Days);
        Assert.Equal(DateTime.Today.AddDays(-6), picker.StartDate);
        Assert.Equal(DateTime.Today, picker.EndDate);
        Assert.Equal(7, picker.RangeDays);

        picker.ApplyShortcut(DateRangeShortcut.Last30Days);
        Assert.Equal(DateTime.Today.AddDays(-29), picker.StartDate);
        Assert.Equal(30, picker.RangeDays);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Closes_DropDown()
    {
        var picker = new AvDateRangePicker { IsDropDownOpen = true };
        picker.ApplyShortcut(DateRangeShortcut.Today);
        Assert.False(picker.IsDropDownOpen);
    }

    #endregion

    #region Clear / 下拉

    [AvaloniaFact]
    public void Clear_Resets_Range_And_DisplayText()
    {
        var picker = new AvDateRangePicker { Range = (new DateTime(2026, 8, 1), new DateTime(2026, 8, 20)) };
        picker.Clear();

        Assert.Null(picker.StartDate);
        Assert.Null(picker.EndDate);
        Assert.Equal(string.Empty, picker.DisplayText);
    }

    [AvaloniaFact]
    public void DropDownOpened_And_Closed_Raised()
    {
        var picker = new AvDateRangePicker();
        var opened = 0;
        var closed = 0;
        picker.DropDownOpened += (_, _) => opened++;
        picker.DropDownClosed += (_, _) => closed++;

        picker.OpenDropDown();
        Assert.True(picker.IsDropDownOpen);
        Assert.Equal(1, opened);

        picker.CloseDropDown();
        Assert.False(picker.IsDropDownOpen);
        Assert.Equal(1, closed);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void HasRange_And_Empty_PseudoClasses()
    {
        var picker = new AvDateRangePicker();
        Assert.Contains(":empty", picker.Classes);
        Assert.DoesNotContain(":has-range", picker.Classes);

        picker.Range = (new DateTime(2026, 8, 1), new DateTime(2026, 8, 20));
        Assert.DoesNotContain(":empty", picker.Classes);
        Assert.Contains(":has-range", picker.Classes);
    }

    [AvaloniaFact]
    public void HasError_And_IsOpen_PseudoClasses()
    {
        var picker = new AvDateRangePicker();
        Assert.DoesNotContain(":error", picker.Classes);
        Assert.DoesNotContain(":is-open", picker.Classes);

        picker.HasError = true;
        Assert.Contains(":error", picker.Classes);

        picker.IsDropDownOpen = true;
        Assert.Contains(":is-open", picker.Classes);
    }

    #endregion
}
