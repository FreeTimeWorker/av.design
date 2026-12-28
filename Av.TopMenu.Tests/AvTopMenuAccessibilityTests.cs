using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.NavMenu.Models;
using Av.TopMenu.Controls;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenu 无障碍名称/选中与展开状态及键盘导航测试（M15）。
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuAccessibilityTests
{
    private static void RaiseKey(AvTopMenu menu, Key key)
    {
        menu.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            Source = menu,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Menu_And_Items_Expose_Name_And_Selected_Expand_Disabled_State()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("home", "首页"),
            new NavMenuItem("products", "产品", new[]
            {
                new NavMenuItem("item-a", "产品A"),
            }),
            new NavMenuItem("disabled", "禁用项") { IsDisabled = true },
        };
        var fixture = new TopMenuFixture(items);

        Assert.Equal("顶部导航", AutomationProperties.GetName(fixture.Menu));
        Assert.Equal("首页", AutomationProperties.GetName(fixture.Item("home")));
        Assert.Equal("未选中", AutomationProperties.GetItemStatus(fixture.Item("home")));
        Assert.Equal("未选中，已折叠", AutomationProperties.GetItemStatus(fixture.Item("products")));
        Assert.Contains("已禁用", AutomationProperties.GetItemStatus(fixture.Item("disabled")));

        fixture.Menu.SelectedKey = "home";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("已选中", AutomationProperties.GetItemStatus(fixture.Item("home")));
    }

    [AvaloniaFact]
    public void Keyboard_Right_Moves_Focus_And_Enter_Selects_Root()
    {
        var fixture = new TopMenuFixture(TestTopMenuData.BuildThreeLevel());
        fixture.Menu.Focusable = true;
        foreach (var key in new[] { "home", "products", "about" })
        {
            fixture.Item(key).Focusable = true;
        }
        var window = new Avalonia.Controls.Window { Width = 820, Height = 60, Content = fixture.Root };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.True(fixture.Menu.Focus(), "测试前置：TopMenu 应可获得焦点");
            Dispatcher.UIThread.RunJobs();
            Assert.Same(fixture.Item("home"), window.FocusManager?.GetFocusedElement());

            RaiseKey(fixture.Menu, Key.Right); // 根焦点移到「产品」
            Assert.Same(fixture.Item("products"), window.FocusManager?.GetFocusedElement());
            RaiseKey(fixture.Menu, Key.Left);  // 回到「首页」
            Assert.Same(fixture.Item("home"), window.FocusManager?.GetFocusedElement());

            RaiseKey(fixture.Menu, Key.Enter); // 选中叶子根项
            Assert.Equal("home", fixture.Menu.SelectedKey);
            Assert.Equal("已选中", AutomationProperties.GetItemStatus(fixture.Item("home")));
        }
        finally { window.Close(); }
    }
}
