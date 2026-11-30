using System;
using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 直接色阶 Brush 规则：匹配形如 Av.Brush.{Palette}.{Step} 且 Step 为数值(50/100/..900)。
/// 通过引用对应颜色键 (color:Av.Color.{Palette}.{Step}) 来生成画刷，交由 ThemeManager 在解析阶段转为 Brush。
/// 优先级较高，确保显式调色板层级的直接引用不被后续通用规则覆盖。
/// </summary>
internal sealed class DirectBrushVariantRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length == 4 && segments[1] == "Brush" && int.TryParse(segments[3], out _))
        {
            mapped = new SemanticResource(key, $"color:Av.Color.{segments[2]}.{segments[3]}");
            return true;
        }
        mapped = null!; return false;
    }
}
