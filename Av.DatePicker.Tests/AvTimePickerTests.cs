using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Av.DatePicker.Events;
using Av.TextBox.Enums;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvTimePicker 测试：默认值、SelectedTimeChanged / TimeSelected 事件（含 ChangeSource）、
/// MinTime / MaxTime 触界事件、DisplayText 格式化（12 小时制）、步长对齐行为、快捷选择、
/// 解析入口、CommittedTime 提交、EffectiveIsEnabled、伪类。
/// <para>详细规格：<c>Av.TimePicker.md</c> §2 / §4 / §18。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTimePickerTests
{
    #region 默认值

    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var picker = new AvTimePicker();
        Assert.Null(picker.SelectedTime);
        Assert.Equal("HH:mm", picker.Format);
        Assert.Equal(1, picker.MinuteStep);
        Assert.Equal(1, picker.SecondStep);
        Assert.False(picker.Use12Hours);
        Assert.Null(picker.MinTime);
        Assert.Null(picker.MaxTime);
        Assert.Null(picker.DisabledTimes);
        Assert.Null(picker.Shortcuts);
        Assert.Null(picker.Placeholder);
        Assert.False(picker.IsClearable);
        Assert.False(picker.IsDropDownOpen);
        Assert.Equal(TextBoxSize.MD, picker.Size);
        Assert.Equal(TextBoxVariant.Outline, picker.Variant);
        Assert.False(picker.HasError);
        Assert.Null(picker.ErrorMessage);

        Assert.False(picker.IsAtMinTime);
        Assert.False(picker.IsAtMaxTime);
        Assert.True(picker.IsValid);
        Assert.Equal(string.Empty, picker.DisplayText);
        Assert.Null(picker.CommittedTime);
        Assert.True(picker.EffectiveIsEnabled);
    }

    #endregion

    #region SelectedTimeChanged / TimeSelected

    [AvaloniaFact]
    public void SelectedTimeChanged_Raised_On_Programmatic_Change()
    {
        var picker = new AvTimePicker();
        TimeChangedEventArgs? captured = null;
        picker.SelectedTimeChanged += (_, e) => captured = e;

        picker.SelectedTime = new TimeSpan(14, 30, 0);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldTime);
        Assert.Equal(new TimeSpan(14, 30, 0), captured.NewTime);
        Assert.Equal(TimeChangeSource.Unknown, captured.ChangeSource);
        Assert.False(captured.IsUserInitiated);
    }

    [AvaloniaFact]
    public void SelectedTimeChanged_Carries_Old_And_New_On_Second_Change()
    {
        var picker = new AvTimePicker { SelectedTime = new TimeSpan(14, 30, 0) };
        TimeChangedEventArgs? captured = null;
        picker.SelectedTimeChanged += (_, e) => captured = e;

        picker.SelectedTime = new TimeSpan(9, 0, 0);

        Assert.NotNull(captured);
        Assert.Equal(new TimeSpan(14, 30, 0), captured!.OldTime);
        Assert.Equal(new TimeSpan(9, 0, 0), captured.NewTime);
    }

    [AvaloniaFact]
    public void SelectedTimeChanged_NotRaised_When_Value_Unchanged()
    {
        var picker = new AvTimePicker { SelectedTime = new TimeSpan(14, 30, 0) };
        var count = 0;
        picker.SelectedTimeChanged += (_, _) => count++;

        picker.SelectedTime = new TimeSpan(14, 30, 0);

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void TimeSelected_NotRaised_On_Programmatic_Change()
    {
        // 规格 §4.2：代码设值 → TimeSelected ❌（仅用户确认时触发）
        var picker = new AvTimePicker();
        var count = 0;
        picker.TimeSelected += (_, _) => count++;

        picker.SelectedTime = new TimeSpan(14, 30, 0);

        Assert.Equal(0, count);
    }

    #endregion

    #region MinTime / MaxTime

    [AvaloniaFact]
    public void MinTimeReached_Raised_When_SelectedTime_Equals_MinTime()
    {
        var picker = new AvTimePicker { MinTime = new TimeSpan(9, 0, 0) };
        var raised = 0;
        picker.MinTimeReached += (_, _) => raised++;

        picker.SelectedTime = new TimeSpan(9, 0, 0);

        Assert.Equal(1, raised);
        Assert.True(picker.IsAtMinTime);
    }

    [AvaloniaFact]
    public void MaxTimeReached_Raised_When_SelectedTime_Equals_MaxTime()
    {
        var picker = new AvTimePicker { MaxTime = new TimeSpan(18, 0, 0) };
        var raised = 0;
        picker.MaxTimeReached += (_, _) => raised++;

        picker.SelectedTime = new TimeSpan(18, 0, 0);

        Assert.Equal(1, raised);
        Assert.True(picker.IsAtMaxTime);
    }

    [AvaloniaFact]
    public void SelectedTime_Below_MinTime_Not_Clamped_And_Invalid()
    {
        var picker = new AvTimePicker { MinTime = new TimeSpan(9, 0, 0) };
        picker.SelectedTime = new TimeSpan(8, 0, 0);

        Assert.Equal(new TimeSpan(8, 0, 0), picker.SelectedTime);
        Assert.False(picker.IsValid);
    }

    [AvaloniaFact]
    public void DisabledTimes_Hit_Makes_SelectedTime_Invalid()
    {
        var picker = new AvTimePicker { DisabledTimes = new List<TimeSpan> { new(14, 30, 0) } };
        Assert.True(picker.IsValid);

        picker.SelectedTime = new TimeSpan(14, 30, 0);

        Assert.False(picker.IsValid);
    }

    #endregion

    #region DisplayText

    [AvaloniaFact]
    public void DisplayText_Default_Format()
    {
        var picker = new AvTimePicker { SelectedTime = new TimeSpan(14, 30, 0) };
        Assert.Equal("14:30", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Empty_When_No_Selection()
    {
        var picker = new AvTimePicker();
        Assert.Equal(string.Empty, picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Use12Hours_Converts_To_12Hour_Clock()
    {
        var picker = new AvTimePicker { Use12Hours = true, SelectedTime = new TimeSpan(14, 30, 0) };
        Assert.Equal("02:30 PM", picker.DisplayText);

        picker.SelectedTime = new TimeSpan(9, 5, 0);
        Assert.Equal("09:05 AM", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_With_Seconds()
    {
        var picker = new AvTimePicker { Format = "HH:mm:ss", SelectedTime = new TimeSpan(14, 30, 25) };
        Assert.Equal("14:30:25", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Follows_Format_Change()
    {
        var picker = new AvTimePicker { SelectedTime = new TimeSpan(14, 30, 0) };
        picker.Format = "HH:mm:ss";
        Assert.Equal("14:30:00", picker.DisplayText);
    }

    #endregion

    #region 步长行为（以代码为准）

    [AvaloniaFact]
    public void MinuteStep_Does_Not_Round_SelectedTime_Set_Directly()
    {
        // 文档 §MinuteStep 声称设置步长后 SelectedTime 自动对齐；代码 OnSelectedTimeChanged 无对齐逻辑 → 以代码为准
        var picker = new AvTimePicker { MinuteStep = 15 };
        picker.SelectedTime = new TimeSpan(12, 37, 0);

        Assert.Equal(new TimeSpan(12, 37, 0), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void OpenDropDown_With_Null_SelectedTime_Selects_Aligned_Current_Time()
    {
        // 打开面板且无选中时间 → 自动选中当前时间并对齐步长（AvTimePicker.cs AlignToStep）
        var picker = new AvTimePicker { MinuteStep = 15 };
        Assert.Null(picker.SelectedTime);

        picker.OpenDropDown();

        Assert.NotNull(picker.SelectedTime);
        var minutes = picker.SelectedTime!.Value.Minutes;
        // Math.Round(m/15)*15 → 0/15/30/45，59 时被 Clamp 到 59
        Assert.True(minutes % 15 == 0 || minutes == 59, $"分钟 {minutes} 应已对齐到 15 分钟步长");
    }

    [AvaloniaFact]
    public void OpenDropDown_Raises_SelectedTimeChanged_When_No_Selection()
    {
        var picker = new AvTimePicker();
        TimeChangedEventArgs? captured = null;
        picker.SelectedTimeChanged += (_, e) => captured = e;

        picker.OpenDropDown();

        Assert.NotNull(captured);
        Assert.NotNull(captured!.NewTime);
    }

    #endregion

    #region 快捷选择

    [AvaloniaFact]
    public void ApplyShortcut_Midnight()
    {
        var picker = new AvTimePicker();
        TimeChangedEventArgs? captured = null;
        picker.TimeSelected += (_, e) => captured = e;

        picker.ApplyShortcut(TimePickerShortcut.Midnight);

        Assert.Equal(TimeSpan.Zero, picker.SelectedTime);
        Assert.NotNull(captured);
        Assert.Null(captured!.OldTime);
        Assert.Equal(TimeSpan.Zero, captured.NewTime);
        Assert.Equal(TimeChangeSource.Shortcut, captured.ChangeSource);
        Assert.True(captured.IsUserInitiated);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Noon()
    {
        var picker = new AvTimePicker();
        picker.ApplyShortcut(TimePickerShortcut.Noon);
        Assert.Equal(new TimeSpan(12, 0, 0), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Morning9_And_Afternoon2()
    {
        var picker = new AvTimePicker();
        picker.ApplyShortcut(TimePickerShortcut.Morning9);
        Assert.Equal(new TimeSpan(9, 0, 0), picker.SelectedTime);

        picker.ApplyShortcut(TimePickerShortcut.Afternoon2);
        Assert.Equal(new TimeSpan(14, 0, 0), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void ApplyShortcut_EndOfDay()
    {
        var picker = new AvTimePicker();
        picker.ApplyShortcut(TimePickerShortcut.EndOfDay);
        Assert.Equal(new TimeSpan(23, 59, 59), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Clamps_To_MaxTime()
    {
        var picker = new AvTimePicker { MaxTime = new TimeSpan(8, 0, 0) };
        picker.ApplyShortcut(TimePickerShortcut.Morning9); // 09:00 超界 → 夹紧到 08:00

        Assert.Equal(new TimeSpan(8, 0, 0), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void ApplyShortcut_Closes_DropDown()
    {
        var picker = new AvTimePicker { IsDropDownOpen = true };
        picker.ApplyShortcut(TimePickerShortcut.Midnight);
        Assert.False(picker.IsDropDownOpen);
    }

    #endregion

    #region 解析入口

    [AvaloniaFact]
    public void TryApplyDisplayText_Parses_And_Sets_SelectedTime()
    {
        var picker = new AvTimePicker();
        var ok = picker.TryApplyDisplayText("14:30");

        Assert.True(ok);
        Assert.Equal(new TimeSpan(14, 30, 0), picker.SelectedTime);
    }

    [AvaloniaFact]
    public void TryApplyDisplayText_Empty_Clears_SelectedTime()
    {
        var picker = new AvTimePicker { SelectedTime = new TimeSpan(14, 30, 0) };
        var ok = picker.TryApplyDisplayText("");

        Assert.True(ok);
        Assert.Null(picker.SelectedTime);
    }

    [AvaloniaFact]
    public void TryApplyDisplayText_Invalid_Raises_ParseError()
    {
        var picker = new AvTimePicker();
        ParseErrorEventArgs? captured = null;
        picker.ParseError += (_, e) => captured = e;

        var ok = picker.TryApplyDisplayText("not-a-time");

        Assert.False(ok);
        Assert.NotNull(captured);
        Assert.Equal("not-a-time", captured!.InputText);
        Assert.Equal("HH:mm", captured.Format);
        Assert.NotNull(captured.Exception);
    }

    #endregion

    #region 下拉开关 / 提交

    [AvaloniaFact]
    public void DropDownOpened_And_Closed_Raised()
    {
        var picker = new AvTimePicker();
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

    [AvaloniaFact]
    public void CommittedTime_Updated_On_DropDown_Close()
    {
        var picker = new AvTimePicker { SelectedTime = new TimeSpan(14, 30, 0) };
        Assert.Null(picker.CommittedTime);

        picker.OpenDropDown();
        picker.CloseDropDown();

        Assert.Equal(new TimeSpan(14, 30, 0), picker.CommittedTime);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void Readonly_PseudoClass_Always_Present()
    {
        var picker = new AvTimePicker();
        Assert.Contains(":readonly", picker.Classes);
    }

    [AvaloniaFact]
    public void Use12Hours_Updates_PseudoClass()
    {
        var picker = new AvTimePicker();
        Assert.DoesNotContain(":use-12-hours", picker.Classes);

        picker.Use12Hours = true;
        Assert.Contains(":use-12-hours", picker.Classes);
    }

    [AvaloniaFact]
    public void ShowSeconds_PseudoClass_Updates_When_Format_Changes()
    {
        // 缺陷记录：FormatProperty.Changed 只调用 RefreshDisplayText（AvTimePicker.cs），
        // 未调用 UpdatePseudoClasses → ":show-seconds" 不会随 Format 变化 → 保留失败测试。
        var picker = new AvTimePicker();
        Assert.DoesNotContain(":show-seconds", picker.Classes);

        picker.Format = "HH:mm:ss";

        Assert.Contains(":show-seconds", picker.Classes);
    }

    [AvaloniaFact]
    public void SelectedTime_Updates_Empty_HasValue_PseudoClasses()
    {
        var picker = new AvTimePicker();
        Assert.Contains(":empty", picker.Classes);
        Assert.DoesNotContain(":has-value", picker.Classes);

        picker.SelectedTime = new TimeSpan(14, 30, 0);
        Assert.DoesNotContain(":empty", picker.Classes);
        Assert.Contains(":has-value", picker.Classes);
    }

    [AvaloniaFact]
    public void HasError_And_IsEnabled_Update_PseudoClasses()
    {
        var picker = new AvTimePicker();
        Assert.DoesNotContain(":error", picker.Classes);
        Assert.DoesNotContain(":disabled", picker.Classes);

        picker.HasError = true;
        Assert.Contains(":error", picker.Classes);

        picker.IsEnabled = false;
        Assert.Contains(":disabled", picker.Classes);
        Assert.False(picker.EffectiveIsEnabled);
    }

    #endregion
}
