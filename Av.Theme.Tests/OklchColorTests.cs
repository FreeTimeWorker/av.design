using Av.Theme.Coloring;
using Avalonia.Media;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// OklchColor 结构契约测试。
/// 规格来源：Document/Av.Theme.md §3 色彩系统。
/// </summary>
public class OklchColorTests
{
    [Fact]
    public void Ctor_Keeps_Valid_Values()
    {
        var c = new OklchColor(0.5, 0.15, 220);
        Assert.Equal(0.5, c.L);
        Assert.Equal(0.15, c.C);
        Assert.Equal(220, c.H);
    }

    [Theory]
    [InlineData(1.1)]
    [InlineData(-0.1)]
    public void Ctor_L_Out_Of_Range_Throws(double l)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OklchColor(l, 0.1, 0));
    }

    [Fact]
    public void Ctor_Negative_Chroma_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OklchColor(0.5, -0.01, 0));
    }

    [Theory]
    [InlineData(400, 40)]
    [InlineData(-30, 330)]
    [InlineData(720, 0)]
    [InlineData(0, 0)]
    [InlineData(359.9, 359.9)]
    public void Hue_Is_Normalized_To_0_360(double input, double expected)
    {
        var c = new OklchColor(0.5, 0.1, input);
        Assert.Equal(expected, c.H, 9);
    }

    [Fact]
    public void ToRgb_White_When_L1_C0()
    {
        var color = new OklchColor(1, 0, 0).ToRgb();
        Assert.Equal(255, color.R);
        Assert.Equal(255, color.G);
        Assert.Equal(255, color.B);
    }

    [Fact]
    public void ToRgb_Black_When_L0_C0()
    {
        var color = new OklchColor(0, 0, 0).ToRgb();
        Assert.Equal(0, color.R);
        Assert.Equal(0, color.G);
        Assert.Equal(0, color.B);
    }

    [Fact]
    public void FromRgb_Red_RoundTrips_Within_Tolerance()
    {
        var back = OklchColor.FromRgb(255, 0, 0).ToRgb();
        Assert.InRange(Math.Abs(back.R - 255), 0, 2);
        Assert.InRange(Math.Abs(back.G - 0), 0, 2);
        Assert.InRange(Math.Abs(back.B - 0), 0, 2);
    }

    [Fact]
    public void FromRgb_Green_RoundTrips_Within_Tolerance()
    {
        var back = OklchColor.FromRgb(0, 128, 64).ToRgb();
        Assert.InRange(Math.Abs(back.R - 0), 0, 2);
        Assert.InRange(Math.Abs(back.G - 128), 0, 2);
        Assert.InRange(Math.Abs(back.B - 64), 0, 2);
    }

    [Fact]
    public void Equality_Ignores_Hue_Wraparound()
    {
        Assert.Equal(new OklchColor(0.5, 0.1, 10), new OklchColor(0.5, 0.1, 370));
        Assert.Equal(new OklchColor(0.5, 0.1, 10), new OklchColor(0.5, 0.1, -350));
    }

    [Fact]
    public void Inequality_Detects_Different_Components()
    {
        Assert.NotEqual(new OklchColor(0.5, 0.1, 10), new OklchColor(0.6, 0.1, 10));
        Assert.NotEqual(new OklchColor(0.5, 0.1, 10), new OklchColor(0.5, 0.2, 10));
        Assert.NotEqual(new OklchColor(0.5, 0.1, 10), new OklchColor(0.5, 0.1, 20));
    }

    [Fact]
    public void ThemeBuilder_FromHex_Parses_Rgb_And_Argb()
    {
        var fromRgb = Av.Theme.Runtime.ThemeBuilder.FromHex("#FF0000");
        var fromArgb = Av.Theme.Runtime.ThemeBuilder.FromHex("#80FF0000"); // alpha 被忽略
        Assert.Equal(fromRgb, fromArgb);
        Assert.InRange(Math.Abs(fromRgb.ToRgb().R - 255), 0, 2);
    }

    [Fact]
    public void ThemeBuilder_FromHex_Invalid_Length_Throws()
    {
        Assert.Throws<ArgumentException>(() => Av.Theme.Runtime.ThemeBuilder.FromHex("#FFF"));
    }
}
