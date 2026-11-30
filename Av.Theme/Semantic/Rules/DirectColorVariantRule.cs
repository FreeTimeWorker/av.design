using System;
using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 直接色阶 Color 规则：匹配 Av.Color.{Palette}.{Step} 形式，且 Step 为数值。
/// 直接将其映射为 palette:{Palette}:{Step} 以便 ThemeManager 后续生成具体颜色与画刷引用。
/// </summary>
internal sealed class DirectColorVariantRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length == 4 && segments[1] == "Color" && int.TryParse(segments[3], out _))
        {
            mapped = new SemanticResource(key, $"palette:{segments[2]}:{segments[3]}");
            return true;
        }
        mapped = null!; return false;
    }
}
