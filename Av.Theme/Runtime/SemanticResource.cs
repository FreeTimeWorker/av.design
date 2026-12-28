using System;

namespace Av.Theme.Runtime;

/// <summary>
/// 语义资源映射条目：记录目标 Key 与其来源表达式 Source（以及可选 Alpha）。
/// Source 语法示例：palette:Primary:500 / color:Av.Color.Primary.500 / brush:Av.Brush.Primary.500 / oklch:L:C:H / literal:value。
/// Alpha 若存在在最终发射阶段覆盖 A 通道。
/// </summary>
public sealed class SemanticResource
{
    /// <summary>目标资源键（Av.Color.* / Av.Brush.* / Av.FontSize.* 等）。</summary>
    public string Key { get; }
    /// <summary>来源表达式（解析逻辑由 ThemeManager 负责）。</summary>
    public string Source { get; }
    /// <summary>可选透明度（0~1）。</summary>
    public double? Alpha { get; }

    /// <summary>
    /// 构造语义资源。
    /// </summary>
    public SemanticResource(string key, string source, double? alpha = null)
    {
        Key = key ?? throw new ArgumentNullException(nameof(key));
        Source = source ?? throw new ArgumentNullException(nameof(source));
        if (alpha is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(alpha));
        Alpha = alpha;
    }
}
