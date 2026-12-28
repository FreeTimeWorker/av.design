using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Color 级别的通用回退规则：
/// 当资源键形如 Av.Color.* 且未被更具体的规则匹配时，按照如下策略选择来源：
///  1. 若包含第三段(如 Av.Color.Primary.*)，则使用该段作为调色板名称 palette:{paletteName}:500
///  2. 否则回退到 Primary 调色板的 500 阶。
/// 提供一个合理的默认色阶，避免语义映射缺失导致的未解析 Key。
/// </summary>
internal sealed class ColorFallbackRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments[1] == "Color")
        {
            // Av.Color.[PaletteName?].X => palette:PaletteName:500 （没有 PaletteName 时使用 Primary）
            var paletteName = segments.Length > 2 ? segments[2] : "Primary";
            mapped = new SemanticResource(key, $"palette:{paletteName}:500");
            return true;
        }
        mapped = null!; return false;
    }
}
