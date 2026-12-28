using System;
using System.Collections.Generic;
using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Surface 背景层级规则：
/// 匹配 Av.(Color|Brush).Surface.(Base|Container|Raised)
/// 根据暗/亮模式选择 Neutral 调色板的不同阶来体现层级关系，Brush 通过引用对应 Color 键实现。
/// </summary>
internal sealed class SurfaceRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && (segments[1] == "Color" || segments[1] == "Brush") && segments[2] == "Surface")
        {
            var mode = segments[3];
            var map = theme.IsDark
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Base"] = "700", ["Container"] = "600", ["Raised"] = "500" }
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Base"] = "50", ["Container"] = "100", ["Raised"] = "200" };
            if (map.TryGetValue(mode, out var step))
            {
                if (segments[1] == "Color")
                {
                    mapped = new SemanticResource(key, $"palette:Neutral:{step}");
                    return true;
                }
                mapped = new SemanticResource(key, $"color:Av.Color.Surface.{mode}");
                return true;
            }
        }
        mapped = null!; return false;
    }
}
