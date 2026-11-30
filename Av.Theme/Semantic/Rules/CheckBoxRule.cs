using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// CheckBox 组件语义规则：映射 Av.Brush.CheckBox.* 到中性/主色/错误色调色板并附加状态 Alpha。
/// 覆盖 Background / Border / Check / Foreground / Focus 全部键，支持默认 / Hover / Checked / Disabled / Error 状态。
/// </summary>
internal sealed class CheckBoxRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "CheckBox")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Background (未选中态：透明或极浅) ----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:50"),
                "Background.Hover" => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Primary:50"),
                "Background.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:100", 0.6),

                // ---- Background (选中态 / 半选态：主色填充) ----
                "Background.Checked" => new SemanticResource(key, "palette:Primary:500"),
                "Background.Checked.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:600"),
                "Background.Checked.Disabled" => new SemanticResource(key, dark ? "palette:Primary:600" : "palette:Primary:300", 0.6),

                // ---- Border ----
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Checked" => new SemanticResource(key, "palette:Primary:500"),
                "Border.Error" => new SemanticResource(key, "palette:Error:500"),
                "Border.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300", 0.5),

                // ---- Check (勾图 / 半选横线) ----
                "Check" => new SemanticResource(key, "palette:Neutral:50"),
                "Check.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:50", 0.7),

                // ---- Foreground (标签文字) ----
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),
                "Foreground.Error" => new SemanticResource(key, "palette:Error:500"),

                // ---- Focus (焦点环) ----
                "Focus" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", 0.65),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
