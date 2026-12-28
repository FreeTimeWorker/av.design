using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Tabs.Controls;
using Av.Tabs.Models;
using Xunit;

namespace Av.Tabs.Tests;

/// <summary>
/// AvTabs 标签项名称/选中与禁用状态、关闭/添加按钮名称及键盘切换测试（M15）。
/// </summary>
[Collection("Avalonia")]
public class AvTabsAccessibilityTests
{
    [AvaloniaFact]
    public void Tab_Item_Exposes_Name_And_Selected_Disabled_State()
    {
        var (tabs, window) = TabsTestHost.Host(t => t.SelectedIndex = 0, new[] { "A", "B" });
        try
        {
            Assert.Equal("标签页", AutomationProperties.GetName(tabs));
            var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
            var item1 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
            Assert.Equal("A", AutomationProperties.GetName(item0));
            Assert.Equal("已选中", AutomationProperties.GetItemStatus(item0));
            Assert.Equal("B", AutomationProperties.GetName(item1));
            Assert.Equal("未选中", AutomationProperties.GetItemStatus(item1));

            item1.IsDisabled = true;
            Assert.Equal("未选中，已禁用", AutomationProperties.GetItemStatus(item1));

            item0.Header = "首页";
            Assert.Equal("首页", AutomationProperties.GetName(item0));

            AutomationProperties.SetName(item0, "自定义标签");
            item0.Header = "新标题";
            Assert.Equal("自定义标签", AutomationProperties.GetName(item0));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Arrow_Key_Switches_Selection_And_Updates_State()
    {
        var (tabs, window) = TabsTestHost.Host(t => t.SelectedIndex = 0, new[] { "A", "B", "C" });
        try
        {
            var item0 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(0));
            var item1 = Assert.IsType<AvTabItem>(tabs.ContainerFromIndex(1));
            Assert.Equal("已选中", AutomationProperties.GetItemStatus(item0));

            TabsTestHost.RaiseKeyDown(tabs, Key.Right);
            Assert.Equal(1, tabs.SelectedIndex);
            Assert.Equal("未选中", AutomationProperties.GetItemStatus(item0));
            Assert.Equal("已选中", AutomationProperties.GetItemStatus(item1));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Add_And_Close_Buttons_Expose_Names()
    {
        var (tabs, window) = TabsTestHost.Host(t => t.AddButton = true, new[] { "A" });
        try
        {
            var addButton = window.GetVisualDescendants().OfType<Button>()
                .First(b => b.Name == TabsParts.AddButton);
            Assert.Equal("添加标签页", AutomationProperties.GetName(addButton));
            Assert.Equal("添加新标签页", AutomationProperties.GetHelpText(addButton));
        }
        finally { window.Close(); }

        var item = new AvTabItem { Header = "首页" };
        Button? closeButton = null;
        item.Template = new Avalonia.Controls.Templates.FuncControlTemplate<AvTabItem>((_, scope) =>
        {
            closeButton = new Button { Name = TabItemParts.CloseButton };
            scope.Register(TabItemParts.CloseButton, closeButton);
            var root = new Grid();
            root.Children.Add(closeButton);
            return root;
        });
        var closeWindow = new Window { Width = 200, Height = 80, Content = item };
        closeWindow.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("关闭 首页", AutomationProperties.GetName(closeButton!));
            Assert.Equal("关闭当前标签页", AutomationProperties.GetHelpText(closeButton!));
        }
        finally { closeWindow.Close(); }
    }
}
