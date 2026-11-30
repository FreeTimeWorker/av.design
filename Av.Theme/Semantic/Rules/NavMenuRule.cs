using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// NavMenu 组件语义规则：Av.Brush.NavMenu.*。
/// 视觉语言与 TopMenu / Dropdown 等导航选择组件一致：
/// - 交互态为浅灰（hover/pressed），不做整块彩色底；
/// - 选中态为"浅主色底 + 主色文字"（轻选中，AntD 侧边栏语言），选中悬停加深一阶；
/// - 弹出面板为浮层白底/深底 + 描边 + 阴影。
/// 覆盖 GenericComponentBrushRule 的推导（实色 Primary:500 底 + 白字过重；Icon/Arrow 兜底色阶过浅）。
/// </summary>
internal sealed class NavMenuRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "NavMenu")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- 容器 ----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "Separator" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),

                // ---- 头部 ----
                "Header.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Header.Icon" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),

                // ---- 折叠开关 ----
                "CollapseButton.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),
                "CollapseButton.Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:700"),
                "CollapseButton.Bg.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),

                // ---- 菜单项基础 ----
                "Item.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Item.Icon" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),
                "Item.Arrow" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),

                // ---- 交互：中性浅灰底（与 TopMenu / Dropdown / Tree 同一交互语言，2026-09-02 定稿；
                //      悬停与选中区分：悬停=灰、选中=浅主色底+主色文字。旧版悬停曾与选中同用 Primary:100，
                //      子项悬停时父级也被控件级 :pointerover 染色，整列青底观感重且与主题不搭） ----
                "Item.Bg.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "Item.Bg.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),
                "Item.Focus" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", 0.5),

                // ---- 选中：浅主色底 + 主色文字（轻选中）；选中悬停加深一阶 ----
                "Item.Bg.Checked" => new SemanticResource(key, dark ? "palette:Primary:800" : "palette:Primary:100"),
                "Item.Bg.Checked.Hover" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:200"),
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
