using System;
using System.Collections.Generic;
using Av.Theme.Coloring;

namespace Av.Theme.Runtime;

/// <summary>
/// 主题定义（内存模型）：包含调色板集合与语义资源映射。
/// </summary>
public sealed class ThemeDefinition
{
    /// <summary>主题名称。</summary>
    public string Name { get; }
    /// <summary>是否暗色模式。</summary>
    public bool IsDark { get; }
    /// <summary>主色基准（仅作记录，调色板生成时已展开）。</summary>
    public OklchColor PrimaryBase { get; }

    /// <summary>
    /// 调色板字典：PaletteName -> (Step -> OklchColor)。
    /// </summary>
    public Dictionary<string, Dictionary<string, OklchColor>> Palettes { get; }

    /// <summary>
    /// 语义资源映射：Key -> SemanticResource（延迟解析到实际 Color/Brush）。
    /// </summary>
    public Dictionary<string, SemanticResource> Semantic { get; }

    /// <summary>
    /// 初始化 <see cref="ThemeDefinition"/> 实例。
    /// </summary>
    /// <param name="name">主题名称，不能为 <c>null</c>。</param>
    /// <param name="isDark">是否为暗色模式。</param>
    /// <param name="primaryBase">主色基准。</param>
    /// <param name="palettes">调色板集合；为 <c>null</c> 时创建空字典。</param>
    /// <param name="semantic">语义资源映射；为 <c>null</c> 时创建空字典。</param>
    public ThemeDefinition(
        string name,
        bool isDark,
        OklchColor primaryBase,
        Dictionary<string, Dictionary<string, OklchColor>>? palettes = null,
        Dictionary<string, SemanticResource>? semantic = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        IsDark = isDark;
        PrimaryBase = primaryBase;
        Palettes = palettes ?? new(StringComparer.OrdinalIgnoreCase);
        Semantic = semantic ?? new(StringComparer.OrdinalIgnoreCase);
    }
}
