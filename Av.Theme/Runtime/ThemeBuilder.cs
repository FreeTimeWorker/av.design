using Av.Theme.Coloring;
using Av.Theme.Palettes;
using Av.Theme.Tokens;
using Av.Theme.Semantic;
using Av.Theme.Contrast;
using Av.Theme.Serialization;

namespace Av.Theme.Runtime;

/// <summary>
/// Build a ThemeDefinition from keys.toml + base colors (Phase 1-7 pipeline helper).
/// Now supports multiple semantic palettes: Primary / Secondary / Neutral / Info / Success / Warning / Error.
/// 主题构建器：根据 keys.toml 与基准 OKLCH 颜色生成完整 ThemeDefinition（含调色板与语义映射）。
/// </summary>
public static class ThemeBuilder
{
    /// <summary>
    /// 构建选项。用于指定主题名字 / 暗色模式 / 基础色 / keys.toml 文本 / 对比策略等。
    /// </summary>
    public sealed class Options
    {
        /// <summary>主题名称（输出到 theme.toml 的 [theme.name]）。</summary>
        public string Name { get; set; } = "Generated";
        /// <summary>是否为暗色模式（影响调色板 L 分布与部分规则）。</summary>
        public bool IsDark { get; set; }
        /// <summary>主色基准（主要使用其 C/H 值；L 被调色板分布覆盖）。默认 #3B82F6 对应的 Oklch(0.6231, 0.1880, 259.8)。</summary>
        public OklchColor PrimaryBase { get; set; } = new(0.6231, 0.1880, 259.8);
        /// <summary>可选次级色基准；未提供时自动从 Primary 偏移 Hue +40°。</summary>
        public OklchColor? SecondaryBase { get; set; }
        /// <summary>可选中性色基准；未提供时按明暗模式给出默认 L、低 Chroma 0.012 与主色相。</summary>
        public OklchColor? NeutralBase { get; set; }
        /// <summary>信息色基准（默认蓝 Hue=210）。</summary>
        public OklchColor? InfoBase { get; set; }
        /// <summary>成功色基准（默认绿 Hue=145）。</summary>
        public OklchColor? SuccessBase { get; set; }
        /// <summary>警告色基准（默认琥珀 Hue=75）。</summary>
        public OklchColor? WarningBase { get; set; }
        /// <summary>错误色基准（默认红 Hue=25）。</summary>
        public OklchColor? ErrorBase { get; set; }
        /// <summary>keys.toml 原始内容（必须）。</summary>
        public string KeysToml { get; set; } = string.Empty;
        /// <summary>可选文件路径，指向一个可能包含 #include 指令的 keys.toml 根文件。如果提供，将覆盖 KeysToml。</summary>
        public string? KeysTomlPath { get; set; }
        /// <summary>文本对比策略，可自定义；默认 <see cref="DefaultContrastAdjuster"/>。</summary>
        public IContrastAdjuster? Contrast { get; set; }
        /// <summary>是否同时生成序列化后的 TOML 字符串。</summary>
        public bool ProduceToml { get; set; }
        /// <summary>用户覆盖集（D1/D2）。为 null 表示不覆盖（行为与旧版完全一致）。</summary>
        public ThemeOverrides? Overrides { get; set; }
        /// <summary>可选记录器，在预处理/解析期间使用。</summary>
        public IThemeLogger? Logger { get; set; }
    }

    /// <summary>
    /// 构建结果：包含 ThemeDefinition 以及可选的 TOML 文本。
    /// </summary>
    public sealed class Result
    {
        /// <summary>构建出的主题对象。</summary>
        public ThemeDefinition Theme { get; }
        /// <summary>若 ProduceToml=true，包含序列化 TOML；否则为 null。</summary>
        public string? Toml { get; }
        /// <summary>
        /// 初始化 <see cref="Result"/> 实例。
        /// </summary>
        /// <param name="theme">构建出的主题对象。</param>
        /// <param name="toml">序列化后的 TOML 文本；未生成时为 <c>null</c>。</param>
        public Result(ThemeDefinition theme, string? toml)
        { Theme = theme; Toml = toml; }
    }

    /// <summary>
    /// 执行主题构建主流程：解析 tokens → 生成/补全调色板 → 语义映射 → 生成 ThemeDefinition（可选序列化）。
    /// 兼容入口：内部 = Compose(ParseGraph)。新增 Overrides 覆盖集后此入口行为对旧调用点零变化。
    /// </summary>
    public static Result Build(Options opt) => Compose(opt, ParseGraph(opt));

    /// <summary>
    /// 三段拆分第 1 段（Parse）：预处理 include + 解析 keys.toml → TokenGraph。
    /// 含文件 IO，编辑器会话应缓存其结果，仅在打开文件/手动重载时调用。
    /// </summary>
    public static TokenGraph ParseGraph(Options opt)
    {
        if (!string.IsNullOrWhiteSpace(opt.KeysTomlPath))
        {
            // Load & preprocess includes
            var logger = opt.Logger ?? NullThemeLogger.Instance;
            opt.KeysToml = Tokens.KeysTomlPreprocessor.Preprocess(opt.KeysTomlPath!, logger);
        }
        if (string.IsNullOrWhiteSpace(opt.KeysToml)) throw new ArgumentException("KeysToml empty after preprocessing");
        return KeysTomlParser.Parse(opt.KeysToml, opt.KeysTomlPath ?? "<runtime>", opt.Logger);
    }

    /// <summary>
    /// 三段拆分第 2+3 段（Palette + Map）：由已解析 TokenGraph 合成最终 ThemeDefinition。
    /// 纯内存运算（毫秒级），编辑器每次改动直接调用即可做到即时生效。
    /// Overrides（L1 角色基准色 + L3 逐键覆盖）在此段生效。
    /// </summary>
    public static Result Compose(Options opt, TokenGraph graph)
    {
        var logger = opt.Logger ?? NullThemeLogger.Instance;
        var bases = ResolveBaseColors(opt);
        var palettes = new Dictionary<string, Dictionary<string, OklchColor>>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in bases)
        {
            palettes[kv.Key] = PaletteGenerator.Generate(kv.Value, opt.IsDark);
        }

        foreach (var g in graph.Groups)
        {
            if (g.Variants.Length == 0) continue;
            if (palettes.ContainsKey(g.Name)) continue;
            OklchColor derived = DeriveFromRoleOrName(g.Name, g.Role, opt.PrimaryBase, palettes.Count);
            palettes[g.Name] = PaletteGenerator.Generate(derived, opt.IsDark);
        }

        // L2 色阶逐档覆盖（G4.3）：在语义映射前改写单档颜色，引用 palette:Role:Step 的键随之联动。
        // 角色/档位已存在的才改写；库版本错位（角色改名/档位缩编）Warn 跳过，防死档静默进入。
        ApplyPaletteStepOverrides(palettes, opt, logger);

        var temp = new ThemeDefinition(opt.Name, opt.IsDark, opt.PrimaryBase, palettes);
        var semantic = SemanticMapper.Map(temp, graph, opt.Contrast ?? new DefaultContrastAdjuster());
        ApplyOverrides(semantic, opt);
        var theme = new ThemeDefinition(opt.Name, opt.IsDark, opt.PrimaryBase, palettes, semantic);
        string? toml = null;
        if (opt.ProduceToml)
            toml = ThemeTomlSerializer.Serialize(theme);
        return new Result(theme, toml);
    }

    /// <summary>
    /// L2 色阶逐档覆盖应用：palettes[role][step] = 覆盖 hex 转 OKLCH。
    /// 与 L1 BaseColors 同规则校验（FromHex 非法抛 ArgumentException，由上层合成入口统一暴露）。
    /// </summary>
    private static void ApplyPaletteStepOverrides(
        Dictionary<string, Dictionary<string, OklchColor>> palettes,
        Options opt,
        IThemeLogger logger)
    {
        var steps = opt.Overrides?.PaletteSteps;
        if (steps == null || steps.Count == 0) return;
        foreach (var roleKv in steps)
        {
            if (!palettes.TryGetValue(roleKv.Key, out var palette))
            {
                logger.Warn($"Palette step override role '{roleKv.Key}' does not exist in generated palettes; skipped.");
                continue;
            }
            foreach (var stepKv in roleKv.Value)
            {
                if (palette.TryGetValue(stepKv.Key, out _))
                    palette[stepKv.Key] = FromHex(stepKv.Value);
                else
                    logger.Warn($"Palette step override '{roleKv.Key}.{stepKv.Key}' does not exist in generated palette; skipped.");
            }
        }
    }

    /// <summary>
    /// L3 逐键覆盖应用（D6）：在 SemanticMapper.Map 之后改写对应键的 Source/Alpha。
    /// 覆盖键必须已存在（模板引用契约）；库版本错位导致的不存在键 Warn 忽略，防止死键静默进入。
    /// </summary>
    private static void ApplyOverrides(Dictionary<string, SemanticResource> semantic, Options opt)
    {
        var ov = opt.Overrides;
        if (ov == null || ov.Overrides.Count == 0) return;
        var logger = opt.Logger ?? NullThemeLogger.Instance;
        foreach (var kv in ov.Overrides)
        {
            if (semantic.TryGetValue(kv.Key, out _))
            {
                semantic[kv.Key] = new SemanticResource(kv.Key, kv.Value.From, kv.Value.Alpha);
            }
            else
            {
                logger.Warn($"Override key '{kv.Key}' does not exist in generated semantic keys; skipped (library version mismatch?).");
            }
        }
    }

    /// <summary>
    /// 解析并推导所有标准基准调色系列（Primary / Secondary / Neutral / Info / Success / Warning / Error）。
    /// 用户覆盖集（Overrides.BaseColors）提供 #hex 的角色优先于默认/派生值；未覆盖角色保持既有派生规则
    /// （Secondary 始终从最终 Primary Hue+40° 派生，保证「只改主色整套联动」体验）。
    /// </summary>
    private static Dictionary<string, OklchColor> ResolveBaseColors(Options opt)
    {
        var ov = opt.Overrides;
        // 取覆盖 hex（若存在）；FromHex 非法值抛 ArgumentException，由上层合成入口统一暴露。
        OklchColor? OverrideHex(string role)
            => ov != null && ov.BaseColors.TryGetValue(role, out var hex) ? FromHex(hex) : null;

        // 优先级：用户覆盖集(Overrides.BaseColors) > Options 显式字段 > 默认/派生。
        // Primary: 覆盖优先，否则沿用 Options.PrimaryBase。
        OklchColor primary = OverrideHex("Primary") ?? opt.PrimaryBase;

        // Secondary: 未指定时 Hue +40°（始终从最终 Primary 派生，保证「只改主色整套联动」）。
        var secondary = OverrideHex("Secondary") ?? opt.SecondaryBase
            ?? new OklchColor(primary.L, primary.C, NormalizeHue(primary.H + 40));

        // Neutral: 近中性（C=0.012），Hue 与 Primary 一致；暗色/亮色模式给不同 L 初值。
        var neutral = OverrideHex("Neutral") ?? opt.NeutralBase
            ?? new OklchColor(opt.IsDark ? 0.55 : 0.60, 0.012, primary.H);

        // 角色色：根据 Primary C 做轻微 clamp，Hue 固定。
        var info = OverrideHex("Info") ?? opt.InfoBase ?? new OklchColor(primary.L, ClampC(primary.C, 0.12), 210);
        var success = OverrideHex("Success") ?? opt.SuccessBase ?? new OklchColor(primary.L, ClampC(primary.C, 0.14), 145);
        var warning = OverrideHex("Warning") ?? opt.WarningBase ?? new OklchColor(primary.L, ClampC(primary.C, 0.14), 75);
        var error = OverrideHex("Error") ?? opt.ErrorBase ?? new OklchColor(primary.L, ClampC(primary.C, 0.15), 25);

        return new Dictionary<string, OklchColor>(StringComparer.OrdinalIgnoreCase)
        {
            ["Primary"] = primary,
            ["Secondary"] = secondary,
            ["Neutral"] = neutral,
            ["Info"] = info,
            ["Success"] = success,
            ["Warning"] = warning,
            ["Error"] = error
        };
    }

    /// <summary>
    /// 根据 tokens 角色或名称派生未声明基色的调色板基准色；对未知角色采用 Hue 均匀扩散策略。
    /// </summary>
    private static OklchColor DeriveFromRoleOrName(string name, string? role, OklchColor primary, int index)
    {
        double baseHue = primary.H;
        double hue;
        switch (role?.ToLowerInvariant())
        {
            case "info": hue = 210; break;
            case "success": hue = 145; break;
            case "warning": hue = 75; break;
            case "error": hue = 25; break;
            case "neutral": hue = baseHue; return new OklchColor(primary.L, 0.012, hue);
            default:
                // 未知角色：基于主色 hue 均匀 +60° 步进扩散。
                hue = NormalizeHue(baseHue + 60 * (index % 6 + 1));
                break;
        }
        return new OklchColor(primary.L, primary.C, hue);
    }

    /// <summary>Hue 归一化到 [0,360)。</summary>
    private static double NormalizeHue(double h)
    {
        h %= 360.0; if (h < 0) h += 360.0; return h;
    }

    /// <summary>轻度限制 Chroma，避免过饱和；在目标附近微调。</summary>
    private static double ClampC(double c, double target)
    {
        return Math.Max(0.01, Math.Min(Math.Max(c, target * 0.8), target));
    }

    /// <summary>
    /// Parse #RRGGBB or #AARRGGBB string into OklchColor (alpha ignored).
    /// 解析十六进制颜色（忽略 Alpha）并转换为 OKLCH。
    /// </summary>
    public static OklchColor FromHex(string hex)
    {
        if (hex is null) throw new ArgumentNullException(nameof(hex));
        hex = hex.Trim();
        if (hex.StartsWith('#')) hex = hex[1..];
        if (hex.Length is not (6 or 8)) throw new ArgumentException("Expect 6 or 8 hex chars");
        int idx = 0;
        if (hex.Length == 8) idx += 2; // 跳过 Alpha
        byte r = Convert.ToByte(hex.Substring(idx, 2), 16);
        byte g = Convert.ToByte(hex.Substring(idx + 2, 2), 16);
        byte b = Convert.ToByte(hex.Substring(idx + 4, 2), 16);
        var av = Avalonia.Media.Color.FromRgb(r, g, b);
        return OklchColor.FromRgb(av);
    }
}
