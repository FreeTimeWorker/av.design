using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;
using Xunit;

namespace Av.Toast.Tests;

/// <summary>AvToastItem/AvToastHost 可读名称、类型状态、LiveSetting 与关闭按钮命名测试（M16）。</summary>
[Collection("Avalonia")]
public class ToastAccessibilityTests
{
    [AvaloniaFact]
    public void ToastItem_And_Host_Expose_Name_Type_State_And_LiveSetting()
    {
        var item = new AvToastItem { Message = "保存成功", Type = ToastType.Success };
        Assert.Equal("保存成功", AutomationProperties.GetName(item));
        Assert.Equal("成功", AutomationProperties.GetItemStatus(item));
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(item));
        Assert.Equal(AutomationControlType.Text, AutomationProperties.GetControlTypeOverride(item));

        item.Message = "网络异常";
        item.Type = ToastType.Error;
        Assert.Equal("网络异常", AutomationProperties.GetName(item));
        Assert.Equal("错误", AutomationProperties.GetItemStatus(item));

        AutomationProperties.SetName(item, "自定义提示");
        item.Message = "其他消息";
        Assert.Equal("自定义提示", AutomationProperties.GetName(item));

        var host = new AvToastHost();
        Assert.Equal("提示消息", AutomationProperties.GetName(host));
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(host));
    }

    [AvaloniaFact]
    public void ToastItem_Close_Button_Is_Named()
    {
        var item = new AvToastItem { Message = "待关闭" };
        Button? closeButton = null;
        item.Template = new FuncControlTemplate<AvToastItem>((_, scope) =>
        {
            closeButton = new Button { Name = "PART_CloseButton" };
            scope.Register("PART_CloseButton", closeButton);
            return new Border { Child = closeButton };
        });

        var window = new Window { Width = 300, Height = 120, Content = item };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("关闭提示", AutomationProperties.GetName(closeButton!));
            Assert.Equal("关闭此提示", AutomationProperties.GetHelpText(closeButton!));
            Assert.True(closeButton!.Focusable);
        }
        finally { window.Close(); }
    }
}
