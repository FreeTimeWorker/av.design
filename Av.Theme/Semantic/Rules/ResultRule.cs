using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Result 组件语义规则：覆盖 8 个画刷令牌（文档 Av.Alert.md §5.2 / §5.5 映射表）。
/// <para>与 <see cref="AlertRule"/> 同理必须写具体 Rule（浅色底方案、无独立 Info 调色板、文字色与状态色分离）；
/// Info / 404 语义统一落到 Primary 主色，500 落到 Error。</para>
/// <para>集成阶段由 SemanticMapper 在 NotificationRule 附近、GenericComponentBrushRule 之前注册（本文件不注册）。</para>
/// </summary>
internal sealed class ResultRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Result")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 文字
                "Title"       => new SemanticResource(key, dark ? "palette:Neutral:50"  : "palette:Neutral:900"),
                "Description" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),
                // 状态大图标
                "Icon.Success" => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "Icon.Info"    => new SemanticResource(key, dark ? "palette:Primary:400"  : "palette:Primary:500"),
                "Icon.Warning" => new SemanticResource(key, dark ? "palette:Warning:400"  : "palette:Warning:500"),
                "Icon.Error"   => new SemanticResource(key, dark ? "palette:Error:400"    : "palette:Error:500"),
                "Icon.404"     => new SemanticResource(key, dark ? "palette:Primary:400"  : "palette:Primary:500"),
                "Icon.500"     => new SemanticResource(key, dark ? "palette:Error:400"    : "palette:Error:500"),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
