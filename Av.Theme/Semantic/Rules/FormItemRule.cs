using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// FormItem 组件语义规则：
/// 匹配 Av.Brush.FormItem.* 键，按暗/亮模式派生标签、必填标识、错误消息、
/// 输入边框（正常/聚焦/错误/成功/警告）、验证状态等语义色。
/// </summary>
internal sealed class FormItemRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "FormItem")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 标签
                "Label.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:800"),
                "Label.Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),

                // 必填标识
                "Required.Foreground" => new SemanticResource(key, "palette:Error:500"),
                "Required.Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),

                // 错误消息
                "Error.Foreground" => new SemanticResource(key, "palette:Error:500"),
                "Error.Foreground.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400", 0.6),

                // 辅助说明文字
                "Helper.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:500"),

                // 输入框 - 正常状态
                "Input.Background" => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:50"),
                "Input.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:800"),
                "Input.Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),
                "Input.Border.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:300", 0.6),

                // 输入框 - 聚焦状态
                "Input.Border.Focus" => new SemanticResource(key, "palette:Primary:500"),

                // 输入框 - 错误状态
                "Input.Border.Error" => new SemanticResource(key, "palette:Error:500"),
                "Input.Border.Error.Disabled" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:300", 0.6),

                // 输入框 - 成功状态
                "Input.Border.Success" => new SemanticResource(key, "palette:Success:500"),

                // 输入框 - 警告状态
                "Input.Border.Warning" => new SemanticResource(key, "palette:Warning:500"),

                // 聚焦指示器
                "Focus.Indicator" => new SemanticResource(key, "palette:Primary:500"),

                // 验证状态颜色
                "Validation.Success" => new SemanticResource(key, "palette:Success:500"),
                "Validation.Warning" => new SemanticResource(key, "palette:Warning:500"),
                "Validation.Error" => new SemanticResource(key, "palette:Error:500"),

                // 内容容器背景与边框（FormItem 包装的内容区域）
                "Content.Background" => new SemanticResource(key, dark ? "palette:Neutral:200" : "palette:Neutral:50"),
                "Content.Border" => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:300"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
