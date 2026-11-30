using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Events;
using Av.TextBox.Enums;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvDateTimePicker 测试：默认值、DisplayText 派生（日期 + 时间组合）、SelectedDate / SelectedTime 分解、
/// SelectedDateTimeChanged 事件、CommittedDateTime 提交、DateTimeSelected 事件参数、
/// EffectiveIsEnabled、伪类。
/// </summary>
[Collection("Avalonia")]
public class AvDateTimePickerTests
{
    #region 默认值

    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var picker = new AvDateTimePicker();
        Assert.Null(picker.SelectedDateTime);
        Assert.Equal("yyyy-MM-dd", picker.DateFormat);
        Assert.Equal("HH:mm", picker.TimeFormat);
        Assert.Equal(Enums.DatePickerMode.Date, picker.DisplayMode);
        Assert.Null(picker.MinDate);
        Assert.Null(picker.MaxDate);
        Assert.Equal(1, picker.MinuteStep);
        Assert.Equal(1, picker.SecondStep);
        Assert.False(picker.Use12Hours);
        Assert.False(picker.IsDropDownOpen);
        Assert.Equal(TextBoxSize.MD, picker.Size);
        Assert.Equal(TextBoxVariant.Outline, picker.Variant);

        var today = DateTime.Today;
        Assert.Equal(today.Year, picker.DisplayMonth.Year);
        Assert.Equal(today.Month, picker.DisplayMonth.Month);

        Assert.Equal(string.Empty, picker.DisplayText);
        Assert.Null(picker.CommittedDateTime);
        Assert.True(picker.EffectiveIsEnabled);
        Assert.Null(picker.SelectedDate);
        Assert.Null(picker.SelectedTime);
    }

    #endregion

    #region DisplayText / 分解属性

    [AvaloniaFact]
    public void DisplayText_Combines_Date_And_Time()
    {
        var picker = new AvDateTimePicker { SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0) };
        Assert.Equal("2026-08-12 14:30", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_With_Seconds_Format()
    {
        var picker = new AvDateTimePicker
        {
            TimeFormat = "HH:mm:ss",
            SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 5),
        };
        Assert.Equal("2026-08-12 14:30:05", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Follows_DateFormat_Change()
    {
        var picker = new AvDateTimePicker
        {
            DateFormat = "yyyy/MM/dd",
            SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0),
        };
        Assert.Equal("2026/08/12 14:30", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Empty_When_No_Selection()
    {
        var picker = new AvDateTimePicker();
        Assert.Equal(string.Empty, picker.DisplayText);
    }

    [AvaloniaFact]
    public void SelectedDate_And_SelectedTime_Are_Derived()
    {
        var picker = new AvDateTimePicker { SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 45) };

        Assert.Equal(new DateTime(2026, 8, 12), picker.SelectedDate);
        Assert.Equal(new TimeSpan(14, 30, 45), picker.SelectedTime);
    }

    #endregion

    #region 事件

    [AvaloniaFact]
    public void SelectedDateTimeChanged_Raised_With_Old_And_New()
    {
        var picker = new AvDateTimePicker();
        DateTimeChangedEventArgs? captured = null;
        picker.SelectedDateTimeChanged += (_, e) => captured = e;

        picker.SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldDateTime);
        Assert.Equal(new DateTime(2026, 8, 12, 14, 30, 0), captured.NewDateTime);
    }

    [AvaloniaFact]
    public void DateTimeSelected_Raised_On_CloseDropDown()
    {
        var picker = new AvDateTimePicker { SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0) };
        picker.OpenDropDown();

        DateTimeChangedEventArgs? captured = null;
        picker.DateTimeSelected += (_, e) => captured = e;

        picker.CloseDropDown();

        Assert.NotNull(captured);
        Assert.Equal(new DateTime(2026, 8, 12, 14, 30, 0), captured!.NewDateTime);
    }

    [AvaloniaFact]
    public void DateTimeSelected_OldDateTime_Is_Last_Committed_Value()
    {
        // 缺陷记录：CloseDropDown 在 SetCurrentValue(IsDropDownOpenProperty, false) 之后读取
        // _committedDateTimeCache（此时已被 OnIsDropDownOpenChanged 更新为当前值），
        // 导致 OldDateTime == NewDateTime（AvDateTimePicker.Interaction.cs CloseDropDown）→ 保留失败测试。
        var picker = new AvDateTimePicker { SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0) };
        picker.OpenDropDown();

        DateTimeChangedEventArgs? captured = null;
        picker.DateTimeSelected += (_, e) => captured = e;

        picker.CloseDropDown();

        Assert.NotNull(captured);
        Assert.Null(captured!.OldDateTime); // 打开面板前 CommittedDateTime 为 null
    }

    [AvaloniaFact]
    public void DropDownOpened_And_Closed_Raised()
    {
        var picker = new AvDateTimePicker();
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
    public void CommittedDateTime_Updated_On_DropDown_Close()
    {
        var picker = new AvDateTimePicker { SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0) };
        Assert.Null(picker.CommittedDateTime);

        picker.OpenDropDown();
        picker.CloseDropDown();

        Assert.Equal(new DateTime(2026, 8, 12, 14, 30, 0), picker.CommittedDateTime);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void Readonly_PseudoClass_Always_Present()
    {
        var picker = new AvDateTimePicker();
        Assert.Contains(":readonly", picker.Classes);
    }

    [AvaloniaFact]
    public void Use12Hours_Updates_PseudoClass()
    {
        var picker = new AvDateTimePicker();
        Assert.DoesNotContain(":use-12-hours", picker.Classes);

        picker.Use12Hours = true;
        Assert.Contains(":use-12-hours", picker.Classes);
    }

    [AvaloniaFact]
    public void ShowSeconds_PseudoClass_Updates_When_TimeFormat_Changes()
    {
        // 缺陷记录：TimeFormatProperty.Changed 只调用 RefreshDisplayText（AvDateTimePicker.cs），
        // 未调用 UpdatePseudoClasses → ":show-seconds" 不随 TimeFormat 更新 → 保留失败测试。
        var picker = new AvDateTimePicker();
        Assert.DoesNotContain(":show-seconds", picker.Classes);

        picker.TimeFormat = "HH:mm:ss";

        Assert.Contains(":show-seconds", picker.Classes);
    }

    [AvaloniaFact]
    public void SelectedDateTime_Updates_Empty_HasValue_PseudoClasses()
    {
        var picker = new AvDateTimePicker();
        Assert.Contains(":empty", picker.Classes);
        Assert.DoesNotContain(":has-value", picker.Classes);

        picker.SelectedDateTime = new DateTime(2026, 8, 12, 14, 30, 0);
        Assert.DoesNotContain(":empty", picker.Classes);
        Assert.Contains(":has-value", picker.Classes);
    }

    [AvaloniaFact]
    public void EffectiveIsEnabled_False_When_Disabled()
    {
        var picker = new AvDateTimePicker { IsEnabled = false };
        Assert.False(picker.EffectiveIsEnabled);
        Assert.Contains(":disabled", picker.Classes);
    }

    #endregion
}
