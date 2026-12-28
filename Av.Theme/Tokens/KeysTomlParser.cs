using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Tomlyn;
using Tomlyn.Model;
using Av.Theme.Runtime;

namespace Av.Theme.Tokens;

/// <summary>
/// keys.toml 解析器：将 keys.toml 文本解析为 <see cref="TokenGraph"/>，并派生颜色/画刷及字面量令牌资源键。
/// </summary>
public static class KeysTomlParser
{
    private static readonly Dictionary<string,string> KindCategoryMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["font"] = "FontFamily",
        ["size"] = "FontSize",
        ["thickness"] = "Thickness",
        ["radius"] = "Corner",
        ["double"] = "Double",
        ["boxshadow"] = "BoxShadows",
        ["geometry"] = "Geometry",
        // Motion kinds (spec + extensions)
        ["duration"] = "Duration",
        ["easing"] = "Easing",
        ["transition"] = "Transition",
        ["delay"] = "Delay",
        ["repeat"] = "Repeat",
        ["keyframe"] = "Keyframe",
        ["curve"] = "Curve",
        ["stagger"] = "Stagger",
        ["group"] = "Group"
    };

    /// <summary>
    /// 把 keys.toml 文本解析为 <see cref="TokenGraph"/>（词法图表）：读取 <c>[meta].version</c>，逐条解析 <c>[[tokens]]</c> 分组，
    /// 并按 variants/modes/states 规则派生全部 <c>Av.{Color|Brush}.{组名}[.{变体|模式}][.{状态...}]</c> 资源键（非颜色类 Kind 的 values= 进入 literal 值字典）。
    /// </summary>
    /// <param name="tomlContent">keys.toml 全文。空白/空串直接抛 <see cref="ArgumentException"/>。</param>
    /// <param name="sourceName">仅用于诊断信息中标注来源（一般是文件路径）；缺省为 <c>"&lt;memory&gt;"</c>。</param>
    /// <param name="logger">解析期告警出口（如"派生出的键重复"）；null 时使用静默日志器。日志不改变解析结果。</param>
    /// <returns>解析结果 <see cref="TokenGraph"/>：版本号 + 全部分组 + 生成的键集合 + literal 值字典。</returns>
    /// <exception cref="ArgumentException">内容为空白/空串。</exception>
    /// <exception cref="FormatException">
    /// 解析失败即**抛异常**（不返回诊断集合）：TOML 语法错误（内层 <c>TomlException</c> 作为 InnerException）、缺少 <c>[[tokens]]</c> 数组、
    /// 表项不是 table、必填字段（<c>name</c>）缺失或为空。派生出重复键时只记一条 logger 告警、不抛。
    /// </exception>
    public static TokenGraph Parse(string tomlContent, string? sourceName = null, IThemeLogger? logger = null)
    {
        logger ??= NullThemeLogger.Instance;
        if (string.IsNullOrWhiteSpace(tomlContent)) throw new ArgumentException("Empty keys.toml content", nameof(tomlContent));
        TomlTable root;
        try
        {
            root = TomlSerializer.Deserialize<TomlTable>(tomlContent)
                ?? throw new FormatException("Invalid TOML root table");
        }
        catch (TomlException tex)
        {
            throw new FormatException($"keys.toml parse error: {tex.Message}", tex);
        }

        int version = 1;
        if (root.TryGetValue("meta", out var metaObj) && metaObj is TomlTable metaTable)
        {
            if (metaTable.TryGetValue("version", out var vObj) && vObj is long lv)
            {
                version = (int)lv;
            }
        }

        if (!root.TryGetValue("tokens", out var tokensObj) || tokensObj is not TomlTableArray tokensArray)
            throw new FormatException("keys.toml missing [[tokens]] array");

        var groups = new List<TokenGroup>();
        int idx = 0;
        foreach (var row in tokensArray)
        {
            idx++;
            if (row is not TomlTable tbl)
                throw new FormatException($"tokens entry at index {idx} is not a table");

            // 基础字段解析
            string? name = tbl.TryGetValue("name", out var nObj) ? nObj as string : null;
            if (string.IsNullOrWhiteSpace(name)) throw CreateFieldException("name", tbl, sourceName);

            string[]? variants = null;
            if (tbl.TryGetValue("variants", out var varObj) && varObj is TomlArray varArr)
                variants = varArr.OfType<object>().Select(o => o.ToString()!).ToArray();

            string[]? modes = null;
            if (tbl.TryGetValue("modes", out var modeObj) && modeObj is TomlArray modeArr)
                modes = modeArr.OfType<object>().Select(o => o.ToString()!).ToArray();

            string[]? states = null;
            if (tbl.TryGetValue("states", out var stObj) && stObj is TomlArray stArr)
                states = stArr.OfType<object>().Select(o => o.ToString()!).ToArray();

            bool scoped = false;
            if (tbl.TryGetValue("scoped", out var scObj) && scObj is bool b) scoped = b; // 当前逻辑与未 scoped 相同，预留扩展

            string? role = null;
            if (tbl.TryGetValue("role", out var roleObj) && roleObj is string rs) role = rs;

            string? kind = null;
            if (tbl.TryGetValue("kind", out var kindObj) && kindObj is string ks) kind = ks;

            // values = ["Name=Value", ...] 仅在 kind 非空时生效，生成 literal 键。
            Dictionary<string,string>? values = null;
            if (tbl.TryGetValue("values", out var valuesObj) && valuesObj is TomlArray valuesArr)
            {
                values = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in valuesArr)
                {
                    var line = entry?.ToString();
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var eq = line.IndexOf('=');
                    if (eq <= 0 || eq == line.Length - 1)
                        throw new FormatException($"Invalid values entry '{line}' in group '{name}'");
                    var k = line.Substring(0, eq).Trim();
                    var v = line.Substring(eq + 1).Trim();
                    values[k] = v;
                }
            }

            groups.Add(new TokenGroup(name!, variants, modes, states, scoped, role, kind, values));
        }

        // 构建资源键集合与 literal 字典
        var keySet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var literal = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

        foreach (var g in groups)
        {
            // 处理非颜色类 literal 资源：Av.{Category}.(GroupName.)ValueKey
            if (g.HasExplicitValues && !string.IsNullOrWhiteSpace(g.Kind) && KindCategoryMap.TryGetValue(g.Kind, out var cat))
            {
                foreach (var kv in g.Values)
                {
                    string key = string.Equals(g.Name, cat, StringComparison.OrdinalIgnoreCase)
                        ? $"Av.{cat}.{kv.Key}" // 若组名与类别同名，避免重复
                        : $"Av.{cat}.{g.Name}.{kv.Key}";
                    if (!keySet.Add(key))
                    {
                        logger.Warn($"Duplicate literal key override: {key}");
                    }
                    literal[key] = kv.Value;
                }
                continue; // literal-only，不再派生 Color/Brush 键
            }

            bool hasVariants = g.Variants.Length > 0;
            bool hasModes = g.Modes.Length > 0;
            bool hasStates = g.States.Length > 0;

            // 无变体/模式/状态 => 基础 Color + Brush
            if (!hasVariants && !hasModes && !hasStates)
            {
                EmitBase("Color", g, null, null);
                EmitBase("Brush", g, null, null);
            }

            // 变体派生（含状态 => 仅为 Brush 派生状态键）
            if (hasVariants)
            {
                foreach (var v in g.Variants)
                {
                    EmitBase("Color", g, v, null);
                    EmitBase("Brush", g, v, null);
                    if (hasStates)
                    {
                        foreach (var st in g.States)
                        {
                            EmitBase("Brush", g, v, st);
                        }
                    }
                }
            }
            // 模式派生
            if (hasModes)
            {
                foreach (var m in g.Modes)
                {
                    EmitBase("Color", g, m, null);
                    EmitBase("Brush", g, m, null);
                    if (hasStates)
                    {
                        foreach (var st in g.States)
                        {
                            EmitBase("Brush", g, m, st);
                        }
                    }
                }
            }
            // 仅状态（无变体/模式） => 只派生 Brush 状态键
            if (!hasVariants && !hasModes && hasStates)
            {
                foreach (var st in g.States)
                {
                    EmitBase("Brush", g, null, st);
                }
            }
        }

        return new TokenGraph(version, groups, keySet, literal);

        // 生成基础键：Av.{Category}.{GroupName}[.{Variant|Mode}][.State[.Sub]]
        void EmitBase(string category, TokenGroup g, string? variantOrMode, string? state)
        {
            var segments = new List<string> {"Av", category};
            segments.Add(g.Name); // 当前实现 scoped 与否统一处理，预留未来差异化
            if (!string.IsNullOrWhiteSpace(variantOrMode)) segments.Add(variantOrMode);
            if (!string.IsNullOrWhiteSpace(state))
            {
                var stParts = state.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                foreach (var sp in stParts)
                    segments.Add(sp);
            }
            var key = string.Join('.', segments);
            if (!keySet.Add(key))
                logger.Warn($"Duplicate generated key override: {key}");
        }
    }

    private static Exception CreateFieldException(string field, TomlTable table, string? sourceName)
    {
        return new FormatException($"keys.toml missing field '{field}' in token table: {table} (source: {sourceName ?? "<memory>"})");
    }
}
