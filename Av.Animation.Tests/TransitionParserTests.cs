using Av.Animation.Core.Model;
using Av.Animation.Core.Parser;
using Xunit;

namespace Av.Animation.Tests;

/// <summary>
/// TransitionParser DSL 解析契约测试（纯逻辑，不依赖 Avalonia/全局状态）。
/// 规格来源：Document/Av.Animation.md §12 DSL 语法。
/// </summary>
public class TransitionParserTests
{
    private static TransitionParser CreateParser() => new();

    [Fact]
    public void ParseLine_Simple_Kind_Duration_Easing()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Button.Press=Scale:Button.Press:Accelerate", "test", 1);

        Assert.NotNull(d);
        Assert.Equal("Button.Press", d!.Name);
        Assert.Single(d.Groups);
        var step = Assert.Single(d.Groups[0].Steps);
        Assert.Equal(TransitionKind.Scale, step.Kind);
        Assert.Equal("Button.Press", step.DurationKey);
        Assert.Equal("Accelerate", step.EasingKey);
        Assert.Null(step.ValueKey);
        Assert.Null(step.DelayMs);
        Assert.Null(step.RepeatCount);
        Assert.Empty(parser.Issues);
    }

    [Fact]
    public void ParseLine_Parallel_Brackets_Yields_Single_Group_Multiple_Steps()
    {
        var parser = CreateParser();
        var d = parser.ParseLine(
            "Button.Combo=[Scale:Button.Press:Accelerate,Opacity:Button.Press:Linear,Elevation:Button.Press:Accelerate]",
            "test", 1);

        Assert.NotNull(d);
        Assert.Single(d!.Groups);
        Assert.Equal(3, d.Groups[0].Steps.Count);
        Assert.Equal(TransitionKind.Scale, d.Groups[0].Steps[0].Kind);
        Assert.Equal(TransitionKind.Opacity, d.Groups[0].Steps[1].Kind);
        Assert.Equal(TransitionKind.Elevation, d.Groups[0].Steps[2].Kind);
        Assert.Empty(parser.Issues);
    }

    [Fact]
    public void ParseLine_Chain_Arrow_Yields_Multiple_Groups()
    {
        var parser = CreateParser();
        var d = parser.ParseLine(
            "Button.Release=(Scale:Button.Release:Decelerate)->(Elevation:Button.Release:Decelerate)",
            "test", 1);

        Assert.NotNull(d);
        Assert.Equal(2, d!.Groups.Count);
        Assert.Single(d.Groups[0].Steps);
        Assert.Single(d.Groups[1].Steps);
        Assert.Equal(TransitionKind.Scale, d.Groups[0].Steps[0].Kind);
        Assert.Equal(TransitionKind.Elevation, d.Groups[1].Steps[0].Kind);
        Assert.Empty(parser.Issues);
    }

    [Fact]
    public void ParseLine_Keyframes_Parse_And_Sort()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Button.Flash=Opacity:Button.Press:Linear{0=1,0.5=0,1=1}", "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.NotNull(step.Keyframes);
        Assert.Equal(3, step.Keyframes!.Count);
        Assert.Equal(0, step.Keyframes[0].Progress);
        Assert.Equal(1, step.Keyframes[0].Value);
        Assert.Equal(0.5, step.Keyframes[1].Progress);
        Assert.Equal(1, step.Keyframes[2].Progress);
    }

    [Fact]
    public void ParseLine_MultiChannel_Keyframes_Parse_Channels()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("MarginAnim=Margin:Button.Hover:Linear{0=4|8|4|8,1=12|16|12|16}", "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.NotNull(step.Keyframes);
        Assert.Equal(4, step.Keyframes![0].Channels!.Length);
        Assert.Equal(4, step.Keyframes![0].Channels![0]);
        Assert.Equal(8, step.Keyframes![0].Channels![1]);
        Assert.Equal(12, step.Keyframes![1].Channels![0]);
        Assert.Equal(16, step.Keyframes![1].Channels![3]);
    }

    [Fact]
    public void ParseLine_Color_Keyframes_Parse_Rgba_Channels()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("ColorAnim=Color:Button.Hover:Linear{0=#FF0000,1=#0000FF}", "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.NotNull(step.Keyframes);
        Assert.Equal(4, step.Keyframes![0].Channels!.Length);
        Assert.Equal(1, step.Keyframes![0].Channels![0], 5);
        Assert.Equal(0, step.Keyframes![0].Channels![1], 5);
        Assert.Equal(1, step.Keyframes![0].Channels![3], 5); // alpha=1
        Assert.Equal(0, step.Keyframes![1].Channels![0], 5);
        Assert.Equal(1, step.Keyframes![1].Channels![2], 5);
    }

    [Fact]
    public void ParseLine_ValueKey_After_At()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Button.HoverBg=Color:Button.Hover:Linear@Av.Color.Button.HoverBackground", "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.Equal("Av.Color.Button.HoverBackground", step.ValueKey);
    }

    [Fact]
    public void ParseLine_CurveKey_Suffix_Hash()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Button.Bounce=Scale:Button.Press:Linear#SpringMedium", "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.Equal("SpringMedium", step.CurveKey);
        Assert.Equal("Linear", step.EasingKey);
    }

    [Fact]
    public void ParseLine_Extended_Delay_Repeat_ValueKey_Curve_Keyframes()
    {
        var parser = CreateParser();
        var d = parser.ParseLine(
            "Button.Complex=Scale:Button.Press:Accelerate:100:3@Av.Value.Scale#BezierCustom{0=1,0.5=0.92,1=1}",
            "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.Equal(100, step.DelayMs);
        Assert.Equal(3, step.RepeatCount);
        Assert.Equal("Av.Value.Scale", step.ValueKey);
        Assert.Equal("BezierCustom", step.CurveKey);
        Assert.Equal(3, step.Keyframes!.Count);
    }

    [Fact]
    public void ParseLine_Infinite_Repeat_Token()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Button.Pulse=Scale:Button.Press:Linear:0:infinite", "test", 1);

        Assert.NotNull(d);
        var step = Assert.Single(d!.Groups[0].Steps);
        Assert.Equal(0, step.DelayMs);
        Assert.Equal(-1, step.RepeatCount); // -1 = Infinite
    }

    [Fact]
    public void ParseLine_Group_Attribute_Prefix()
    {
        var parser = CreateParser();
        var d = parser.ParseLine(
            "StaggeredList@group(delay=100,stagger=50,repeat=2)=[Scale:Button.Press:Accelerate,Opacity:Button.Press:Linear]",
            "test", 1);

        Assert.NotNull(d);
        Assert.Equal("StaggeredList", d!.Name);
        var group = Assert.Single(d.Groups);
        Assert.Equal(100, group.GroupDelayMs);
        Assert.Equal(50, group.GroupStaggerStride);
        Assert.Equal(2, group.GroupRepeat);
        Assert.Equal(2, group.Steps.Count);
        Assert.Empty(parser.Issues);
    }

    [Fact]
    public void ParseLine_Missing_Equals_Records_Issue_And_Returns_Null()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Broken.NoSeparator", "test", 1);

        Assert.Null(d);
        var issue = Assert.Single(parser.Issues);
        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Contains("Missing '=' separator", issue.Message);
        Assert.Equal(1, issue.Line);
    }

    [Fact]
    public void ParseLine_Unknown_Kind_Records_Issue_And_Returns_Null()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Bad.Kind=NotAKind:XS:Linear", "test", 2);

        Assert.Null(d);
        var issue = Assert.Single(parser.Issues);
        Assert.Equal(IssueSeverity.Error, issue.Severity);
        Assert.Contains("Unknown kind", issue.Message);
        Assert.Contains("NotAKind", issue.Message);
    }

    [Fact]
    public void ParseLine_Too_Few_Parts_Records_Issue_And_Returns_Null()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Bad.Parts=Opacity", "test", 3);

        Assert.Null(d);
        var issue = Assert.Single(parser.Issues);
        Assert.Contains("Expect Kind:Duration:Easing", issue.Message);
    }

    [Fact]
    public void ParseLine_Blank_And_Comment_Lines_Are_Ignored()
    {
        var parser = CreateParser();
        Assert.Null(parser.ParseLine("", "test", 1));
        Assert.Null(parser.ParseLine("   ", "test", 2));
        Assert.Null(parser.ParseLine("# comment line", "test", 3));
        Assert.Empty(parser.Issues);
    }

    [Fact]
    public void ParseLine_Chain_Group_Without_Parentheses_Records_Issue()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Bad.Chain=Scale:Button.Press:Accelerate->Opacity:Button.Press:Linear", "test", 1);

        Assert.Null(d);
        var issue = Assert.Single(parser.Issues);
        Assert.Contains("must be enclosed in parentheses", issue.Message);
    }

    [Fact]
    public void ParseLines_Parses_Multiple_Lines_And_Clears_Issues_Between_Calls()
    {
        var parser = CreateParser();
        var lines = new[]
        {
            "FadeIn=Opacity:MD:Standard",
            "Broken.NoSeparator",
            "FadeOut=Opacity:SM:Decelerate",
            "Bad.Kind=Nope:XS:Linear"
        };
        var descriptors = parser.ParseLines(lines, "multi");

        Assert.Equal(2, descriptors.Count);
        Assert.Equal(2, parser.Issues.Count);

        // 再次调用 ParseLines 应清空上一次的 Issues
        var second = parser.ParseLines(new[] { "Clean=Scale:XS:Linear" }, "second");
        Assert.Single(second);
        Assert.Empty(parser.Issues);
    }

    [Fact]
    public void ParseLine_Name_With_Group_Attribute_Does_Not_Include_Attribute_In_Name()
    {
        var parser = CreateParser();
        var d = parser.ParseLine("Attributed@group(repeat=infinite)=[Scale:XS:Linear]", "test", 1);

        Assert.NotNull(d);
        Assert.Equal("Attributed", d!.Name);
        Assert.Equal(-1, Assert.Single(d.Groups).GroupRepeat);
    }
}
