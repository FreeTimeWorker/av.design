using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Av.Card.Controls;
using Xunit;

namespace Av.Card.Tests;

/// <summary>
/// AvCard 无障碍状态测试（Av.Card.md §12）：头部名称与折叠状态播报（HelpText / ItemStatus）。
/// </summary>
[Collection("Avalonia")]
public class AvCardAutomationTests
{
    [AvaloniaFact]
    public void Header_Automation_Name_Is_Header_Text()
    {
        var (_, _, parts) = CardTestHost.Host(c => c.Header = "订单概览");
        Assert.Equal("订单概览", AutomationProperties.GetName(parts.Header));
    }

    [AvaloniaFact]
    public void Collapse_State_Announced_When_Collapsible()
    {
        // Av.Card.md §12.2：IsCollapsible=true 时头部播报折叠状态
        var (card, _, parts) = CardTestHost.Host(c => { c.IsCollapsible = true; c.IsCollapsed = false; });
        Assert.Equal("已展开，按 Enter 折叠", AutomationProperties.GetHelpText(parts.Header));
        Assert.Equal("expanded", AutomationProperties.GetItemStatus(parts.Header));

        card.IsCollapsed = true;
        Assert.Equal("已折叠，按 Enter 展开", AutomationProperties.GetHelpText(parts.Header));
        Assert.Equal("collapsed", AutomationProperties.GetItemStatus(parts.Header));

        card.IsCollapsible = false;
        Assert.Null(AutomationProperties.GetHelpText(parts.Header));
        Assert.Null(AutomationProperties.GetItemStatus(parts.Header));
    }
}
