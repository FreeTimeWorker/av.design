using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Toast 组件语义规则：映射 Av.Brush.Toast.* 到调色板。
/// 覆盖 Background / Foreground / Border / Icon / CloseButton / ProgressBar / Type 全部键。
/// Toast 使用浅色背景 + 深色文字（与 Tooltip 深色背景相反）。
/// </summary>
internal sealed class ToastRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Toast")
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

                // ---- Shadow（阴影）----
                "Shadow" => new SemanticResource(key, "#1A000000"),

                // ---- Icon（图标颜色）----
                "Icon.Info" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "Icon.Success" => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "Icon.Warning" => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "Icon.Error" => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // ---- CloseButton（关闭按钮）----
                "CloseButton.Foreground" => new SemanticResource(key, dark ? "palette:Neutral:500" : "palette:Neutral:400"),
                "CloseButton.Foreground.Hover" => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),

                // ---- ProgressBar（进度条）----
                "ProgressBar.Background" => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:100"),
                "ProgressBar.Fill.Info" => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "ProgressBar.Fill.Success" => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "ProgressBar.Fill.Warning" => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "ProgressBar.Fill.Error" => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // ---- Type（类型专属背景/边框）----
                "Type.Info.Background" => new SemanticResource(key, dark ? "palette:Primary:900" : "palette:Primary:50"),
                "Type.Success.Background" => new SemanticResource(key, dark ? "palette:Success:900" : "palette:Success:50"),
                "Type.Warning.Background" => new SemanticResource(key, dark ? "palette:Warning:900" : "palette:Warning:50"),
                "Type.Error.Background" => new SemanticResource(key, dark ? "palette:Error:900" : "palette:Error:50"),
                "Type.Info.Border" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:200"),
                "Type.Success.Border" => new SemanticResource(key, dark ? "palette:Success:700" : "palette:Success:200"),
                "Type.Warning.Border" => new SemanticResource(key, dark ? "palette:Warning:700" : "palette:Warning:200"),
                "Type.Error.Border" => new SemanticResource(key, dark ? "palette:Error:700" : "palette:Error:200"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200")
            };
            return true;
        }
        mapped = null!;
        return false;
    }
}
