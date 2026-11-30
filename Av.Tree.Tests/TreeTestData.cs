namespace Av.Tree.Tests;

/// <summary>扁平树数据测试模型（默认 Id/ParentId 字段反射建树）。</summary>
public class TreeTestItem
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public string Name { get; set; } = "";
    public bool IsSelected { get; set; }
}

/// <summary>自定义字段名数据模型（IdField/ParentIdField 测试用）。</summary>
public class CustomTreeItem
{
    public int NodeId { get; set; }
    public int? NodeParentId { get; set; }
    public string Name { get; set; } = "";
}

/// <summary>
/// 共享测试数据：5 节点扁平列表。
/// 层级：R1(根) → C1 → GC1；R1 → C2；R2(根)。
/// </summary>
public static class TreeTestData
{
    public static readonly List<TreeTestItem> Items = new()
    {
        new() { Id = 1, ParentId = null, Name = "R1" },
        new() { Id = 2, ParentId = 1, Name = "C1" },
        new() { Id = 3, ParentId = 1, Name = "C2" },
        new() { Id = 4, ParentId = 2, Name = "GC1" },
        new() { Id = 5, ParentId = null, Name = "R2" },
    };

    public static TreeTestItem R1 => Items[0];
    public static TreeTestItem C1 => Items[1];
    public static TreeTestItem C2 => Items[2];
    public static TreeTestItem GC1 => Items[3];
    public static TreeTestItem R2 => Items[4];
}
