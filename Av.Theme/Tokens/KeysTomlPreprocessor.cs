using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tomlyn;
using Tomlyn.Model;
using Av.Theme.Runtime;

namespace Av.Theme.Tokens;

internal static class KeysTomlPreprocessor
{
    private const string IncludePrefix = "#include";

    private sealed class NameKindComparer : IEqualityComparer<(string name,string? kind)>
    {
        public bool Equals((string name, string? kind) a, (string name, string? kind) b)
            => string.Equals(a.name,b.name,StringComparison.OrdinalIgnoreCase) && string.Equals(a.kind,b.kind,StringComparison.OrdinalIgnoreCase);
        public int GetHashCode((string name, string? kind) obj)
            => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(obj.name), obj.kind == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(obj.kind));
    }

    public static string Preprocess(string rootPath, IThemeLogger logger)
    {
        logger ??= NullThemeLogger.Instance;
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var collected = new List<(string path,string text)>();
        Expand(rootPath, visited, collected, logger, new Stack<string>());

        Dictionary<string, object?>? meta = null;
        var rawGroups = new List<Dictionary<string, object?>>();

        foreach (var (_, text) in collected)
        {
            TomlTable? table;
            try
            {
                table = TomlSerializer.Deserialize<TomlTable>(text);
            }
            catch (TomlException tex)
            {
                logger.Error($"Preprocess parse error: {tex.Message}");
                throw new FormatException("Included file parse error", tex);
            }
            if (table is null) continue;
            if (table.TryGetValue("meta", out var mObj) && mObj is TomlTable mTable && meta == null)
                meta = CopyTable(mTable);
            if (table.TryGetValue("tokens", out var tObj) && tObj is TomlTableArray arr)
            {
                foreach (var entry in arr.OfType<TomlTable>())
                    rawGroups.Add(CopyTable(entry));
            }
        }

        var merged = Merge(rawGroups, logger);
        var sb = new StringBuilder();
        if (meta != null)
        {
            sb.AppendLine("[meta]");
            foreach (var kv in meta)
                sb.Append(kv.Key).Append(" = ").AppendLine(FormatValue(kv.Value));
            sb.AppendLine();
        }
        foreach (var g in merged)
        {
            sb.AppendLine("[[tokens]]");
            foreach (var kv in g)
            {
                if (kv.Key == "values" && kv.Value is List<string> list)
                {
                    sb.AppendLine("values = [");
                    foreach (var v in list)
                        sb.Append("  \"").Append(v).AppendLine("\",");
                    sb.AppendLine("]");
                }
                else if (kv.Value is List<string> arrList && (kv.Key == "variants" || kv.Key == "modes" || kv.Key == "states"))
                {
                    sb.Append(kv.Key).Append(" = [").Append(string.Join(',', arrList.Select(s => "\""+s+"\""))).AppendLine("]");
                }
                else
                {
                    sb.Append(kv.Key).Append(" = ").AppendLine(FormatValue(kv.Value));
                }
            }
            sb.AppendLine();
        }
        logger.Info($"Preprocess complete: files={collected.Count} groupsIn={rawGroups.Count} groupsOut={merged.Count}");
        return sb.ToString();
    }

    private static void Expand(string path, HashSet<string> visited, List<(string,string)> collected, IThemeLogger logger, Stack<string> stack)
    {
        var full = Path.GetFullPath(path);
        if (!File.Exists(full)) { logger.Warn($"Include missing: {path}"); return; }
        if (!visited.Add(full)) { logger.Debug($"Skip duplicate include: {path}"); return; }
        if (stack.Contains(full)) { logger.Warn($"Cycle include: {path}"); return; }
        stack.Push(full);
        var lines = File.ReadAllLines(full);
        var sb = new StringBuilder();
        var dir = Path.GetDirectoryName(full)!;
        foreach (var raw in lines)
        {
            var trimmed = raw.TrimStart();
            if (trimmed.StartsWith(IncludePrefix, StringComparison.Ordinal))
            {
                var rest = trimmed.Substring(IncludePrefix.Length).Trim();
                if (rest.StartsWith('"') && rest.EndsWith('"'))
                {
                    var rel = rest.Trim('"');
                    var child = Path.Combine(dir, rel);
                    logger.Debug($"Include -> {rel}");
                    Expand(child, visited, collected, logger, stack);
                }
                else
                    logger.Warn($"Malformed include: {raw}");
            }
            else sb.AppendLine(raw);
        }
        collected.Add((full, sb.ToString()));
        stack.Pop();
    }

    private static Dictionary<string, object?> CopyTable(TomlTable t)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in t.Keys)
            d[k] = t[k];
        return d;
    }

    private static List<Dictionary<string, object?>> Merge(List<Dictionary<string, object?>> groups, IThemeLogger logger)
    {
        var map = new Dictionary<(string name,string? kind), Dictionary<string, object?>>(new NameKindComparer());
        foreach (var g in groups)
        {
            if (!g.TryGetValue("name", out var nameObj) || nameObj is not string name) continue;
            string? kind = g.TryGetValue("kind", out var kindObj) ? kindObj as string : null;
            var key = (name, kind);
            if (!map.TryGetValue(key, out var agg))
            {
                agg = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase) { ["name"] = name };
                if (kind != null) agg["kind"] = kind;
                map[key] = agg;
            }
            if (g.TryGetValue("role", out var role)) agg["role"] = role;
            if (g.TryGetValue("scoped", out var scoped)) agg["scoped"] = scoped;
            MergeArray(g, agg, "variants");
            MergeArray(g, agg, "modes");
            MergeArray(g, agg, "states");
            if (g.TryGetValue("values", out var vObj) && vObj is TomlArray vArr)
            {
                if (!agg.TryGetValue("values", out var existing) || existing is not List<string> list)
                {
                    list = new List<string>();
                    agg["values"] = list;
                }
                var dict = list.Select(s => s.Split('=',2)).Where(p=>p.Length==2).ToDictionary(p=>p[0], p=>p[1]);
                foreach (var entry in vArr)
                {
                    var line = entry?.ToString();
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var eq = line.IndexOf('=');
                    if (eq <= 0 || eq == line.Length-1) continue;
                    var k = line.Substring(0,eq).Trim();
                    var val = line[(eq+1)..].Trim();
                    bool existed = dict.ContainsKey(k);
                    dict[k] = val;
                    if (existed) logger.Warn($"Override value {name}.{k}");
                }
                list.Clear();
                foreach (var kv in dict)
                    list.Add(kv.Key+"="+kv.Value);
            }
        }
        return map.Values.ToList();
    }

    private static void MergeArray(Dictionary<string, object?> src, Dictionary<string, object?> dst, string field)
    {
        if (!src.TryGetValue(field, out var obj) || obj is not TomlArray arr) return;
        if (!dst.TryGetValue(field, out var existing) || existing is not List<string> list)
        {
            list = new List<string>();
            dst[field] = list;
        }
        var set = new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
        foreach (var e in arr)
        {
            var s = e?.ToString();
            if (string.IsNullOrWhiteSpace(s)) continue;
            if (set.Add(s)) list.Add(s);
        }
    }

    private static string FormatValue(object? v) => v switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        string s => "\"" + s.Replace("\"","\\\"") + "\"",
        TomlArray a => "[" + string.Join(',', a.OfType<object>().Select(o => FormatValue(o))) + "]",
        _ => v?.ToString() ?? string.Empty
    };
}
