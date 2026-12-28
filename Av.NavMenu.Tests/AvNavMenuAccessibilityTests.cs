using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Av.NavMenu.Controls;
using Av.NavMenu.Models;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenu 无障碍名称/选中与展开状态及键盘导航测试（M15）。
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuAccessibilityTests
{
    [AvaloniaFact]
    public void Menu_And_Items_Expose_Name_And_Selected_Expand_Disabled_State()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("dashboard", "仪表盘"),
            new NavMenuItem("settings", "系统设置", new[]
            {
                new NavMenuItem("profile", "个人资料"),
            }),
            new NavMenuItem("disabled", "禁用项") { IsDisabled = true },
        };
        var fixture = new NavMenuFixture(items);

        Assert.Equal("导航菜单", AutomationProperties.GetName(fixture.Menu));
        Assert.Equal("仪表盘", AutomationProperties.GetName(fixture.Item("dashboard")));
        Assert.Equal("系统设置", AutomationProperties.GetName(fixture.Item("settings")));
        Assert.Equal("未选中，已折叠", AutomationProperties.GetItemStatus(fixture.Item("settings")));
        Assert.Contains("已禁用", AutomationProperties.GetItemStatus(fixture.Item("disabled")));

        fixture.Click(fixture.Item("settings"));
        Assert.Equal("未选中，已展开", AutomationProperties.GetItemStatus(fixture.Item("settings")));

        fixture.Click(fixture.Item("dashboard"));
        Assert.Equal("已选中", AutomationProperties.GetItemStatus(fixture.Item("dashboard")));
        Assert.Equal("未选中，已展开", AutomationProperties.GetItemStatus(fixture.Item("settings")));
    }

    [AvaloniaFact]
    public void Keyboard_Down_Right_And_Enter_Navigates_And_Expands()
    {
        var fixture = new NavMenuFixture(TestMenuData.BuildThreeLevel());

        fixture.PressKey(Key.Down);  // 仪表盘
        fixture.PressKey(Key.Down);  // 系统设置
        fixture.PressKey(Key.Right); // 展开
        Assert.Contains("settings", fixture.Menu.OpenKeys!);
        Assert.Contains("已展开", AutomationProperties.GetItemStatus(fixture.Item("settings")));

        fixture.PressKey(Key.Enter); // Enter 选中当前项
        Assert.Equal("settings", fixture.Menu.SelectedKey);
        Assert.Contains("已选中", AutomationProperties.GetItemStatus(fixture.Item("settings")));
    }
}
