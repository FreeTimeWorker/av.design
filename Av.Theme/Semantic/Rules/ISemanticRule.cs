using Av.Theme.Runtime;
using Av.Theme.Contrast;

namespace Av.Theme.Semantic.Rules;

/// <summary>
/// 语义映射规则接口：实现类决定是否能为某个资源键生成语义来源。
/// 规则链按预设顺序遍历，第一个返回 true 的结果即被采用。
/// </summary>
internal interface ISemanticRule
{
    /// <summary>
    /// 尝试把给定资源 key 映射为一个 <see cref="SemanticResource"/>。
    /// </summary>
    /// <param name="theme">当前主题定义（可用其暗/亮模式、调色板数据）。</param>
    /// <param name="contrast">对文本类资源提供对比度策略的接口。</param>
    /// <param name="key">完整资源键（如 Av.Brush.Button.Background.Hover）。</param>
    /// <param name="segments">由 '.' 分割的片段数组，便于按层级判断。</param>
    /// <param name="mapped">输出成功映射后的语义资源。</param>
    /// <returns>若当前规则适用并已生成 mapped 返回 true，否则 false。</returns>
    bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped);
}
