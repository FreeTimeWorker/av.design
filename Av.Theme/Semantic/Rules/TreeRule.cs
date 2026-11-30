using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Tree 组件语义规则：
/// 匹配 Av.Brush.Tree.* 键，按暗/亮模式派生表头、表体、行、排序、编辑等状态所需的颜色。
/// 若未匹配的具体子键则回退到一个中性色阶 (Neutral:300)。
/// </summary>
internal sealed class TreeRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Tree")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 容器/表体=纸面纯色（亮=纯白 / 暗=纯深灰）；表头低一档做分层
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300"),
                "Border.Hover" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Border.Focus" => new SemanticResource(key, "palette:Primary:500"),
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),

                // 表头
                "Header.Background" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Header.Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300"),
                "Header.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),

                // 表体
                "Body.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Body.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),
                "Cell.Border" => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:200"),

                // 行状态：悬停=中性叠加；选中/编辑=主色浅叠加（淡色型）
                "Row.Hover" => new SemanticResource(key, dark ? "#FFFFFF" : "#000000", dark ? 0.12 : 0.08),
                "Row.Selected" => new SemanticResource(key, "palette:Primary:400", dark ? 0.32 : 0.18),
                "Row.Selected.Hover" => new SemanticResource(key, "palette:Primary:400", dark ? 0.44 : 0.28),
                "Row.Editing" => new SemanticResource(key, "palette:Primary:400", dark ? 0.22 : 0.12),

                // 树形展开/折叠图标
                "ExpandIcon" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:600"),
                "ExpandIcon.Hover" => new SemanticResource(key, "palette:Primary:500"),

                // 排序图标
                "Sort.Icon" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:500", 0.6),
                "Sort.Icon.Active" => new SemanticResource(key, "palette:Primary:500"),

                // 列头交互
                "ColumnHeader.Hover" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:100"),
                "ColumnHeader.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:200"),

                // 单元格编辑器：与表体同纸面，靠主题色边框表达编辑态
                "CellEditor.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "CellEditor.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),
                "CellEditor.Border" => new SemanticResource(key, "palette:Primary:500"),

                // 禁用态
                "Disabled.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),
                "Disabled.Background" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100", 0.5),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
