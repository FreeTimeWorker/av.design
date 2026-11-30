using System;
using System.Collections.Generic;
using System.Linq;
using Av.Theme.Runtime;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// G4 主题编辑器引擎契约测试：
/// 三段拆分兼容性（Build == Compose(ParseGraph)）、L1/L3 覆盖应用（D1/D2/D6）、
/// user.toml 往返（schema §4.2）、SemanticImpact 反查。
/// </summary>
public class ThemeEditorEngineTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private static ThemeBuilder.Result BuildReal(bool isDark, ThemeOverrides? overrides = null)
        => ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "TestTheme",
            IsDark = isDark,
            KeysTomlPath = KeysTomlPath,
            Overrides = overrides
        });

    // ---- 三段拆分：兼容入口 == 显式管线（逐键 Source/Alpha 相等） ----

    [Fact]
    public void SplitPipeline_Matches_OneShot_Build_Without_Overrides()
    {
        var opt = new ThemeBuilder.Options { Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath };
        var oneShot = ThemeBuilder.Build(opt).Theme;

        var opt2 = new ThemeBuilder.Options { Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath };
        var graph = ThemeBuilder.ParseGraph(opt2);
        var split = ThemeBuilder.Compose(opt2, graph).Theme;

        Assert.Equal(oneShot.Semantic.Count, split.Semantic.Count);
        foreach (var kv in oneShot.Semantic)
        {
            Assert.True(split.Semantic.TryGetValue(kv.Key, out var actual), $"拆分管线缺键 {kv.Key}");
            Assert.Equal(kv.Value.Source, actual.Source);
            Assert.Equal(kv.Value.Alpha, actual.Alpha);
        }
    }

    [Fact]
    public void SplitPipeline_Matches_OneShot_Build_With_Overrides()
    {
        var ov = new ThemeOverrides
        {
            BaseColors = { ["Primary"] = "#7C4DFF" },
            Overrides =
            {
                ["Av.Brush.Select.Background"] = new SourceEntry("palette:Error:300", null),
                ["Av.Brush.Switch.Track.On"] = new SourceEntry("palette:Success:500", 0.9)
            }
        };
        var opt = new ThemeBuilder.Options { Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath, Overrides = ov };
        var oneShot = ThemeBuilder.Build(opt).Theme;

        var opt2 = new ThemeBuilder.Options { Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath, Overrides = ov };
        var split = ThemeBuilder.Compose(opt2, ThemeBuilder.ParseGraph(opt2)).Theme;

        foreach (var kv in oneShot.Semantic)
        {
            Assert.Equal(kv.Value.Source, split.Semantic[kv.Key].Source);
            Assert.Equal(kv.Value.Alpha, split.Semantic[kv.Key].Alpha);
        }
    }

    [Fact]
    public void ParseGraph_Caches_Graph_Across_Compose_Calls()
    {
        // 编辑器会话模式：ParseGraph 一次，Compose 多次（不同覆盖），全部基于同一 graph。
        var opt = new ThemeBuilder.Options { Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath };
        var graph = ThemeBuilder.ParseGraph(opt);

        var baseTheme = ThemeBuilder.Compose(opt, graph).Theme;
        var ov = new ThemeOverrides { Overrides = { ["Av.Brush.Button.Background"] = new SourceEntry("#112233", null) } };
        var opt2 = new ThemeBuilder.Options { Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath, Overrides = ov };
        var covered = ThemeBuilder.Compose(opt2, graph).Theme;

        Assert.Equal("#112233", covered.Semantic["Av.Brush.Button.Background"].Source);
        Assert.NotEqual("#112233", baseTheme.Semantic["Av.Brush.Button.Background"].Source);
    }

    // ---- L3 逐键覆盖（D6） ----

    [Fact]
    public void Override_Changes_Derived_Key_Source()
    {
        var ov = new ThemeOverrides
        {
            Overrides = { ["Av.Brush.Select.Background"] = new SourceEntry("palette:Error:300", null) }
        };
        var theme = BuildReal(false, ov).Theme;

        var sr = theme.Semantic["Av.Brush.Select.Background"];
        Assert.Equal("palette:Error:300", sr.Source);
        Assert.Null(sr.Alpha);

        // 基线不受影响
        Assert.NotEqual("palette:Error:300", BuildReal(false).Theme.Semantic["Av.Brush.Select.Background"].Source);
    }

    [Fact]
    public void Override_Applies_Alpha_To_Literal_And_Palette_Keys()
    {
        var ov = new ThemeOverrides
        {
            Overrides =
            {
                ["Av.Brush.Switch.Track.On"] = new SourceEntry("palette:Success:500", 0.9),
                ["Av.Double.Select.Item.Height"] = new SourceEntry("literal:40", null)
            }
        };
        var theme = BuildReal(false, ov).Theme;

        Assert.Equal(0.9, theme.Semantic["Av.Brush.Switch.Track.On"].Alpha);
        Assert.Equal("palette:Success:500", theme.Semantic["Av.Brush.Switch.Track.On"].Source);
        Assert.Equal("literal:40", theme.Semantic["Av.Double.Select.Item.Height"].Source);
    }

    [Fact]
    public void Override_Unknown_Key_Is_Skipped_Without_Throw()
    {
        var ov = new ThemeOverrides
        {
            Overrides = { ["Av.Brush.Nonexistent.Foo"] = new SourceEntry("#112233", null) }
        };
        var theme = BuildReal(false, ov).Theme; // 不应抛异常
        Assert.False(theme.Semantic.ContainsKey("Av.Brush.Nonexistent.Foo"));
    }

    // ---- L1 角色基准色覆盖 ----

    [Fact]
    public void BaseColor_Override_Reshapes_Palette_And_Derives_Secondary()
    {
        var ov = new ThemeOverrides { BaseColors = { ["Primary"] = "#7C4DFF" } };
        var theme = BuildReal(false, ov).Theme;

        // Primary 色板与「直接以该 hex 为 PrimaryBase」的默认构建逐档一致
        var reference = BuildReal(false, new ThemeOverrides()).Theme; // 默认 PrimaryBase
        var direct = ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath,
            PrimaryBase = ThemeBuilder.FromHex("#7C4DFF")
        }).Theme;

        foreach (var step in new[] { "50", "200", "500", "800" })
        {
            var a = theme.Palettes["Primary"][step];
            var b = direct.Palettes["Primary"][step];
            Assert.Equal(b.L, a.L, 6);
            Assert.Equal(b.C, a.C, 6);
            Assert.Equal(b.H, a.H, 6);
            _ = reference; // 编译占位避免误用
        }

        // Secondary 从新 Primary Hue+40° 派生（联动未被破坏）
        var primaryH = theme.Palettes["Primary"]["500"].H;
        var secondaryH = theme.Palettes["Secondary"]["500"].H;
        Assert.Equal((primaryH + 40) % 360, secondaryH, 6);
    }

    [Fact]
    public void BaseColor_Override_Does_Not_Touch_Uncovered_Roles()
    {
        var ov = new ThemeOverrides { BaseColors = { ["Error"] = "#FF0000" } };
        var covered = BuildReal(false, ov).Theme;
        var baseline = BuildReal(false).Theme;

        // 只覆盖 Error：Primary/Secondary/Neutral/Success 色板与基线逐档一致（影响隔离）
        foreach (var role in new[] { "Primary", "Secondary", "Neutral", "Success" })
        {
            foreach (var step in new[] { "50", "500", "900" })
            {
                var a = covered.Palettes[role][step];
                var b = baseline.Palettes[role][step];
                Assert.True(a.L == b.L && a.C == b.C && a.H == b.H,
                    $"角色 {role}·{step} 不应受 Error 覆盖影响 ({a} vs {b})");
            }
        }

        // Error 色板确实变化（#FF0000 是红，与默认 Error 派生色不同）
        var err = covered.Palettes["Error"]["500"];
        Assert.NotEqual(baseline.Palettes["Error"]["500"].H, err.H, 6);
    }

    // ---- user.toml 往返（schema §4.2） ----

    [Fact]
    public void UserFile_RoundTrip_Preserves_Overrides()
    {
        var src = new ThemeOverrides
        {
            Name = "示例主题",
            BaseColors = { ["Primary"] = "#3F65F5", ["Error"] = "#E53935" },
            Overrides =
            {
                ["Av.Brush.Select.Background"] = new SourceEntry("palette:Neutral:100", null),
                ["Av.Brush.Switch.Track.On"] = new SourceEntry("palette:Success:500", 0.9),
                ["Av.Brush.Button.Primary.Bg"] = new SourceEntry("#E53935", null),
                ["Av.Double.Select.Item.Height"] = new SourceEntry("literal:40", null)
            }
        };

        var text = ThemeUserFile.Serialize(src);
        var back = ThemeUserFile.Parse(text);

        Assert.Equal("示例主题", back.Name);
        Assert.Equal("#3F65F5", back.BaseColors["Primary"]);
        Assert.Equal("#E53935", back.BaseColors["Error"]);
        Assert.Equal(4, back.Overrides.Count);
        Assert.Equal(new SourceEntry("palette:Neutral:100", null), back.Overrides["Av.Brush.Select.Background"]);
        Assert.Equal(new SourceEntry("palette:Success:500", 0.9), back.Overrides["Av.Brush.Switch.Track.On"]);
        Assert.Equal(new SourceEntry("literal:40", null), back.Overrides["Av.Double.Select.Item.Height"]);
    }

    [Fact]
    public void UserFile_Serialize_Is_Stable_And_Idempotent()
    {
        var src = new ThemeOverrides
        {
            Name = "Stable",
            BaseColors = { ["Primary"] = "#3f65f5" }, // 小写输入应归一化大写
            Overrides = { ["Av.Brush.Select.Background"] = new SourceEntry("palette:Error:300", null) }
        };
        var text1 = ThemeUserFile.Serialize(src);
        var reparsed = ThemeUserFile.Parse(text1);
        var text2 = ThemeUserFile.Serialize(reparsed);
        Assert.Equal(text1, text2); // 幂等
        Assert.Contains("#3F65F5", text1); // hex 归一化
    }

    [Fact]
    public void UserFile_Unknown_Base_Role_Throws()
    {
        var text = """
            [meta]
            name = "bad"
            [base]
            Magenta = "#FF00FF"
            """;
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text));
    }

    [Fact]
    public void UserFile_Invalid_Hex_Throws()
    {
        var text = """
            [base]
            Primary = "not-a-color"
            """;
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text));
    }

    [Fact]
    public void UserFile_Override_Missing_From_Throws()
    {
        var text = """
            [override]
            "Av.Brush.Select.Background" = { alpha = 0.5 }
            """;
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text));
    }

    [Fact]
    public void UserFile_Override_OutOfRange_Alpha_Throws()
    {
        var text = """
            [override]
            "Av.Brush.Select.Background" = { from = "palette:Error:300", alpha = 1.5 }
            """;
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text));
    }

    // ---- SemanticImpact 反查 ----

    [Fact]
    public void SemanticImpact_Finds_Palette_Users_In_Real_Theme()
    {
        var theme = BuildReal(false).Theme;
        var users = SemanticImpact.FindByPalette(theme, "Primary", "500");
        Assert.NotEmpty(users);
        // 用户键的 Source 确实指向该色阶（三种引用形态其一：palette / color:Av.Color / brush:Av.Brush）
        foreach (var key in users)
        {
            var src = theme.Semantic[key].Source;
            Assert.True(
                src.Equals("palette:Primary:500", StringComparison.OrdinalIgnoreCase)
                || src.Equals("color:Av.Color.Primary.500", StringComparison.OrdinalIgnoreCase)
                || src.Equals("brush:Av.Brush.Primary.500", StringComparison.OrdinalIgnoreCase),
                $"键 {key} 的 Source '{src}' 未指向 Primary·500");
        }
    }

    [Fact]
    public void SemanticImpact_FindUsers_By_Fragment()
    {
        var theme = BuildReal(false).Theme;
        var users = SemanticImpact.FindUsers(theme, "palette:Neutral:100");
        Assert.NotEmpty(users);
        Assert.All(users, k => Assert.Contains("palette:Neutral:100", theme.Semantic[k].Source));
    }

    [Fact]
    public void SemanticImpact_Describe_Is_Human_Readable()
    {
        Assert.Equal("由 Primary·500 推导", SemanticImpact.DescribeSource("palette:Primary:500"));
        Assert.Equal("直接色 #FF0000", SemanticImpact.DescribeSource("#FF0000"));
        Assert.Equal("字面量 32", SemanticImpact.DescribeSource("literal:32"));
        Assert.Equal("OKLCH 自定义色", SemanticImpact.DescribeSource("oklch:0.6:0.1:200"));
        Assert.Equal("引用 Av.Color.Primary.500", SemanticImpact.DescribeSource("color:Av.Color.Primary.500"));
    }

    // ---- G4.3 L2 色阶逐档覆盖（[palette] 通道）----

    private static double RgbDistance(Avalonia.Media.Color a, Avalonia.Media.Color b)
        => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

    private static string HexOf(Avalonia.Media.Color c)
        => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    [Fact]
    public void PaletteStep_Override_Reshapes_Single_Step_Color()
    {
        var ov = new ThemeOverrides();
        ov.PaletteSteps["Primary"] = new Dictionary<string, string> { ["500"] = "#FF0000" };
        var theme = BuildReal(false, ov).Theme;

        var actual = theme.Palettes["Primary"]["500"].ToRgb();
        var expected = Avalonia.Media.Color.FromRgb(0xFF, 0, 0);
        Assert.True(RgbDistance(actual, expected) < 40, $"覆盖档 500 应接近纯红，实际 #{HexOf(actual)}");
        // 邻档不受影响（只改 500）
        var neighbor = theme.Palettes["Primary"]["400"].ToRgb();
        Assert.True(RgbDistance(neighbor, expected) > 100, "400 档不应被 500 的覆盖改写");
    }

    [Fact]
    public void PaletteStep_Override_Is_Visible_Through_Referencing_Semantic_Key()
    {
        // 找一个真实引用 palette:Primary:500 的语义键，其解析色应跟随档位覆盖
        var baseTheme = BuildReal(false).Theme;
        var referencing = baseTheme.Semantic.Keys.FirstOrDefault(
            k => baseTheme.Semantic[k].Source.Equals("palette:Primary:500", StringComparison.OrdinalIgnoreCase));
        Assert.NotNull(referencing);

        var ov = new ThemeOverrides();
        ov.PaletteSteps["Primary"] = new Dictionary<string, string> { ["500"] = "#00FF00" };
        var theme = BuildReal(false, ov).Theme;
        Assert.Equal("palette:Primary:500", theme.Semantic[referencing].Source); // 语义映射不变
        var resolved = theme.Palettes["Primary"]["500"].ToRgb();
        var expected = Avalonia.Media.Color.FromRgb(0, 0xFF, 0);
        Assert.True(RgbDistance(resolved, expected) < 40, $"引用键的解析色应变绿，实际 #{HexOf(resolved)}");
    }

    [Fact]
    public void PaletteStep_Unknown_Role_Or_Step_Is_Skipped_With_Warn()
    {
        // 未知角色：整段跳过 + Warn
        var ov = new ThemeOverrides();
        ov.PaletteSteps["DoesNotExist"] = new Dictionary<string, string> { ["500"] = "#FF0000" };
        var warns = new List<string>();
        ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "T",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
            Overrides = ov,
            Logger = new CollectingLogger(warns)
        });
        Assert.Contains(warns, w => w.Contains("role 'DoesNotExist'"));

        // 未知档位：该档跳过 + Warn，其它档不受影响
        var ov2 = new ThemeOverrides();
        ov2.PaletteSteps["Primary"] = new Dictionary<string, string> { ["999"] = "#FF0000" };
        var warns2 = new List<string>();
        var theme2 = ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "T", IsDark = false, KeysTomlPath = KeysTomlPath,
            Overrides = ov2, Logger = new CollectingLogger(warns2)
        }).Theme;
        Assert.Contains(warns2, w => w.Contains("Primary.999"));
        var baseline = BuildReal(false).Theme.Palettes["Primary"]["500"];
        Assert.Equal(baseline.L, theme2.Palettes["Primary"]["500"].L); // 500 未受影响（999 不存在被跳过）
        Assert.Equal(baseline.C, theme2.Palettes["Primary"]["500"].C);
    }

    [Fact]
    public void PaletteStep_UserFile_RoundTrip_And_Idempotent_Serialize()
    {
        var ov = new ThemeOverrides { Name = "档级测试" };
        ov.BaseColors["Primary"] = "#7C4DFF";
        ov.PaletteSteps["Primary"] = new Dictionary<string, string>
            { ["500"] = "#123456", ["100"] = "#ABCDEF" };
        ov.Overrides["Av.Brush.Select.Background"] = new SourceEntry("palette:Neutral:100", 0.5);

        var toml = ThemeUserFile.Serialize(ov);
        Assert.Contains("\"Primary.100\"", toml);
        Assert.Contains("\"Primary.500\"", toml);

        var parsed = ThemeUserFile.Parse(toml);
        Assert.Equal("档级测试", parsed.Name);
        Assert.Equal("#ABCDEF", parsed.PaletteSteps["Primary"]["100"]);
        Assert.Equal("#123456", parsed.PaletteSteps["Primary"]["500"]);
        Assert.Equal("#7C4DFF", parsed.BaseColors["Primary"]);
        Assert.True(parsed.Overrides.ContainsKey("Av.Brush.Select.Background"));

        // 幂等：再序列化结果一致
        Assert.Equal(toml, ThemeUserFile.Serialize(parsed));
    }

    [Fact]
    public void PaletteStep_UserFile_Invalid_Entry_Throws()
    {
        // 未知角色
        var text1 = "[palette]\n\"Ghost.500\" = \"#FF0000\"\n";
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text1));
        // 未知档位
        var text2 = "[palette]\n\"Primary.000\" = \"#FF0000\"\n";
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text2));
        // 非法 hex
        var text3 = "[palette]\n\"Primary.500\" = \"notacolor\"\n";
        Assert.Throws<FormatException>(() => ThemeUserFile.Parse(text3));
        // 覆盖后合成生效（解析 → 合成逐层打通）
        var parsed = ThemeUserFile.Parse("[palette]\n\"Primary.500\" = \"#FF0000\"\n");
        var theme = BuildReal(false, parsed).Theme;
        Assert.True(RgbDistance(theme.Palettes["Primary"]["500"].ToRgb(),
            Avalonia.Media.Color.FromRgb(0xFF, 0, 0)) < 40);
    }

    private sealed class CollectingLogger : IThemeLogger
    {
        private readonly List<string> _warns;
        public CollectingLogger(List<string> warns) => _warns = warns;
        public void Debug(string message) { }
        public void Info(string message) { }
        public void Warn(string message) => _warns.Add(message);
        public void Error(string message) => _warns.Add(message);
    }
}
