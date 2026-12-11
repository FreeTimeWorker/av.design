using System;
using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 通用组件语义规则：按命名约定自动推导 Av.Brush.&lt;Component&gt;.&lt;State&gt; 的色阶映射。
/// <para>使新组件只需在模板引用主题键 + toml 声明键，无需再手写组件级 Rule。</para>
/// <para>推导顺序（优先级从高到低）：固定键(Mask/Shadow) → 状态色(Error/Warning/Success/Info/Disabled/Focus/Checked/On/Off/ReadOnly/Hover/Pressed) → 基础色系(Fill/Stroke/Track/Bg/Border/Text/Thumb/Icon) → 默认兜底。</para>
/// <para>约定详见 Document/主题系统-通用组件规则.md。</para>
/// </summary>
internal sealed class GenericComponentBrushRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush")
        {
            // 直接色阶键（Av.Brush.Palette.Step，如 Av.Brush.Primary.500）由 DirectBrushVariantRule 处理，此处跳过。
            if (segments.Length == 4 && int.TryParse(segments[3], out _))
            {
                mapped = null!;
                return false;
            }
            var path = string.Join('.', segments.Skip(3));
            mapped = Resolve(theme, key, path);
            return true;
        }
        mapped = null!;
        return false;
    }

    private static SemanticResource Resolve(ThemeDefinition theme, string key, string path)
    {
        bool dark = theme.IsDark;

        // ---- 1. 固定语义键 ----
        if (path.Contains("Mask", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, "#80000000");
        if (path.Contains("Shadow", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, "#1A000000");

        // ---- 2. 状态色（优先于基础色系） ----
        if (path.Contains("Error", StringComparison.OrdinalIgnoreCase) || path.Contains("Danger", StringComparison.OrdinalIgnoreCase))
            return Hoverable(key, dark, "Error", "500", "400", path);
        if (path.Contains("Warning", StringComparison.OrdinalIgnoreCase))
            return Hoverable(key, dark, "Warning", "500", "400", path);
        if (path.Contains("Success", StringComparison.OrdinalIgnoreCase))
            return Hoverable(key, dark, "Success", "500", "400", path);
        if (path.Contains("Info", StringComparison.OrdinalIgnoreCase))
            return Hoverable(key, dark, "Info", "500", "400", path);

        if (path.Contains("Focus", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", 0.5);
        if (path.Contains("Disabled", StringComparison.OrdinalIgnoreCase))
            return Disabled(key, path, dark);
        if (path.Contains("ReadOnly", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300");
        if (path.Contains("Checked", StringComparison.OrdinalIgnoreCase) || SegmentEquals(path, "On"))
            return Hoverable(key, dark, "Primary", "500", "400", path);
        if (SegmentEquals(path, "Off"))
            return new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300");

        // ---- 3. 基础色系（按语义片段） ----
        // 填充 / 强调（TrackFill / Stroke / Active）
        if (path.Contains("Fill", StringComparison.OrdinalIgnoreCase)
            || (path.Contains("Stroke", StringComparison.OrdinalIgnoreCase) && !path.Contains("Bg", StringComparison.OrdinalIgnoreCase))
            || path.Contains("Active", StringComparison.OrdinalIgnoreCase))
            return Hoverable(key, dark, "Primary", "500", "400", path);
        if (path.Contains("Accent", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500");

        // 文本（Title/Foreground 为主要文字，TextFg/Label/Description/Message 为次要文字）
        if (path.Contains("Title", StringComparison.OrdinalIgnoreCase) || path.Contains("Foreground", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900");
        if (path.Contains("TextFg", StringComparison.OrdinalIgnoreCase) || path.Contains("Label", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600");
        if (path.Contains("Description", StringComparison.OrdinalIgnoreCase) || path.Contains("Message", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500");

        // 背景（Background 为容器背景，Track/Bg 为轨道/基底）
        if (path.Contains("Background", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF");
        if (path.Contains("Animated", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100");
        if (path.Contains("Track", StringComparison.OrdinalIgnoreCase) || path.Contains("Bg", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200");

        // 边框
        if (path.Contains("Border", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300");

        // 彩色背景上的浅色前景（Thumb / Dot / Check）
        if (path.Contains("Thumb", StringComparison.OrdinalIgnoreCase)
            || path.Contains("Dot", StringComparison.OrdinalIgnoreCase)
            || path.Contains("Check", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, "palette:Neutral:50");

        // 图标
        if (path.Contains("Icon", StringComparison.OrdinalIgnoreCase))
            return new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300");

        // ---- 4. 默认兜底 ----
        return new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300");
    }

    /// <summary>
    /// 通用禁用色：先看键名末段是哪一类元素，再套 <see cref="DisabledTone"/> 的统一色阶。
    /// <para>此前一律输出"Neutral:300/600 @0.5"，导致禁用文字（对比度 1.5:1）、
    /// 禁用项底色（整块灰色）都不可用。</para>
    /// </summary>
    private static SemanticResource Disabled(string key, string path, bool dark)
    {
        // 取"元素类别"：优先取 Disabled 前一段（Check.Disabled / Background.Disabled），
        // 其次取末段（Tree.Node.Disabled.Foreground / Title.ForegroundDisabled）。
        var parts = path.Split('.');
        var kind = parts.Length >= 2 && parts[^1].Equals("Disabled", StringComparison.OrdinalIgnoreCase)
            ? parts[^2]
            : parts[^1];

        // 文字 / 图标 / 序号：可读的深一档中性灰
        if (ContainsAny(kind, "Foreground", "Title", "TextFg", "Label", "Description", "Message", "Icon", "Color"))
            return DisabledTone.Foreground(key, dark);

        // 边框 / 描边 / 分隔
        if (ContainsAny(kind, "Border", "Stroke", "Divider", "Separator"))
            return DisabledTone.Border(key, dark);

        // 填充 / 底色 / 轨道
        if (ContainsAny(kind, "Background", "Bg", "Fill", "Track"))
            return DisabledTone.Fill(key, dark);

        // 选中填充（勾选框 / 单选框选中且禁用）
        if (kind.Contains("Checked", StringComparison.OrdinalIgnoreCase))
            return DisabledTone.CheckedFill(key, dark);

        // 勾 / 圆点 / 圆钮：落在"选中填充"上的前景
        if (ContainsAny(kind, "Check", "Dot", "Thumb"))
            return DisabledTone.OnCheckedFill(key, dark);

        // 无类别线索（如 Tabs.Item.Disabled）：按文字处理
        return DisabledTone.Foreground(key, dark);
    }

    private static bool ContainsAny(string path, params string[] fragments)
        => fragments.Any(f => path.Contains(f, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 基础色 + Hover/Pressed 阶偏移：
    /// 亮色下 Hover 加深一阶、Pressed 加深两阶；暗色下 Hover 提亮一阶、Pressed 不变。
    /// </summary>
    private static SemanticResource Hoverable(string key, bool dark, string palette, string lightStep, string darkStep, string path)
    {
        int delta = 0;
        if (path.Contains("Hover", StringComparison.OrdinalIgnoreCase)) delta = dark ? -1 : +1;
        else if (path.Contains("Pressed", StringComparison.OrdinalIgnoreCase)) delta = dark ? 0 : +2;

        var step = dark ? darkStep : lightStep;
        return new SemanticResource(key, $"palette:{palette}:{Shift(step, delta)}");
    }

    private static string Shift(string step, int delta)
    {
        if (!int.TryParse(step, out var v)) return step;
        v = Math.Clamp(v + delta * 100, 0, 900);
        return v.ToString();
    }

    /// <summary>
    /// 判断 path 的任一 '.' 分段是否完全等于给定片段（区分 On/Off 与 Icon/Notification 等含 "on" 的键）。
    /// </summary>
    private static bool SegmentEquals(string path, string segment)
        => path.Split('.').Any(s => s.Equals(segment, StringComparison.OrdinalIgnoreCase));
}
