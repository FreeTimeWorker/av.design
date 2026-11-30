using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// TopMenu 组件语义规则：Av.Brush.TopMenu.*。
/// 视觉语言与组件库其他导航/选择组件一致：
/// - 交互态为浅灰（hover/pressed），不做整块彩色底；
/// - 选中态为"浅主色底 + 主色文字"（轻选中），对齐 Tabs（主色文字+指示条）/ Dropdown（勾选标记）的克制风格；
/// - 弹出面板为浮层白底/深底 + 描边 + 阴影。
/// </summary>
internal sealed class TopMenuRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "TopMenu")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- 容器 ----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),

                // ---- 菜单项基础 ----
                "Item.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Item.Icon" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),
                "Item.Arrow" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),

                // ---- 交互：浅灰底（Neutral 阶，与 Dropdown.Item.Bg.Hover 同一语言） ----
                "Item.Bg.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "Item.Bg.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "Item.Focus" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", 0.5),

                // ---- 选中：透明底 + 主色加粗文字（最克制，AntD 顶部导航语言）；选中悬停给浅主色底 ----
                "Item.Bg.Checked" => new SemanticResource(key, "#00000000"),
                "Item.Bg.Checked.Hover" => new SemanticResource(key, dark ? "palette:Primary:800" : "palette:Primary:100"),
                "Item.Check" => new SemanticResource(key, dark ? "palette:Primary:200" : "palette:Primary:600"),
                "Item.Check.Icon" => new SemanticResource(key, dark ? "palette:Primary:200" : "palette:Primary:600"),

                // ---- 禁用 ----
                "Item.Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:400", 0.6),
                "Item.Icon.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:400", 0.6),

                // ---- 弹出面板（浮层） ----
                "Popup.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Popup.Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "Popup.Shadow" => new SemanticResource(key, "#1A000000"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!;
        return false;
    }
}
