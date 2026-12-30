using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Dialog 组件语义规则：映射 Av.Brush.Dialog.* 到调色板。
/// 覆盖 Background / Foreground / Border / Mask / Shadow / Title / CloseButton / Button / MessageBox.Icon 全部键。
/// </summary>
internal sealed class DialogRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Dialog")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // ---- Background（背景）----
                "Background" => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),

                // ---- Foreground（前景/文字）----
                "Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),

                // ---- Border（边框）----
                "Border" => new SemanticResource(key, dark ? "palette:Neutral:600" : "palette:Neutral:200"),

                // ---- Mask（遮罩）----
                "Mask" => new SemanticResource(key, "#80000000"),

                // ---- Shadow（阴影）----
                "Shadow" => new SemanticResource(key, "#1A0F172A"),

                // ---- Title（标题）----
                "Title.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),

                // ---- CloseButton（关闭按钮）----
                "CloseButton.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "CloseButton.Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),

                // ---- Button（按钮）----
                "Button.Primary.Background" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Button.Primary.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:900" : "#FFFFFF"),
                "Button.Secondary.Background" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "Button.Secondary.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:100" : "palette:Neutral:700"),

                // ---- MessageBox Icon（消息框图标）----
                "MessageBox.Icon.Info" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "MessageBox.Icon.Warning" => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "MessageBox.Icon.Error" => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),
                "MessageBox.Icon.Question" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),

                // ---- MessageBox Border（消息框类型边框）----
                "MessageBox.Border.Info" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "MessageBox.Border.Warning" => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "MessageBox.Border.Error" => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),
                "MessageBox.Border.Question" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200")
            };
            return true;
        }
        mapped = null!;
        return false;
    }
}
