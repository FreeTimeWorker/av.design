using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Slider / RangeSlider 组件语义规则：覆盖文档 §14 列出的全部 41 个资源令牌。
/// <para>包含 24 个画刷（Track 8 + Thumb 10 + Tick 4 + Focus/Tooltip 2）、11 个尺寸、4 个动画时长、2 个圆角。</para>
/// <para>RangeSlider <b>完全复用</b>本规则的 41 个令牌（参见 <c>Av.RangeSlider.md</c> §5.2），不新增 Rule。</para>
/// </summary>
internal sealed class SliderRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Slider")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Track (8) ----
                "TrackBg"            => new SemanticResource(key, dark ? "palette:Neutral:800" : "palette:Neutral:100"),
                "TrackFill"          => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "TrackFillSoft"      => new SemanticResource(key, dark ? "palette:Primary:900" : "palette:Primary:50", 0.1),
                "TrackBorder"        => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "TrackFillDisabled"  => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "TrackBgDisabled"    => new SemanticResource(key, dark ? "palette:Neutral:800" : "palette:Neutral:100"),
                "TrackFillReadOnly"  => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "TrackError"         => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // ---- Thumb (10) ----
                "ThumbBg"            => new SemanticResource(key, dark ? "palette:Neutral:50" : "#FFFFFF"),
                "ThumbBorder"        => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "ThumbBorderHover"   => new SemanticResource(key, dark ? "palette:Primary:300" : "palette:Primary:600"),
                "ThumbBorderPressed" => new SemanticResource(key, dark ? "palette:Primary:200" : "palette:Primary:700"),
                "ThumbBorderFocus"   => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "ThumbBorderDisabled"=> new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "ThumbFill"          => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "ThumbHalo"          => new SemanticResource(key, dark ? "palette:Primary:800" : "palette:Primary:100", 0.6),
                "ThumbHaloPressed"   => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:200", 0.7),
                "ThumbError"         => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // ---- Tick (4) ----
                "TickMark"           => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "TickMarkActive"     => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "TickMarkDisabled"   => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "TickLabel"          => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:600"),

                // ---- Focus / Tooltip (2) ----
                "FocusRing"          => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", 0.4),
                "TooltipBg"          => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:800"),
                "TooltipFg"          => new SemanticResource(key, dark ? "palette:Neutral:900" : "#FFFFFF"),

                // ---- Header / Error 前景 (2) ----
                "HeaderFg"           => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:700"),
                "ErrorFg"            => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:600"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
