using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Av.Design;          // AvDesignHost（库公开入口）
using Av.Theme.Runtime;   // ThemeBuilder / ThemeManager / ThemeOverrides
using Av.Theme.Coloring;  // OklchColor
using Av.Animation;       // AnimationBootstrap
using Avalonia.Controls;  // ResourceDictionary
using Avalonia.Media;     // Color

namespace AvGallery.Services;

/// <summary>
/// 壳层主题服务（Gallery 版）。
/// <para>与作者工作台的关键差异：<b>不探测任何磁盘 <c>Themes/</c> 目录</b>，而是把 <c>Av.Design</c> 包内置主题
/// 复制一份到用户可写位置作为<b>工作副本</b>（<c>%LOCALAPPDATA%\AvGallery\theme-src</c>，
/// 见 <see cref="WorkingThemeDirectory"/>），构建、<c>#include</c> 展开与编辑都在这份副本上进行。</para>
/// <para><b>为什么不直接编辑包的物化目录</b>：<c>AvDesignHost.ThemeKeysPath</c> 指向
/// <c>%TEMP%\Av.Design\&lt;版本&gt;</c>，那是包的主题缓存——在里面改动会静默改变"内置主题"这个基底，
/// 且换包版本时被整体重建丢弃。工作副本与包隔离，才是可放心编辑的位置。</para>
/// <para>启动引导由 <see cref="AvDesignHost.Configure"/> 完成（见 App.axaml.cs）；
/// 本服务只负责「换主色 / 明暗切换 / 自定义主题 / 主题实验台运行时构建」。</para>
/// </summary>
public partial class ThemeService : ObservableObject
{
    /// <summary>主题键审计需要仓库根，NuGet 消费方没有该上下文，故 Gallery 不开启该审计。</summary>

    [ObservableProperty]
    private ThemeVariant _currentTheme = ThemeVariant.Default;

    [ObservableProperty]
    private bool _isDarkTheme = false;

    /// <summary>
    /// 当前主色基准（仅 C/H 参与调色板生成，L 由调色板分布决定）。
    /// 默认值为顶栏默认色板「靛蓝 #3B82F6」（Oklch 0.6231 / 0.1880 / 259.8）。
    /// </summary>
    private OklchColor _primaryBase = new(0.6231, 0.1880, 259.8);

    /// <summary>用户是否改过主色。未改过时明暗切换直接走 AvDesignHost.SetThemeVariant（包内置主题）。</summary>
    private bool _primaryOverridden;

    private string? _keysPath;                  // 工作副本的 keys.toml 路径

    public event Action<ThemeVariant>? ThemeChanged;

    /// <summary>当前主色基准。</summary>
    public OklchColor PrimaryBase => _primaryBase;

    /// <summary>工作副本 keys.toml 的绝对路径（主题编辑器会话据此 ParseGraph 并缓存）。</summary>
    public string? KeysTomlPath => _keysPath;

    /// <summary>
    /// 同步壳状态并确保 keys 路径就绪。主题本身已由 AvDesignHost.Configure() 应用，这里不重复构建。
    /// </summary>
    public void InitializeTheme()
    {
        _keysPath = ResolveWorkingKeysPath();

        if (Application.Current == null) return;
        var current = Application.Current.RequestedThemeVariant ?? ThemeVariant.Default;
        CurrentTheme = current;
        IsDarkTheme = current == ThemeVariant.Dark;
    }

    public void ToggleTheme() => SetTheme(IsDarkTheme ? ThemeVariant.Light : ThemeVariant.Dark);

    /// <summary>
    /// 切换主色（把颜色转 OKLCH 作为 PrimaryBase 重建整棵主题）。
    /// 重建前先按当前 RequestedThemeVariant 校准明暗标志，避免与页面内自行切换的变体脱节。
    /// </summary>
    public void SetPrimaryColor(Color color)
    {
        if (Application.Current == null) return;

        var requested = Application.Current.RequestedThemeVariant ?? ThemeVariant.Default;
        if ((requested == ThemeVariant.Dark) != IsDarkTheme)
        {
            CurrentTheme = requested;
            IsDarkTheme = requested == ThemeVariant.Dark;
        }

        _primaryBase = OklchColor.FromRgb(color);
        _primaryOverridden = true;
        ApplyBuilt(IsDarkTheme);
    }

    public void SetTheme(ThemeVariant theme)
    {
        if (Application.Current == null) return;

        var isDark = theme == ThemeVariant.Dark;
        CurrentTheme = theme;
        IsDarkTheme = isDark;

        if (_primaryOverridden || _keysPath == null)
        {
            // 用户改过主色：按当前主色重建（库入口只认内置默认主色）。
            ApplyBuilt(isDark);
        }
        else
        {
            // 未改过主色：走库公开入口（内部 = 重建主题字典 + 设置请求变体 + 重同步动画）。
            AvDesignHost.SetThemeVariant(isDark);
        }

        ThemeChanged?.Invoke(theme);
    }

    /// <summary>
    /// 主题实验台入口：用编辑框里的 keys.toml 原文 + 主色 + 明暗即时构建并应用，返回构建结果（含生成的 theme.toml）。
    /// <c>#include</c> 以工作副本目录（<see cref="WorkingThemeDirectory"/>）为基准展开。
    /// </summary>
    public ThemeBuilder.Result? ApplyRuntimeKeys(string rawKeys, bool isDark, string themeName, string primaryHex)
    {
        if (string.IsNullOrWhiteSpace(rawKeys)) return null;
        try
        {
            var expanded = ExpandIncludesInline(rawKeys);
            var primary = ThemeBuilder.FromHex(primaryHex);
            var result = ThemeBuilder.Build(new ThemeBuilder.Options
            {
                Name = themeName,
                IsDark = isDark,
                PrimaryBase = primary,
                KeysToml = expanded,
                ProduceToml = true
            });

            CurrentTheme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
            IsDarkTheme = isDark;
            ThemeManager.Instance.Apply(result.Theme);
            if (Application.Current != null)
                Application.Current.RequestedThemeVariant = CurrentTheme;

            // 动画需要按同一份 keys 重新引导：先把展开后的内容落到可写位置再走文件路径管线。
            var tempKeysPath = WriteRuntimeKeys(expanded);
            if (tempKeysPath != null && Application.Current?.Resources is ResourceDictionary rd)
            {
                if (!AnimationBootstrap.IsInitialized)
                    AnimationBootstrap.InitializeFromKeys(tempKeysPath, rd);
                else
                    AnimationBootstrap.ReinitializeFromKeys(tempKeysPath, rd);

                // 订阅 ThemeManager.ThemeChanged，主题被换时自动同步动画资源
                AnimationBootstrap.InitializeFromResources(rd);
            }

            ThemeChanged?.Invoke(CurrentTheme);
            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] ApplyRuntimeKeys failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 合成应用用户主题：包内置 keys.toml 推导 + 用户覆盖集，一步构建并应用。
    /// 编辑器会话 / 业务 App 加载 *.user.toml 后调用此入口。
    /// </summary>
    /// <param name="overrides">用户覆盖集（可变会话状态：改后重调本方法即重算）。</param>
    /// <param name="isDark">明暗模式。</param>
    /// <param name="themeName">主题名（空则取 overrides.Name，再缺省 "GalleryTheme"）。</param>
    public ThemeBuilder.Result? ApplyUserTheme(ThemeOverrides overrides, bool isDark, string? themeName = null)
    {
        if (_keysPath == null || !File.Exists(_keysPath)) return null;
        var name = string.IsNullOrWhiteSpace(themeName)
            ? (string.IsNullOrWhiteSpace(overrides.Name) ? "GalleryTheme" : overrides.Name)
            : themeName;
        try
        {
            var result = ThemeBuilder.Build(new ThemeBuilder.Options
            {
                Name = name,
                IsDark = isDark,
                KeysTomlPath = _keysPath,
                Overrides = overrides,
                ProduceToml = false
            });
            ApplyResult(result.Theme, isDark);
            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] ApplyUserTheme failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 主题已被外部（如主题编辑器会话）直接应用：仅同步壳状态与订阅者，不重建主题。
    /// 编辑器页完成 Compose+Apply 后调用，保证顶栏明暗开关/订阅者与当前主题一致。
    /// </summary>
    public void NotifyExternalApply(bool isDark)
    {
        CurrentTheme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        IsDarkTheme = isDark;
        if (Application.Current != null)
            Application.Current.RequestedThemeVariant = CurrentTheme;
        ThemeChanged?.Invoke(CurrentTheme);
    }

    /// <summary>按当前主色基准构建并应用主题（包内置 keys 为基底）。</summary>
    private void ApplyBuilt(bool isDark)
    {
        if (_keysPath == null || !File.Exists(_keysPath)) return;
        try
        {
            var result = ThemeBuilder.Build(new ThemeBuilder.Options
            {
                Name = "GalleryTheme",
                IsDark = isDark,
                PrimaryBase = _primaryBase,
                KeysTomlPath = _keysPath,
                ProduceToml = false
            });
            ApplyResult(result.Theme, isDark);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] Build/Apply failed: {ex.Message}");
        }
    }

    private void ApplyResult(ThemeDefinition theme, bool isDark)
    {
        // 先 Apply 再设置 RequestedThemeVariant（确保 Avalonia 触发 DynamicResource 重解析时
        // ThemeManager 的 flat 字典已是新值）。
        CurrentTheme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        IsDarkTheme = isDark;
        ThemeManager.Instance.Apply(theme);
        if (Application.Current != null)
            Application.Current.RequestedThemeVariant = CurrentTheme;

        SyncAnimations();
    }

    /// <summary>按包内置 keys 重同步动画资源（换主色后仍用同一份 keys）。</summary>
    private void SyncAnimations()
    {
        if (Application.Current?.Resources is not ResourceDictionary rd) return;
        var path = _keysPath;
        if (path == null || !File.Exists(path)) return;
        try
        {
            if (!AnimationBootstrap.IsInitialized)
                AnimationBootstrap.InitializeFromKeys(path, rd);
            else
                AnimationBootstrap.ReinitializeFromKeys(path, rd);
            AnimationBootstrap.InitializeFromResources(rd);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] SyncAnimations failed: {ex.Message}");
        }
    }

    /// <summary>
    /// 把实验台的 keys.toml 原文（含 <c>#include</c>）就地展开——相对路径以工作副本目录为基准。
    /// 库内 KeysTomlPreprocessor 为 internal，消费方无法直接调用，故此处做等价展开。
    /// </summary>
    private string ExpandIncludesInline(string raw)
    {
        var themesDir = ResolveWorkingThemesDirectory();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sb = new StringBuilder();

        void ProcessLines(string content, string baseDir)
        {
            using var reader = new StringReader(content);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                var trimmed = line.TrimStart();
                if (trimmed.StartsWith("#include", StringComparison.Ordinal))
                {
                    var rest = trimmed.Substring("#include".Length).Trim();
                    if (rest.StartsWith('"') && rest.EndsWith('"'))
                    {
                        var rel = rest.Trim('"');
                        var full = Path.GetFullPath(Path.Combine(baseDir, rel));
                        if (File.Exists(full) && visited.Add(full))
                            ProcessLines(File.ReadAllText(full), Path.GetDirectoryName(full)!);
                        continue;
                    }
                }
                sb.AppendLine(line);
            }
        }

        if (themesDir != null) ProcessLines(raw, themesDir);
        else sb.Append(raw);
        return sb.ToString();
    }

    /// <summary>
    /// 展开后的运行时 keys 落盘到用户可写位置（<c>%LOCALAPPDATA%\AvGallery\runtime.keys.toml</c>），
    /// 供 AnimationBootstrap 的既有文件路径管线使用。不写应用目录（避免 Program Files 只读场景失败）。
    /// </summary>
    private static string? WriteRuntimeKeys(string expanded)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AvGallery");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "runtime.keys.toml");
            File.WriteAllText(path, expanded, new UTF8Encoding(false));
            return path;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] WriteRuntimeKeys failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 主题工作副本目录（<c>%LOCALAPPDATA%\AvGallery\theme-src</c>）：包内置主题整树的用户可写副本。
    /// 首次访问时创建；包版本变化时整体重建（按 <c>.package-version</c> 标记比对）。
    /// </summary>
    public static string WorkingThemeDirectory => _workingThemeDirectory ??= EnsureWorkingThemeCopy();

    private static string? _workingThemeDirectory;

    private static string EnsureWorkingThemeCopy()
    {
        var dst = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AvGallery", "theme-src");
        try
        {
            var src = AvDesignHost.ThemesDirectory;   // 包的物化目录：视作只读缓存
            var version = typeof(AvDesignHost).Assembly.GetName().Version?.ToString() ?? "0.0.0";
            var marker = Path.Combine(dst, ".package-version");

            var upToDate = Directory.Exists(dst)
                           && File.Exists(marker)
                           && File.ReadAllText(marker).Trim() == version
                           && File.Exists(Path.Combine(dst, "keys.toml"));
            if (upToDate) return dst;

            if (Directory.Exists(dst)) Directory.Delete(dst, recursive: true);
            CopyTree(src, dst);
            File.WriteAllText(marker, version, new UTF8Encoding(false));
            return dst;
        }
        catch (Exception ex)
        {
            // 副本不可用时不阻断应用：退回直接读包目录（只读使用，编辑功能失效）
            Console.WriteLine($"[ThemeService] 主题工作副本准备失败，回退到包内置目录: {ex.Message}");
            return AvDesignHost.ThemesDirectory;
        }
    }

    private static void CopyTree(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);
        foreach (var file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(targetDir, Path.GetRelativePath(sourceDir, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private string? ResolveWorkingKeysPath()
    {
        try
        {
            var path = Path.Combine(WorkingThemeDirectory, "keys.toml");
            return File.Exists(path) ? path : null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] ResolveWorkingKeysPath failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>工作副本目录（<c>#include</c> 相对路径以此为基准）。</summary>
    private string? ResolveWorkingThemesDirectory()
    {
        try
        {
            var dir = WorkingThemeDirectory;
            return Directory.Exists(dir) ? dir : null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] ResolveWorkingThemesDirectory failed: {ex.Message}");
            return null;
        }
    }

    public string GetThemeDisplayName() => IsDarkTheme ? "暗色模式" : "浅色模式";
    public string GetToggleButtonText() => IsDarkTheme ? "亮色" : "浅色";
}
