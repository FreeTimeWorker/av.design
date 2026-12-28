using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.DatePicker.Controls;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// DatePicker 系列控件无障碍名称/展开状态与键盘路径测试（M13）。
/// </summary>
[Collection("Avalonia")]
public class AvDatePickerAccessibilityTests
{
    private static Window Mount(Control content)
    {
        var window = new Window { Width = 520, Height = 480, Content = content };
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.DatePicker/Themes/Generic.axaml"));
        window.Styles.Add(styles);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void RaiseKey(Control source, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        source.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = modifiers,
            Source = source,
        });
        Dispatcher.UIThread.RunJobs();
    }

    private static T? FindPanelInPopup<T>(Control picker) where T : Control
    {
        var popup = picker.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        if (popup?.Child is null) return null;
        return popup.Child.GetVisualDescendants().OfType<T>().FirstOrDefault()
               ?? popup.Child.GetLogicalDescendants().OfType<T>().FirstOrDefault();
    }

    private static void AssertClosedAndFocusRestored(Control picker)
    {
        Dispatcher.UIThread.RunJobs();
        Assert.True(picker.IsKeyboardFocusWithin, "Esc 关闭后焦点应回到选择框输入区");
    }

    // ---------- AvDatePicker ----------

    [AvaloniaFact]
    public void DatePicker_Automation_Name_HelpText_And_Status()
    {
        var picker = new AvDatePicker { Placeholder = "选择日期" };
        Assert.Equal("选择日期", AutomationProperties.GetName(picker));
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(picker));

        picker.SelectedDate = new DateTime(2026, 1, 2);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("选择日期", AutomationProperties.GetName(picker));
        Assert.Equal("2026-01-02", AutomationProperties.GetHelpText(picker));

        picker.ErrorMessage = "日期必填";
        Assert.Equal("日期必填", AutomationProperties.GetHelpText(picker));

        picker.IsDropDownOpen = true;
        Assert.Equal("已展开", AutomationProperties.GetItemStatus(picker));

        var valueOnly = new AvDatePicker { SelectedDate = new DateTime(2026, 1, 2) };
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("2026-01-02", AutomationProperties.GetName(valueOnly));

        var explicitName = new AvDatePicker { Placeholder = "选择日期" };
        AutomationProperties.SetName(explicitName, "出生日期");
        explicitName.Placeholder = "请选择出生日期";
        Assert.Equal("出生日期", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void DatePicker_Enter_Opens_And_Escape_In_Panel_Closes_With_Focus_Restored()
    {
        var picker = new AvDatePicker();
        var window = Mount(picker);
        try
        {
            var textBox = picker.GetVisualDescendants().OfType<Control>()
                .FirstOrDefault(c => c.Name == "PART_TextBox");
            Assert.NotNull(textBox);
            Assert.True(textBox!.Focus(), "测试前置：内部输入框应能获得焦点");

            RaiseKey(textBox, Key.Enter);
            Assert.True(picker.IsDropDownOpen);

            var calendar = FindPanelInPopup<AvCalendarPanel>(picker);
            Assert.NotNull(calendar);
            RaiseKey(calendar!, Key.Escape);
            Assert.False(picker.IsDropDownOpen);
            AssertClosedAndFocusRestored(picker);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void DatePicker_Calendar_Arrow_Moves_And_Enter_Selects_Date()
    {
        var picker = new AvDatePicker { SelectedDate = new DateTime(2026, 1, 2) };
        var window = Mount(picker);
        try
        {
            picker.OpenDropDown();
            Dispatcher.UIThread.RunJobs();
            var calendar = FindPanelInPopup<AvCalendarPanel>(picker);
            Assert.NotNull(calendar);

            RaiseKey(calendar!, Key.Down);
            RaiseKey(calendar!, Key.Enter);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new DateTime(2026, 1, 9), picker.SelectedDate);
        }
        finally { window.Close(); }
    }

    // ---------- AvDateRangePicker ----------

    [AvaloniaFact]
    public void DateRangePicker_Automation_Name_HelpText_And_Status()
    {
        var picker = new AvDateRangePicker { Placeholder = "选择日期范围" };
        Assert.Equal("选择日期范围", AutomationProperties.GetName(picker));
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(picker));

        picker.StartDate = new DateTime(2026, 1, 1);
        picker.EndDate = new DateTime(2026, 1, 5);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("选择日期范围", AutomationProperties.GetName(picker));
        Assert.Equal("2026-01-01 ~ 2026-01-05", AutomationProperties.GetHelpText(picker));

        picker.IsDropDownOpen = true;
        Assert.Equal("已展开", AutomationProperties.GetItemStatus(picker));

        var explicitName = new AvDateRangePicker { Placeholder = "选择日期范围" };
        AutomationProperties.SetName(explicitName, "活动日期");
        explicitName.Placeholder = "请选择活动日期";
        Assert.Equal("活动日期", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void DateRangePicker_Enter_Opens_And_Escape_In_Calendar_Closes()
    {
        var picker = new AvDateRangePicker();
        var window = Mount(picker);
        try
        {
            RaiseKey(picker, Key.Enter);
            Assert.True(picker.IsDropDownOpen);

            var calendar = FindPanelInPopup<AvCalendarPanel>(picker);
            Assert.NotNull(calendar);
            RaiseKey(calendar!, Key.Escape);
            Assert.False(picker.IsDropDownOpen);
            AssertClosedAndFocusRestored(picker);
        }
        finally { window.Close(); }
    }

    // ---------- AvDateTimePicker ----------

    [AvaloniaFact]
    public void DateTimePicker_Automation_Name_HelpText_And_Status()
    {
        var picker = new AvDateTimePicker { Placeholder = "选择日期时间" };
        Assert.Equal("选择日期时间", AutomationProperties.GetName(picker));
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(picker));

        picker.SelectedDateTime = new DateTime(2026, 1, 2, 9, 30, 0);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("选择日期时间", AutomationProperties.GetName(picker));
        Assert.Equal("2026-01-02 09:30", AutomationProperties.GetHelpText(picker));

        picker.IsDropDownOpen = true;
        Assert.Equal("已展开", AutomationProperties.GetItemStatus(picker));

        var explicitName = new AvDateTimePicker { Placeholder = "选择日期时间" };
        AutomationProperties.SetName(explicitName, "预约时间");
        explicitName.Placeholder = "请选择预约时间";
        Assert.Equal("预约时间", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void DateTimePicker_Escape_In_Panel_Closes()
    {
        var picker = new AvDateTimePicker();
        var window = Mount(picker);
        try
        {
            picker.OpenDropDown();
            Dispatcher.UIThread.RunJobs();
            Assert.True(picker.IsDropDownOpen);

            var calendar = FindPanelInPopup<AvCalendarPanel>(picker);
            Assert.NotNull(calendar);
            RaiseKey(calendar!, Key.Escape);
            Assert.False(picker.IsDropDownOpen);
            AssertClosedAndFocusRestored(picker);
        }
        finally { window.Close(); }
    }

    // ---------- AvTimePicker ----------

    [AvaloniaFact]
    public void TimePicker_Automation_Name_HelpText_And_Status()
    {
        var picker = new AvTimePicker { Placeholder = "选择时间" };
        Assert.Equal("选择时间", AutomationProperties.GetName(picker));
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(picker));

        picker.SelectedTime = new TimeSpan(9, 30, 0);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("选择时间", AutomationProperties.GetName(picker));
        Assert.Equal("09:30", AutomationProperties.GetHelpText(picker));

        picker.IsDropDownOpen = true;
        Assert.Equal("已展开", AutomationProperties.GetItemStatus(picker));

        var explicitName = new AvTimePicker { Placeholder = "选择时间" };
        AutomationProperties.SetName(explicitName, "提醒时间");
        explicitName.Placeholder = "请选择提醒时间";
        Assert.Equal("提醒时间", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void TimePicker_Escape_In_Panel_Closes()
    {
        var picker = new AvTimePicker();
        var window = Mount(picker);
        try
        {
            picker.OpenDropDown();
            Dispatcher.UIThread.RunJobs();
            Assert.True(picker.IsDropDownOpen);

            var timePanel = FindPanelInPopup<AvTimePanel>(picker);
            Assert.NotNull(timePanel);
            RaiseKey(timePanel!, Key.Escape);
            Assert.False(picker.IsDropDownOpen);
            AssertClosedAndFocusRestored(picker);
        }
        finally { window.Close(); }
    }
}
