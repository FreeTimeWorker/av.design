using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// Brush 回退规则：若未被更具体规则匹配，尝试通过替换 Av.Brush 前缀映射到同名 Color 再生成 Brush。
/// 例如 Av.Brush.Primary.500 => color:Av.Color.Primary.500。
/// </summary>
internal sealed class BrushFallbackRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments[1] == "Brush")
        {
            mapped = new SemanticResource(key, $"color:{key.Replace("Av.Brush.", "Av.Color.")}");
            return true;
        }
        mapped = null!; return false;
    }
}
