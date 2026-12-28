using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Headless.XUnit;
using Av.Skeleton.Controls;
using Xunit;

namespace Av.Skeleton.Tests;

/// <summary>AvSkeleton 加载状态与名称/角色测试（M16）。</summary>
[Collection("Avalonia")]
public class SkeletonAccessibilityTests
{
    [AvaloniaFact]
    public void Skeleton_Exposes_Loading_State_And_Updates_When_Loaded()
    {
        var skeleton = new AvSkeleton();
        Assert.Equal("内容加载中", AutomationProperties.GetName(skeleton));
        Assert.Equal("加载中", AutomationProperties.GetItemStatus(skeleton));
        Assert.Equal(AutomationControlType.Pane, AutomationProperties.GetControlTypeOverride(skeleton));

        skeleton.IsLoading = false;
        Assert.Equal("内容加载完成", AutomationProperties.GetName(skeleton));
        Assert.Equal("已加载完成", AutomationProperties.GetItemStatus(skeleton));
    }

    [AvaloniaFact]
    public void Skeleton_Preserves_Explicit_Name()
    {
        var skeleton = new AvSkeleton();
        AutomationProperties.SetName(skeleton, "列表占位");
        skeleton.IsLoading = false;
        Assert.Equal("列表占位", AutomationProperties.GetName(skeleton));
    }
}
