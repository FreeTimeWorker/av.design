using Av.Progress.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>
/// AvProgress.PercentText 派生文本契约测试。
/// <para>详细规格：<c>Av.Progress.md</c> §2.2 / §15 用例 6-7 ——
/// 默认格式 <c>"{0:F0}%"</c>；Format 占位符 <c>{0}</c>=Percent、<c>{1}</c>=Value、<c>{2}</c>=Max；
/// 非法格式串回退默认文本。</para>
/// </summary>
[Collection("Avalonia")]
public class AvProgressPercentTextTests
{
    [AvaloniaFact]
    public void PercentText_Default_Format_Rounds_Percent()
    {
        var p = new AvProgress { Value = 37.5, Max = 100 };
        Assert.Equal("38%", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Default_Format_Truncates()
    {
        var p = new AvProgress { Value = 33.3, Max = 100 };
        Assert.Equal("33%", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Format_Placeholder0_Is_Percent()
    {
        var p = new AvProgress { Value = 50, Max = 100, Format = "{0} / 100" };
        Assert.Equal("50 / 100", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Format_Placeholder1_Is_Value()
    {
        var p = new AvProgress { Value = 3, Max = 10, Format = "{1}/{2}" };
        Assert.Equal("3/10", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Format_Placeholder2_Is_Max()
    {
        var p = new AvProgress { Value = 3, Max = 10, Format = "上限 {2}" };
        Assert.Equal("上限 10", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Format_With_All_Three_Placeholders()
    {
        var p = new AvProgress { Value = 3, Max = 10, Format = "{0}% ({1}/{2})" };
        Assert.Equal("30% (3/10)", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Invalid_Format_Falls_Back_To_Default()
    {
        // "{0:x" 是非法复合格式串（未闭合的格式项），string.Format 抛 FormatException，
        // 组件应捕获并回退默认 "{0:F0}%"。
        var p = new AvProgress { Value = 50, Max = 100, Format = "{0:x" };
        Assert.Equal("50%", p.PercentText);
    }

    [AvaloniaFact]
    public void Format_Change_Updates_Text()
    {
        var p = new AvProgress { Value = 50, Max = 100 };
        Assert.Equal("50%", p.PercentText);

        p.Format = "{0} / 100";
        Assert.Equal("50 / 100", p.PercentText);
    }

    [AvaloniaFact]
    public void Value_Change_With_Custom_Format_Updates_Text()
    {
        var p = new AvProgress { Value = 1, Max = 10, Format = "{1}/{2}" };
        Assert.Equal("1/10", p.PercentText);

        p.Value = 7;
        Assert.Equal("7/10", p.PercentText);
    }

    [AvaloniaFact]
    public void Max_Change_Updates_PercentText()
    {
        var p = new AvProgress { Value = 3, Max = 10, Format = "{1}/{2}" };
        Assert.Equal("3/10", p.PercentText);

        p.Max = 20;
        Assert.Equal("3/20", p.PercentText);
    }

    [AvaloniaFact]
    public void PercentText_Uses_Clamped_Percent_In_Format()
    {
        // Value=150 超过 Max=100：Percent 被钳制为 100，{0} 取钳制后的值
        var p = new AvProgress { Value = 150, Max = 100, Format = "{0}%" };
        Assert.Equal("100%", p.PercentText);
    }
}
