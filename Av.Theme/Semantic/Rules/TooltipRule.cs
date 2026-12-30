using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Tooltip 组件语义规则：映射 Av.Brush.Tooltip.* 到调色板。
/// 覆盖 Background / Foreground / Border / Arrow / Accent / Shadow 全部键。
/// Light 主题使用浅色背景 + 深色文字，Dark 主题使用深色背景 + 浅色文字（与 Dialog/Toast 一致）。
/// Accent 使用主题色（Primary）作为底部点缀边框。
/// </summary>
internal sealed class TooltipRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Tooltip")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Background（背景）----
                // Light: 白色（#FFFFFF），Dark: Neutral:800（深色）
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),

                // ---- Foreground（前景/文字）----
                // Light: Neutral:900（深色文字），Dark: Neutral:50（浅色文字）
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),

                // ---- Border（边框）----
                // Light: Neutral:200，Dark: Neutral:600
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),

                // ---- Arrow（箭头）----
                // 与背景同色
                "Arrow" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),

                // ---- Accent（主题色点缀）----
                // Light: Primary:500，Dark: Primary:400
                "Accent" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),

                // ---- Shadow（阴影）----
                // 低透明度黑色
                "Shadow" => new SemanticResource(key, "#1A0F172A"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF")
            };
            return true;
        }
        mapped = null!;
        return false;
    }
}