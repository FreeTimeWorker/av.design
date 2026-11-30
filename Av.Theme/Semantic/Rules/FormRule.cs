using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Form 组件语义规则：
/// 匹配 Av.Brush.Form.* 键。Form 组件是纯布局容器，资源较少，
/// 主要为容器背景和分割线提供语义色。
/// </summary>
internal sealed class FormRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Form")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 容器级
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:50", 0.0),
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:200"),

                // 分割线
                "Divider" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:200"),

                //  footer / action bar
                "Footer.Background" => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:100"),
                "Footer.Border" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:200"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
