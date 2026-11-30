using Av.Progress.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>
/// AvProgress.Percent 派生属性计算契约测试。
/// <para>详细规格：<c>Av.Progress.md</c> §11.1 —— <c>Percent = Max > 0 ? Clamp(Value / Max * 100, 0, 100) : 0</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvProgressPercentTests
{
    [AvaloniaFact]
    public void Percent_Is_50_When_Value_50_Max_100()
    {
        var p = new AvProgress { Value = 50 };
        Assert.Equal(50d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Percent_Is_100_When_Value_Equals_Max()
    {
        var p = new AvProgress { Value = 100, Max = 100 };
        Assert.Equal(100d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Percent_Clamps_To_100_When_Value_Exceeds_Max()
    {
        var p = new AvProgress { Value = 150, Max = 100 };
        Assert.Equal(100d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Percent_Clamps_To_0_When_Value_Negative()
    {
        var p = new AvProgress { Value = -20, Max = 100 };
        Assert.Equal(0d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Percent_Is_0_When_Max_Is_Zero_No_Division_By_Zero()
    {
        var p = new AvProgress { Value = 50, Max = 0 };
        Assert.Equal(0d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Percent_Is_0_When_Max_Is_Negative()
    {
        var p = new AvProgress { Value = 50, Max = -10 };
        Assert.Equal(0d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Percent_Is_50_When_Value_100_Max_200()
    {
        var p = new AvProgress { Value = 100, Max = 200 };
        Assert.Equal(50d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Value_Change_Updates_Percent()
    {
        var p = new AvProgress();
        Assert.Equal(0d, p.Percent, 6);

        p.Value = 25;
        Assert.Equal(25d, p.Percent, 6);

        p.Value = 75;
        Assert.Equal(75d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Max_Change_Updates_Percent()
    {
        var p = new AvProgress { Value = 100, Max = 200 };
        Assert.Equal(50d, p.Percent, 6);

        p.Max = 400;
        Assert.Equal(25d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Max_Change_To_Zero_Forces_Percent_Zero()
    {
        var p = new AvProgress { Value = 50, Max = 100 };
        Assert.Equal(50d, p.Percent, 6);

        p.Max = 0;
        Assert.Equal(0d, p.Percent, 6);
    }

    [AvaloniaFact]
    public void Value_Change_Updates_PercentText_Along_With_Percent()
    {
        var p = new AvProgress();
        Assert.Equal("0%", p.PercentText);

        p.Value = 50;
        Assert.Equal("50%", p.PercentText);
    }
}
