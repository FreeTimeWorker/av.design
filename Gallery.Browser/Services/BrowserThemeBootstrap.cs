using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Av.Animation;
using Av.Design;
using Av.Theme.Coloring;
using Av.Theme.Runtime;
using Av.Theme.Tokens;

namespace AvGallery.Services;

/// <summary>
/// 浏览器端主题引导：WASM 没有可写的本地文件系统，不能走 AvDesignHost.Configure() 的
/// “嵌入主题 → 临时目录 → 文件管线”。这里直接从 Av.Design 程序集的嵌入资源读取
/// keys.toml / tokens/*.toml，在内存中展开 #include 后交给 ThemeBuilder 构建主题。
/// </summary>
public static class BrowserThemeBootstrap
{
    private const string LinkMarker = ".ThemeSrc.";
    private const string SystemFontStack = "Microsoft YaHei UI, Noto Sans SC, Noto Sans CJK SC, Source Han Sans SC, WenQuanYi Micro Hei, PingFang SC, Segoe UI, Arial, sans-serif";
    private const string MonoFontStack = "Cascadia Code, Consolas, monospace";
    private const string BrowserFontFamily = "avares://AvGallery/Assets/Fonts#Noto Sans CJK SC";
    private static string? _expandedKeys;

    /// <summary>内存中展开后的完整 keys.toml（含全部 tokens，字体令牌已指向随站点下发的 CJK 字体子集）。</summary>
    public static string ExpandedKeys => _expandedKeys ??= BuildExpandedKeys()
        .Replace(SystemFontStack, BrowserFontFamily, StringComparison.Ordinal)
        .Replace(MonoFontStack, BrowserFontFamily, StringComparison.Ordinal);

    public static void Configure(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // 与 AvDesignHost.Configure 顺序一致：先 FormItem 变体跟踪，再并入组件样式，最后应用主题。
        Av.FormItem.Services.ThemeService.Initialize(app);
        foreach (var uri in AvDesignHost.ComponentStyles)
        {
            var styles = (Styles)AvaloniaXamlLoader.Load(new Uri(uri));
            app.Styles.Add(styles);
        }

        var isDark = app.RequestedThemeVariant == ThemeVariant.Dark;
        Apply(app, isDark, new OklchColor(0.66, 0.14, 220));
    }

    public static void Apply(Application app, bool isDark, OklchColor primaryBase)
    {
        var result = ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = AvDesignHost.DefaultThemeName,
            IsDark = isDark,
            PrimaryBase = primaryBase,
            KeysToml = ExpandedKeys,
        });

        ThemeManager.Instance.Apply(result.Theme);
        app.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;

        if (app.Resources is ResourceDictionary rd)
        {
            var graph = KeysTomlParser.Parse(ExpandedKeys, "browser", null);
            AnimationResourceBuilder.Emit(graph, rd);
            AnimationBootstrap.InitializeFromResources(rd);
        }
    }

    private static string BuildExpandedKeys()
    {
        var asm = typeof(AvDesignHost).Assembly;
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in asm.GetManifestResourceNames())
        {
            var i = name.IndexOf(LinkMarker, StringComparison.Ordinal);
            if (i < 0) continue;
            var rel = name[(i + LinkMarker.Length)..];
            if (!rel.EndsWith(".toml", StringComparison.OrdinalIgnoreCase)) continue;
            // 与 Av.Design/EmbeddedThemeSource.cs 相同的资源名还原规则：目录分隔点 ↔ '/'
            rel = rel[..^".toml".Length].Replace('.', '/') + ".toml";
            using var stream = asm.GetManifestResourceStream(name);
            if (stream is null) continue;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            files[rel] = reader.ReadToEnd();
        }

        if (!files.ContainsKey("keys.toml"))
            throw new InvalidOperationException("Av.Design 内置主题资源未找到（EmbeddedResource Themes/**/*.toml 缺失）。");

        var sb = new StringBuilder();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Expand(string path)
        {
            path = path.Replace('\\', '/').TrimStart('/');
            if (!files.TryGetValue(path, out var content) || !visited.Add(path)) return;
            var slash = path.LastIndexOf('/');
            var dir = slash >= 0 ? path[..(slash + 1)] : "";
            foreach (var raw in content.Split('\n'))
            {
                var line = raw.TrimEnd('\r');
                var trimmed = line.TrimStart();
                if (trimmed.StartsWith("#include", StringComparison.Ordinal))
                {
                    var rest = trimmed["#include".Length..].Trim();
                    if (rest.Length >= 2 && rest[0] == '"' && rest[^1] == '"')
                    {
                        Expand(NormalizeRelative(dir, rest[1..^1]));
                        continue;
                    }
                }
                sb.Append(line).Append('\n');
            }
        }

        Expand("keys.toml");
        return sb.ToString();
    }

    private static string NormalizeRelative(string baseDir, string relative)
    {
        var parts = new List<string>();
        foreach (var p in (baseDir + relative.Replace('\\', '/')).Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (p == ".") continue;
            if (p == "..")
            {
                if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
            }
            else
            {
                parts.Add(p);
            }
        }
        return string.Join('/', parts);
    }
}
