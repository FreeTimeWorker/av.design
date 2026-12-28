using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Headless.XUnit;
using Av.Empty.Controls;
using Xunit;

namespace Av.Empty.Tests;

/// <summary>AvEmpty 可读名称/角色与显式值保留测试（M16）。</summary>
[Collection("Avalonia")]
public class EmptyAccessibilityTests
{
    [AvaloniaFact]
    public void Empty_Exposes_Description_As_Name_And_Role()
    {
        var empty = new AvEmpty { Description = "暂无数据" };
        Assert.Equal("暂无数据", AutomationProperties.GetName(empty));
        Assert.Equal(AutomationControlType.Pane, AutomationProperties.GetControlTypeOverride(empty));

        empty.Description = "没有匹配的结果";
        Assert.Equal("没有匹配的结果", AutomationProperties.GetName(empty));

        var defaultEmpty = new AvEmpty();
        Assert.Equal("暂无数据", AutomationProperties.GetName(defaultEmpty));

        AutomationProperties.SetName(empty, "自定义空状态");
        empty.Description = "再次修改";
        Assert.Equal("自定义空状态", AutomationProperties.GetName(empty));
    }
}
