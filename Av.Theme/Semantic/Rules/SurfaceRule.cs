using System;
using System.Collections.Generic;
using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Surface 背景层级规则：
/// 匹配 Av.(Color|Brush).Surface.(Base|Container|Raised)
/// 使用显式明暗面层级色（亮：浅灰底 + 纯白浮层；暗：深底逐级抬亮），Brush 通过引用对应 Color 键实现。
/// </summary>
internal sealed class SurfaceRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && (segments[1] == "Color" || segments[1] == "Brush") && segments[2] == "Surface")
        {
            var mode = segments[3];
            var map = theme.IsDark
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Base"] = "#111318", ["Container"] = "#171A20", ["Raised"] = "#1E222A" }
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["Base"] = "#F6F7F9", ["Container"] = "#FFFFFF", ["Raised"] = "#FFFFFF" };
            if (map.TryGetValue(mode, out var hex))
            {
                if (segments[1] == "Color")
                {
                    mapped = new SemanticResource(key, hex);
                    return true;
                }
                mapped = new SemanticResource(key, $"color:Av.Color.Surface.{mode}");
                return true;
            }
        }
        mapped = null!; return false;
    }
}
