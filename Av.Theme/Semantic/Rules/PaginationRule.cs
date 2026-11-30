using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Pagination 组件语义规则：Av.Brush.Pagination.*（文档 Document/Av.Pagination.md §6.1 / §9.4）。
/// 视觉语言与 NavMenu / TopMenu / Dropdown / Tree 一致：
/// - 交互态 = 中性浅灰底（hover / pressed），不做整块彩色底；
/// - 当前页 = 浅主色底 + 主色文字（"轻选中"，非实色块），悬停加深一阶；
/// - 上一页/下一页图标 = 中性灰，悬停加深。
/// 必须显式接管的原因（实测通用推导结果不合适）：
/// - <c>Item.Background.Hover</c> 命中通用规则的 "Background" 分支 → 纸面白，悬停零反馈；
/// - <c>Item.Background.Active</c> 命中 "Active" 分支 → 实色 Primary:500，选中过重。
/// </summary>
internal sealed class PaginationRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Pagination")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- 页号按钮基础 ----
                "Item.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Item.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Item.Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),

                // ---- 交互态（中性灰，与 NavMenu/Tree 悬停语言一致） ----
                "Item.Background.Hover" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "Item.Background.Pressed" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:300"),

                // ---- 当前页（浅主色底 + 主色文字） ----
                "Item.Background.Active" => new SemanticResource(key, dark ? "palette:Primary:800" : "palette:Primary:100"),
                "Item.Background.Active.Hover" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:200"),
                "Item.Foreground.Active" => new SemanticResource(key, dark ? "palette:Primary:200" : "palette:Primary:600"),
                "Item.Border.Active" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:300"),

                // ---- 上一页/下一页图标 ----
                "Item.Icon" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),
                "Item.Icon.Hover" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:700"),

                // ---- 文案 ----
                "Total.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "Ellipsis.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "SizeChanger.Label" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "QuickJumper.Label" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),

                // ---- 焦点环 / 禁用 ----
                "Focus" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500", 0.5),
                "Disabled.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:400", 0.6),
                "Disabled.Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "palette:Neutral:100"),
                "Disabled.Border" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }

        mapped = null!;
        return false;
    }
}
