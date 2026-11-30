using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Media;
using Av.Theme.Semantic;
using Av.Theme.Tokens;
using Av.Theme.Coloring;
using System.IO;
using System.Globalization;

namespace Av.Theme.Runtime;

/// <summary>
/// ThemeManager simplified for new key prefixes (Av.Double.*, Av.Thickness.*).
/// 主题管理器：负责把 ThemeDefinition 中的调色板、语义映射、字面料等资源转换成 Avalonia 运行时 ResourceDictionary。
/// 支持的语义前缀示例：Av.Color.*, Av.Brush.*, Av.FontSize.*, Av.Double.*, Av.Thickness.*, Av.Corner.*, Av.Duration.* 等。
/// </summary>
public sealed class ThemeManager
{
    /// <summary>
    /// 单例实例。// Singleton instance
    /// </summary>
    public static ThemeManager Instance { get; } = new();

    private readonly object _gate = new(); // 线程锁 / synchronization gate
    private ThemeDefinition? _current;      // 当前已应用的主题定义 current theme
    private IThemeLogger _logger = NullThemeLogger.Instance; // 日志实现 logger
    private double _motionScale = 1.0; // 运行时 Motion 缩放（Reduced Motion 可设置为 0~1）/ animation scale factor

    /// <summary>当前主题（可能为 null 表示未加载）。</summary>
    public ThemeDefinition? Current => _current;

    /// <summary>主题变更事件：当调用 Apply() 后（包括清空）触发。</summary>
    public event EventHandler<ThemeDefinition?>? ThemeChanged;

    private ThemeManager() { }

    /// <summary>
    /// 设置日志实现。
    /// </summary>
    public void SetLogger(IThemeLogger logger) => _logger = logger ?? NullThemeLogger.Instance;

    /// <summary>
    /// 设置动效缩放 (0=禁用动画, 1=正常)。在下次 Apply 时生效；如需立即刷新，可手动重新调用 Apply(Current)。
    /// Set motion / animation scale (0 disables, 1 normal). Re-apply current theme to make it effective immediately.
    /// </summary>
    public void SetMotionScale(double scale)
    {
        if (scale < 0) scale = 0;
        if (scale > 2) scale = 2; // 上限保护 / clamp upper bound
        lock (_gate)
        {
            if (Math.Abs(_motionScale - scale) < 0.0001) return; // 若未变化则忽略 / ignore if no change
            _motionScale = scale;
        }
        // 若已有主题，主动重新应用以刷新动效资源
        if (Current != null)
        {
            Apply(Current);
        }
    }

    /// <summary>
    /// 当前动效缩放（0=禁用动画，1=正常）。组件据此判断 ReducedMotion 降级。
    /// Current motion scale (0 disables animations, 1 normal). Components use it for ReducedMotion fallback.
    /// </summary>
    public double MotionScale
    {
        get
        {
            lock (_gate)
            {
                return _motionScale;
            }
        }
    }

    /// <summary>
    /// 应用主题（可为 null 表示清空）。重复调用同一个实例时，如果仅仅是动效缩放变化也会重新发射；因此不直接 return。
    /// Apply a theme. If theme is null clears existing tagged dictionary. Re-applying same reference is idempotent except motion scale refresh.
    /// </summary>
    public void Apply(ThemeDefinition? theme)
    {
        lock (_gate)
        {
            if (ReferenceEquals(theme, _current) && theme != null)
            {
                _logger.Debug("ThemeManager.Apply: same theme instance, skipping.");
                // 但如果只是 MotionScale 改变，需要继续重新发射；因此不直接 return。
            }

            var app = Application.Current;
            if (app == null)
            {
                // 应用程序还未初始化（例如早期生命周期）时记录警告，仍然更新内部状态。
                _logger.Warn("ThemeManager.Apply: Application.Current is null.");
                _current = theme; // still update state
                ThemeChanged?.Invoke(this, _current);
                return;
            }

            // 查找已注入的主题资源字典（以 Tag==AvTheme 标记）。
            var merged = app.Resources.MergedDictionaries; // IList<IResourceProvider>
            int existingIndex = -1;
            ResourceDictionary? existingDict = null;
            for (int i = 0; i < merged.Count; i++)
            {
                if (merged[i] is ResourceDictionary rd && rd.TryGetResource("Tag", null, out var tagVal) && Equals(tagVal, "AvTheme"))
                {
                    existingIndex = i;
                    existingDict = rd;
                    break;
                }
            }

            if (theme == null)
            {
                // 传入 null => 清除主题资源字典。
                if (existingIndex >= 0)
                {
                    merged.RemoveAt(existingIndex);
                }
                _current = null;
                ThemeChanged?.Invoke(this, null);
                _logger.Info("ThemeManager: cleared theme.");
                return;
            }

            // 新建主题资源字典，并标记 Tag=AvTheme 便于识别与替换。
            var newDict = new ResourceDictionary { ["Tag"] = "AvTheme" };

            // Collect motion literal staging so we can process transitions after durations/easings exist.
            var motionLiteral = new List<(string key,string raw)>();

            // 0. 处理字面量（非颜色）类型的 tokens，例如 Double / Thickness / Corner / FontSize / FontFamily / Duration 等。
            // 遍历所有语义资源中以 literal: 开头的来源，并根据 Key 前缀解析为具体类型。
            foreach (var kv in theme.Semantic)
            {
                var key = kv.Key;
                var sr = kv.Value;
                if (!sr.Source.StartsWith("literal:", StringComparison.OrdinalIgnoreCase)) continue;
                var raw = sr.Source.Substring("literal:".Length).Trim();

                // Motion kinds handled after base scalar parsing
                if (key.StartsWith("Av.Easing.") || key.StartsWith("Av.Transition.") || key.StartsWith("Av.Duration."))
                {
                    motionLiteral.Add((key, raw));
                    continue;
                }

                object obj = raw; // 默认字符串 / default keep raw string
                try
                {
                    if (key.StartsWith("Av.FontSize."))
                    {
                        if (TryParseDouble(raw, out var d)) obj = d; else WarnExpect(key, raw, "double(FontSize)");
                    }
                    else if (key.StartsWith("Av.Double."))
                    {
                        if (TryParseDouble(raw, out var d)) obj = d; else WarnExpect(key, raw, "double(Av.Double)");
                    }
                    else if (key.StartsWith("Av.Thickness."))
                    {
                        obj = ParseThicknessList(key, raw);
                    }
                    else if (key.StartsWith("Av.Corner."))
                    {
                        obj = ParseCornerRadiusList(key, raw);
                    }
                    else if (key.StartsWith("Av.FontFamily."))
                    {
                        obj = BuildFontFamilyWithFallback(raw, key);
                    }
                    else if (key.StartsWith("Av.Geometry."))
                    {
                        // 图标/几何资产：Path mini-language 路径串 -> StreamGeometry（统一图标语言第 1 层）
                        obj = Avalonia.Media.StreamGeometry.Parse(raw);
                    }
                    else if (key.StartsWith("Av.BoxShadows."))
                    {
                        // 空格分隔的阴影值，如 "0 2 8 0 #26000000"（多阴影以逗号分隔）
                        obj = Avalonia.Media.BoxShadows.Parse(raw);
                    }
                    else if (key.StartsWith("Av.Duration."))
                    {
                        // 已迁移到 Av.Animation，直接保留原始字符串或忽略
                        obj = raw;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn($"Failed to materialize literal token '{key}' value '{raw}': {ex.Message}");
                }
                newDict[key] = obj;
            }

            // 0.5 处理运动类 Token（Easing / Transition），在基础标量之后发射
            foreach (var (mKey, mRaw) in motionLiteral)
            {
                try
                {
                    if (mKey.StartsWith("Av.Duration."))
                    {
                        // Duration: 尝试解析为 TimeSpan
                        if (int.TryParse(mRaw, out var ms))
                            newDict[mKey] = System.TimeSpan.FromMilliseconds(ms);
                        else if (System.TimeSpan.TryParse(mRaw, out var ts))
                            newDict[mKey] = ts;
                        else
                            newDict[mKey] = mRaw;
                    }
                    else if (mKey.StartsWith("Av.Easing."))
                    {
                        // Easing: 解析为 Avalonia Easing 对象（XAML Transition.Easing 为强类型，
                        // DynamicResource 绑定字符串会抛 InvalidCastException）。与
                        // AnimationResourceBuilder.Emit 共用 MotionTokens 物化逻辑，保证类型一致。
                        newDict[mKey] = Tokens.MotionTokens.MaterializeEasing(mRaw);
                    }
                    else if (mKey.StartsWith("Av.Transition."))
                    {
                        // Transition: 存储为 DSL 字符串，由动画系统解析
                        newDict[mKey] = mRaw;
                    }
                    else
                    {
                        newDict[mKey] = mRaw;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn($"Failed to materialize motion token '{mKey}' value '{mRaw}': {ex.Message}");
                }
            }

            // 1. 发射调色板颜色与画刷：把 ThemeDefinition.Palettes 中的 OKLCH 数据转换为 sRGB Color 和 SolidColorBrush。
            foreach (var (paletteName, steps) in theme.Palettes)
            {
                foreach (var (step, oklch) in steps)
                {
                    var colorKey = $"Av.Color.{paletteName}.{step}";
                    var brushKey = $"Av.Brush.{paletteName}.{step}";
                    var avaloniaColor = oklch.ToRgb();
                    newDict[colorKey] = avaloniaColor;        // 颜色对象
                    newDict[brushKey] = new SolidColorBrush(avaloniaColor); // 对应画刷
                }
            }

            // 2. 解析语义映射（Color / Brush）。这里的 SemanticResource.Source 有多种语法：
            //    palette:Name:Step  / color:ExistingColorKey / brush:ExistingBrushKey / oklch:L:C:H / literal:value
            // 先收集颜色和画刷类的 Key，再尝试解析，未解析成功的第二轮重试（处理前后依赖）。
            var colors = theme.Semantic.Values.Where(s => s.Key.StartsWith("Av.Color.")).OrderBy(s => s.Key).ToList();
            var brushes = theme.Semantic.Values.Where(s => s.Key.StartsWith("Av.Brush.")).OrderBy(s => s.Key).ToList();

            var unresolved = new List<SemanticResource>();
            foreach (var sr in colors)
            {
                if (!TryResolveSemantic(newDict, sr)) unresolved.Add(sr);
            }
            foreach (var sr in brushes)
            {
                if (!TryResolveSemantic(newDict, sr)) unresolved.Add(sr);
            }

            if (unresolved.Count > 0)
            {
                // 第二轮再尝试一次（某些 Key 可能在第一轮后具备了解析条件）。
                var still = new List<SemanticResource>();
                foreach (var sr in unresolved)
                {
                    if (!TryResolveSemantic(newDict, sr)) still.Add(sr);
                }
                if (still.Count > 0)
                {
                    foreach (var sr in still)
                    {
                        _logger.Warn($"Unresolved semantic key '{sr.Key}' source='{sr.Source}'");
                    }
                }
            }

            // 注入或替换资源字典。使用 RemoveAt + Insert 替代索引赋值，
            // 确保 Avalonia 的 ResourceDictionary 正确触发 ResourcesChanged 事件，
            // 使 Popup 内的 DynamicResource 引用也能被重新解析。
            if (existingIndex >= 0)
            {
                merged.RemoveAt(existingIndex);
                merged.Insert(existingIndex, newDict);
                _logger.Info($"ThemeManager: replaced existing theme dictionary at index {existingIndex} with '{theme.Name}'.");
            }
            else
            {
                merged.Add(newDict);
                _logger.Info($"ThemeManager: added theme dictionary '{theme.Name}'.");
            }

            _current = theme;
            ThemeChanged?.Invoke(this, _current); // 触发事件通知订阅者主题资源已刷新。
        }
    }

    /// <summary>尝试解析 double，统一使用 InvariantCulture。</summary>
    private static bool TryParseDouble(string raw, out double d)
        => double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out d);

    /// <summary>
    /// 解析 Thickness 字面量：
    /// 1 => Uniform；2 => (lr, tb)；4 => (l, t, r, b)。其它长度退化为第一个值。
    /// </summary>
    private Thickness ParseThicknessList(string key, string raw)
    {
        // 支持: 1 => uniform; 2 => (lr, tb); 4 => l,t,r,b
        var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            WarnExpect(key, raw, "Thickness pattern");
            return new Thickness(0);
        }
        double[] nums = new double[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!TryParseDouble(parts[i], out var v))
            {
                WarnExpect(key, raw, "numeric segment for Thickness");
                return new Thickness(0);
            }
            nums[i] = v;
        }
        return nums.Length switch
        {
            1 => new Thickness(nums[0]),
            2 => new Thickness(nums[0], nums[1], nums[0], nums[1]),
            4 => new Thickness(nums[0], nums[1], nums[2], nums[3]),
            _ => new Thickness(nums[0])
        };
    }

    /// <summary>
    /// 解析 CornerRadius 字面量：1 => uniform；4 => TL,TR,BR,BL。
    /// </summary>
    private CornerRadius ParseCornerRadiusList(string key, string raw)
    {
        // 支持: 1 => uniform; 4 => TL,TR,BR,BL
        var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            WarnExpect(key, raw, "CornerRadius pattern");
            return new CornerRadius(0);
        }
        double[] nums = new double[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            if (!TryParseDouble(parts[i], out var v))
            {
                WarnExpect(key, raw, "numeric segment for CornerRadius");
                return new CornerRadius(0);
            }
            nums[i] = v;
        }
        return nums.Length switch
        {
            1 => new CornerRadius(nums[0]),
            4 => new CornerRadius(nums[0], nums[1], nums[2], nums[3]),
            _ => new CornerRadius(nums[0])
        };
    }

    /// <summary>记录字面量解析失败的警告。</summary>
    private void WarnExpect(string key, string raw, string expect)
        => _logger.Warn($"Literal token '{key}' value '{raw}' not valid for expected {expect}.");

    /// <summary>
    /// 构建 FontFamily，支持：
    ///  1. 文件路径 + #FamilyName 形式（相对 BaseDirectory 自动解析绝对路径）。
    ///  2. 直接的字体族名称（Segoe UI 等）。
    ///  3. 多个候选以逗号分隔（自动回退）。
    /// </summary>
    private FontFamily BuildFontFamilyWithFallback(string raw, string key)
    {
        // raw example: "Fonts/Example.ttf#Example, Microsoft YaHei UI, Segoe UI, sans-serif"
        var parts = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (parts.Count == 0)
            return new FontFamily(raw);

        var resolved = new List<string>();
        foreach (var part in parts)
        {
            var candidate = part;
            try
            {
                // Already absolute asset/file URI -> keep
                if (candidate.StartsWith("avares://", StringComparison.OrdinalIgnoreCase) || candidate.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    resolved.Add(candidate);
                    continue;
                }

                if (candidate.Contains('#'))
                {
                    var segs = candidate.Split('#', 2);
                    var path = segs[0];
                    var family = segs.Length > 1 ? segs[1] : string.Empty;

                    // Heuristic: treat as font file if has extension .ttf/.otf/.ttc
                    if (PathHasFontExtension(path))
                    {
                        var full = TryResolveFontPath(path);
                        if (full != null)
                        {
                            resolved.Add($"file://{full.Replace('\\', '/')}#{family}");
                        }
                        else
                        {
                            _logger.Warn($"Font file not found for '{path}' in token '{key}', skipping this candidate.");
                        }
                        continue;
                    }
                }

                // Plain family name (e.g. Segoe UI)
                resolved.Add(candidate);
            }
            catch (Exception ex)
            {
                _logger.Warn($"Error processing font candidate '{candidate}' for token '{key}': {ex.Message}");
            }
        }

        if (resolved.Count == 0)
        {
            _logger.Warn($"All font candidates invalid for '{key}'. Falling back to system default.");
            return FontFamily.Default;
        }

        return new FontFamily(string.Join(", ", resolved));

        static bool PathHasFontExtension(string path)
            => path.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith(".otf", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith(".ttc", StringComparison.OrdinalIgnoreCase);

        static string? TryResolveFontPath(string relPath)
        {
            try
            {
                var baseDir = AppContext.BaseDirectory; // more stable than CWD when switching themes
                var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(baseDir, relPath.Replace('/', System.IO.Path.DirectorySeparatorChar)));
                return System.IO.File.Exists(full) ? full : null;
            }
            catch { return null; }
        }
    }

    /// <summary>
    /// 解析语义资源：根据 source 语法查找/生成对应的颜色或画刷。支持透明度 Alpha 覆盖。
    /// </summary>
    private bool TryResolveSemantic(ResourceDictionary dict, SemanticResource sr)
    {
        var key = sr.Key;
        var source = sr.Source;
        if (string.IsNullOrWhiteSpace(source)) return true; // 空字符串视为已解析（无操作）

        if (source.StartsWith("palette:", StringComparison.OrdinalIgnoreCase))
        {
            // palette:PaletteName:Step
            var parts = source.Split(':');
            if (parts.Length == 3)
            {
                var palette = parts[1];
                var step = parts[2];
                var colorKey = $"Av.Color.{palette}.{step}";
                if (dict.TryGetValue(colorKey, out var colorObj) && colorObj is Avalonia.Media.Color c)
                {
                    EmitTarget(dict, key, c, sr.Alpha);
                    return true;
                }
                return false;
            }
        }
        else if (source.StartsWith("color:", StringComparison.OrdinalIgnoreCase))
        {
            // color:ExistingColorKey
            var colorRef = source.Substring("color:".Length);
            if (dict.TryGetValue(colorRef, out var colorObj) && colorObj is Avalonia.Media.Color c)
            {
                EmitTarget(dict, key, c, sr.Alpha);
                return true;
            }
            return false;
        }
        else if (source.StartsWith("brush:", StringComparison.OrdinalIgnoreCase))
        {
            // brush:ExistingBrushKey (直接引用已有 Brush)
            var brushRef = source.Substring("brush:".Length);
            if (dict.TryGetValue(brushRef, out var brushObj) && brushObj is Avalonia.Media.Brush b)
            {
                dict[key] = b;
                return true;
            }
            return false;
        }
        else if (source.StartsWith("oklch:", StringComparison.OrdinalIgnoreCase))
        {
            // oklch:L:C:H 直接内联 L C H 数值
            var parts = source.Split(':');
            if (parts.Length == 4 &&
                double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var L) &&
                double.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var C) &&
                double.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var H))
            {
                try
                {
                    var oklch = new OklchColor(L, C, H);
                    var color = oklch.ToRgb();
                    EmitTarget(dict, key, color, sr.Alpha);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.Warn($"Failed to parse OKLCH expression '{source}' for key '{key}': {ex.Message}");
                }
            }
            return false;
        }
        else if (source.StartsWith("literal:", StringComparison.OrdinalIgnoreCase))
        {
            // literal:xxx => 直接作为字符串放入。对于非颜色字面量在前面已处理，这里只为兼容。
            var literal = source.Substring("literal:".Length);
            dict[key] = literal;
            return true;
        }
        else if (source.StartsWith("#"))
        {
            // 十六进制颜色：#RRGGBB / #AARRGGBB（Color.Parse 两种格式均支持）
            try
            {
                var color = Avalonia.Media.Color.Parse(source);
                EmitTarget(dict, key, color, sr.Alpha);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Warn($"Failed to parse hex color '{source}' for key '{key}': {ex.Message}");
                return false;
            }
        }
        else
        {
            _logger.Warn($"Unknown semantic source expression '{source}' for key '{key}'");
            return false;
        }
        return false;
    }

    /// <summary>
    /// 将解析好的基础颜色（可带 alpha 覆盖）发射为目标 Key：
    /// 如果是 Av.Color.* => 存储 Color；Av.Brush.* => 存储 SolidColorBrush；其它情况也默认存 Color。
    /// </summary>
    private void EmitTarget(ResourceDictionary dict, string targetKey, Avalonia.Media.Color baseColor, double? alpha)
    {
        if (alpha is >= 0 and <= 1)
        {
            baseColor = Avalonia.Media.Color.FromArgb((byte)Math.Round(alpha.Value * 255), baseColor.R, baseColor.G, baseColor.B);
        }
        if (targetKey.StartsWith("Av.Color."))
        {
            dict[targetKey] = baseColor;
        }
        else if (targetKey.StartsWith("Av.Brush."))
        {
            dict[targetKey] = new SolidColorBrush(baseColor);
        }
        else
        {
            dict[targetKey] = baseColor;
        }
    }
}
