using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Notification.Controls;
using Av.Notification.Enums;
using Xunit;

namespace Av.Notification.Tests;

/// <summary>AvNotification 名称/正文提示/类型状态/LiveSetting 与关闭按钮命名测试（M16）。</summary>
[Collection("Avalonia")]
public class NotificationAccessibilityTests
{
    [AvaloniaFact]
    public void Notification_Exposes_Name_HelpText_Type_State_And_LiveSetting()
    {
        var n = new AvNotification { Title = "系统更新", Message = "有新版本可用" };
        Assert.Equal("系统更新", AutomationProperties.GetName(n));
        Assert.Equal("有新版本可用", AutomationProperties.GetHelpText(n));
        Assert.Equal("信息", AutomationProperties.GetItemStatus(n));
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(n));
        Assert.Equal(AutomationControlType.Text, AutomationProperties.GetControlTypeOverride(n));

        n.Type = NotificationType.Warning;
        Assert.Equal("警告", AutomationProperties.GetItemStatus(n));
        n.Title = "系统告警";
        Assert.Equal("系统告警", AutomationProperties.GetName(n));

        AutomationProperties.SetName(n, "自定义通知");
        n.Title = "再次更新";
        Assert.Equal("自定义通知", AutomationProperties.GetName(n));

        var messageOnly = new AvNotification { Message = "仅正文" };
        Assert.Equal("仅正文", AutomationProperties.GetName(messageOnly));
    }

    [AvaloniaFact]
    public void Close_Button_Is_Named()
    {
        var n = new AvNotification { Title = "提示" };
        Button? closeButton = null;
        n.Template = new FuncControlTemplate<AvNotification>((_, scope) =>
        {
            closeButton = new Button { Name = "PART_CloseButton" };
            scope.Register("PART_CloseButton", closeButton);
            return new Border { Child = closeButton };
        });

        var window = new Window { Width = 320, Height = 120, Content = n };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("关闭通知", AutomationProperties.GetName(closeButton!));
            Assert.Equal("关闭当前通知", AutomationProperties.GetHelpText(closeButton!));
            Assert.True(closeButton!.Focusable);
        }
        finally { window.Close(); }
    }
}
