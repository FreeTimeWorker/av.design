using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Headless.XUnit;
using Av.Loading.Controls;
using Xunit;

namespace Av.Loading.Tests;

/// <summary>AvLoading 与 AvLoadingOverlay 忙碌状态/名称/角色测试（M16）。</summary>
[Collection("Avalonia")]
public class LoadingAccessibilityTests
{
    [AvaloniaFact]
    public void Loading_Exposes_Busy_State_And_Updates_When_Stopped()
    {
        var loading = new AvLoading();
        Assert.Equal("加载中", AutomationProperties.GetName(loading));
        Assert.Equal("加载中", AutomationProperties.GetItemStatus(loading));
        Assert.Equal(AutomationControlType.ProgressBar, AutomationProperties.GetControlTypeOverride(loading));
        Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(loading));

        loading.IsSpinning = false;
        Assert.Equal("加载已停止", AutomationProperties.GetName(loading));
        Assert.Equal("已停止", AutomationProperties.GetItemStatus(loading));

        loading.IsSpinning = true;
        Assert.Equal("加载中", AutomationProperties.GetName(loading));
    }

    [AvaloniaFact]
    public void Loading_Overlay_Uses_Tip_As_Name_And_Exposes_Busy_Role()
    {
        var overlay = new AvLoadingOverlay();
        Assert.Equal("加载中", AutomationProperties.GetName(overlay));
        Assert.Equal("加载中", AutomationProperties.GetItemStatus(overlay));
        Assert.Equal(AutomationControlType.ProgressBar, AutomationProperties.GetControlTypeOverride(overlay));

        overlay.Tip = "正在同步数据";
        Assert.Equal("正在同步数据", AutomationProperties.GetName(overlay));

        AutomationProperties.SetName(overlay, "自定义加载");
        overlay.Tip = "另一条提示";
        Assert.Equal("自定义加载", AutomationProperties.GetName(overlay));
    }
}
