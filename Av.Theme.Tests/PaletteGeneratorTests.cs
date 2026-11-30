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
        Assert.Equal(0.66, palette["500"].L);
        Assert.Equal(0.35, palette["900"].L);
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
}
