using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// TextBox 组件语义规则：映射 Av.Brush.TextBox.* 到中性/主色/错误色调色板并附加状态 Alpha。
/// 覆盖 Background / Border / Foreground / Placeholder / Icon / Caret / Selection / Count 全部键。
/// 支持 Outline / Filled / Underline 三种变体所需资源。
/// </summary>
internal sealed class TextBoxRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "TextBox")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Background (Outline 默认)：纸面纯色（亮=纯白 / 暗=纯深灰），灰白档会呈现禁用感 ----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Background.Hover" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Background.Focus" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Background.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100", 0.6),

                // ---- Background (Filled 变体)：有底感的输入面，比纸面低一档 ----
                "Background.Filled" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Background.Filled.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Background.Filled.Focus" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),

                // ---- Border ----
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:400"),
                "Border.Focus" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Error" => new SemanticResource(key, "palette:Error:500"),
                "Border.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300", 0.5),

                // ---- Foreground (文本颜色) ----
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),

                // ---- Placeholder ----
                "Placeholder" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400", 0.7),

                // ---- Icon (Prefix / Suffix) ----
                "Icon" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:500"),
                "Icon.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:700"),

                // ---- Caret ----
                "Caret" => new SemanticResource(key, "palette:Primary:500"),

                // ---- Selection ----
                "Selection" => new SemanticResource(key, dark ? "palette:Primary:600" : "palette:Primary:200", dark ? 0.6 : 0.55),

                // ---- Count (字数统计) ----
                "Count" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),
                "Count.Overflow" => new SemanticResource(key, "palette:Error:500"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
