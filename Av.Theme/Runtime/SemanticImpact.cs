using System;
using System.Collections.Generic;
using System.Linq;

namespace Av.Theme.Runtime;

/// <summary>
/// 语义影响面反查（可解释性基础设施，G4.3 编辑器的「改动影响面」数据源）。
/// 规则链是唯一推导源，本工具只读 ThemeDefinition.Semantic 的 Source 表达式，零额外映射表。
/// </summary>
public static class SemanticImpact
{
    /// <summary>
    /// 反查引用指定调色板色阶的所有语义键。
    /// 覆盖三种引用形态：palette:Role:step 直接引用 / color:Av.Color.Role.step / brush:Av.Brush.Role.step 间接引用。
    /// </summary>
    public static IReadOnlyList<string> FindByPalette(ThemeDefinition theme, string palette, string step)
    {
        var paletteRef = $"palette:{palette}:{step}";
        var colorRef = $"color:Av.Color.{palette}.{step}";
        var brushRef = $"brush:Av.Brush.{palette}.{step}";
        return theme.Semantic
            .Where(kv => kv.Value.Source.Equals(paletteRef, StringComparison.OrdinalIgnoreCase)
                         || kv.Value.Source.Equals(colorRef, StringComparison.OrdinalIgnoreCase)
                         || kv.Value.Source.Equals(brushRef, StringComparison.OrdinalIgnoreCase))
            .Select(kv => kv.Key)
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>反查 Source 包含指定片段的所有语义键（宽松匹配，供搜索/过滤）。</summary>
    public static IReadOnlyList<string> FindUsers(ThemeDefinition theme, string sourceFragment)
        => theme.Semantic
            .Where(kv => kv.Value.Source.Contains(sourceFragment, StringComparison.OrdinalIgnoreCase))
            .Select(kv => kv.Key)
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>把来源表达式转可读描述（UI 徽标/说明文案用）。</summary>
    public static string DescribeSource(string source)
    {
        if (string.IsNullOrWhiteSpace(source)) return "（无来源）";
        if (source.StartsWith("palette:", StringComparison.OrdinalIgnoreCase))
        {
            var seg = source.Split(':');
            return seg.Length == 3 ? $"由 {seg[1]}·{seg[2]} 推导" : source;
        }
        if (source.StartsWith("#", StringComparison.OrdinalIgnoreCase))
            return $"直接色 {source}";
        if (source.StartsWith("oklch:", StringComparison.OrdinalIgnoreCase))
            return "OKLCH 自定义色";
        if (source.StartsWith("color:", StringComparison.OrdinalIgnoreCase))
            return $"引用 {source["color:".Length..]}";
        if (source.StartsWith("brush:", StringComparison.OrdinalIgnoreCase))
            return $"引用画刷 {source["brush:".Length..]}";
        if (source.StartsWith("literal:", StringComparison.OrdinalIgnoreCase))
            return $"字面量 {source["literal:".Length..]}";
        return source;
    }
}
