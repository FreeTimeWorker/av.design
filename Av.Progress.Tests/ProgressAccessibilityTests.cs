using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Headless.XUnit;
using Av.Progress.Controls;
using Av.Progress.Enums;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>AvProgress 进度值、状态与角色无障碍测试（M16）。</summary>
[Collection("Avalonia")]
public class ProgressAccessibilityTests
{
    [AvaloniaFact]
    public void Progress_Exposes_Percent_Text_Status_And_Role()
    {
        var progress = new AvProgress { Value = 30, Max = 100 };
        Assert.Equal("进度条", AutomationProperties.GetName(progress));
        Assert.Equal("30%", AutomationProperties.GetItemStatus(progress));
        Assert.Equal("进行中", AutomationProperties.GetHelpText(progress));
        Assert.Equal(AutomationControlType.ProgressBar, AutomationProperties.GetControlTypeOverride(progress));

        progress.Value = 75;
        Assert.Equal("75%", AutomationProperties.GetItemStatus(progress));

        progress.Status = ProgressStatus.Success;
        Assert.Equal("已完成", AutomationProperties.GetHelpText(progress));

        progress.Status = ProgressStatus.Error;
        Assert.Equal("出错", AutomationProperties.GetHelpText(progress));
    }

    [AvaloniaFact]
    public void Progress_Preserves_Explicit_Name_And_Status()
    {
        var progress = new AvProgress { Value = 10 };
        AutomationProperties.SetName(progress, "上传进度");
        AutomationProperties.SetItemStatus(progress, "自定义状态");

        progress.Value = 80;
        progress.Status = ProgressStatus.Warning;

        Assert.Equal("上传进度", AutomationProperties.GetName(progress));
        Assert.Equal("自定义状态", AutomationProperties.GetItemStatus(progress));
        Assert.Equal("警告", AutomationProperties.GetHelpText(progress));
    }
}
