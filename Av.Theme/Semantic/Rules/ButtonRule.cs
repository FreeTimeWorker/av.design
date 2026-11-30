using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Button 组件语义规则：映射 Av.Brush.Button.* 到主色/错误色/中性色调并附加状态 Alpha。
/// 支持 Background / Border / Foreground 及 Hover / Pressed / Disabled / Danger / Text 场景。
/// </summary>
internal sealed class ButtonRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Button")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 背景
                "Background" => new SemanticResource(key, "palette:Primary:500"),
                "Background.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:600"),
                "Background.Pressed" => new SemanticResource(key, dark ? "palette:Primary:500" : "palette:Primary:700"),
                "Background.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300", 0.45),
                "Background.Secondary" => new SemanticResource(key, "palette:Secondary:500"),
                "Background.Secondary.Hover" => new SemanticResource(key, dark ? "palette:Secondary:400" : "palette:Secondary:600"),
                "Background.Secondary.Pressed" => new SemanticResource(key, dark ? "palette:Secondary:500" : "palette:Secondary:700"),
                "Background.Text" => new SemanticResource(key, dark ? "palette:Neutral:700" : "#FFFFFF", 0.0),
                "Background.Text.Hover" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:100", dark ? 0.35 : 0.6),
                "Background.Danger" => new SemanticResource(key, "palette:Error:500"),
                "Background.Danger.Hover" => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:600"),

                // 边框
                "Border" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:300" : "palette:Primary:600"),
                "Border.Pressed" => new SemanticResource(key, dark ? "palette:Primary:500" : "palette:Primary:700"),
                "Border.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300", 0.5),
                "Border.Danger" => new SemanticResource(key, "palette:Error:500"),
                "Border.Secondary" => new SemanticResource(key, dark ? "palette:Secondary:400" : "palette:Secondary:500"),
                "Border.Secondary.Hover" => new SemanticResource(key, dark ? "palette:Secondary:300" : "palette:Secondary:600"),

                // 前景
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:600", 0.6),
                "Foreground.Danger" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:50"),

                // Content text (separate to allow variant overrides later)
                "Content" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Content.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Content.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Content.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:600", 0.6),
                "Content.Danger" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:50"),
                // Variant-specific content colors (always high-contrast against filled backgrounds)
                "Content.OnPrimary" => new SemanticResource(key, "palette:Neutral:50"),
                "Content.OnDanger" => new SemanticResource(key, "palette:Neutral:50"),
                "Content.OnSecondary" => new SemanticResource(key, "palette:Neutral:50"),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
