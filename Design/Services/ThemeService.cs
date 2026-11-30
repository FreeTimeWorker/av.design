using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Av.Theme.Runtime; // ThemeBuilder & ThemeManager
using Av.Theme.Coloring; // OklchColor
using Av.Animation;      // AnimationBootstrap
using Avalonia.Controls; // ResourceDictionary
using Avalonia.Media;    // Color

namespace Design.Services;

public partial class ThemeService : ObservableObject
{
    [ObservableProperty]
    private ThemeVariant _currentTheme = ThemeVariant.Default;

    [ObservableProperty]
    private bool _isDarkTheme = false;

    /// <summary>
    /// 当前主色基准（仅 C/H 参与调色板生成，L 由调色板分布决定）。
    /// 默认值与 ThemeBuilder.Options 默认一致（Oklch 0.66/0.14/220），保证改造前后启动观感不变。
    /// </summary>
    private OklchColor _primaryBase = new(0.66, 0.14, 220);

    private string? _keysPath; // keys.toml absolute path

    public event Action<ThemeVariant>? ThemeChanged;

    /// <summary>当前主色基准。</summary>
    public OklchColor PrimaryBase => _primaryBase;

    /// <summary>已解析的 keys.toml 路径（编辑器会话用同一路径做 ParseGraph 缓存）。</summary>
    public string? KeysTomlPath => _keysPath;

    /// <summary>
    /// Initialize theme (optionally with keys.toml path) and build both Theme + Animation resources.
    /// </summary>
    public void InitializeTheme(string? keysPath = null)
    {
        _keysPath = ResolveKeysPath(keysPath);
        if (Application.Current != null)
        {
            var current = Application.Current.RequestedThemeVariant ?? ThemeVariant.Default;
            CurrentTheme = current;
            IsDarkTheme = current == ThemeVariant.Dark;
            BuildAndApplyUnified();
        }
    }

    public void ToggleTheme()
    {
        if (Application.Current != null)
        {
            var newTheme = IsDarkTheme ? ThemeVariant.Light : ThemeVariant.Dark;
            SetTheme(newTheme);
        }
    }

    /// <summary>
    /// 切换主色（参考 PlotInfoImport：把颜色转 OKLCH 作为 PrimaryBase 重建整棵主题）。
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
        BuildAndApplyUnified();
    }

    public void SetTheme(ThemeVariant theme)
    {
        if (Application.Current != null)
        {
            // 先更新状态和重建主题字典，再切换 RequestedThemeVariant
            // 确保 Avalonia 的 ThemeVariant 系统触发 DynamicResource 重解析时，
            // ThemeManager 的 flat 字典已经是新值，不会出现旧值覆盖新值的时序问题。
            CurrentTheme = theme;
            IsDarkTheme = theme == ThemeVariant.Dark;
            BuildAndApplyUnified();
            Application.Current.RequestedThemeVariant = theme;
            ThemeChanged?.Invoke(theme);
        }
    }

    /// <summary>
    /// Apply runtime edited keys (raw text from editor) plus primary color & dark mode, returning build result.
    /// Includes simple #include expansion relative to /Themes directory.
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

            // set RequestedThemeVariant to align Avalonia base theme
            if (Application.Current != null)
            {
                // 先 Apply 再设置 RequestedThemeVariant，保持与 SetTheme 一致的顺序
                CurrentTheme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
                IsDarkTheme = isDark;
                ThemeManager.Instance.Apply(result.Theme);
                Application.Current.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
            }

            // Write expanded content to a temp file for AnimationBootstrap (so it can re-expand transitions consistently)
            var tempDir = Path.Combine(AppContext.BaseDirectory, "TempRuntimeTheme");
            Directory.CreateDirectory(tempDir);
            var tempKeysPath = Path.Combine(tempDir, "runtime.keys.toml");
            File.WriteAllText(tempKeysPath, expanded, Encoding.UTF8);

            if (Application.Current?.Resources is ResourceDictionary rd)
            {
                if (!AnimationBootstrap.IsInitialized)
                    AnimationBootstrap.InitializeFromKeys(tempKeysPath, rd);
                else
                    AnimationBootstrap.ReinitializeFromKeys(tempKeysPath, rd);

                // Subscribe ThemeManager.ThemeChanged to auto-sync animations
                AnimationBootstrap.InitializeFromResources(rd);
            }

            return result;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] ApplyRuntimeKeys failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// 合成应用用户主题（D1/D2）：库默认 keys.toml 推导 + 用户覆盖集，一步构建并应用。
    /// 编辑器会话 / 业务 App 加载 *.user.toml 后调用此入口。
    /// </summary>
    /// <param name="overrides">用户覆盖集（可变会话状态：改后重调本方法即重算）。</param>
    /// <param name="isDark">明暗模式。</param>
    /// <param name="themeName">主题名（空则取 overrides.Name，再缺省 "AppTheme"）。</param>
    public ThemeBuilder.Result? ApplyUserTheme(ThemeOverrides overrides, bool isDark, string? themeName = null)
    {
        if (_keysPath == null || !File.Exists(_keysPath)) return null;
        var name = string.IsNullOrWhiteSpace(themeName)
            ? (string.IsNullOrWhiteSpace(overrides.Name) ? "AppTheme" : overrides.Name)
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

    private void ApplyResult(Av.Theme.Runtime.ThemeDefinition theme, bool isDark)
    {
        // 先 Apply 再设置 RequestedThemeVariant，保持与 SetTheme 一致的顺序
        // （确保 Avalonia 触发 DynamicResource 重解析时 flat 字典已是新值）。
        CurrentTheme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        IsDarkTheme = isDark;
        ThemeManager.Instance.Apply(theme);
        if (Application.Current != null)
            Application.Current.RequestedThemeVariant = CurrentTheme;

        SyncAnimations();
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

    private void SyncAnimations()
    {
        if (Application.Current?.Resources is not ResourceDictionary rd) return;
        if (_keysPath == null || !File.Exists(_keysPath)) return;
        try
        {
            if (!AnimationBootstrap.IsInitialized)
                AnimationBootstrap.InitializeFromKeys(_keysPath, rd);
            else
                AnimationBootstrap.ReinitializeFromKeys(_keysPath, rd);
            AnimationBootstrap.InitializeFromResources(rd);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] SyncAnimations failed: {ex.Message}");
        }
    }

    private void BuildAndApplyUnified()
    {
        if (_keysPath == null || !File.Exists(_keysPath)) return; // silent if no keys.toml
        try
        {
            var result = ThemeBuilder.Build(new ThemeBuilder.Options
            {
                Name = "AppTheme",
                IsDark = IsDarkTheme,
                PrimaryBase = _primaryBase,
                KeysTomlPath = _keysPath,
                ProduceToml = false
            });
            ThemeManager.Instance.Apply(result.Theme);
#if DEBUG
            RunThemeKeyAudit(result.Theme);
#endif

            SyncAnimations();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] Build/Apply failed: {ex.Message}");
        }
    }

    private string ExpandIncludesInline(string raw)
    {
        // Simple DFS include expansion (#include "relative.toml") relative to Themes directory.
        var themesDir = Path.Combine(AppContext.BaseDirectory, "Themes");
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
                        {
                            ProcessLines(File.ReadAllText(full), Path.GetDirectoryName(full)!);
                        }
                        continue;
                    }
                }
                sb.AppendLine(line);
            }
        }
        ProcessLines(raw, themesDir);
        return sb.ToString();
    }

    /// <summary>
    /// Debug 模式：审计主题键完整性，把"模板引用了但主题未生成"的键输出到控制台，
    /// 避免 DynamicResource 静默失败（透明/默认色）难以定位。
    /// </summary>
    private void RunThemeKeyAudit(ThemeDefinition theme)
    {
        try
        {
            if (_keysPath == null) return;
            var repoRoot = Path.GetDirectoryName(Path.GetDirectoryName(_keysPath));
            if (repoRoot == null || !Directory.Exists(repoRoot)) return;
            ThemeKeyAuditor.Print(ThemeKeyAuditor.Audit(theme, repoRoot));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ThemeService] ThemeKeyAudit failed: {ex.Message}");
        }
    }

    private string? ResolveKeysPath(string? provided)
    {
        // 1. 优先使用显式提供的路径
        if (!string.IsNullOrWhiteSpace(provided) && File.Exists(provided)) return Path.GetFullPath(provided);

        try
        {
            // 2. 优先从当前工作目录（启动目录）查找
            var workingDir = Directory.GetCurrentDirectory();
            var candidateWorking = Path.Combine(workingDir, "Themes", "keys.toml");
            if (File.Exists(candidateWorking)) return candidateWorking;

            // 3. 然后从应用程序目录查找
            var baseDir = AppContext.BaseDirectory;
            var candidateBase = Path.Combine(baseDir, "Themes", "keys.toml");
            if (File.Exists(candidateBase)) return candidateBase;
        }
        catch { }
        return null;
    }

    public string GetThemeDisplayName() => IsDarkTheme ? "暗色模式" : "浅色模式";
    public string GetToggleButtonText() => IsDarkTheme ? "亮色" : "浅色";
}