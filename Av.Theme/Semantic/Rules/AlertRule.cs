using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Alert 组件语义规则：覆盖 17 个画刷令牌（文档 Av.Alert.md §5.1 / §5.5 映射表）。
/// <para>「浅色底 + 深色文字」方案无法由 <see cref="GenericComponentBrushRule"/> 自动推导：
/// ① 类型底需 X:50（Light）/ X:900（Dark）浅色调，通用规则对 Background 段强制映射中性容器色；
/// ② 库中无独立 Info 调色板，通用规则会映射不存在的 palette:Info → 审计报未解析；
/// ③ 标题/描述文字色须取中性色阶而非类型色。故必须写具体 Rule。</para>
/// <para>集成阶段由 SemanticMapper 在 NotificationRule 附近、GenericComponentBrushRule 之前注册（本文件不注册）。</para>
/// </summary>
internal sealed class AlertRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Alert")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 中性回退
                "Bg"                     => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border"                 => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "Title"                  => new SemanticResource(key, dark ? "palette:Neutral:50"  : "palette:Neutral:900"),
                "Description"            => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "CloseIcon"              => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400"),
                // 类型配色（浅底 50/900 · 浅边框 200/700 · 图标+强调条 500/400）
                "Type.Info.Background"    => new SemanticResource(key, dark ? "palette:Primary:900"  : "palette:Primary:50"),
                "Type.Info.Border"        => new SemanticResource(key, dark ? "palette:Primary:700"  : "palette:Primary:200"),
                "Type.Info.Icon"          => new SemanticResource(key, dark ? "palette:Primary:400"  : "palette:Primary:500"),
                "Type.Success.Background" => new SemanticResource(key, dark ? "palette:Success:900"  : "palette:Success:50"),
                "Type.Success.Border"     => new SemanticResource(key, dark ? "palette:Success:700"  : "palette:Success:200"),
                "Type.Success.Icon"       => new SemanticResource(key, dark ? "palette:Success:400"  : "palette:Success:500"),
                "Type.Warning.Background" => new SemanticResource(key, dark ? "palette:Warning:900"  : "palette:Warning:50"),
                "Type.Warning.Border"     => new SemanticResource(key, dark ? "palette:Warning:700"  : "palette:Warning:200"),
                "Type.Warning.Icon"       => new SemanticResource(key, dark ? "palette:Warning:400"  : "palette:Warning:500"),
                "Type.Error.Background"   => new SemanticResource(key, dark ? "palette:Error:900"    : "palette:Error:50"),
                "Type.Error.Border"       => new SemanticResource(key, dark ? "palette:Error:700"    : "palette:Error:200"),
                "Type.Error.Icon"         => new SemanticResource(key, dark ? "palette:Error:400"    : "palette:Error:500"),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
