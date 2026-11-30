using System.Linq;
using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// DataGrid 组件语义规则：
/// 匹配 Av.Brush.DataGrid.* 键，按暗/亮模式派生表头、行、排序、禁用等状态所需的颜色。
/// 若未匹配的具体子键则回退到一个中性色阶 (Neutral:300)。
/// </summary>
internal sealed class DataGridRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "DataGrid")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 容器与表体=纸面纯色（亮=纯白 / 暗=纯深灰，对齐 Dialog/Alert 容器惯例）；表头低一档做分层
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:500" : "palette:Primary:500"),
                "Border.Focus" => new SemanticResource(key, "palette:Primary:600"),
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),
                "Header.Background" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Header.Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300"),
                "Header.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),
                "Body.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Body.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),
                "Cell.Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300"),
                // 行状态：悬停=中性叠加，选中（当前编辑行）=主色浅叠加（淡色型）
                "Row.Hover" => new SemanticResource(key, dark ? "#FFFFFF" : "#000000", dark ? 0.12 : 0.08),
                "Row.Selected" => new SemanticResource(key, "palette:Primary:400", dark ? 0.32 : 0.18),
                "Sort.Icon" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:700"),
                "Sort.Icon.Active" => new SemanticResource(key, "palette:Primary:500"),
                "Sort.Button.Hover" => new SemanticResource(key, dark ? "palette:Primary:600" : "palette:Primary:100", 0.6),
                "Sort.Button.Pressed" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:200", 0.6),
                "Disabled.Background" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100", 0.5),
                "Disabled.Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300", 0.5),
                "Disabled.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400", 0.6),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
