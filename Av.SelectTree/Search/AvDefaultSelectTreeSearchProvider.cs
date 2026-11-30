using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;
using TinyPinyin;

namespace Av.SelectTree.Search;

/// <summary>
/// SelectTree 默认检索服务（契约 §3.2/§3.3 默认规则，G2.3）：
/// 按参与成员路径（默认 = 树内容列 + 附带列）对每个数据对象派生 原文 / 全拼串 / 简拼串，
/// 命中 = 任一检索串 Contains(关键字)（OrdinalIgnoreCase）。
/// 全拼/简拼派生逐字走 TinyPinyin（默认读音、无多音字消歧，§15#2 诚实边界）；非中文文本不派生拼音。
/// 派生结果按数据对象缓存——实例生命周期 = 一次数据快照（面板在 ItemsSource/参与列变化时重建实例）。
/// </summary>
public sealed class AvDefaultSelectTreeSearchProvider : IAvSelectTreeSearchProvider
{
    // 跨实例共享的拼音缓存：同一文本只算一次（全量树首筛时避免逐对象重复派生）
    private static readonly ConcurrentDictionary<string, (string FullPinyin, string Initials)> PinyinCache = new();

    private readonly IReadOnlyList<string> _memberPaths;
    private readonly Dictionary<object, IReadOnlyList<string>> _derivedCache = new();

    /// <summary>以参与检索的成员路径构造（路径为空集合 = 无检索列，恒不命中）。</summary>
    public AvDefaultSelectTreeSearchProvider(IReadOnlyList<string> memberPaths)
    {
        _memberPaths = memberPaths ?? throw new ArgumentNullException(nameof(memberPaths));
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Derive(object data)
    {
        if (_derivedCache.TryGetValue(data, out var cached))
        {
            return cached;
        }

        var bag = new List<string>(_memberPaths.Count * 3);
        foreach (var path in _memberPaths)
        {
            var text = ReadMemberText(data, path);
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }
            bag.Add(text);
            if (!ContainsChinese(text))
            {
                continue; // 纯 ASCII/数字文本无拼音可派
            }

            var (full, initials) = PinyinCache.GetOrAdd(text, static t =>
            {
                try
                {
                    return (PinyinHelper.GetPinyin(t, ""), PinyinHelper.GetPinyinInitials(t, ""));
                }
                catch
                {
                    return (string.Empty, string.Empty); // 个别字符派生失败不阻断整体检索
                }
            });
            if (full.Length > 0)
            {
                bag.Add(full);
            }
            if (initials.Length > 0 && !string.Equals(initials, full, StringComparison.Ordinal))
            {
                bag.Add(initials);
            }
        }

        _derivedCache[data] = bag;
        return bag;
    }

    /// <inheritdoc />
    public bool IsMatch(object data, string keyword)
    {
        if (string.IsNullOrEmpty(keyword))
        {
            return false;
        }
        foreach (var entry in Derive(data))
        {
            if (entry.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static bool ContainsChinese(string text)
    {
        foreach (var c in text)
        {
            if (PinyinHelper.IsChinese(c))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>取对象成员文本（支持 "Org.Name" 式一级路径；取值失败/集合/索引器返回 null）。</summary>
    internal static string? ReadMemberText(object data, string path)
    {
        object? current = data;
        foreach (var segment in path.Split('.'))
        {
            if (current == null)
            {
                return null;
            }
            var prop = current.GetType().GetProperty(segment, BindingFlags.Public | BindingFlags.Instance);
            if (prop == null || !prop.CanRead || prop.GetIndexParameters().Length > 0)
            {
                return null;
            }
            current = prop.GetValue(current);
        }
        return current switch
        {
            null => null,
            string s => s,
            _ => Convert.ToString(current, System.Globalization.CultureInfo.InvariantCulture),
        };
    }
}
