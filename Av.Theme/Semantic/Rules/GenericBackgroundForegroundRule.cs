using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 通用 Background / Foreground 规则：
/// 当键形如 Av.Brush.*.Background 或 Av.Brush.*.Foreground 且未被更具体规则处理时：
///  - Background 依据暗/亮模式选择 Neutral 基础阶 (Dark:700 / Light:50)
///  - Foreground 依据暗/亮模式选择对比阶 (Dark:Neutral:50 / Light:Neutral:900)
/// </summary>
internal sealed class GenericBackgroundForegroundRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush")
        {
            var last = segments[^1];
            if (last is "Background" or "Foreground")
            {
                bool dark = theme.IsDark;
                if (last == "Background")
                {
                    var step = dark ? "700" : "50"; // neutral base background
                    mapped = new SemanticResource(key, $"palette:Neutral:{step}");
                    return true;
                }
                mapped = new SemanticResource(key, dark ? "palette:Neutral:50" : "palette:Neutral:900");
                return true;
            }
        }
        mapped = null!; return false;
    }
}
