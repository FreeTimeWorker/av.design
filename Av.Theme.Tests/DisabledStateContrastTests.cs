using Avalonia.Media;
using Av.Theme.Runtime;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// 禁用态可读性契约：文字必须"灰而不糊"。
/// <para>回归背景：禁用画刷曾带 0.6 alpha，控件模板又叠整体 Opacity 0.45~0.5（FormItem 再乘 0.6），
/// 实测浅色主题下禁用文字与禁用底色的对比度只剩 1.19:1（深色 1.16:1），肉眼无法分辨内容。</para>
/// <para>判据：禁用前景（按 alpha 合成到其禁用底色上）对该底色的 WCAG 对比度 ≥ 3:1；
/// 且组件级禁用画刷自身不再携带 alpha（避免与模板层任何整体透明度相乘）。</para>
/// </summary>
public class DisabledStateContrastTests
{
    private const double MinRatio = 3.0;

    private static readonly string KeysTomlPath = LocateKeysToml();

    private static string LocateKeysToml()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "Themes", "keys.toml");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("未找到仓库根的 Themes/keys.toml");
    }

    private static ThemeDefinition Build(bool dark) => ThemeBuilder.Build(new ThemeBuilder.Options
    {
        Name = "DisabledContrast",
        IsDark = dark,
        KeysTomlPath = KeysTomlPath
    }).Theme;

    /// <summary>禁用前景 / 禁用底色的成对清单（跨组件、跨主题都必须可读）。</summary>
    public static TheoryData<string, string> Pairs => new()
    {
        { "Av.Brush.TextBox.Foreground.Disabled", "Av.Brush.TextBox.Background.Disabled" },
        { "Av.Brush.NumberInput.Foreground.Disabled", "Av.Brush.NumberInput.Background.Disabled" },
        { "Av.Brush.NumberInput.Stepper.Foreground.Disabled", "Av.Brush.NumberInput.Stepper.Background.Disabled" },
        { "Av.Brush.Button.Content.Disabled", "Av.Brush.Button.Background.Disabled" },
        { "Av.Brush.CheckBox.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.CheckBox.Check.Disabled", "Av.Brush.CheckBox.Background.Checked.Disabled" },
        { "Av.Brush.RadioButton.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.RadioButton.Dot.Disabled", "Av.Brush.RadioButton.Background.Checked.Disabled" },
        { "Av.Brush.Switch.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.Tabs.Item.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.Breadcrumb.Item.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.NavMenu.Item.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.TopMenu.Item.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.Steps.Title.ForegroundDisabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.Steps.Circle.Disabled.Foreground", "Av.Brush.Steps.Circle.Disabled.Background" },
        { "Av.Brush.Pagination.Disabled.Foreground", "Av.Brush.Pagination.Disabled.Background" },
        { "Av.Brush.Tree.Disabled.Foreground", "Av.Brush.Tree.Disabled.Background" },
        { "Av.Brush.DataGrid.Disabled.Foreground", "Av.Brush.DataGrid.Disabled.Background" },
        { "Av.Brush.DatePicker.Foreground.Disabled", "Av.Brush.DatePicker.Background.Disabled" },
        { "Av.Brush.DatePicker.Panel.Day.Foreground.Disabled", "Av.Brush.DatePicker.Panel.Day.Background.Disabled" },
        { "Av.Brush.DateRangePicker.Foreground.Disabled", "Av.Brush.DateRangePicker.Background.Disabled" },
        { "Av.Brush.DateRangePicker.Panel.Day.Foreground.Disabled", "Av.Brush.DateRangePicker.Panel.Day.Background.Disabled" },
        { "Av.Brush.TimePicker.Foreground.Disabled", "Av.Brush.TimePicker.Background.Disabled" },
        { "Av.Brush.TimePicker.Panel.Item.Foreground.Disabled", "Av.Brush.TimePicker.Panel.Background" },
        { "Av.Brush.Select.Foreground.Disabled", "Av.Brush.Select.Background.Disabled" },
        { "Av.Brush.Select.Option.Disabled", "Av.Brush.Select.Dropdown.Background" },
        { "Av.Brush.Dropdown.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.Dropdown.Item.Foreground.Disabled", "Av.Brush.Dropdown.Menu.Background" },
        { "Av.Brush.FormItem.Label.Foreground.Disabled", "Av.Brush.Surface.Base" },
        { "Av.Brush.Text.Disabled", "Av.Brush.Surface.Base" },
    };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void Disabled_Foreground_Is_Readable_On_Its_Disabled_Surface(string foregroundKey, string backgroundKey)
    {
        foreach (var dark in new[] { false, true })
        {
            var theme = Build(dark);
            var background = ResolveColor(theme, backgroundKey);
            var (foreground, alpha) = ResolveColorWithAlpha(theme, foregroundKey);
            if (alpha < 1)
                foreground = Blend(foreground, background, alpha);

            var ratio = ContrastRatio(foreground, background);
            Assert.True(ratio >= MinRatio,
                $"{foregroundKey} 对 {backgroundKey} 的对比度只有 {ratio:F2}:1（要求 ≥ {MinRatio}:1，dark={dark}）");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Disabled_Brushes_Carry_No_Extra_Alpha(bool dark)
    {
        var theme = Build(dark);
        string[] keys =
        [
            "Av.Brush.TextBox.Foreground.Disabled",
            "Av.Brush.TextBox.Background.Disabled",
            "Av.Brush.TextBox.Border.Disabled",
            "Av.Brush.NumberInput.Foreground.Disabled",
            "Av.Brush.NumberInput.Background.Disabled",
            "Av.Brush.NumberInput.Border.Disabled",
            "Av.Brush.NumberInput.Stepper.Foreground.Disabled",
            "Av.Brush.NumberInput.Stepper.Background.Disabled",
            "Av.Brush.Button.Background.Disabled",
            "Av.Brush.Button.Content.Disabled",
            "Av.Brush.CheckBox.Foreground.Disabled",
            "Av.Brush.CheckBox.Check.Disabled",
            "Av.Brush.RadioButton.Foreground.Disabled",
            "Av.Brush.RadioButton.Dot.Disabled",
            "Av.Brush.Switch.Foreground.Disabled",
            "Av.Brush.Tabs.Item.Disabled",
            "Av.Brush.Breadcrumb.Item.Foreground.Disabled",
            "Av.Brush.NavMenu.Item.Foreground.Disabled",
            "Av.Brush.TopMenu.Item.Foreground.Disabled",
            "Av.Brush.Steps.Title.ForegroundDisabled",
            "Av.Brush.Steps.Circle.Disabled.Foreground",
            "Av.Brush.Pagination.Disabled.Foreground",
            "Av.Brush.Tree.Disabled.Foreground",
            "Av.Brush.DataGrid.Disabled.Foreground",
            "Av.Brush.DatePicker.Foreground.Disabled",
            "Av.Brush.DatePicker.Panel.Day.Foreground.Disabled",
            "Av.Brush.DateRangePicker.Foreground.Disabled",
            "Av.Brush.TimePicker.Foreground.Disabled",
            "Av.Brush.Select.Foreground.Disabled",
            "Av.Brush.Select.Option.Disabled",
            "Av.Brush.Dropdown.Item.Foreground.Disabled",
            "Av.Brush.FormItem.Label.Foreground.Disabled",
        ];

        foreach (var key in keys)
        {
            Assert.True(theme.Semantic.ContainsKey(key), $"缺少语义键 {key}");
            Assert.Null(theme.Semantic[key].Alpha);
        }
    }

    /// <summary>
    /// 禁用态只由画刷表达：组件 XAML 里 <c>:disabled</c> 选择器不得再设置 <c>Opacity</c>。
    /// <para>排除 <c>not(:disabled)</c>（点击反馈）与 <c>state-loading</c> 等非禁用场景。</para>
    /// </summary>
    [Fact]
    public void Disabled_Styles_Do_Not_Set_Opacity()
    {
        var repoRoot = Path.GetDirectoryName(Path.GetDirectoryName(KeysTomlPath))!;
        var offenders = new List<string>();

        foreach (var file in Directory.EnumerateFiles(repoRoot, "*.axaml", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(repoRoot, file);
            // 只审组件主题：跳过演示程序、构建产物与设计稿副本
            if (!relative.StartsWith("Av.", StringComparison.OrdinalIgnoreCase)) continue;
            if (relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
                relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") ||
                relative.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase))
                continue;

            var text = File.ReadAllText(file);
            var cursor = 0;
            while (true)
            {
                var styleStart = text.IndexOf("<Style Selector=", cursor, StringComparison.Ordinal);
                if (styleStart < 0) break;
                var selectorEnd = text.IndexOf('"', text.IndexOf('"', styleStart) + 1);
                if (selectorEnd < 0) break;
                var styleEnd = text.IndexOf("</Style>", selectorEnd, StringComparison.Ordinal);
                if (styleEnd < 0) break;

                var selector = text.Substring(styleStart, selectorEnd - styleStart);
                var body = text.Substring(selectorEnd, styleEnd - selectorEnd);
                cursor = styleEnd + 1;

                if (!selector.Contains(":disabled", StringComparison.Ordinal)) continue;
                if (selector.Contains("not(:disabled)", StringComparison.Ordinal)) continue;
                foreach (System.Text.RegularExpressions.Match setter in
                         System.Text.RegularExpressions.Regex.Matches(body, "<Setter\\b[^>]*>"))
                {
                    var tag = setter.Value;
                    if (!tag.Contains("Property=\"Opacity\"", StringComparison.Ordinal)) continue;
                    // Opacity="1" 是显式复位（父级透明度不外泄），不算"用透明度表达禁用"
                    if (tag.Contains("Value=\"1\"", StringComparison.Ordinal)) continue;
                    offenders.Add($"{relative}: {selector.Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            "以下 :disabled 样式仍在设置 Opacity（禁用态应由实色画刷表达）：" + Environment.NewLine +
            string.Join(Environment.NewLine, offenders));
    }

    /// <summary>
    /// 本仓库模板引用的 Av.* 键必须都能从主题生成（ThemeKeyAuditor）。
    /// 现有 ThemeKeyAuditorTests 固定审计另一份检出目录，本用例按仓库相对路径审计当前检出，
    /// 避免新增禁用画刷键只改模板、忘记补 tokens/*.toml 时静默解析失败。
    /// </summary>
    [Fact]
    public void This_Repo_Template_Keys_Are_All_Resolvable()
    {
        var repoRoot = Path.GetDirectoryName(Path.GetDirectoryName(KeysTomlPath))!;
        var report = ThemeKeyAuditor.Audit(Build(false), repoRoot);

        Assert.True(report.ScannedFiles > 0, "应扫描到 axaml 文件");
        Assert.Empty(report.MissingKeys);
        Assert.Empty(report.UnresolvableSources);
    }

    private static (Color Color, double Alpha) ResolveColorWithAlpha(ThemeDefinition theme, string key, int depth = 0)
    {
        Assert.True(depth < 4, $"语义键引用链过深：{key}");
        Assert.True(theme.Semantic.TryGetValue(key, out var resource), $"缺少语义键 {key}");
        var source = resource!.Source;

        if (source.StartsWith("color:", StringComparison.OrdinalIgnoreCase)
            || source.StartsWith("brush:", StringComparison.OrdinalIgnoreCase))
        {
            var target = source[(source.IndexOf(':') + 1)..];
            return ResolveColorWithAlpha(theme, target, depth + 1);
        }

        Color color;
        if (source.StartsWith("palette:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = source.Split(':');
            Assert.Equal(3, parts.Length);
            Assert.True(theme.Palettes.TryGetValue(parts[1], out var steps), $"缺少调色板 {parts[1]}");
            Assert.True(steps!.TryGetValue(parts[2], out var oklch), $"缺少色阶 {parts[1]}:{parts[2]}");
            color = oklch.ToRgb();
        }
        else if (source.StartsWith("oklch:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = source.Split(':');
            color = new Av.Theme.Coloring.OklchColor(
                double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture),
                double.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture)).ToRgb();
        }
        else
        {
            color = Color.Parse(source);
        }

        return (color, resource.Alpha ?? 1.0);
    }

    private static Color ResolveColor(ThemeDefinition theme, string key)
    {
        var (color, alpha) = ResolveColorWithAlpha(theme, key);
        if (alpha >= 1) return color;

        // 半透明底色按页面底色压平
        var page = theme.IsDark ? Color.Parse("#1F1F1F") : Colors.White;
        return Blend(color, page, alpha);
    }

    private static Color Blend(Color fg, Color bg, double alpha)
    {
        byte C(byte a, byte b) => (byte)Math.Round(a * alpha + b * (1 - alpha));
        return Color.FromRgb(C(fg.R, bg.R), C(fg.G, bg.G), C(fg.B, bg.B));
    }

    private static double ContrastRatio(Color a, Color b)
    {
        var la = RelativeLuminance(a);
        var lb = RelativeLuminance(b);
        var hi = Math.Max(la, lb);
        var lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    private static double RelativeLuminance(Color color)
        => 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);

    private static double Linear(byte channel)
    {
        var c = channel / 255.0;
        return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
