using Av.Columns;
using Av.SelectTree.Search;
using System.Reflection;

namespace Av.SelectTree;

public partial class AvSelectTree
{
    private IAvSelectTreeSearchProvider? _defaultProvider;
    private List<string>? _effectiveMembers;
    private Dictionary<object, object>? _byId; // 镜像索引：Id → 数据对象（保树祖先闭包上溯用）

    #region 检索服务解析

    /// <summary>参与检索的成员路径（默认 = 树内容列 Binding + AttachedSearchMembers，§18#1；
    /// SearchColumns 非空 = 白名单覆盖内容列；无任何列时回退数据项公共标量属性）。
    /// 附带列恒追加参与匹配（AttachedSearchMembers 语义 = 参与匹配但不显示）。</summary>
    private List<string> EffectiveSearchMembers()
    {
        if (_effectiveMembers != null)
        {
            return _effectiveMembers;
        }

        var members = new List<string>();
        if (SearchColumns is { Count: > 0 })
        {
            members.AddRange(SearchColumns);
        }
        else
        {
            var treeCell = ResolveTreeCellBinding();
            if (!string.IsNullOrEmpty(treeCell))
            {
                members.Add(treeCell!);
            }
        }

        if (AttachedSearchMembers != null)
        {
            foreach (var path in AttachedSearchMembers)
            {
                if (!string.IsNullOrEmpty(path) && !members.Contains(path))
                {
                    members.Add(path);
                }
            }
        }

        if (members.Count == 0 && _fullItems is { Count: > 0 })
        {
            members.AddRange(ScalarMemberPaths(_fullItems[0].GetType()));
        }

        _effectiveMembers = members;
        return members;
    }

    /// <summary>树内容列 Binding：TreeCellBinding 显式值优先；否则首个非勾选文本列的 Binding。</summary>
    private string? ResolveTreeCellBinding()
    {
        if (!string.IsNullOrEmpty(TreeCellBinding))
        {
            return TreeCellBinding;
        }
        if (Columns != null)
        {
            foreach (var col in Columns)
            {
                if (col is SelectionColumn) continue;
                if (col is Column { Binding: not null } textCol && !string.IsNullOrEmpty(textCol.Binding))
                {
                    return textCol.Binding;
                }
            }
        }
        return null;
    }

    private List<string> ScalarMemberPaths(Type itemType)
    {
        var paths = new List<string>();
        foreach (var prop in itemType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead) continue;
            if (prop.GetIndexParameters().Length > 0) continue;
            if (prop.PropertyType != typeof(string) && typeof(System.Collections.IEnumerable).IsAssignableFrom(prop.PropertyType)) continue;
            if (string.Equals(prop.Name, SelectionBindingPath, StringComparison.Ordinal)) continue;
            paths.Add(prop.Name);
        }
        return paths;
    }

    /// <summary>检索服务：使用方注入优先；否则懒建默认服务（实例生命周期 = 数据快照——items/参与列变化即失效重建）。</summary>
    private IAvSelectTreeSearchProvider ResolveProvider()
        => SearchProvider ?? (_defaultProvider ??= new AvDefaultSelectTreeSearchProvider(EffectiveSearchMembers()));

    /// <summary>数据快照/参与列变化 → 检索派生缓存与保树镜像索引全部失效（懒重建）。</summary>
    private void InvalidateSearchCache()
    {
        _defaultProvider = null;
        _effectiveMembers = null;
        _byId = null;
    }

    #endregion

    #region 命中保树（§4/§18#2：HITS ∪ 祖先闭包 = VISIBLE 整树重建）

    /// <summary>按关键字计算保树可见集（原数据序；空集 = 无命中 → 空态覆盖层）。
    /// 命中节点的祖先闭包沿 ParentId 逐级上溯到根（含多级祖先，父链数据缺失即停）。</summary>
    private List<object> ComputeVisibleTree(string keyword)
    {
        if (_fullItems == null)
        {
            return new List<object>();
        }

        var provider = ResolveProvider();
        var hits = new List<object>();
        foreach (var item in _fullItems)
        {
            if (provider.IsMatch(item, keyword))
            {
                hits.Add(item);
            }
        }
        if (hits.Count == 0)
        {
            return new List<object>();
        }

        EnsureMirrorIndex();
        var visible = new HashSet<object>(hits);
        foreach (var hit in hits)
        {
            var ancestor = ParentDataOf(hit);
            while (ancestor != null && visible.Add(ancestor))
            {
                ancestor = ParentDataOf(ancestor);
            }
        }

        var result = new List<object>(visible.Count);
        foreach (var item in _fullItems)
        {
            if (visible.Contains(item))
            {
                result.Add(item);
            }
        }
        return result;
    }

    /// <summary>懒建 Id → 数据镜像索引（重复 Id 首个生效，对齐 Tree 建树"父匹配第一个"宽容语义）。</summary>
    private void EnsureMirrorIndex()
    {
        if (_byId != null || _fullItems == null) return;
        var index = new Dictionary<object, object>();
        foreach (var item in _fullItems)
        {
            var id = GetPropertyValue(item, IdField);
            if (id != null && !index.ContainsKey(id))
            {
                index[id] = item;
            }
        }
        _byId = index;
    }

    /// <summary>数据对象的直接父（ParentIdField 值在镜像索引中找不到 = 根/孤儿 → null）。</summary>
    private object? ParentDataOf(object data)
    {
        var parentId = GetPropertyValue(data, ParentIdField);
        if (parentId == null || _byId == null || !_byId.TryGetValue(parentId, out var parent))
        {
            return null;
        }
        return ReferenceEquals(parent, data) ? null : parent; // 自环防护
    }

    #endregion
}
