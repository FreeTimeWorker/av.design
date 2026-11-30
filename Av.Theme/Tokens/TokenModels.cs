using System;
using System.Collections.Generic;

namespace Av.Theme.Tokens;

/// <summary>
/// Phase 3: In-memory token declaration models parsed from keys.toml.
/// 代表 keys.toml 中一个 [[tokens]] 分组的声明信息（语义分组）。
/// </summary>
public sealed class TokenGroup
{
    /// <summary>组名称（如 Primary / Neutral / Text）。</summary>
    public string Name { get; }
    /// <summary>色阶或变体集合（50..900 等）。为空表示不按色阶派生。</summary>
    public string[] Variants { get; }
    /// <summary>模式集合（如 Surface 的 Base / Container / Raised）。</summary>
    public string[] Modes { get; }
    /// <summary>状态集合（如 Text 的 Primary / Secondary / Disabled）。支持点分层级。</summary>
    public string[] States { get; }
    /// <summary>是否为组件作用域（scoped=true），只影响语义层级组织。</summary>
    public bool Scoped { get; }
    /// <summary>角色（accent / neutral / info / success / warning / error 等，用于派生 Hue）。</summary>
    public string? Role { get; }
    /// <summary>非颜色类 Kind：font / size / thickness / radius / double 等。</summary>
    public string? Kind { get; } // font, size, spacing, radius, etc.
    /// <summary>当 Kind 存在并提供 values= 语法时，记录键值对（literal 原始内容）。</summary>
    public IReadOnlyDictionary<string,string> Values { get; } // for non-color kinds

    /// <summary>是否包含显式非颜色 literal 值集合。</summary>
    public bool HasExplicitValues => Values.Count > 0 && !string.IsNullOrWhiteSpace(Kind);

    /// <summary>
    /// 构造 TokenGroup。
    /// </summary>
    public TokenGroup(string name, string[]? variants, string[]? modes, string[]? states, bool scoped, string? role, string? kind = null, Dictionary<string,string>? values = null)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Variants = variants ?? Array.Empty<string>();
        Modes = modes ?? Array.Empty<string>();
        States = states ?? Array.Empty<string>();
        Scoped = scoped;
        Role = role;
        Kind = kind;
        Values = values ?? new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    }
}

/// <summary>
/// 解析后的 tokens 语法图：包含所有组、生成的资源键集合以及 literal 值字典。
/// </summary>
public sealed class TokenGraph
{
    /// <summary>文件 meta.version。</summary>
    public int Version { get; }
    /// <summary>所有 TokenGroup 列表。</summary>
    public IReadOnlyList<TokenGroup> Groups { get; }
    /// <summary>生成的 Av.* 资源键集合（不含 literal-only 键）。</summary>
    public HashSet<string> ResourceKeys { get; }
    /// <summary>literal 键值字典（Av.Double.* / Av.FontSize.* 等）。key -> 原始值字符串。</summary>
    public Dictionary<string,string> LiteralValues { get; } // key -> raw literal value (used for non-color kinds)

    /// <summary>
    /// 构造 TokenGraph。
    /// </summary>
    public TokenGraph(int version, IReadOnlyList<TokenGroup> groups, HashSet<string> resourceKeys, Dictionary<string,string>? literalValues = null)
    {
        Version = version;
        Groups = groups;
        ResourceKeys = resourceKeys;
        LiteralValues = literalValues ?? new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    }
}
