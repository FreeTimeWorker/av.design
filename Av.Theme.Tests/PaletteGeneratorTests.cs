using Av.Theme.Coloring;
using Av.Theme.Palettes;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// PaletteGenerator 调色板生成契约测试。
/// 规格来源：Document/Av.Theme.md §4 调色板生成（10 阶 50..900，Light/Dark 固定 L 分布）。
/// </summary>
public class PaletteGeneratorTests
{
    private static readonly OklchColor Base = new(0.66, 0.14, 220);

    private static readonly string[] ExpectedSteps =
        { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" };

    [Fact]
    public void Generate_Light_Returns_All_10_Steps()
    {
        var palette = PaletteGenerator.Generate(Base, isDark: false);
        Assert.Equal(10, palette.Count);
        Assert.Equal(ExpectedSteps, palette.Keys.OrderBy(k => int.Parse(k)).ToArray());
    }

    [Fact]
    public void Light_Mode_Uses_Light_L_Distribution()
    {
        var palette = PaletteGenerator.Generate(Base, isDark: false);
        Assert.Equal(0.97, palette["50"].L);
        Assert.Equal(0.65, palette["500"].L);
        Assert.Equal(0.32, palette["900"].L);
    }

    [Fact]
    public void Dark_Mode_Uses_Dark_L_Distribution()
    {
        var palette = PaletteGenerator.Generate(Base, isDark: true);
        Assert.Equal(0.82, palette["50"].L);
        Assert.Equal(0.44, palette["500"].L);
        Assert.Equal(0.22, palette["900"].L);
    }

    [Fact]
    public void Hue_Is_Preserved_Across_All_Steps()
    {
        foreach (var isDark in new[] { false, true })
        {
            var palette = PaletteGenerator.Generate(Base, isDark);
            Assert.All(palette.Values, c => Assert.Equal(220, c.H));
        }
    }

    [Fact]
    public void Chroma_Middle_Step_Is_Stronger_Than_Ends()
    {
        var palette = PaletteGenerator.Generate(Base, isDark: false);
        Assert.True(palette["500"].C > palette["50"].C, "中段（500）色度应高于端点（50）");
        Assert.True(palette["500"].C > palette["900"].C, "中段（500）色度应高于端点（900）");
    }

    [Fact]
    public void Custom_Light_Distribution_Is_Used()
    {
        var config = new PaletteConfig
        {
            LightDistribution = new[] { 0.99, 0.9, 0.8, 0.7, 0.6, 0.5, 0.4, 0.3, 0.2, 0.1 }
        };
        var palette = PaletteGenerator.Generate(Base, isDark: false, config);
        Assert.Equal(0.99, palette["50"].L);
        Assert.Equal(0.5, palette["500"].L);
        Assert.Equal(0.1, palette["900"].L);
    }

    [Fact]
    public void Invalid_Distribution_Length_Throws()
    {
        var config = new PaletteConfig { LightDistribution = new[] { 0.9, 0.8, 0.7 } };
        Assert.Throws<ArgumentException>(() => PaletteGenerator.Generate(Base, isDark: false, config));

        var darkConfig = new PaletteConfig { DarkDistribution = new double[10] }; // 长度正确，不抛
        var ok = PaletteGenerator.Generate(Base, isDark: true, darkConfig);
        Assert.Equal(10, ok.Count);
    }

    [Fact]
    public void Steps_Are_Sorted_Ascending_By_Progress()
    {
        var palette = PaletteGenerator.Generate(Base, isDark: false);
        var steps = palette.Keys.Select(int.Parse).ToArray();
        for (int i = 1; i < steps.Length; i++)
        {
            Assert.True(steps[i] > steps[i - 1]);
        }
    }

    private static string Hex(OklchColor c)
    {
        var rgb = c.ToRgb();
        return $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";
    }

    private static readonly string[] ExpectedLightPrimary =
        { "#F0F6FF", "#E0ECFF", "#C6DCFF", "#A2C6FF", "#77ABFF", "#448BFE", "#2F6DD2", "#2455A3", "#254477", "#24334B" };
    private static readonly string[] ExpectedDarkPrimary =
        { "#B3C5E3", "#87ACE7", "#5E91E6", "#3876DC", "#135BCA", "#004AB2", "#003B92", "#002D73", "#052354", "#0D1A30" };
    private static readonly string[] ExpectedLightNeutral =
        { "#F4F5F7", "#E9EBEF", "#D7DBE1", "#C0C4CB", "#A6ABB2", "#8B8F97", "#6E7278", "#55585D", "#434548", "#323334" };
    private static readonly string[] ExpectedDarkNeutral =
        { "#C3C4C6", "#A8ABAF", "#8F9298", "#777B81", "#5F636A", "#4F5359", "#3F4348", "#303337", "#252729", "#1A1B1C" };

    [Fact]
    public void Light_Primary_Palette_Matches_Reference_Hexes()
    {
        var palette = PaletteGenerator.Generate(new OklchColor(0.6231, 0.1880, 259.8), isDark: false);
        Assert.Equal(ExpectedLightPrimary, ExpectedSteps.Select(step => Hex(palette[step])).ToArray());
    }

    [Fact]
    public void Dark_Primary_Palette_Matches_Reference_Hexes()
    {
        var palette = PaletteGenerator.Generate(new OklchColor(0.6231, 0.1880, 259.8), isDark: true);
        Assert.Equal(ExpectedDarkPrimary, ExpectedSteps.Select(step => Hex(palette[step])).ToArray());
    }

    [Fact]
    public void Light_Neutral_Palette_Matches_Reference_Hexes()
    {
        var palette = PaletteGenerator.Generate(new OklchColor(0.60, 0.012, 259.8), isDark: false);
        Assert.Equal(ExpectedLightNeutral, ExpectedSteps.Select(step => Hex(palette[step])).ToArray());
    }

    [Fact]
    public void Dark_Neutral_Palette_Matches_Reference_Hexes()
    {
        var palette = PaletteGenerator.Generate(new OklchColor(0.55, 0.012, 259.8), isDark: true);
        Assert.Equal(ExpectedDarkNeutral, ExpectedSteps.Select(step => Hex(palette[step])).ToArray());
    }

    [Fact]
    public void Out_Of_Gamut_Chroma_Is_Compressed_Without_Changing_L_Or_H()
    {
        var highChroma = new OklchColor(0.62, 0.40, 145);
        var rawEndpointC = 0.40 * 0.25; // 50 阶在对称收束下的原始色度
        var palette = PaletteGenerator.Generate(highChroma, isDark: false);

        // 高彩度基色在浅端被二分压缩进 sRGB 色域，而不是直接裁剪成霓虹色
        Assert.True(palette["50"].C < rawEndpointC,
            $"50 阶色度应从 {rawEndpointC:F4} 压缩，实际 {palette["50"].C:F4}");
        Assert.Equal(0.97, palette["50"].L);
        Assert.Equal(145, palette["50"].H);
        Assert.All(palette.Values, c => Assert.Equal(145, c.H));
    }
}
