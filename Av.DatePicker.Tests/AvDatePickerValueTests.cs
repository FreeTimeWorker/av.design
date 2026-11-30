using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvDatePicker 值行为测试：SelectedDate 联动、MinDate/MaxDate 触界事件、DisplayMonth 自动翻月、
/// 派生属性（IsToday / IsAtMinDate / IsAtMaxDate / IsValid）、快捷选择、解析入口、下拉开关事件、伪类。
/// <para>详细规格：<c>Av.DatePicker.md</c> §2.4 / §4.2 / §18.2 ~ 18.4 / §18.10。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDatePickerValueTests
{
    #region SelectedDate 变更事件

    [AvaloniaFact]
    public void SelectedDateChanged_IsRaised_On_Programmatic_Change()
    {
        // 规格 §4.2：代码设值 → SelectedDateChanged 触发（Source=Unknown, IsUserInitiated=false）。
        // 缺陷记录：当前实现从未 RaiseEvent(SelectedDateChangedEvent)（AvDatePicker.cs OnSelectedDateChanged 仅刷派生属性），
        // 该事件永远不会触发 → 保留失败测试。
        var picker = new AvDatePicker();
        DateChangedEventArgs? captured = null;
        picker.SelectedDateChanged += (_, e) => captured = e;

        picker.SelectedDate = new DateTime(2026, 8, 5);

        Assert.NotNull(captured);
        Assert.Equal(new DateTime(2026, 8, 5), captured!.NewDate);
    }

    [AvaloniaFact]
    public void DateSelected_NotRaised_On_Programmatic_Change()
    {
        // 规格 §4.2：代码设值 → DateSelected ❌（仅用户确认时触发）
        var picker = new AvDatePicker();
        var count = 0;
        picker.DateSelected += (_, _) => count++;

        picker.SelectedDate = new DateTime(2026, 8, 5);

        Assert.Equal(0, count);
    }

    #endregion

    #region MinDate / MaxDate 触界

    [AvaloniaFact]
    public void MinDateReached_Raised_When_SelectedDate_Equals_MinDate()
    {
        var picker = new AvDatePicker { MinDate = new DateTime(2026, 8, 1) };
        var raised = 0;
        picker.MinDateReached += (_, _) => raised++;

        picker.SelectedDate = new DateTime(2026, 8, 1);

        Assert.Equal(1, raised);
        Assert.True(picker.IsAtMinDate);
    }

    [AvaloniaFact]
    public void MaxDateReached_Raised_When_SelectedDate_Equals_MaxDate()
    {
        var picker = new AvDatePicker { MaxDate = new DateTime(2026, 8, 31) };
        var raised = 0;
        picker.MaxDateReached += (_, _) => raised++;

        picker.SelectedDate = new DateTime(2026, 8, 31);

        Assert.Equal(1, raised);
        Assert.True(picker.IsAtMaxDate);
    }

    [AvaloniaFact]
    public void MinDateReached_NotRaised_When_SelectedDate_Below_MinDate()
    {
        // 代码仅在 SelectedDate.Date == MinDate.Date 时触发（非越界钳制）—— 以代码为准
        var picker = new AvDatePicker { MinDate = new DateTime(2026, 8, 10) };
        var raised = 0;
        picker.MinDateReached += (_, _) => raised++;

        picker.SelectedDate = new DateTime(2026, 8, 1);

        Assert.Equal(0, raised);
    }

    [AvaloniaFact]
    public void SelectedDate_Below_MinDate_Is_Not_Clamped_And_Invalid()
    {
        // 规格 §2.4 声称越界自动夹紧，代码未实现（OnSelectedDateChanged 无钳制逻辑）→ 以代码为准记录差异
        var picker = new AvDatePicker { MinDate = new DateTime(2026, 8, 10) };
        picker.SelectedDate = new DateTime(2026, 8, 1);

        Assert.Equal(new DateTime(2026, 8, 1), picker.SelectedDate);
        Assert.False(picker.IsValid);
    }

    [AvaloniaFact]
    public void MinDate_Greater_Than_MaxDate_Does_Not_Throw()
    {
        // 规格 §2.4 声称 setter 抛 ArgumentException，代码无校验（AvDatePicker.Properties.cs 无 Coerce）→ 以代码为准
        var picker = new AvDatePicker();
        var ex = Record.Exception(() =>
        {
            picker.MinDate = new DateTime(2026, 8, 20);
            picker.MaxDate = new DateTime(2026, 8, 1);
        });

        Assert.Null(ex);
        // 区间空 → SelectedDate 落在两者之间时 IsValid=false
        picker.SelectedDate = new DateTime(2026, 8, 10);
        Assert.False(picker.IsValid);
    }

    [AvaloniaFact]
    public void DisabledDates_Hit_Makes_SelectedDate_Invalid()
    {
        var picker = new AvDatePicker { DisabledDates = new List<DateTime> { new(2026, 8, 5) } };
        Assert.True(picker.IsValid);

        picker.SelectedDate = new DateTime(2026, 8, 5);

        Assert.False(picker.IsValid);
    }

    #endregion

    #region DisplayMonth 自动跟随

    [AvaloniaFact]
    public void DisplayMonth_AutoFollows_SelectedDate()
    {
        var picker = new AvDatePicker { DisplayMonth = new DateTime(2025, 3, 1) };
        picker.SelectedDate = new DateTime(2025, 5, 15);

        Assert.Equal(new DateTime(2025, 5, 1), picker.DisplayMonth);
    }

    [AvaloniaFact]
    public void MonthChanged_Raised_With_Delta_When_DisplayMonth_Follows()
    {
        var picker = new AvDatePicker { DisplayMonth = new DateTime(2025, 3, 1) };
        MonthChangedEventArgs? captured = null;
        picker.MonthChanged += (_, e) => captured = e;

        picker.SelectedDate = new DateTime(2025, 5, 15);

        Assert.NotNull(captured);
        Assert.Equal(new DateTime(2025, 3, 1), captured!.OldMonth);
        Assert.Equal(new DateTime(2025, 5, 1), captured.NewMonth);
        Assert.Equal(2, captured.MonthDelta);
    }

    [AvaloniaFact]
    public void MonthChanged_Raised_When_DisplayMonth_Set_Directly()
    {
        var picker = new AvDatePicker { DisplayMonth = new DateTime(2025, 3, 1) };
        MonthChangedEventArgs? captured = null;
        picker.MonthChanged += (_, e) => captured = e;

        picker.DisplayMonth = new DateTime(2025, 6, 1);

        Assert.NotNull(captured);
        Assert.Equal(3, captured!.MonthDelta); // 2025-03 → 2025-06，差 3 个月
    }

    #endregion

    #region DisplayMode 事件

    [AvaloniaFact]
    public void DisplayModeChanged_Raised_When_Mode_Changes()
    {
        var picker = new AvDatePicker();
        DisplayModeChangedEventArgs? captured = null;
        picker.DisplayModeChanged += (_, e) => captured = e;

        picker.DisplayMode = DatePickerMode.Week;

        Assert.NotNull(captured);
        Assert.Equal(DatePickerMode.Date, captured!.OldMode);
        Assert.Equal(DatePickerMode.Week, captured.NewMode);
    }

    [AvaloniaFact]
    public void DisplayModeChanged_NotRaised_When_Same_Mode()
    {
        var picker = new AvDatePicker();
        var count = 0;
        picker.DisplayModeChanged += (_, _) => count++;

        picker.DisplayMode = DatePickerMode.Date;

        Assert.Equal(0, count);
    }

    #endregion

    #region 派生属性

    [AvaloniaFact]
    public void IsToday_True_When_SelectedDate_Is_Today()
    {
        var picker = new AvDatePicker();
        Assert.False(picker.IsToday);

        picker.SelectedDate = DateTime.Today;

        Assert.True(picker.IsToday);
        Assert.Contains(":today", picker.Classes);
    }

    [AvaloniaFact]
    public void IsAtMinDate_And_IsAtMaxDate_Flags()
    {
        var picker = new AvDatePicker
        {
            MinDate = new DateTime(2026, 8, 1),
            MaxDate = new DateTime(2026, 8, 31),
        };

        picker.SelectedDate = new DateTime(2026, 8, 1);
        Assert.True(picker.IsAtMinDate);
        Assert.False(picker.IsAtMaxDate);

        picker.SelectedDate = new DateTime(2026, 8, 31);
        Assert.False(picker.IsAtMinDate);
        Assert.True(picker.IsAtMaxDate);
    }

    [AvaloniaFact]
    public void IsValid_True_For_Selection_Within_Range()
    {
        var picker = new AvDatePicker
        {
            MinDate = new DateTime(2026, 8, 1),
            MaxDate = new DateTime(2026, 8, 31),
            SelectedDate = new DateTime(2026, 8, 15),
        };
        Assert.True(picker.IsValid);
    }

    [AvaloniaFact]
    public void EffectiveIsEnabled_False_When_Disabled()
    {
        var picker = new AvDatePicker { IsEnabled = false };
        Assert.False(picker.EffectiveIsEnabled);
    }

    #endregion

    #region 下拉开关

    [AvaloniaFact]
    public void DropDownOpened_And_Closed_Raised()
    {
        var picker = new AvDatePicker();
        var opened = 0;
        var closed = 0;
        picker.DropDownOpened += (_, _) => opened++;
        picker.DropDownClosed += (_, _) => closed++;

        picker.IsDropDownOpen = true;
        Assert.True(picker.IsDropDownOpen);
        Assert.Equal(1, opened);

        picker.IsDropDownOpen = false;
        Assert.False(picker.IsDropDownOpen);
        Assert.Equal(1, closed);
    }

    [AvaloniaFact]
    public void CommittedDate_Updated_On_DropDown_Close()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.CommittedDate);

        picker.SelectedDate = new DateTime(2026, 8, 5);
        Assert.Null(picker.CommittedDate); // 未提交前保持 null

        picker.IsDropDownOpen = true;
        picker.IsDropDownOpen = false;

        Assert.Equal(new DateTime(2026, 8, 5), picker.CommittedDate);
    }

    [AvaloniaFact]
    public void OpenDropDown_And_CloseDropDown_Methods_Work()
    {
        var picker = new AvDatePicker();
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

    #region 快捷选择

    [AvaloniaFact]
    public void ApplyShortcut_Today_Sets_Today_And_Raises_DateSelected()
    {
        var picker = new AvDatePicker();
        DateChangedEventArgs? captured = null;
        picker.DateSelected += (_, e) => captured = e;

        picker.ApplyShortcut(DatePickerShortcut.Today);

        Assert.Equal(DateTime.Today, picker.SelectedDate);
        Assert.NotNull(captured);
        Assert.Equal(DateTime.Today, captured!.NewDate);
        Assert.Equal(DateChangeSource.Shortcut, captured.ChangeSource);
        Assert.True(captured.IsUserInitiated);
    }

    [AvaloniaFact]
    public void ApplyShortcut_DateSelected_OldDate_Is_Previous_Value()
    {
        // 规格 §4.1：OldDate = 变更前的日期。缺陷记录：ApplyShortcut 先 SetCurrentValue 再读 SelectedDate，
        // OldDate == NewDate == 目标值（AvDatePicker.Interaction.cs ApplyShortcut）→ 保留失败测试。
        var picker = new AvDatePicker();
        DateChangedEventArgs? captured = null;
        picker.DateSelected += (_, e) => captured = e;

        picker.ApplyShortcut(DatePickerShortcut.Today);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldDate); // 变更前为 null
        Assert.Equal(DateTime.Today, captured.NewDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Yesterday()
    {
        var picker = new AvDatePicker();
        picker.ApplyShortcut(DatePickerShortcut.Yesterday);
        Assert.Equal(DateTime.Today.AddDays(-1), picker.SelectedDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_ThisWeek_Uses_StartOfThisWeek_Formula()
    {
        // 代码公式：today.AddDays(-(int)today.DayOfWeek)（AvDatePicker.Interaction.cs StartOfThisWeek）。
        // 注：文档 §3.4 声称"本周一"，代码返回"本周日起点"（zh-CN 周首日为周一时的上一个周日）→ 以代码为准。
        var picker = new AvDatePicker();
        picker.ApplyShortcut(DatePickerShortcut.ThisWeek);
        Assert.Equal(DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek), picker.SelectedDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_LastMonth_Is_First_Day_Of_Previous_Month()
    {
        var picker = new AvDatePicker();
        picker.ApplyShortcut(DatePickerShortcut.LastMonth);

        var expected = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
        Assert.Equal(expected, picker.SelectedDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Last7Days_And_Last30Days_Resolve_To_Today()
    {
        // v1.0 决策：单日选择 = 今日（文档 §3.4）
        var picker = new AvDatePicker();
        picker.ApplyShortcut(DatePickerShortcut.Last7Days);
        Assert.Equal(DateTime.Today, picker.SelectedDate);

        picker.ApplyShortcut(DatePickerShortcut.Last30Days);
        Assert.Equal(DateTime.Today, picker.SelectedDate);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Closes_DropDown_When_Open()
    {
        var picker = new AvDatePicker { IsDropDownOpen = true };
        picker.ApplyShortcut(DatePickerShortcut.Today);
        Assert.False(picker.IsDropDownOpen);
    }

    #endregion

    #region 解析入口

    [AvaloniaFact]
    public void TryApplyDisplayText_Parses_And_Sets_SelectedDate()
    {
        var picker = new AvDatePicker();
        var ok = picker.TryApplyDisplayText("2026-08-05");

        Assert.True(ok);
        Assert.Equal(new DateTime(2026, 8, 5), picker.SelectedDate);
    }

    [AvaloniaFact]
    public void TryApplyDisplayText_Empty_Clears_SelectedDate()
    {
        var picker = new AvDatePicker { SelectedDate = new DateTime(2026, 8, 5) };
        var ok = picker.TryApplyDisplayText("");

        Assert.True(ok);
        Assert.Null(picker.SelectedDate);
    }

    [AvaloniaFact]
    public void TryApplyDisplayText_Invalid_Raises_ParseError()
    {
        var picker = new AvDatePicker();
        ParseErrorEventArgs? captured = null;
        picker.ParseError += (_, e) => captured = e;

        var ok = picker.TryApplyDisplayText("not-a-date");

        Assert.False(ok);
        Assert.NotNull(captured);
        Assert.Equal("not-a-date", captured!.InputText);
        Assert.Equal("yyyy-MM-dd", captured.Format);
        Assert.NotNull(captured.Exception);
    }

    #endregion

    #region 伪类联动

    [AvaloniaFact]
    public void HasError_Updates_Error_PseudoClass()
    {
        var picker = new AvDatePicker();
        Assert.DoesNotContain(":error", picker.Classes);

        picker.HasError = true;
        Assert.Contains(":error", picker.Classes);

        picker.HasError = false;
        Assert.DoesNotContain(":error", picker.Classes);
    }

    [AvaloniaFact]
    public void Size_Updates_Size_PseudoClasses()
    {
        var picker = new AvDatePicker();
        Assert.Contains(":size-md", picker.Classes);

        picker.Size = Av.TextBox.Enums.TextBoxSize.LG;
        Assert.Contains(":size-lg", picker.Classes);
        Assert.DoesNotContain(":size-md", picker.Classes);
    }

    [AvaloniaFact]
    public void IsEnabled_False_Adds_Disabled_PseudoClass()
    {
        var picker = new AvDatePicker();
        Assert.DoesNotContain(":disabled", picker.Classes);

        picker.IsEnabled = false;
        Assert.Contains(":disabled", picker.Classes);
    }

    [AvaloniaFact]
    public void IsDropDownOpen_Updates_IsOpen_PseudoClass()
    {
        var picker = new AvDatePicker();
        Assert.DoesNotContain(":is-open", picker.Classes);

        picker.IsDropDownOpen = true;
        Assert.Contains(":is-open", picker.Classes);
    }

    [AvaloniaFact]
    public void SelectedDate_Updates_Empty_HasValue_PseudoClasses()
    {
        var picker = new AvDatePicker();
        Assert.Contains(":empty", picker.Classes);
        Assert.DoesNotContain(":has-value", picker.Classes);

        picker.SelectedDate = new DateTime(2026, 8, 5);
        Assert.DoesNotContain(":empty", picker.Classes);
        Assert.Contains(":has-value", picker.Classes);
    }

    [AvaloniaFact]
    public void IsClearable_And_ShowToday_Update_PseudoClasses()
    {
        var picker = new AvDatePicker();
        Assert.DoesNotContain(":clearable", picker.Classes);
        Assert.Contains(":show-today", picker.Classes);

        picker.IsClearable = true;
        Assert.Contains(":clearable", picker.Classes);

        picker.ShowToday = false;
        Assert.DoesNotContain(":show-today", picker.Classes);
    }

    #endregion

    #region 自定义快捷项

    private sealed class TestShortcutItem : Av.DatePicker.Models.IDatePickerShortcutItem
    {
        public string Label => "自定义";
        public DateTime Date { get; init; } = new(2026, 8, 18);
        public bool IsEnabled => true;
    }

    [AvaloniaFact]
    public void Shortcuts_Accepts_Custom_IDatePickerShortcutItem()
    {
        var picker = new AvDatePicker
        {
            Shortcuts = new List<object> { DatePickerShortcut.Today, new TestShortcutItem() },
        };

        Assert.Equal(2, picker.Shortcuts!.Count);
        Assert.IsType<TestShortcutItem>(picker.Shortcuts[1]);
    }

    #endregion
}
