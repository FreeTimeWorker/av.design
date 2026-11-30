using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvCalendarPanel 测试：DayCells 网格生成（42 单元格 / 周首日 / 当月计数）、禁用逻辑
/// （MinDate / MaxDate / DisabledDates / IsSundayDisabled）、Month/Year/Week 视图、
/// 事件（DateSelected / MonthChanged / DisplayModeChanged / 触界）、伪类、范围高亮。
/// <para>详细规格：<c>Av.DatePicker.md</c> §13.3 / §13.4 / §13.6。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCalendarPanelTests
{
    #region 属性默认值

    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var panel = new AvCalendarPanel();
        Assert.Null(panel.SelectedDate);
        Assert.Equal(DatePickerMode.Date, panel.DisplayMode);
        Assert.Null(panel.MinDate);
        Assert.Null(panel.MaxDate);
        Assert.Null(panel.DisabledDates);
        Assert.Equal(FirstDayOfWeek.Auto, panel.FirstDayOfWeek);
        Assert.True(panel.ShowToday);
        Assert.False(panel.IsSundayDisabled);
        Assert.True(panel.IsWeekendHighlighted);
        Assert.False(panel.ShowWeekNumbers);
        Assert.False(panel.IsReadOnly);
        Assert.Null(panel.RangeStartDate);
        Assert.Null(panel.RangeEndDate);
        Assert.Null(panel.HoverDate);

        var today = DateTime.Today;
        Assert.Equal(today.Year, panel.DisplayMonth.Year);
        Assert.Equal(today.Month, panel.DisplayMonth.Month);

        Assert.True(panel.IsValid);
        Assert.False(panel.IsToday);
        Assert.False(panel.IsAtMinDate);
        Assert.False(panel.IsAtMaxDate);
        Assert.Equal(42, panel.DayCells.Count);
        Assert.Equal(7, panel.WeekdayLabels.Count);
        Assert.Empty(panel.WeekNumbers);
    }

    #endregion

    #region DayCells 网格

    [AvaloniaFact]
    public void DayCells_42_Consecutive_Days_Starting_On_FirstDayOfWeek()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
        };

        Assert.Equal(42, panel.DayCells.Count);
        // 2026-08-01 是周六；周日周首 → 网格起点 = 2026-07-26（周日）
        Assert.Equal(new DateTime(2026, 7, 26), panel.DayCells[0].Date);
        Assert.Equal(new DateTime(2026, 7, 26).AddDays(41), panel.DayCells[41].Date);
        // 第 6 项恰好是 2026-08-01（8 月 1 日在第一行末列）
        Assert.Equal(new DateTime(2026, 8, 1), panel.DayCells[6].Date);
    }

    [AvaloniaFact]
    public void DayCells_Monday_FirstDayOfWeek_Starts_On_Monday()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Monday,
        };

        Assert.Equal(new DateTime(2026, 7, 27), panel.DayCells[0].Date); // 周一
        Assert.Equal(DayOfWeek.Monday, panel.DayCells[0].Date.DayOfWeek);
    }

    [AvaloniaFact]
    public void DayCells_Saturday_FirstDayOfWeek_Starts_On_First_Of_Month()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Saturday,
        };

        // 2026-08-01 本身就是周六 → diff=0，网格从 8/1 开始
        Assert.Equal(new DateTime(2026, 8, 1), panel.DayCells[0].Date);
    }

    [AvaloniaFact]
    public void DayCells_CurrentMonth_Count_Matches_Days_In_Month()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
        };

        Assert.Equal(31, panel.DayCells.Count(c => c.IsCurrentMonth));
        Assert.All(panel.DayCells, c => Assert.True(c.Date == c.Date.Date)); // 全部 0 点
    }

    [AvaloniaFact]
    public void DayCells_Marks_Today()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
        };

        Assert.Contains(panel.DayCells, c => c.IsToday && c.Date == DateTime.Today.Date);
    }

    [AvaloniaFact]
    public void DayCells_Marks_SelectedDate()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            SelectedDate = new DateTime(2026, 8, 5),
        };

        var cell = panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 5));
        Assert.True(cell.IsSelected);
        Assert.False(panel.DayCells.First(c => c.Date == new DateTime(2026, 8, 6)).IsSelected);
    }

    [AvaloniaFact]
    public void SelectedDate_Change_Refreshes_Selection_State()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
        };

        panel.SelectedDate = new DateTime(2026, 8, 10);
        Assert.True(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 10)).IsSelected);

        panel.SelectedDate = new DateTime(2026, 8, 20);
        Assert.False(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 10)).IsSelected);
        Assert.True(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 20)).IsSelected);
    }

    #endregion

    #region 禁用逻辑

    [AvaloniaFact]
    public void IsSundayDisabled_Disables_Sunday_Cells()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            IsSundayDisabled = true,
        };

        foreach (var c in panel.DayCells.Where(c => c.Date.DayOfWeek == DayOfWeek.Sunday))
        {
            Assert.True(c.IsDisabled, $"周日 {c.Date:yyyy-MM-dd} 应禁用");
        }
        Assert.All(panel.DayCells.Where(c => c.Date.DayOfWeek == DayOfWeek.Monday),
            c => Assert.False(c.IsDisabled));
    }

    [AvaloniaFact]
    public void DisabledDates_Mark_Cells_Disabled()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            DisabledDates = new List<DateTime> { new(2026, 8, 5), new(2026, 8, 20) },
        };

        Assert.True(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 5)).IsDisabled);
        Assert.True(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 20)).IsDisabled);
        Assert.False(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 6)).IsDisabled);
    }

    [AvaloniaFact]
    public void MinDate_MaxDate_Mark_Out_Of_Range_Cells_Disabled()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            MinDate = new DateTime(2026, 8, 10),
            MaxDate = new DateTime(2026, 8, 20),
        };

        Assert.True(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 9)).IsDisabled);
        Assert.False(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 10)).IsDisabled);
        Assert.False(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 20)).IsDisabled);
        Assert.True(panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 21)).IsDisabled);
    }

    [AvaloniaFact]
    public void SelectedDate_Out_Of_Range_Makes_IsValid_False()
    {
        var panel = new AvCalendarPanel
        {
            MinDate = new DateTime(2026, 8, 10),
            MaxDate = new DateTime(2026, 8, 20),
            SelectedDate = new DateTime(2026, 8, 1),
        };

        Assert.False(panel.IsValid);
    }

    [AvaloniaFact]
    public void IsAtMinDate_And_IsAtMaxDate_Reflect_Boundaries()
    {
        var panel = new AvCalendarPanel
        {
            MinDate = new DateTime(2026, 8, 1),
            MaxDate = new DateTime(2026, 8, 31),
            SelectedDate = new DateTime(2026, 8, 1),
        };
        Assert.True(panel.IsAtMinDate);
        Assert.False(panel.IsAtMaxDate);

        panel.SelectedDate = new DateTime(2026, 8, 31);
        Assert.False(panel.IsAtMinDate);
        Assert.True(panel.IsAtMaxDate);
    }

    #endregion

    #region 多视图模式

    [AvaloniaFact]
    public void MonthMode_Generates_12_Month_Cells()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            DisplayMode = DatePickerMode.Month,
        };

        Assert.Equal(12, panel.DayCells.Count);
        Assert.All(panel.DayCells, c => Assert.Equal(DayCellKind.Month, c.Kind));
        Assert.Equal(new DateTime(2026, 1, 1), panel.DayCells[0].Date);
        Assert.Equal("1 月", panel.DayCells[0].DisplayText);
        Assert.Equal(new DateTime(2026, 12, 1), panel.DayCells[11].Date);
        Assert.True(panel.DayCells[7].IsCurrentMonth); // 8 月
    }

    [AvaloniaFact]
    public void YearMode_Generates_12_Year_Cells_From_Decade()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            DisplayMode = DatePickerMode.Year,
        };

        Assert.Equal(12, panel.DayCells.Count);
        Assert.All(panel.DayCells, c => Assert.Equal(DayCellKind.Year, c.Kind));
        Assert.Equal(new DateTime(2020, 1, 1), panel.DayCells[0].Date); // decade 起点 2020
        Assert.Equal("2026", panel.DayCells[6].DisplayText);
        Assert.Equal(new DateTime(2031, 1, 1), panel.DayCells[11].Date);
        Assert.True(panel.DayCells[6].IsCurrentMonth);
    }

    [AvaloniaFact]
    public void WeekMode_Generates_6_Week_Cells()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            DisplayMode = DatePickerMode.Week,
        };

        Assert.Equal(6, panel.DayCells.Count);
        Assert.All(panel.DayCells, c => Assert.Equal(DayCellKind.Week, c.Kind));
        Assert.All(panel.DayCells, c => Assert.False(string.IsNullOrEmpty(c.SecondaryText)));
        Assert.Equal(new DateTime(2026, 7, 26), panel.DayCells[0].Date);
    }

    #endregion

    #region WeekNumbers

    [AvaloniaFact]
    public void ShowWeekNumbers_True_Populates_WeekNumbers()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
        };
        Assert.Empty(panel.WeekNumbers);

        panel.ShowWeekNumbers = true;

        Assert.Equal(6, panel.WeekNumbers.Count);
    }

    [AvaloniaFact]
    public void ShowWeekNumbers_True_Then_Rebuild_Populates()
    {
        // ShowWeekNumbers 联动已实现（Changed → RebuildDayCells）：构造时开启即填充；
        // 后续触发 RebuildDayCells（如 FirstDayOfWeek 变化）后保持填充。
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            ShowWeekNumbers = true,
        };
        Assert.Equal(6, panel.WeekNumbers.Count);

        panel.FirstDayOfWeek = FirstDayOfWeek.Monday; // 触发 RebuildDayCells

        Assert.Equal(6, panel.WeekNumbers.Count);
    }

    #endregion

    #region 事件

    [AvaloniaFact]
    public void DateSelected_Raised_On_SelectedDate_Change()
    {
        var panel = new AvCalendarPanel();
        DateChangedEventArgs? captured = null;
        panel.DateSelected += (_, e) => captured = e;

        panel.SelectedDate = new DateTime(2026, 8, 5);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldDate);
        Assert.Equal(new DateTime(2026, 8, 5), captured.NewDate);
        Assert.Equal(DateChangeSource.Unknown, captured.ChangeSource);
        Assert.False(captured.IsUserInitiated);
    }

    [AvaloniaFact]
    public void MonthChanged_Raised_With_Delta()
    {
        var panel = new AvCalendarPanel { DisplayMonth = new DateTime(2026, 8, 1) };
        MonthChangedEventArgs? captured = null;
        panel.MonthChanged += (_, e) => captured = e;

        panel.DisplayMonth = new DateTime(2026, 9, 1);

        Assert.NotNull(captured);
        Assert.Equal(new DateTime(2026, 8, 1), captured!.OldMonth);
        Assert.Equal(new DateTime(2026, 9, 1), captured.NewMonth);
        Assert.Equal(1, captured.MonthDelta);
    }

    [AvaloniaFact]
    public void MonthChanged_NotRaised_For_Same_Month_Different_Day()
    {
        var panel = new AvCalendarPanel { DisplayMonth = new DateTime(2026, 8, 1) };
        var count = 0;
        panel.MonthChanged += (_, _) => count++;

        panel.DisplayMonth = new DateTime(2026, 8, 20); // 年月未变

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void DisplayModeChanged_Raised_When_Mode_Changes()
    {
        var panel = new AvCalendarPanel();
        DisplayModeChangedEventArgs? captured = null;
        panel.DisplayModeChanged += (_, e) => captured = e;

        panel.DisplayMode = DatePickerMode.Month;

        Assert.NotNull(captured);
        Assert.Equal(DatePickerMode.Date, captured!.OldMode);
        Assert.Equal(DatePickerMode.Month, captured.NewMode);
    }

    [AvaloniaFact]
    public void MinDateReached_Raised_When_SelectedDate_Equals_MinDate()
    {
        var panel = new AvCalendarPanel { MinDate = new DateTime(2026, 8, 1) };
        var raised = 0;
        panel.MinDateReached += (_, _) => raised++;

        panel.SelectedDate = new DateTime(2026, 8, 1);

        Assert.Equal(1, raised);
    }

    [AvaloniaFact]
    public void MaxDateReached_Raised_When_SelectedDate_Equals_MaxDate()
    {
        var panel = new AvCalendarPanel { MaxDate = new DateTime(2026, 8, 31) };
        var raised = 0;
        panel.MaxDateReached += (_, _) => raised++;

        panel.SelectedDate = new DateTime(2026, 8, 31);

        Assert.Equal(1, raised);
    }

    [AvaloniaFact]
    public void SelectedDate_AutoFollows_DisplayMonth()
    {
        var panel = new AvCalendarPanel { DisplayMonth = new DateTime(2025, 3, 1) };
        panel.SelectedDate = new DateTime(2025, 5, 15);

        Assert.Equal(new DateTime(2025, 5, 1), panel.DisplayMonth);
    }

    #endregion

    #region 范围高亮

    [AvaloniaFact]
    public void RangeStart_End_Highlight_InRange_Cells()
    {
        var panel = new AvCalendarPanel
        {
            DisplayMonth = new DateTime(2026, 8, 1),
            FirstDayOfWeek = FirstDayOfWeek.Sunday,
            RangeStartDate = new DateTime(2026, 8, 3),
            RangeEndDate = new DateTime(2026, 8, 5),
        };

        var start = panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 3));
        var mid = panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 4));
        var end = panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 5));
        var outside = panel.DayCells.Single(c => c.Date == new DateTime(2026, 8, 6));

        Assert.True(start.IsRangeStart);
        Assert.True(start.IsInRange);
        Assert.True(mid.IsInRange);
        Assert.True(end.IsRangeEnd);
        Assert.True(end.IsInRange);
        Assert.False(outside.IsInRange);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void DisplayMode_Updates_Mode_PseudoClasses()
    {
        var panel = new AvCalendarPanel();
        Assert.Contains(":mode-date", panel.Classes);

        panel.DisplayMode = DatePickerMode.Year;
        Assert.Contains(":mode-year", panel.Classes);
        Assert.DoesNotContain(":mode-date", panel.Classes);
    }

    [AvaloniaFact]
    public void IsReadOnly_Adds_Readonly_PseudoClass()
    {
        var panel = new AvCalendarPanel();
        Assert.DoesNotContain(":readonly", panel.Classes);

        panel.IsReadOnly = true;
        Assert.Contains(":readonly", panel.Classes);
    }

    [AvaloniaFact]
    public void Out_Of_Range_Selection_Adds_Invalid_PseudoClass()
    {
        var panel = new AvCalendarPanel { MinDate = new DateTime(2026, 8, 10) };
        Assert.DoesNotContain(":invalid", panel.Classes);

        panel.SelectedDate = new DateTime(2026, 8, 1);
        Assert.Contains(":invalid", panel.Classes);
    }

    [AvaloniaFact]
    public void ShowWeekNumbers_Adds_Show_Week_Numbers_PseudoClass()
    {
        var panel = new AvCalendarPanel();
        Assert.DoesNotContain(":show-week-numbers", panel.Classes);

        panel.ShowWeekNumbers = true;
        Assert.Contains(":show-week-numbers", panel.Classes);
    }

    [AvaloniaFact]
    public void SelectedDate_Today_Adds_Today_PseudoClass()
    {
        var panel = new AvCalendarPanel();
        Assert.DoesNotContain(":today", panel.Classes);

        panel.SelectedDate = DateTime.Today;
        Assert.Contains(":today", panel.Classes);
    }

    #endregion
}
