using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Av.Theme.Runtime;

/// <summary>
/// 主题键完整性审计：扫描仓库内组件 axaml 引用的 Av.* 资源键，与主题语义映射比对，
/// 报告"模板引用了但主题未生成"的缺失键，以及映射 Source 不可解析的条目，
/// 把静默失败（DynamicResource 找不到键不报错）变成启动可见的输出。
/// 由 ThemeService 在 Debug 构建下自动调用，也可作为独立工具使用。
/// </summary>
public static class ThemeKeyAuditor
{
    private static readonly Regex ResourceRefRegex = new(
        @"(?:DynamicResource|StaticResource)\s+([A-Za-z][A-Za-z0-9_.]*)",
        RegexOptions.Compiled);

    /// <summary>审计报告：一次 <see cref="Audit"/> 的统计与问题清单（构造函数不填充任何内容，由审计过程写入）。</summary>
    public sealed class Report
    {
        /// <summary>本次实际扫描的 .axaml 文件数（bin / obj / .git / .vs / .qwen 目录被跳过，不计入）。</summary>
        public int ScannedFiles { get; set; }

        /// <summary>扫描到的全部引用键：去重（忽略大小写，按名排序）后的 <c>Av.*</c> 资源键，已剥离 XML 注释、已排除 <c>Av.Converter.*</c>（那是代码注册的转换器资源，不是主题令牌）。</summary>
        public List<string> ReferencedKeys { get; } = new();

        /// <summary>
        /// "模板引用了、但当前主题没有这个键"的键（模板 ↔ 主题 之间缺映射）。
        /// 这类键在运行时 DynamicResource 解析失败且**不报错**，表现为透明/回退到默认色，因此需要审计显式暴露。
        /// </summary>
        public List<string> MissingKeys { get; } = new();

        /// <summary>
        /// 与 <see cref="MissingKeys"/> 相反的一侧：键存在映射，但映射的 Source 表达式无效——
        /// <c>palette:Role:Step</c> 指向不存在的角色或档位、<c>color:</c>/<c>brush:</c> 指向不存在的语义键。
        /// 每条格式为 <c>"目标键 -&gt; 来源表达式"</c>。即：前者"键缺映射"，这里"映射的取值来源坏了"。
        /// </summary>
        public List<string> UnresolvableSources { get; } = new();

        /// <summary>是否存在任意问题（<see cref="MissingKeys"/> 或 <see cref="UnresolvableSources"/> 非空）；<see cref="Print"/> 据此决定输出"发现问题"还是"通过"。</summary>
        public bool HasIssues => MissingKeys.Count > 0 || UnresolvableSources.Count > 0;
    }

    /// <summary>
    /// 审计指定仓库根目录下的全部 axaml 资源引用。
    /// </summary>
    /// <param name="theme">当前主题定义（含语义映射与调色板）。</param>
    /// <param name="repoRoot">仓库根目录（包含各组件项目与 Themes 目录）。</param>
    public static Report Audit(ThemeDefinition theme, string repoRoot)
    {
        var report = new Report();
        if (!Directory.Exists(repoRoot)) return report;

        var referenced = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(repoRoot, "*.axaml", SearchOption.AllDirectories))
        {
            if (IsExcluded(file)) continue;
            report.ScannedFiles++;
            // 剥离 XML 注释后再匹配，避免注释里的示例键（如 "DynamicResource Av.Brush.Tabs.*"）被误报为缺失
            var text = Regex.Replace(File.ReadAllText(file), @"<!--.*?-->", string.Empty, RegexOptions.Singleline);
            foreach (Match m in ResourceRefRegex.Matches(text))
            {
                var key = m.Groups[1].Value;
                // Av.Converter.* 是组件代码注册的转换器资源（如 Av.TextBox 的 FontSizeRatioConverter），
                // 不是主题令牌，过滤掉以避免误报。
                if (key.StartsWith("Av.", StringComparison.OrdinalIgnoreCase)
                    && !key.StartsWith("Av.Converter.", StringComparison.OrdinalIgnoreCase))
                    referenced.Add(key);
            }
        }
        report.ReferencedKeys.AddRange(referenced);

        // 1. 模板引用了但主题未生成的键（必然解析失败 -> 显示为透明/默认色）
        report.MissingKeys.AddRange(referenced
            .Where(k => !theme.Semantic.ContainsKey(k))
            .OrderBy(k => k, StringComparer.Ordinal));

        // 2. 映射 Source 可解析性（palette:X:Y 引用不存在的调色板/色阶；color:/brush: 引用不存在的键）
        foreach (var kv in theme.Semantic)
        {
            var src = kv.Value.Source;
            if (src.StartsWith("palette:", StringComparison.OrdinalIgnoreCase))
            {
                var parts = src.Split(':');
                if (parts.Length == 3
                    && (!theme.Palettes.TryGetValue(parts[1], out var steps) || !steps.ContainsKey(parts[2])))
                    report.UnresolvableSources.Add($"{kv.Key} -> {src}");
            }
            else if (src.StartsWith("color:", StringComparison.OrdinalIgnoreCase)
                     && !theme.Semantic.ContainsKey(src.Substring("color:".Length)))
                report.UnresolvableSources.Add($"{kv.Key} -> {src}");
            else if (src.StartsWith("brush:", StringComparison.OrdinalIgnoreCase)
                     && !theme.Semantic.ContainsKey(src.Substring("brush:".Length)))
                report.UnresolvableSources.Add($"{kv.Key} -> {src}");
        }

        return report;
    }

    /// <summary>把审计结果输出到控制台（Debug 模式）。</summary>
    public static void Print(Report report)
    {
        if (report.HasIssues)
        {
            Console.WriteLine($"[ThemeKeyAudit] 发现问题：扫描 {report.ScannedFiles} 个 axaml，引用 {report.ReferencedKeys.Count} 个键；缺失 {report.MissingKeys.Count} 个，不可解析 Source {report.UnresolvableSources.Count} 个");
            foreach (var k in report.MissingKeys)
                Console.WriteLine($"  [缺失] 模板引用但主题未生成: {k}");
            foreach (var s in report.UnresolvableSources)
                Console.WriteLine($"  [未解析] {s}");
        }
        else
        {
            Console.WriteLine($"[ThemeKeyAudit] 通过：{report.ScannedFiles} 个 axaml，{report.ReferencedKeys.Count} 个引用键全部有映射。");
        }
    }

    private static bool IsExcluded(string path)
        => path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        || path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        || path.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        || path.Contains($"{Path.DirectorySeparatorChar}.vs{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        || path.Contains($"{Path.DirectorySeparatorChar}.qwen{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
}
