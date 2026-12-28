using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Tooltip.Controls;
using Xunit;

namespace Av.Tooltip.Tests;

/// <summary>AvTooltipPopup 名称/角色/状态与宿主 HelpText 联动测试（M16）。</summary>
[Collection("Avalonia")]
public class TooltipAccessibilityTests
{
    [AvaloniaFact]
    public void Popup_Exposes_Name_Tooltip_Role_And_Open_State()
    {
        var popup = new AvTooltipPopup { Content = "帮助说明" };
        Assert.Equal("帮助说明", AutomationProperties.GetName(popup));
        Assert.Equal(AutomationControlType.ToolTip, AutomationProperties.GetControlTypeOverride(popup));
        Assert.Equal("已隐藏", AutomationProperties.GetItemStatus(popup));

        popup.IsOpen = true;
        Assert.Equal("已显示", AutomationProperties.GetItemStatus(popup));

        popup.Content = "更新后的说明";
        Assert.Equal("更新后的说明", AutomationProperties.GetName(popup));

        AutomationProperties.SetName(popup, "自定义提示");
        popup.Content = "再次更新";
        Assert.Equal("自定义提示", AutomationProperties.GetName(popup));
    }

    [AvaloniaFact]
    public void Attached_Content_Syncs_Host_HelpText_And_Preserves_Explicit()
    {
        var host = new Button();
        AvTooltip.SetContent(host, "复制内容");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("复制内容", AutomationProperties.GetHelpText(host));

        AvTooltip.SetContent(host, null);
        Dispatcher.UIThread.RunJobs();
        Assert.True(string.IsNullOrEmpty(AutomationProperties.GetHelpText(host)));

        var explicitHost = new Button();
        AutomationProperties.SetHelpText(explicitHost, "已有提示");
        AvTooltip.SetContent(explicitHost, "工具提示");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("已有提示", AutomationProperties.GetHelpText(explicitHost));
    }
}
