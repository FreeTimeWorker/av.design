using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Switch 组件语义规则：映射 Av.Brush.Switch.* 到中性/主色/错误色调色板。
/// 覆盖 Track / Border / Thumb / Foreground / Focus / LoadingRing / StatusIcon 全部键。
/// </summary>
internal sealed class SwitchRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Switch")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Track（轨道）----
                "Track.Off" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "Track.Off.Hover" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "Track.On" => new SemanticResource(key, "palette:Primary:500"),
                "Track.On.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:600"),
                "Track.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),

                // ---- Border（边框）----
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "Border.Error" => new SemanticResource(key, "palette:Error:500"),
                "Border.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),

                // ---- Foreground（前景/文字）----
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:700"),
                "Foreground.Error" => new SemanticResource(key, "palette:Error:500"),
                "Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),

                // ---- Thumb（滑块）----
                "Thumb" => new SemanticResource(key, "palette:Neutral:50"),
                "Thumb.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:100"),

                // ---- Focus / LoadingRing / StatusIcon ----
                "Focus" => new SemanticResource(key, "palette:Primary:500", 0.4),
                "LoadingRing" => new SemanticResource(key, "palette:Primary:500"),
                "SuccessIcon" => new SemanticResource(key, "palette:Success:500"),
                "ErrorIcon" => new SemanticResource(key, "palette:Error:500"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!;
        return false;
    }
}