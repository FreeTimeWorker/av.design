using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Alert.Controls;
using Av.Alert.Enums;
using Xunit;

namespace Av.Alert.Tests;

/// <summary>AvAlert/AvResult 名称、类型状态、角色与关闭按钮命名测试（M16）。</summary>
[Collection("Avalonia")]
public class AlertAccessibilityTests
{
    [AvaloniaFact]
    public void Alert_Exposes_Name_HelpText_Type_State_And_Role()
    {
        var alert = new AvAlert
        {
            Title = "保存失败",
            Description = "请检查表单后重试",
            Type = AlertType.Error,
        };
        Assert.Equal("保存失败", AutomationProperties.GetName(alert));
        Assert.Equal("请检查表单后重试", AutomationProperties.GetHelpText(alert));
        Assert.Equal("错误", AutomationProperties.GetItemStatus(alert));
        Assert.Equal(AutomationControlType.Pane, AutomationProperties.GetControlTypeOverride(alert));
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(alert));

        alert.Type = AlertType.Warning;
        Assert.Equal("警告", AutomationProperties.GetItemStatus(alert));
        alert.Title = "请确认";
        Assert.Equal("请确认", AutomationProperties.GetName(alert));

        AutomationProperties.SetName(alert, "自定义提示");
        alert.Title = "再次修改";
        Assert.Equal("自定义提示", AutomationProperties.GetName(alert));

        var descriptionOnly = new AvAlert { Description = "仅描述" };
        Assert.Equal("仅描述", AutomationProperties.GetName(descriptionOnly));
    }

    [AvaloniaFact]
    public void Result_Exposes_Title_Description_And_Status()
    {
        var result = new AvResult
        {
            Title = "支付成功",
            Description = "订单已完成",
            Status = ResultStatus.Success,
        };
        Assert.Equal("支付成功", AutomationProperties.GetName(result));
        Assert.Equal("订单已完成", AutomationProperties.GetHelpText(result));
        Assert.Equal("成功", AutomationProperties.GetItemStatus(result));
        Assert.Equal(AutomationControlType.Pane, AutomationProperties.GetControlTypeOverride(result));

        result.Status = ResultStatus.NotFound404;
        Assert.Equal("页面不存在", AutomationProperties.GetItemStatus(result));
    }

    [AvaloniaFact]
    public void Alert_Close_Button_Is_Named()
    {
        var alert = new AvAlert { Title = "提示", Closable = true };
        Button? closeButton = null;
        alert.Template = new FuncControlTemplate<AvAlert>((_, scope) =>
        {
            closeButton = new Button { Name = "PART_CloseButton" };
            scope.Register("PART_CloseButton", closeButton);
            return new Border { Child = closeButton };
        });

        var window = new Window { Width = 320, Height = 100, Content = alert };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("关闭提示", AutomationProperties.GetName(closeButton!));
            Assert.Equal("关闭当前提示", AutomationProperties.GetHelpText(closeButton!));
            Assert.True(closeButton!.Focusable);
        }
        finally { window.Close(); }
    }
}
