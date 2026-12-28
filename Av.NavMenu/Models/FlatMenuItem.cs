namespace Av.NavMenu.Models;

/// <summary>扁平化后的菜单项视图（只读，由 MenuFlattener 生成）。</summary>
public sealed class FlatMenuItem
{
    /// <summary>
    /// 初始化 <see cref="FlatMenuItem"/> 实例。
    /// </summary>
    /// <param name="item">原始层级数据项。</param>
    /// <param name="parent">父项；根节点为 <c>null</c>。</param>
    /// <param name="depth">层级深度（根为 0）。</param>
    /// <param name="hasChildren">是否有子级。</param>
    /// <param name="isOpen">是否展开（仅在有子级时有意义）。</param>
    public FlatMenuItem(IHierarchicalMenuItem item, IHierarchicalMenuItem? parent, int depth,
                        bool hasChildren, bool isOpen)
    {
        Item = item;
        Parent = parent;
        Depth = depth;
        HasChildren = hasChildren;
        IsOpen = isOpen;
    }

    /// <summary>原始层级数据项。</summary>
    public IHierarchicalMenuItem Item { get; }

    /// <summary>父项；根节点为 null。</summary>
    public IHierarchicalMenuItem? Parent { get; }

    /// <summary>层级深度（根为 0）。</summary>
    public int Depth { get; }

    /// <summary>是否有子级。</summary>
    public bool HasChildren { get; }

    /// <summary>是否展开（仅 HasChildren 时有意义，= openKeys.Contains(Key)）。</summary>
    public bool IsOpen { get; }

    /// <summary>
    /// 项的唯一标识（等价于 <see cref="Item"/> 的 Key，每次读取都转发到数据项）：
    /// 扁平列表的展开判定（<c>openKeys.Contains(Key)</c>）、Key→项控件 映射与选中反查都用它。
    /// 同一菜单内 Key 必须唯一，重复 Key 会被 <see cref="Av.NavMenu.Services.MenuFlattener"/> 视为重复/环而丢弃（以首个为准）。
    /// </summary>
    public string Key => Item.Key;
}
