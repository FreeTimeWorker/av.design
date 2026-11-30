namespace Av.NavMenu.Models;

/// <summary>
/// <see cref="IHierarchicalMenuItem"/> 扩展方法。
/// </summary>
public static class IHierarchicalMenuItemExtensions
{
    /// <summary>是否有子级（Children 非空）。</summary>
    public static bool HasChildren(this IHierarchicalMenuItem item)
        => item.Children is { Count: > 0 };

    /// <summary>是否为叶子节点。</summary>
    public static bool IsLeaf(this IHierarchicalMenuItem item)
        => !item.HasChildren();
}
