using System.Diagnostics;
using Av.NavMenu.Models;

namespace Av.NavMenu.Services;

/// <summary>
/// 菜单层级扁平化服务：把层级数据按"展开路径"展平为可见项列表，
/// 供渲染 / 选中反查 / 键盘导航 / OpenKeys 同步共用。
/// </summary>
public static class MenuFlattener
{
    /// <summary>
    /// 按当前展开集合展平为"可见项"列表（前序遍历）。
    /// 仅当 openKeys 包含节点 Key 时下钻其 Children；
    /// IsVisible=false 的节点及其整棵子树跳过。
    /// 重复 Key 视为环：以首个为准，其余跳过并输出 Debug 警告。
    /// </summary>
    /// <param name="items">根集合；null/空返回空列表。</param>
    /// <param name="openKeys">展开 Key 集合；null 视为空。</param>
    public static IReadOnlyList<FlatMenuItem> Flatten(
        IEnumerable<IHierarchicalMenuItem>? items, IReadOnlySet<string>? openKeys)
    {
        var result = new List<FlatMenuItem>();
        if (items == null) return result;

        // 显式栈 + "逆序入栈"技巧：Stack 后进先出，保证兄弟节点按原顺序出栈。
        var stack = new Stack<(IHierarchicalMenuItem Node, IHierarchicalMenuItem? Parent, int Depth)>();
        foreach (var item in items.Reverse())
        {
            stack.Push((item, null, 0));
        }

        // 环/重复保护：全局 visited 记录已产出节点的 Key。
        var visited = new HashSet<string>(StringComparer.Ordinal);
        while (stack.Count > 0)
        {
            var (node, parent, depth) = stack.Pop();

            // 可见性：IsVisible=false 的节点在此被拦截，其子树自然不可达。
            if (!node.IsVisible) continue;

            if (!visited.Add(node.Key))
            {
                Debug.WriteLine($"[MenuFlattener] 重复 Key '{node.Key}'，已跳过（以首个为准）。");
                continue;
            }

            var hasChildren = node.HasChildren();
            var isOpen = hasChildren && openKeys != null && openKeys.Contains(node.Key);
            result.Add(new FlatMenuItem(node, parent, depth, hasChildren, isOpen));

            if (hasChildren && isOpen && node.Children != null)
            {
                foreach (var child in node.Children.Reverse())
                {
                    stack.Push((child, node, depth + 1));
                }
            }
        }

        return result;
    }

    /// <summary>
    /// 全量展平（忽略 openKeys，所有层级全部展开）。
    /// 用于：初始全展开、AutoExpandParent 的祖先计算、隐藏项全量反查。
    /// </summary>
    public static IReadOnlyList<FlatMenuItem> FlattenAll(
        IEnumerable<IHierarchicalMenuItem>? items)
    {
        var result = new List<FlatMenuItem>();
        if (items == null) return result;

        var visited = new HashSet<string>(StringComparer.Ordinal);

        void Walk(IEnumerable<IHierarchicalMenuItem> nodes, IHierarchicalMenuItem? parent, int depth)
        {
            foreach (var node in nodes)
            {
                if (!node.IsVisible) continue;
                if (!visited.Add(node.Key))
                {
                    Debug.WriteLine($"[MenuFlattener] 重复 Key '{node.Key}'，已跳过（以首个为准）。");
                    continue;
                }

                var hasChildren = node.HasChildren();
                result.Add(new FlatMenuItem(node, parent, depth, hasChildren, isOpen: false));

                if (hasChildren && node.Children != null)
                {
                    Walk(node.Children, node, depth + 1);
                }
            }
        }

        Walk(items, null, 0);
        return result;
    }

    /// <summary>
    /// 在可见扁平列表中按 Key 查找；未找到（含被折叠/隐藏而不可见）返回 null。
    /// </summary>
    public static FlatMenuItem? FindByKey(
        IReadOnlyList<FlatMenuItem> flat, string key)
    {
        if (flat.Count == 0 || key == null) return null;
        foreach (var entry in flat)
        {
            if (string.Equals(entry.Key, key, StringComparison.Ordinal)) return entry;
        }
        return null;
    }

    /// <summary>
    /// 计算"选中项需要展开的祖先 Key 集合"（AutoExpandParent 用）：
    /// 从选中节点沿 Parent 链向根收集；选中项自身不含在内。
    /// 目标不可见/不存在时返回空集合。
    /// </summary>
    public static IReadOnlySet<string> ResolveAncestorKeys(
        IEnumerable<IHierarchicalMenuItem>? items, string selectedKey)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        if (items == null || selectedKey == null) return result;

        // 全量展平（含折叠分支，不含隐藏项）；重复 Key 以首个为准。
        var flatAll = FlattenAll(items);
        if (flatAll.Count == 0) return result;

        var byKey = new Dictionary<string, FlatMenuItem>(StringComparer.Ordinal);
        foreach (var entry in flatAll)
        {
            if (!byKey.ContainsKey(entry.Key)) byKey[entry.Key] = entry;
        }

        if (!byKey.TryGetValue(selectedKey, out var target)) return result;

        for (var parent = target.Parent; parent != null;)
        {
            result.Add(parent.Key);
            if (!byKey.TryGetValue(parent.Key, out var parentEntry)) break;
            parent = parentEntry.Parent;
        }

        return result;
    }

    /// <summary>
    /// 从层级数据中定位到指定 Key 的原始节点（含不可见节点，全量搜索）。
    /// 重复 Key 时返回首个命中；引用级环保护防止死循环。
    /// </summary>
    public static IHierarchicalMenuItem? FindNode(
        IEnumerable<IHierarchicalMenuItem>? items, string key)
    {
        if (items == null || key == null) return null;

        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        return FindNodeCore(items, key, visited);
    }

    private static IHierarchicalMenuItem? FindNodeCore(
        IEnumerable<IHierarchicalMenuItem> nodes, string key, HashSet<object> visited)
    {
        foreach (var node in nodes)
        {
            if (string.Equals(node.Key, key, StringComparison.Ordinal)) return node;
            if (node.Children == null || !visited.Add(node)) continue;
            var found = FindNodeCore(node.Children, key, visited);
            if (found != null) return found;
        }
        return null;
    }
}
