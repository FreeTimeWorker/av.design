using System.Linq;
using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Select 组件语义规则：
/// 处理 Av.Brush.Select.* 相关键，包含下拉面板、标签(Tag)、选项状态(Hover/Selected/Disabled)等。
/// </summary>
internal sealed class SelectRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Select")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // Tag 系列
                "Tag.Background" => new SemanticResource(key, dark ? "palette:Primary:800" : "palette:Primary:100"),
                "Tag.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Primary:700"),
                "Tag.Border" => new SemanticResource(key, dark ? "palette:Primary:600" : "palette:Primary:200"),
                "Tag.Close" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:500"),
                "Tag.Close.Hover" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:700"),

                // 主容器（触发器）：纸面纯色（亮=纯白 / 暗=深灰纸面 #1E222A）
                "Background" => new SemanticResource(key, dark ? "#1E222A" : "#FFFFFF"),
                // 禁用态：实色画刷表达（模板层不叠整体 Opacity，取值口径见 DisabledTone）
                "Background.Disabled" => DisabledTone.Fill(key, dark),
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "Border.Disabled" => DisabledTone.Border(key, dark),
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Foreground.Disabled" => DisabledTone.Foreground(key, dark),
                "Watermark" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500", dark ? 0.70 : 0.65),
                "Accent" => new SemanticResource(key, dark ? "palette:Primary:300" : "palette:Primary:600"),

                // 选项系列：默认透明继承面板底；悬停=中性叠加；选中=主色浅叠加（淡色型）
                "Option" => new SemanticResource(key, "#00000000"),
                "Option.Hover" => new SemanticResource(key, dark ? "#FFFFFF" : "#000000", dark ? 0.12 : 0.08),
                "Option.Selected" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", dark ? 0.20 : 0.10),
                "Option.Selected.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", dark ? 0.28 : 0.16),
                "Option.Disabled" => DisabledTone.Foreground(key, dark),

                // 下拉面板：纸面纯色（与触发器同色，靠边框/阴影表达浮起）
                "Dropdown.Background" => new SemanticResource(key, dark ? "#1E222A" : "#FFFFFF"),
                "Dropdown.Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),
                "Dropdown.Separator" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),

                // 清除按钮与分隔线
                "Clear" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:500"),
                "Separator" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
