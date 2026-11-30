using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Progress 组件语义规则：覆盖 12 个画刷令牌。
/// <para>包含 Line Track 5 + Circle Track 5 + Text 3 = 13 个画刷。</para>
/// </summary>
internal sealed class ProgressRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Progress")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Line Track (5) ----
                "TrackBg"            => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "TrackFill"          => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "TrackFillSuccess"   => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "TrackFillWarning"   => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "TrackFillError"     => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // ---- Circle Track (5) ----
                "CircleTrackBg"           => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "CircleTrackFill"         => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "CircleTrackFillSuccess"  => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "CircleTrackFillWarning"  => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "CircleTrackFillError"    => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // ---- Text (3) ----
                "TextFg"            => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "TextFgSuccess"     => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "TextFgError"       => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
