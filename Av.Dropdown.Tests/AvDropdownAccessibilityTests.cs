using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Av.Dropdown.Controls;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvDropdown 无障碍名称/展开状态与键盘开合测试（M13）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownAccessibilityTests
{
    [AvaloniaFact]
    public void Automation_Name_Uses_Content_Default_And_Preserves_Explicit()
    {
        var dropdown = new AvDropdown { Content = "更多操作" };
        Assert.Equal("更多操作", AutomationProperties.GetName(dropdown));

        dropdown.Content = new TextBlock { Text = "导出" };
        Assert.Equal("导出", AutomationProperties.GetName(dropdown));

        var plain = new AvDropdown();
        Assert.Equal("下拉菜单", AutomationProperties.GetName(plain));

        var explicitName = new AvDropdown { Content = "更多操作" };
        AutomationProperties.SetName(explicitName, "文件菜单");
        explicitName.Content = "其他操作";
        Assert.Equal("文件菜单", AutomationProperties.GetName(explicitName));
    }

    [AvaloniaFact]
    public void ItemStatus_Reflects_DropDownOpen_And_Preserves_Explicit()
    {
        var dropdown = new AvDropdown();
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(dropdown));

        dropdown.IsDropDownOpen = true;
        Assert.Equal("已展开", AutomationProperties.GetItemStatus(dropdown));

        dropdown.IsDropDownOpen = false;
        Assert.Equal("已折叠", AutomationProperties.GetItemStatus(dropdown));

        var explicitStatus = new AvDropdown();
        AutomationProperties.SetItemStatus(explicitStatus, "自定义状态");
        explicitStatus.IsDropDownOpen = true;
        Assert.Equal("自定义状态", AutomationProperties.GetItemStatus(explicitStatus));
    }

    [AvaloniaFact]
    public void Keyboard_Down_Opens_And_Escape_Closes_Restoring_Focus()
    {
        var dropdown = new AvDropdown
        {
            Content = "菜单",
            ItemsSource = new[] { new TestMenuItem { Header = "项1" } },
        };
        var window = new Window { Width = 320, Height = 240, Content = dropdown };
        TestSupport.AttachDropdownTheme(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            dropdown.Focus();
            Dispatcher.UIThread.RunJobs();

            TestSupport.PressKey(dropdown, Key.Down);
            Assert.True(dropdown.IsDropDownOpen);

            TestSupport.PressKey(dropdown, Key.Escape);
            Assert.False(dropdown.IsDropDownOpen);
            Assert.True(dropdown.IsFocused);
        }
        finally { window.Close(); }
    }
}
