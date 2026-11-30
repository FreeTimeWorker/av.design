using Av.Theme.Runtime;
using Av.Theme.Tokens;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// KeysTomlParser 契约测试（纯逻辑 + 仓库真实 keys.toml）。
/// 规格来源：Document/Av.Theme.md §8 TOML 配置系统。
/// </summary>
public class KeysTomlParserTests
{
    /// <summary>仓库真实 keys.toml 绝对路径。</summary>
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static string ReadRealKeysToml() => File.ReadAllText(KeysTomlPath);

    [Fact]
    public void Parse_RealFile_Root_Groups_And_Version()
    {
        var graph = KeysTomlParser.Parse(ReadRealKeysToml(), KeysTomlPath);

        Assert.Equal(1, graph.Version);
        Assert.True(graph.Groups.Count >= 10, $"预期 >=10 个组，实际 {graph.Groups.Count}");
    }

    [Fact]
    public void Parse_RealFile_Generates_Color_And_Brush_Keys()
    {
        var graph = KeysTomlParser.Parse(ReadRealKeysToml(), KeysTomlPath);

        Assert.Contains("Av.Color.Primary.500", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Primary.500", graph.ResourceKeys);
        Assert.Contains("Av.Color.Neutral.50", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Error.900", graph.ResourceKeys);
    }

    [Fact]
    public void Parse_RealFile_Modes_And_States_Derive_Keys()
    {
        var graph = KeysTomlParser.Parse(ReadRealKeysToml(), KeysTomlPath);

        // modes → Color + Brush；states-only → 仅 Brush
        Assert.Contains("Av.Color.Surface.Base", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Surface.Base", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Text.Primary", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Text.Disabled", graph.ResourceKeys);
        Assert.DoesNotContain("Av.Color.Text.Primary", graph.ResourceKeys);
    }

    [Fact]
    public void Parse_RealFile_Produces_Literal_Values_By_Category()
    {
        var graph = KeysTomlParser.Parse(ReadRealKeysToml(), KeysTomlPath);

        // 组名与类别同名 → 键不含组名：Av.{Category}.{ValueKey}
        Assert.Equal("14", graph.LiteralValues["Av.FontSize.MD"]);
        Assert.Equal("2", graph.LiteralValues["Av.Corner.SM"]);
        Assert.Equal("80", graph.LiteralValues["Av.Duration.XS"]);
        Assert.Equal("CubicInOut", graph.LiteralValues["Av.Easing.Standard"]);
        Assert.StartsWith("Opacity:MD:Standard", graph.LiteralValues["Av.Transition.FadeIn"]);
        // 字体统一为系统回退链（去内嵌）后，Base 是字体串而非 avares 资源路径
        Assert.StartsWith("Microsoft YaHei UI", graph.LiteralValues["Av.FontFamily.Base"]);
        Assert.Contains("Cascadia", graph.LiteralValues["Av.FontFamily.Mono"]);
    }

    [Fact]
    public void Parse_Geometry_Kind_Maps_To_Av_Geometry_Icon_Keys()
    {
        // 纯契约测试（keys.toml 的 include 展开在 ThemeBuilder 层，真实 icons.toml 注册由
        // ThemeManagerTests.Apply_Emits_Literal_Scalar_Tokens 的物化断言覆盖）。
        var graph = KeysTomlParser.Parse("""
            [[tokens]]
            name = "Icon"
            kind = "geometry"
            values = [
              "Check=M 5.5 12.5 L 10.2 17.2 L 18.8 6.8",
              "Star=M 12 3.5 L 10 9.2",
            ]
            """);

        // 组名 Icon 与类别 Geometry 不同名 → 键形 Av.Geometry.{Group}.{Key}
        Assert.Contains("Av.Geometry.Icon.Check", graph.ResourceKeys);
        Assert.Equal("M 5.5 12.5 L 10.2 17.2 L 18.8 6.8", graph.LiteralValues["Av.Geometry.Icon.Check"]);
        Assert.Equal("M 12 3.5 L 10 9.2", graph.LiteralValues["Av.Geometry.Icon.Star"]);
    }

    [Fact]
    public void Parse_RealFile_NonColor_Kinds_Enter_Both_KeySets_And_Literal_Values()
    {
        var graph = KeysTomlParser.Parse(ReadRealKeysToml(), KeysTomlPath);

        // 实现行为：literal-only 键同时进入 ResourceKeys 与 LiteralValues。
        // （TokenGraph 文档注释声称 ResourceKeys "不含 literal-only 键"，但实现并未排除；
        //   SemanticMapper 后续会用 literal: 来源覆盖这些键的语义映射，功能上无影响。）
        Assert.Contains("Av.FontSize.MD", graph.ResourceKeys);
        Assert.Equal("14", graph.LiteralValues["Av.FontSize.MD"]);
        Assert.Contains("Av.Corner.SM", graph.ResourceKeys);
        Assert.Equal("2", graph.LiteralValues["Av.Corner.SM"]);

        // 颜色类键不会进入 LiteralValues
        Assert.DoesNotContain("Av.Color.Primary.500", graph.LiteralValues);
    }

    [Fact]
    public void Parse_Empty_Content_Throws_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => KeysTomlParser.Parse("   "));
    }

    [Fact]
    public void Parse_Without_Tokens_Array_Throws_FormatException()
    {
        Assert.Throws<FormatException>(() => KeysTomlParser.Parse("[meta]\nversion = 1\n"));
    }

    [Fact]
    public void Parse_Group_Without_Name_Throws_FormatException()
    {
        const string content = "[[tokens]]\nvariants = [\"50\"]\n";
        Assert.Throws<FormatException>(() => KeysTomlParser.Parse(content));
    }

    [Fact]
    public void Parse_Invalid_Values_Entry_Without_Equals_Throws_FormatException()
    {
        const string content = """
            [[tokens]]
            name = "Duration"
            kind = "duration"
            values = ["BadEntryNoEquals"]
            """;
        Assert.Throws<FormatException>(() => KeysTomlParser.Parse(content));
    }

    [Fact]
    public void Parse_Malformed_Toml_Throws_FormatException()
    {
        Assert.Throws<FormatException>(() => KeysTomlParser.Parse("this is not toml {{{"));
    }

    [Fact]
    public void Parse_Inline_Group_With_Values_Produces_Literal_And_Skips_Color_Keys()
    {
        const string content = """
            [[tokens]]
            name = "ButtonSize"
            kind = "double"
            values = ["MD=32", "LG=40"]
            """;
        var graph = KeysTomlParser.Parse(content, "inline");

        Assert.Equal("32", graph.LiteralValues["Av.Double.ButtonSize.MD"]);
        Assert.Equal("40", graph.LiteralValues["Av.Double.ButtonSize.LG"]);
        Assert.DoesNotContain("Av.Color.ButtonSize.MD", graph.ResourceKeys);
    }

    [Fact]
    public void Parse_Variants_Produce_Both_Color_And_Brush_Per_Step()
    {
        const string content = """
            [[tokens]]
            name = "Primary"
            variants = ["50", "500", "900"]
            """;
        var graph = KeysTomlParser.Parse(content, "inline");

        Assert.Contains("Av.Color.Primary.50", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Primary.50", graph.ResourceKeys);
        Assert.Contains("Av.Color.Primary.900", graph.ResourceKeys);
        Assert.Contains("Av.Brush.Primary.900", graph.ResourceKeys);
    }

    [Fact]
    public void TokenGroup_Defaults_Are_Empty_Arrays()
    {
        var group = new TokenGroup("G", null, null, null, false, null);
        Assert.Empty(group.Variants);
        Assert.Empty(group.Modes);
        Assert.Empty(group.States);
        Assert.False(group.HasExplicitValues);
    }

    [Fact]
    public void TokenGraph_Constructor_Defaults_LiteralValues()
    {
        var graph = new TokenGraph(1, Array.Empty<TokenGroup>(), new HashSet<string>());
        Assert.NotNull(graph.LiteralValues);
        Assert.Empty(graph.LiteralValues);
    }
}
