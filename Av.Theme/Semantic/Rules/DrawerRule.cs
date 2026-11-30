using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Drawer 组件语义规则：映射 Av.Brush.Drawer.* 到调色板。
/// 覆盖 Background / Foreground / Border / Mask / Shadow / Title / CloseButton 全部键。
/// </summary>
internal sealed class DrawerRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Drawer")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Background（背景）----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),

                // ---- Foreground（前景/文字）----
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),

                // ---- Border（边框）----
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),

                // ---- Mask（遮罩）----
                "Mask" => new SemanticResource(key, "#80000000"),

                // ---- Shadow（阴影）----
                "Shadow" => new SemanticResource(key, "#1A000000"),

                // ---- Title（标题）----
                "Title.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),

                // ---- CloseButton（关闭按钮）----
                "CloseButton.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "CloseButton.Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200")
            };
            return true;
        }
        mapped = null!;
        return false;
    }
}