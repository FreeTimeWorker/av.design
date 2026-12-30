using Av.Theme.Runtime;
using Xunit;
using static Av.Tests.Common.TestRepoPaths;

namespace Av.Theme.Tests;

/// <summary>
/// ThemeBuilder 全管道（#include 展开 → KeysTomlParser → PaletteGenerator → SemanticMapper）契约测试，
/// 以及 SemanticMapper 规则链的关键映射断言。
/// 规格来源：Document/Av.Theme.md §5/§9、Document/主题系统-通用组件规则.md。
/// </summary>
public class ThemeBuilderSemanticTests
{
    private static ThemeBuilder.Result BuildReal(bool isDark)
        => ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "TestTheme",
            IsDark = isDark,
            KeysTomlPath = KeysTomlPath
        });

    [Fact]
    public void Build_RealFile_Produces_Theme_With_Palettes_And_Semantic()
    {
        var theme = BuildReal(false).Theme;

        Assert.Equal("TestTheme", theme.Name);
        Assert.False(theme.IsDark);

        // 7 个标准调色板，每个 10 阶
        foreach (var name in new[] { "Primary", "Secondary", "Neutral", "Info", "Success", "Warning", "Error" })
        {
            Assert.True(theme.Palettes.ContainsKey(name), $"缺少调色板 {name}");
            Assert.Equal(10, theme.Palettes[name].Count);
        }

        // include 片段中的组件键应进入语义映射
        Assert.Contains("Av.Brush.Button.Background", theme.Semantic.Keys);
        Assert.Contains("Av.Brush.Alert.Bg", theme.Semantic.Keys);
        Assert.Contains("Av.Brush.Select.Option", theme.Semantic.Keys);
        Assert.Contains("Av.Brush.Tree.Row.Hover", theme.Semantic.Keys);
    }

    [Fact]
    public void Build_RealFile_All_Semantic_Entries_Have_Source()
    {
        var theme = BuildReal(false).Theme;
        Assert.NotEmpty(theme.Semantic);
        Assert.All(theme.Semantic.Values, sr => Assert.False(string.IsNullOrWhiteSpace(sr.Source)));
    }

    [Fact]
    public void Build_RealFile_Literal_Tokens_Materialized_As_Literal_Sources()
    {
        var theme = BuildReal(false).Theme;
        Assert.Equal("literal:32", theme.Semantic["Av.Double.ButtonSize.MD"].Source);
        Assert.Equal("literal:16,0,16,0", theme.Semantic["Av.Thickness.ButtonPadding.MD"].Source);
        Assert.Equal("literal:0:0:0.150", theme.Semantic["Av.Duration.Alert.Closed"].Source);
        Assert.Equal("literal:CubicOut", theme.Semantic["Av.Easing.Alert.TypeChange"].Source);
    }

    [Fact]
    public void Build_Dark_Variant_Is_Dark()
    {
        var theme = BuildReal(true).Theme;
        Assert.True(theme.IsDark);
    }

    private const string InlineKeys = """
        [[tokens]]
        name = "Primary"
        variants = ["50","100","200","300","400","500","600","700","800","900"]

        [[tokens]]
        name = "Neutral"
        variants = ["50","100","200","300","400","500","600","700","800","900"]

        [[tokens]]
        name = "Surface"
        modes = ["Base","Container","Raised"]

        [[tokens]]
        name = "Text"
        states = ["Primary","Secondary","Inverse","Disabled"]

        [[tokens]]
        name = "Button"
        states = ["Background","Background.Hover","Background.Pressed","Foreground",
                  "Background.Secondary","Background.Danger",
                  "Content.OnPrimary","Content.OnDanger","Content.OnSecondary"]

        [[tokens]]
        name = "Skeleton"
        states = ["Bg","BgAnimated"]

        [[tokens]]
        name = "Foo"
        states = ["Fill","Mask","Shadow","TrackFillError"]
        """;

    private static ThemeDefinition BuildInline(bool isDark)
        => ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "Inline",
            IsDark = isDark,
            KeysToml = InlineKeys,
            PrimaryBase = new Av.Theme.Coloring.OklchColor(0.6231, 0.1880, 259.8)
        }).Theme;

    [Fact]
    public void DirectColorVariantRule_Maps_Color_Step_To_Palette()
    {
        var theme = BuildInline(false);
        Assert.Equal("palette:Primary:500", theme.Semantic["Av.Color.Primary.500"].Source);
        Assert.Equal("palette:Neutral:300", theme.Semantic["Av.Color.Neutral.300"].Source);
    }

    [Fact]
    public void ButtonRule_Maps_Background_And_States()
    {
        var light = BuildInline(false);
        Assert.Equal("palette:Primary:600", light.Semantic["Av.Brush.Button.Background"].Source);
        Assert.Equal("palette:Primary:700", light.Semantic["Av.Brush.Button.Background.Hover"].Source);
        Assert.Equal("palette:Primary:800", light.Semantic["Av.Brush.Button.Background.Pressed"].Source);
        Assert.Equal("palette:Neutral:900", light.Semantic["Av.Brush.Button.Foreground"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.Button.Content.OnPrimary"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.Button.Content.OnDanger"].Source);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.Button.Background.Secondary"].Source);
        Assert.Equal("palette:Neutral:900", light.Semantic["Av.Brush.Button.Content.OnSecondary"].Source);
        Assert.Equal("palette:Error:600", light.Semantic["Av.Brush.Button.Background.Danger"].Source);

        var dark = BuildInline(true);
        Assert.Equal("palette:Primary:500", dark.Semantic["Av.Brush.Button.Background"].Source);
        Assert.Equal("palette:Primary:400", dark.Semantic["Av.Brush.Button.Background.Hover"].Source);
        Assert.Equal("palette:Primary:600", dark.Semantic["Av.Brush.Button.Background.Pressed"].Source);
        Assert.Equal("palette:Neutral:50", dark.Semantic["Av.Brush.Button.Foreground"].Source);
        Assert.Equal("palette:Neutral:700", dark.Semantic["Av.Brush.Button.Background.Secondary"].Source);
    }

    [Fact]
    public void TextBrushRule_Delegates_To_Contrast_Adjuster()
    {
        var light = BuildInline(false);
        Assert.StartsWith("oklch:0.1800:0.0100", light.Semantic["Av.Brush.Text.Primary"].Source); // 浅底 → 深色文字
        Assert.StartsWith("oklch:0.4800:0.0100", light.Semantic["Av.Brush.Text.Secondary"].Source);
        Assert.StartsWith("oklch:0.9000:0.0100", light.Semantic["Av.Brush.Text.Inverse"].Source);
        Assert.Equal(0.75, light.Semantic["Av.Brush.Text.Disabled"].Alpha);
        Assert.StartsWith("oklch:0.5000:0.0100", light.Semantic["Av.Brush.Text.Disabled"].Source);

        var dark = BuildInline(true);
        Assert.StartsWith("oklch:0.9200:0.0100", dark.Semantic["Av.Brush.Text.Primary"].Source); // 深底 → 浅色文字
        Assert.StartsWith("oklch:0.6800:0.0100", dark.Semantic["Av.Brush.Text.Secondary"].Source);
        Assert.StartsWith("oklch:0.1600:0.0100", dark.Semantic["Av.Brush.Text.Inverse"].Source);
        Assert.Equal(0.78, dark.Semantic["Av.Brush.Text.Disabled"].Alpha);
        Assert.StartsWith("oklch:0.6200:0.0100", dark.Semantic["Av.Brush.Text.Disabled"].Source);
    }

    [Fact]
    public void SurfaceRule_Maps_Modes_To_Neutral_Steps()
    {
        var light = BuildInline(false);
        Assert.Equal("#F6F7F9", light.Semantic["Av.Color.Surface.Base"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Color.Surface.Container"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Color.Surface.Raised"].Source);
        Assert.Equal("color:Av.Color.Surface.Base", light.Semantic["Av.Brush.Surface.Base"].Source);

        var dark = BuildInline(true);
        Assert.Equal("#111318", dark.Semantic["Av.Color.Surface.Base"].Source);
        Assert.Equal("#171A20", dark.Semantic["Av.Color.Surface.Container"].Source);
        Assert.Equal("#1E222A", dark.Semantic["Av.Color.Surface.Raised"].Source);
    }

    [Fact]
    public void GenericComponentBrushRule_Fixed_Semantic_Keys()
    {
        var light = BuildInline(false);
        Assert.Equal("#80000000", light.Semantic["Av.Brush.Foo.Mask"].Source);
        Assert.Equal("#1A0F172A", light.Semantic["Av.Brush.Foo.Shadow"].Source);
    }

    [Fact]
    public void GenericComponentBrushRule_State_And_Base_Color_Mapping()
    {
        var light = BuildInline(false);
        Assert.Equal("palette:Error:500", light.Semantic["Av.Brush.Foo.TrackFillError"].Source);
        Assert.Equal("palette:Primary:500", light.Semantic["Av.Brush.Foo.Fill"].Source);

        var dark = BuildInline(true);
        Assert.Equal("palette:Error:400", dark.Semantic["Av.Brush.Foo.TrackFillError"].Source);
        Assert.Equal("palette:Primary:400", dark.Semantic["Av.Brush.Foo.Fill"].Source);
    }

    [Fact]
    public void GenericComponentBrushRule_Skeleton_Takeover_Mapping()
    {
        var light = BuildInline(false);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.Skeleton.Bg"].Source);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.Skeleton.BgAnimated"].Source);

        var dark = BuildInline(true);
        Assert.Equal("palette:Neutral:700", dark.Semantic["Av.Brush.Skeleton.Bg"].Source);
        Assert.Equal("palette:Neutral:700", dark.Semantic["Av.Brush.Skeleton.BgAnimated"].Source);
    }

    [Fact]
    public void Map_Covers_Every_ResourceKey_From_Graph()
    {
        var theme = BuildReal(false).Theme;
        // 通过真实文件重建 graph 验证语义覆盖完整性
        var graph = KeysTomlPreprocessorViaBuilderHelper.BuildExpandedGraph();
        foreach (var key in graph.ResourceKeys)
        {
            Assert.True(theme.Semantic.ContainsKey(key), $"语义映射缺少键 {key}");
        }
    }

    [Fact]
    public void FormControls_Backgrounds_Use_Paper_Solids()
    {
        // 输入/数据承载组件背景=纸面纯色（对齐 Dialog/Alert 容器惯例）：灰白档会呈现禁用感。
        // 亮=纯白 #FFFFFF；暗=深灰纸面 #1E222A（未改动的表体仍为 Neutral:800）；表头/Filled 低一档做分层（100/700）。
        var light = BuildReal(false).Theme;
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.TextBox.Background"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.TextBox.Background.Focus"].Source);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.TextBox.Background.Filled"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.NumberInput.Background"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.DataGrid.Background"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.DataGrid.Body.Background"].Source);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.DataGrid.Header.Background"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.Tree.Background"].Source);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.Tree.Header.Background"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.Select.Background"].Source);
        Assert.Equal("#FFFFFF", light.Semantic["Av.Brush.Select.Dropdown.Background"].Source);
        // 暗色=深灰纸面
        var dark = BuildReal(true).Theme;
        Assert.Equal("#1E222A", dark.Semantic["Av.Brush.TextBox.Background"].Source);
        Assert.Equal("palette:Neutral:800", dark.Semantic["Av.Brush.DataGrid.Body.Background"].Source);
        Assert.Equal("palette:Neutral:700", dark.Semantic["Av.Brush.DataGrid.Header.Background"].Source);
        Assert.Equal("#1E222A", dark.Semantic["Av.Brush.Select.Dropdown.Background"].Source);
    }

    [Fact]
    public void RowState_Colors_Use_Neutral_Hover_And_Tonal_Selection()
    {
        var light = BuildReal(false).Theme;
        // 悬停=中性叠加，不再用主题浅底
        Assert.Equal("#000000", light.Semantic["Av.Brush.Tree.Row.Hover"].Source);
        Assert.Equal(0.08, light.Semantic["Av.Brush.Tree.Row.Hover"].Alpha);
        Assert.Equal("#000000", light.Semantic["Av.Brush.Select.Option.Hover"].Source);
        // 选中=主色浅叠加（淡色型），不再是实色/深色阶
        Assert.Equal("palette:Primary:400", light.Semantic["Av.Brush.Tree.Row.Selected"].Source);
        Assert.Equal(0.18, light.Semantic["Av.Brush.Tree.Row.Selected"].Alpha);
        Assert.Equal("palette:Primary:400", light.Semantic["Av.Brush.DataGrid.Row.Selected"].Source);
        Assert.Equal("palette:Primary:500", light.Semantic["Av.Brush.Select.Option.Selected"].Source);
        Assert.Equal(0.10, light.Semantic["Av.Brush.Select.Option.Selected"].Alpha);
        // 选中+悬停加深一档（custom 容器兜底样式消费，对齐 Tree.Row.Selected.Hover）
        Assert.Equal("palette:Primary:500", light.Semantic["Av.Brush.Select.Option.Selected.Hover"].Source);
        Assert.Equal(0.16, light.Semantic["Av.Brush.Select.Option.Selected.Hover"].Alpha);
        // 选项默认透明（继承面板底）；已选项强调色两态可读
        Assert.Equal("#00000000", light.Semantic["Av.Brush.Select.Option"].Source);
        Assert.Equal("palette:Primary:600", light.Semantic["Av.Brush.Select.Accent"].Source);

        var dark = BuildReal(true).Theme;
        Assert.Equal("#FFFFFF", dark.Semantic["Av.Brush.Select.Option.Hover"].Source);
        Assert.Equal(0.20, dark.Semantic["Av.Brush.Select.Option.Selected"].Alpha);
        Assert.Equal(0.28, dark.Semantic["Av.Brush.Select.Option.Selected.Hover"].Alpha);
        Assert.Equal("palette:Primary:300", dark.Semantic["Av.Brush.Select.Accent"].Source);
    }

    [Fact]
    public void Neutral_Base_Is_Near_Achromatic_And_Tracks_Primary_Hue()
    {
        // Neutral 基准色近中性（C=0.012），带极轻主色相；避免纯灰的苍白感，同时不产生明显色偏
        var theme = BuildReal(false).Theme;
        var neutralBase = theme.Palettes["Neutral"].Values.First();
        Assert.InRange(neutralBase.C, 0.0, 0.005);
        Assert.Equal(theme.PrimaryBase.H, neutralBase.H, 6);
    }

    [Fact]
    public void TextBox_Rule_Uses_Refreshed_Neutral_Border_And_Placeholder()
    {
        var light = BuildReal(false).Theme;
        Assert.Equal("palette:Neutral:200", light.Semantic["Av.Brush.TextBox.Border"].Source);
        Assert.Equal("palette:Primary:500", light.Semantic["Av.Brush.TextBox.Border.Hover"].Source);
        Assert.Equal("palette:Neutral:500", light.Semantic["Av.Brush.TextBox.Placeholder"].Source);
        Assert.Equal(0.65, light.Semantic["Av.Brush.TextBox.Placeholder"].Alpha);
        Assert.Equal("palette:Primary:200", light.Semantic["Av.Brush.TextBox.Selection"].Source);
        Assert.Equal(0.45, light.Semantic["Av.Brush.TextBox.Selection"].Alpha);

        var dark = BuildReal(true).Theme;
        Assert.Equal("palette:Neutral:600", dark.Semantic["Av.Brush.TextBox.Border"].Source);
        Assert.Equal("palette:Primary:300", dark.Semantic["Av.Brush.TextBox.Border.Hover"].Source);
        Assert.Equal("palette:Neutral:400", dark.Semantic["Av.Brush.TextBox.Placeholder"].Source);
        Assert.Equal(0.70, dark.Semantic["Av.Brush.TextBox.Placeholder"].Alpha);
        Assert.Equal("palette:Primary:500", dark.Semantic["Av.Brush.TextBox.Selection"].Source);
        Assert.Equal(0.6, dark.Semantic["Av.Brush.TextBox.Selection"].Alpha);
    }

    [Fact]
    public void Select_Rule_Uses_Refreshed_Surfaces_And_Tag_Colors()
    {
        var light = BuildReal(false).Theme;
        Assert.Equal("palette:Neutral:200", light.Semantic["Av.Brush.Select.Border"].Source);
        Assert.Equal("palette:Neutral:900", light.Semantic["Av.Brush.Select.Foreground"].Source);
        Assert.Equal("palette:Neutral:500", light.Semantic["Av.Brush.Select.Watermark"].Source);
        Assert.Equal(0.65, light.Semantic["Av.Brush.Select.Watermark"].Alpha);
        Assert.Equal("palette:Primary:100", light.Semantic["Av.Brush.Select.Tag.Background"].Source);
        Assert.Equal("palette:Primary:700", light.Semantic["Av.Brush.Select.Tag.Foreground"].Source);
        Assert.Equal("palette:Neutral:100", light.Semantic["Av.Brush.Select.Separator"].Source);

        var dark = BuildReal(true).Theme;
        Assert.Equal("palette:Neutral:600", dark.Semantic["Av.Brush.Select.Border"].Source);
        Assert.Equal("palette:Neutral:50", dark.Semantic["Av.Brush.Select.Foreground"].Source);
        Assert.Equal("palette:Primary:800", dark.Semantic["Av.Brush.Select.Tag.Background"].Source);
        Assert.Equal("palette:Primary:600", dark.Semantic["Av.Brush.Select.Tag.Border"].Source);
        Assert.Equal("palette:Neutral:700", dark.Semantic["Av.Brush.Select.Separator"].Source);
    }

    [Fact]
    public void White_Text_On_Filled_Buttons_Meets_WCAG_AA()
    {
        var light = BuildReal(false).Theme;
        var lightBtn = light.Palettes["Primary"]["600"].ToRgb();
        Assert.True(ContrastRatio(Avalonia.Media.Colors.White, lightBtn) >= 4.5,
            $"白字对浅色 Primary:600 对比度不足：{ContrastRatio(Avalonia.Media.Colors.White, lightBtn):F2}:1");

        var dark = BuildReal(true).Theme;
        var darkBtn = dark.Palettes["Primary"]["500"].ToRgb();
        Assert.True(ContrastRatio(Avalonia.Media.Colors.White, darkBtn) >= 4.5,
            $"白字对深色 Primary:500 对比度不足：{ContrastRatio(Avalonia.Media.Colors.White, darkBtn):F2}:1");
    }

    [Fact]
    public void Light_Secondary_Text_Has_Readable_Hierarchy()
    {
        var theme = BuildReal(false).Theme;
        var secondary = ParseOklch(theme.Semantic["Av.Brush.Text.Secondary"].Source).ToRgb();
        var surface = Avalonia.Media.Color.Parse("#F6F7F9");
        var ratio = ContrastRatio(secondary, surface);
        Assert.InRange(ratio, 5.0, 7.0);
    }

    private static Av.Theme.Coloring.OklchColor ParseOklch(string source)
    {
        var parts = source.Split(':');
        return new Av.Theme.Coloring.OklchColor(
            double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture),
            double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static double ContrastRatio(Avalonia.Media.Color a, Avalonia.Media.Color b)
    {
        static double Linear(byte channel)
        {
            var c = channel / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        static double Luminance(Avalonia.Media.Color c)
            => 0.2126 * Linear(c.R) + 0.7152 * Linear(c.G) + 0.0722 * Linear(c.B);
        var la = Luminance(a);
        var lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    [Fact]
    public void FromHex_And_Generate_Integration()
    {
        var primary = Av.Theme.Runtime.ThemeBuilder.FromHex("#E53E3E");
        var palette = Av.Theme.Palettes.PaletteGenerator.Generate(primary, isDark: false);
        Assert.Equal(10, palette.Count);
        Assert.All(palette.Values, c => Assert.Equal(primary.H, c.H));
    }
}

/// <summary>辅助：绕过 internal KeysTomlPreprocessor，用与 AnimationBootstrap.ExpandIncludes 相同的展开逻辑重建 TokenGraph。</summary>
internal static class KeysTomlPreprocessorViaBuilderHelper
{
    public static Av.Theme.Tokens.TokenGraph BuildExpandedGraph()
    {
        var path = KeysTomlPath;
        var content = ExpandIncludes(path);
        return Av.Theme.Tokens.KeysTomlParser.Parse(content, path);
    }

    private static string ExpandIncludes(string rootPath)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sb = new System.Text.StringBuilder();
        void Expand(string p)
        {
            var full = Path.GetFullPath(p);
            if (!File.Exists(full) || !visited.Add(full)) return;
            var dir = Path.GetDirectoryName(full)!;
            foreach (var raw in File.ReadAllLines(full))
            {
                var trimmed = raw.TrimStart();
                if (trimmed.StartsWith("#include", StringComparison.Ordinal))
                {
                    var rest = trimmed.Substring("#include".Length).Trim();
                    if (rest.StartsWith('"') && rest.EndsWith('"'))
                    {
                        Expand(Path.Combine(dir, rest.Trim('"')));
                        continue;
                    }
                }
                sb.AppendLine(raw);
            }
        }
        Expand(rootPath);
        return sb.ToString();
    }
}
