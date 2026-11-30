using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 全局最终回退规则：
/// 当所有更高优先级规则均未匹配时，提供一个固定的 Primary:500 作为占位来源，确保不会出现未解析资源。
/// 放在规则链末尾（永远返回 true）。
/// </summary>
internal sealed class GlobalFallbackRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        mapped = new SemanticResource(key, "palette:Primary:500");
        return true;
    }
}
