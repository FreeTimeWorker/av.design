using System.Linq;
using Av.Theme.Contrast;
using Av.Theme.Runtime;

namespace Av.Theme.Semantic.Rules;

internal sealed class NotificationRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Notification")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                "Bg"          => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border"      => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "Title"       => new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900"),
                "Message"     => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "CloseIcon"   => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400"),
                "IconInfo"    => new SemanticResource(key, dark ? "palette:Primary:400" : "palette:Primary:500"),
                "IconSuccess" => new SemanticResource(key, dark ? "palette:Success:400" : "palette:Success:500"),
                "IconWarning" => new SemanticResource(key, dark ? "palette:Warning:400" : "palette:Warning:500"),
                "IconError"   => new SemanticResource(key, dark ? "palette:Error:400" : "palette:Error:500"),

                // Type（类型专属背景/边框）
                "Type.Info.Background" => new SemanticResource(key, dark ? "palette:Primary:900" : "palette:Primary:50"),
                "Type.Info.Border" => new SemanticResource(key, dark ? "palette:Primary:700" : "palette:Primary:200"),
                "Type.Success.Background" => new SemanticResource(key, dark ? "palette:Success:900" : "palette:Success:50"),
                "Type.Success.Border" => new SemanticResource(key, dark ? "palette:Success:700" : "palette:Success:200"),
                "Type.Warning.Background" => new SemanticResource(key, dark ? "palette:Warning:900" : "palette:Warning:50"),
                "Type.Warning.Border" => new SemanticResource(key, dark ? "palette:Warning:700" : "palette:Warning:200"),
                "Type.Error.Background" => new SemanticResource(key, dark ? "palette:Error:900" : "palette:Error:50"),
                "Type.Error.Border" => new SemanticResource(key, dark ? "palette:Error:700" : "palette:Error:200"),

                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}