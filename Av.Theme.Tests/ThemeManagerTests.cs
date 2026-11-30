using Avalonia;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Av.Theme.Runtime;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// ThemeManager 单例契约测试（Apply 注入/清除、MotionScale、ThemeChanged）。
/// 规格来源：Document/Av.Theme.md §7 主题管理器。
/// 每个测试结束后恢复全局状态（SetMotionScale(1) + Apply(null)）。
/// </summary>
[Collection("Avalonia")]
public class ThemeManagerTests : IDisposable
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    private ThemeDefinition BuildTheme(bool isDark, string name)
        => ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = name,
            IsDark = isDark,
            KeysTomlPath = KeysTomlPath
        }).Theme;

    public void Dispose()
    {
        ThemeManager.Instance.SetMotionScale(1);
        ThemeManager.Instance.Apply(null);
    }

    private static ResourceDictionary? FindAvThemeDictionary()
    {
        var app = Application.Current;
        if (app == null) return null;
        foreach (var provider in app.Resources.MergedDictionaries)
        {
            if (provider is ResourceDictionary rd
                && rd.TryGetResource("Tag", null, out var tag)
                && Equals(tag, "AvTheme"))
            {
                return rd;
            }
        }
        return null;
    }

    private static int CountAvThemeDictionaries()
    {
        var app = Application.Current!;
        int count = 0;
        foreach (var provider in app.Resources.MergedDictionaries)
        {
            if (provider is ResourceDictionary rd
                && rd.TryGetResource("Tag", null, out var tag)
                && Equals(tag, "AvTheme"))
            {
                count++;
            }
        }
        return count;
    }

    [AvaloniaFact]
    public void Instance_Is_Singleton()
    {
        Assert.Same(ThemeManager.Instance, ThemeManager.Instance);
    }

    [AvaloniaFact]
    public void MotionScale_Default_Is_One()
    {
        Assert.Equal(1, ThemeManager.Instance.MotionScale);
    }

    [AvaloniaFact]
    public void SetMotionScale_Clamps_To_0_2()
    {
        try
        {
            ThemeManager.Instance.SetMotionScale(0.5);
            Assert.Equal(0.5, ThemeManager.Instance.MotionScale);

            ThemeManager.Instance.SetMotionScale(0);
            Assert.Equal(0, ThemeManager.Instance.MotionScale);

            ThemeManager.Instance.SetMotionScale(3);   // 越界上限 → 2
            Assert.Equal(2, ThemeManager.Instance.MotionScale);

            ThemeManager.Instance.SetMotionScale(-1);  // 越界下限 → 0
            Assert.Equal(0, ThemeManager.Instance.MotionScale);
        }
        finally
        {
            ThemeManager.Instance.SetMotionScale(1);
        }
    }

    [AvaloniaFact]
    public void SetMotionScale_Without_Theme_Does_Not_Fire_Event()
    {
        try
        {
            int fired = 0;
            ThemeManager.Instance.ThemeChanged += (_, _) => fired++;

            ThemeManager.Instance.SetMotionScale(0.5);

            Assert.Equal(0, fired);
            Assert.Equal(0.5, ThemeManager.Instance.MotionScale);
        }
        finally
        {
            ThemeManager.Instance.SetMotionScale(1);
        }
    }

    [AvaloniaFact]
    public void SetMotionScale_With_Theme_Fires_ThemeChanged_Only_On_Change()
    {
        try
        {
            var theme = BuildTheme(false, "Motion");
            ThemeManager.Instance.Apply(theme);
            int fired = 0;
            ThemeManager.Instance.ThemeChanged += (_, _) => fired++;

            ThemeManager.Instance.SetMotionScale(0.5);
            Assert.Equal(1, fired);

            // 相同值不再触发（SetMotionScale 内部 early-return）
            ThemeManager.Instance.SetMotionScale(0.5);
            Assert.Equal(1, fired);
            Assert.Equal(0.5, ThemeManager.Instance.MotionScale);
        }
        finally
        {
            ThemeManager.Instance.SetMotionScale(1);
        }
    }

    [AvaloniaFact]
    public void Apply_Injects_ResourceDictionary_Tagged_AvTheme()
    {
        var theme = BuildTheme(false, "Injected");
        ThemeManager.Instance.Apply(theme);

        var dict = FindAvThemeDictionary();
        Assert.NotNull(dict);
        Assert.Same(theme, ThemeManager.Instance.Current);
        Assert.Equal(1, CountAvThemeDictionaries());
    }

    [AvaloniaFact]
    public void Apply_Emits_Palette_Color_And_Brush()
    {
        var theme = BuildTheme(false, "Palette");
        ThemeManager.Instance.Apply(theme);

        var dict = FindAvThemeDictionary()!;
        Assert.True(dict.TryGetValue("Av.Color.Primary.500", out var colorObj));
        var color = Assert.IsType<Color>(colorObj);

        Assert.True(dict.TryGetValue("Av.Brush.Primary.500", out var brushObj));
        var brush = Assert.IsType<SolidColorBrush>(brushObj);
        Assert.Equal(color, brush.Color);
    }

    [AvaloniaFact]
    public void Apply_Resolves_Semantic_Brush_From_Palette()
    {
        var theme = BuildTheme(false, "Semantic");
        ThemeManager.Instance.Apply(theme);

        var dict = FindAvThemeDictionary()!;
        // Av.Brush.Button.Background → ButtonRule → palette:Primary:500
        Assert.True(dict.TryGetValue("Av.Brush.Button.Background", out var brushObj));
        var brush = Assert.IsType<SolidColorBrush>(brushObj);

        var primary = (Color)dict["Av.Color.Primary.500"]!;
        Assert.Equal(primary, brush.Color);
    }

    [AvaloniaFact]
    public void Apply_Emits_Literal_Scalar_Tokens()
    {
        var theme = BuildTheme(false, "Literals");
        ThemeManager.Instance.Apply(theme);

        var dict = FindAvThemeDictionary()!;
        Assert.Equal(14d, dict["Av.FontSize.MD"]);
        Assert.Equal(new CornerRadius(2), dict["Av.Corner.SM"]);
        Assert.Equal(new Thickness(1), dict["Av.Thickness.Alert.Border"]);
        Assert.Equal(32d, dict["Av.Double.ButtonSize.MD"]);
        // 图标几何注册表：路径串应物化为可绑定 Path.Data 的 Geometry 强类型对象
        Assert.IsAssignableFrom<Avalonia.Media.StreamGeometry>(dict["Av.Geometry.Icon.Check"]);
        Assert.IsAssignableFrom<Avalonia.Media.StreamGeometry>(dict["Av.Geometry.Icon.Star"]);
    }

    [AvaloniaFact]
    public void Apply_Emits_Motion_Tokens_As_Typed_Values()
    {
        var theme = BuildTheme(false, "MotionTokens");
        ThemeManager.Instance.Apply(theme);

        var dict = FindAvThemeDictionary()!;
        // Av.Duration.* → TimeSpan（motionLiteral 第二遍处理）
        Assert.Equal(TimeSpan.FromMilliseconds(80), dict["Av.Duration.XS"]);
        Assert.Equal(TimeSpan.FromMilliseconds(150), dict["Av.Duration.Alert.Closed"]);
        // Av.Easing.* → Easing 对象（MaterializeEasing）
        var easing = Assert.IsAssignableFrom<Easing>(dict["Av.Easing.Standard"]);
        Assert.IsType<CubicEaseInOut>(easing);
    }

    [AvaloniaFact]
    public void Apply_Replaces_Existing_Dictionary_Without_Duplicates()
    {
        var light = BuildTheme(false, "Light");
        var dark = BuildTheme(true, "Dark");

        ThemeManager.Instance.Apply(light);
        Assert.Equal(1, CountAvThemeDictionaries());

        ThemeManager.Instance.Apply(dark);
        Assert.Equal(1, CountAvThemeDictionaries());
        Assert.Same(dark, ThemeManager.Instance.Current);

        // 替换后的字典内容应来自新主题（暗色调色板色值）
        var dict = FindAvThemeDictionary()!;
        var expectedDarkColor = dark.Palettes["Neutral"]["50"].ToRgb();
        Assert.Equal(expectedDarkColor, (Color)dict["Av.Color.Neutral.50"]!);
    }

    [AvaloniaFact]
    public void Current_Reflects_Applied_Theme_And_Null_After_Clear()
    {
        var theme = BuildTheme(false, "Current");
        Assert.Null(ThemeManager.Instance.Current);

        ThemeManager.Instance.Apply(theme);
        Assert.Same(theme, ThemeManager.Instance.Current);

        ThemeManager.Instance.Apply(null);
        Assert.Null(ThemeManager.Instance.Current);
    }

    [AvaloniaFact]
    public void Apply_Null_Removes_Tagged_Dictionary()
    {
        var theme = BuildTheme(false, "Clear");
        ThemeManager.Instance.Apply(theme);
        Assert.NotNull(FindAvThemeDictionary());

        ThemeManager.Instance.Apply(null);

        Assert.Null(FindAvThemeDictionary());
        Assert.Equal(0, CountAvThemeDictionaries());
    }

    [AvaloniaFact]
    public void ThemeChanged_Fires_On_Apply_And_Null()
    {
        var theme = BuildTheme(false, "Events");
        var received = new List<ThemeDefinition?>();
        ThemeManager.Instance.ThemeChanged += (_, t) => received.Add(t);

        ThemeManager.Instance.Apply(theme);
        ThemeManager.Instance.Apply(null);

        Assert.Equal(2, received.Count);
        Assert.Same(theme, received[0]);
        Assert.Null(received[1]);
    }

    [AvaloniaFact]
    public void Apply_Same_Instance_Twice_Keeps_Single_Dictionary()
    {
        var theme = BuildTheme(false, "Idempotent");
        ThemeManager.Instance.Apply(theme);
        ThemeManager.Instance.Apply(theme);

        Assert.Equal(1, CountAvThemeDictionaries());
        Assert.Same(theme, ThemeManager.Instance.Current);
    }

    [AvaloniaFact]
    public void SetLogger_Accepts_Custom_Logger()
    {
        var logger = new RecordingLogger();
        ThemeManager.Instance.SetLogger(logger);

        // Apply(null) 会触发 Info 日志（清除主题）
        ThemeManager.Instance.Apply(null);
        Assert.True(logger.Messages.Count > 0);
    }

    private sealed class RecordingLogger : IThemeLogger
    {
        public List<string> Messages { get; } = new();
        public void Debug(string message) => Messages.Add(message);
        public void Info(string message) => Messages.Add(message);
        public void Warn(string message) => Messages.Add(message);
        public void Error(string message) => Messages.Add(message);
    }
}
