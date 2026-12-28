using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Av.Breadcrumb.Controls;
using Av.Breadcrumb.Models;
using Xunit;

namespace Av.Breadcrumb.Tests;

/// <summary>
/// AvBreadcrumb 根名称、项名称/当前与禁用状态及 Enter 触发测试（M15）。
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbAccessibilityTests
{
    [AvaloniaFact]
    public void Breadcrumb_And_Items_Expose_Name_Current_And_Disabled_State()
    {
        var bc = new AvBreadcrumb
        {
            ItemsSource = new List<BreadcrumbItem>
            {
                new() { Text = "首页" },
                new() { Text = "禁用项", IsDisabled = true },
                new() { Text = "当前页", IsCurrent = true },
            },
        };
        var window = TestSupport.Mount(bc);
        try
        {
            Assert.Equal("面包屑导航", AutomationProperties.GetName(bc));
            var items = window.GetVisualDescendants().OfType<AvBreadcrumbItem>().ToList();
            Assert.Equal(3, items.Count);

            Assert.Equal("首页", AutomationProperties.GetName(items[0]));
            Assert.Equal("禁用项", AutomationProperties.GetName(items[1]));
            Assert.Equal("已禁用", AutomationProperties.GetItemStatus(items[1]));
            Assert.Equal("当前页", AutomationProperties.GetName(items[2]));
            Assert.Equal("current", AutomationProperties.GetItemStatus(items[2]));
            Assert.True(items[0].Focusable);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Clickable_Item_Is_Activated_By_Enter()
    {
        var clicked = 0;
        var bc = new AvBreadcrumb
        {
            ItemsSource = new List<string> { "首页", "分类", "详情" },
        };
        bc.ItemClicked += (_, _) => clicked++;
        var window = TestSupport.Mount(bc);
        try
        {
            var items = window.GetVisualDescendants().OfType<AvBreadcrumbItem>().ToList();
            Assert.True(items[0].Focusable);
            TestSupport.PressKey(items[0], Key.Enter);
            Assert.Equal(1, clicked);
        }
        finally { window.Close(); }
    }
}
