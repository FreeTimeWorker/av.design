using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 文本类 Brush 规则：匹配 Av.Brush.Text.{State}，委托给 IContrastAdjuster 依据背景亮度/主题模式生成 OKLCH 颜色。
/// </summary>
internal sealed class TextBrushRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Text")
        {
            mapped = contrast.MapTextBrush(theme, key, segments[3]);
            return true;
        }
        mapped = null!; return false;
    }
}
