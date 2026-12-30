using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Button 组件语义规则：映射 Av.Brush.Button.* 到主色/错误色/中性色调并附加状态 Alpha。
/// Primary/Danger 使用实色 600/700/800 色阶并配白字；Secondary 为中性 tonal（Neutral 100/200/300 配深字）。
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
                // 背景：Primary 实色按钮（亮色用 600 保证白字 ≥4.5:1；暗色用 500 并在悬停提亮）
                "Background" => new SemanticResource(key, dark ? "palette:Primary:500" : "palette:Primary:600"),
                "Background.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:700"),
                "Background.Pressed" => new SemanticResource(key, dark ? "palette:Primary:600" : "palette:Primary:800"),
                // 禁用态：实色画刷表达（模板层不叠整体 Opacity，取值口径见 DisabledTone）
                "Background.Disabled" => DisabledTone.Fill(key, dark),
                // Secondary：中性色调（neutral tonal），不再用 Primary 偏移色相
                "Background.Secondary" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Background.Secondary.Hover" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "Background.Secondary.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:800" : "palette:Neutral:300"),
                "Background.Text" => new SemanticResource(key, dark ? "palette:Neutral:700" : "#FFFFFF", 0.0),
                "Background.Text.Hover" => new SemanticResource(key, "palette:Primary:" + (dark ? "700" : "100"), dark ? 0.5 : 0.8),
                // Danger：亮色用 Error:600 保证白字对比度
                "Background.Danger" => new SemanticResource(key, dark ? "palette:Error:500" : "palette:Error:600"),
                "Background.Danger.Hover" => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:700"),
                "Background.Danger.Pressed" => new SemanticResource(key, dark ? "palette:Error:600" : "palette:Error:800"),

                // 边框：与各变体背景同步色阶
                "Border" => new SemanticResource(key, dark ? "palette:Primary:500" : "palette:Primary:600"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:700"),
                "Border.Pressed" => new SemanticResource(key, dark ? "palette:Primary:600" : "palette:Primary:800"),
                "Border.Disabled" => DisabledTone.Border(key, dark),
                "Border.Danger" => new SemanticResource(key, dark ? "palette:Error:500" : "palette:Error:600"),
                "Border.Secondary" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "Border.Secondary.Hover" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:300"),

                // 前景
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => DisabledTone.Foreground(key, dark),
                "Foreground.Danger" => new SemanticResource(key, "#FFFFFF"),

                // Content text (separate to allow variant overrides later)
                "Content" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Content.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Content.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Content.Disabled" => DisabledTone.Foreground(key, dark),
                "Content.Danger" => new SemanticResource(key, "#FFFFFF"),
                // Variant-specific content colors (always high-contrast against filled backgrounds)
                "Content.OnPrimary" => new SemanticResource(key, "#FFFFFF"),
                "Content.OnDanger" => new SemanticResource(key, "#FFFFFF"),
                "Content.OnSecondary" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
