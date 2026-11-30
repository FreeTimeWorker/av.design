using Av.Progress.Controls;
using Av.Progress.Enums;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>
/// AvProgress 属性默认值契约测试。
/// <para>详细规格：<c>Av.Progress.md</c> §2.1 / §2.2 / §15 用例 1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvProgressPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Value_Default_Is_Zero()
    {
        var p = new AvProgress();
        Assert.Equal(0d, p.Value);
    }

    [AvaloniaFact]
    public void Max_Default_Is_Hundred()
    {
        var p = new AvProgress();
        Assert.Equal(100d, p.Max);
    }

    [AvaloniaFact]
    public void Type_Default_Is_Line()
    {
        var p = new AvProgress();
        Assert.Equal(ProgressType.Line, p.Type);
    }

    [AvaloniaFact]
    public void Size_Default_Is_MD()
    {
        var p = new AvProgress();
        Assert.Equal(ProgressSize.MD, p.Size);
    }

    [AvaloniaFact]
    public void Status_Default_Is_Active()
    {
        var p = new AvProgress();
        Assert.Equal(ProgressStatus.Active, p.Status);
    }

    [AvaloniaFact]
    public void ShowText_Default_Is_True()
    {
        var p = new AvProgress();
        Assert.True(p.ShowText);
    }

    [AvaloniaFact]
    public void Format_Default_Is_Null()
    {
        var p = new AvProgress();
        Assert.Null(p.Format);
    }

    [AvaloniaFact]
    public void StrokeWidth_Default_Is_Six()
    {
        var p = new AvProgress();
        Assert.Equal(6d, p.StrokeWidth);
    }

    [AvaloniaFact]
    public void Percent_Default_Is_Zero()
    {
        var p = new AvProgress();
        Assert.Equal(0d, p.Percent);
    }

    [AvaloniaFact]
    public void PercentText_Default_Is_ZeroPercent()
    {
        var p = new AvProgress();
        Assert.Equal("0%", p.PercentText);
    }
}
