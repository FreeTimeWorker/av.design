using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Av.Columns;
using TreeControl = Av.Tree.Tree;
using Xunit;

namespace Av.SelectTree.Tests;

/// <summary>
/// AvSelectTree 面板骨架测试（G2.2）：DP 默认值 / 模板装配与 Tree 直通 / ItemsSource 快照推流 /
/// 多选勾选列托管 / 检索保树渲染（§4）/ 个性化服务 / 空态覆盖层 / 还原语义（§18#4）。
/// 规格：Document/Av.SelectTree.md §5.1/§9/§16。
/// </summary>
public class SelectTreePanelTests
{
    private static OrgNode[] Rows() => OrgSamples.All();

    private static Column NameColumn() => new() { Header = "名称", Binding = "Name", IsReadOnly = true };

    private static IEnumerable<object> TreeItems(TreeControl tree)
        => tree.ItemsSource == null ? Array.Empty<object>() : tree.ItemsSource.Cast<object>();

    private static string[] TreeItemNames(TreeControl tree)
        => TreeItems(tree).Cast<OrgNode>().Select(n => n.Name).ToArray();

    // ---------- DP 默认值 ----------

    [AvaloniaFact]
    public void Defaults_Match_Contract()
    {
        var panel = new AvSelectTree();
        Assert.Null(panel.ItemsSource);
        Assert.Equal("Id", panel.IdField);
        Assert.Equal("ParentId", panel.ParentIdField);
        Assert.Null(panel.TreeCellBinding);
        Assert.NotNull(panel.Columns);
        Assert.Empty(panel.Columns!);
        Assert.False(panel.IsMultiple);
        Assert.Equal(Av.Tree.TreeSelectionMode.Independent, panel.SelectionMode);
        Assert.Equal("IsSelected", panel.SelectionBindingPath);
        Assert.NotNull(panel.SearchColumns);
        Assert.Empty(panel.SearchColumns!);
        Assert.NotNull(panel.AttachedSearchMembers);
        Assert.Empty(panel.AttachedSearchMembers!);
        Assert.Null(panel.SearchProvider);
        Assert.True(panel.AutoExpandOnFilter);
        Assert.True(panel.ExpandAll);
        Assert.Null(panel.ShowHeader); // 默认 null = 自动表头（单列隐藏 / 多列显示）
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), panel.HeaderRowHeight);
        Assert.Equal(new GridLength(36, GridUnitType.Pixel), panel.BodyRowHeight);
    }

    // ---------- 模板装配 + Tree 直通 ----------

    [AvaloniaFact]
    public void Template_Assembles_Tree_And_Forwards_Visual_Props()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
            ExpandAll = true,
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            Assert.False(tree.Editable, "面板强制只读选择语义（Editable=false）");
            Assert.False(tree.RenderHeader, "自动表头：单列纯内容 → 无表头（传统下拉树）");
            Assert.True(tree.ExpandAll);
            Assert.Equal(panel.Columns, tree.Columns); // 同实例直通（列实例属使用方，多面板须各自独立）
            Assert.Equal(6, TreeItems(tree).Count());
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Auto_Header_Follows_Visible_Column_Count()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() }, // 单内容列
            TreeCellBinding = "Name",
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            Assert.False(tree.RenderHeader, "自动表头：单列纯内容 → 无表头（传统下拉树形态）");

            // 多列（名称 + 编码）→ 自动显示表头（列头语义合理）
            panel.Columns = new() { NameColumn(), new Column { Header = "编码", Binding = "Code", IsReadOnly = true } };
            Assert.True(tree.RenderHeader, "自动表头：多列应显示表头");

            // 显式 false 覆盖自动判定
            panel.ShowHeader = false;
            Assert.False(tree.RenderHeader, "ShowHeader=false 显式覆盖应生效");

            // 显式 true 在单列下也生效
            panel.ShowHeader = true;
            panel.Columns = new() { NameColumn() };
            Assert.True(tree.RenderHeader, "ShowHeader=true 单列也应显示表头");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ItemsSource_Replacement_Pushes_New_Snapshot()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            Assert.Equal(6, TreeItems(tree).Count());

            var subset = Rows().Take(2).ToArray();
            panel.ItemsSource = subset;
            Assert.Equal(2, TreeItems(tree).Count());
            Assert.Equal(subset.Select(n => n.Name), TreeItemNames(tree));
        }
        finally { window.Close(); }
    }

    // ---------- 多选勾选列托管（面板自持，运行期可切换） ----------

    [AvaloniaFact]
    public void Multi_Toggles_SelectionColumn_Presence()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            IsMultiple = true,
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            Assert.True(tree.IsMultiple);
            var selectionColumn = Assert.Single(panel.Columns!, c => c is SelectionColumn);
            Assert.Equal(0, panel.Columns.IndexOf(selectionColumn));

            // 运行期切单选 → 勾选列移除
            panel.IsMultiple = false;
            Assert.False(tree.IsMultiple);
            Assert.DoesNotContain(panel.Columns!, c => c is SelectionColumn);
        }
        finally { window.Close(); }
    }

    // ---------- 检索保树（§4/§18#2） ----------

    [AvaloniaFact]
    public void Search_Deep_Leaf_Keeps_Ancestor_Chain()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);

            // "检测" 只命中 GC1（质量检测中心）→ 可见集 = GC1 ∪ 祖先闭包 {C1, R1}
            panel.ApplyFilter("检测");
            Assert.Equal(new[] { "市农业农村局", "农产品质量安全监管科", "质量检测中心" }, TreeItemNames(tree));
            Assert.False(TestHost.EmptyTextOf(window)!.IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Search_Pinyin_Full_And_Initials_Hit()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);

            // 简拼：农产品质量安全监管科 首字母 …NCP… 命中 C1 → 保树含 R1
            panel.ApplyFilter("NCP");
            Assert.Equal(new[] { "市农业农村局", "农产品质量安全监管科" }, TreeItemNames(tree));

            // 全拼：质量检测中心 = ZHILIANGJIANCEZHONGXIN，"JIANCE" 子串命中 GC1 → 保树含 R1,C1
            panel.ApplyFilter("jiance"); // 大小写不敏感
            Assert.Equal(new[] { "市农业农村局", "农产品质量安全监管科", "质量检测中心" }, TreeItemNames(tree));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Search_No_Hit_Shows_Empty_Overlay()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            panel.ApplyFilter("不存在的关键字");
            Assert.Empty(TreeItems(tree));
            Assert.True(TestHost.EmptyTextOf(window)!.IsVisible);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Clear_Keyword_Restores_Full_Items()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            panel.ApplyFilter("执法");
            Assert.Equal(new[] { "市市场监督管理局", "执法稽查大队" }, TreeItemNames(tree));

            panel.ApplyFilter(null);
            Assert.Equal(6, TreeItems(tree).Count());
            Assert.True(tree.ExpandAll);
            Assert.False(TestHost.EmptyTextOf(window)!.IsVisible);
        }
        finally { window.Close(); }
    }

    // ---------- 附带列 / 白名单 / 个性化 ----------

    [AvaloniaFact]
    public void Attached_Search_Members_Participate_Without_Display_Column()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
            AttachedSearchMembers = new() { "Code" },
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            // Code=QK-001 参与匹配（不显示列）→ 命中 C1 + 保树 R1
            panel.ApplyFilter("QK-001");
            Assert.Equal(new[] { "市农业农村局", "农产品质量安全监管科" }, TreeItemNames(tree));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void SearchColumns_Whitelist_Restricts_Content_Columns()
    {
        // 显示两列（名称 + 编码），白名单仅 Name、无附带列 → 编码不可命中
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn(), new Column { Header = "编码", Binding = "Code", IsReadOnly = true } },
            TreeCellBinding = "Name",
            SearchColumns = new() { "Name" },
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            panel.ApplyFilter("QK-001");
            Assert.Empty(TreeItems(tree));
            Assert.True(TestHost.EmptyTextOf(window)!.IsVisible);

            panel.ApplyFilter("农资");
            Assert.Equal(new[] { "市农业农村局", "农资监管科" }, TreeItemNames(tree));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Custom_Search_Provider_Overrides_Default_Rules()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
            SearchProvider = new ExactCodeProvider(),
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            // 精确编码命中（IgnoreCase）+ 保树
            panel.ApplyFilter("jc-001");
            Assert.Equal(new[] { "市农业农村局", "农产品质量安全监管科", "质量检测中心" }, TreeItemNames(tree));

            // 名称不参与（提供方只按 Code 精确匹配）
            panel.ApplyFilter("检测");
            Assert.Empty(TreeItems(tree));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ExpandAll_False_Initial_Restores_Collapsed_After_Clear()
    {
        var panel = new AvSelectTree
        {
            ItemsSource = Rows(),
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
            ExpandAll = false, // 初始折叠（§18#4 还原语义 = 组件初始展开态）
        };
        var window = TestHost.Mount(panel);
        try
        {
            var tree = TestHost.TreeOf(window);
            Assert.False(tree.ExpandAll);

            // 筛选强制展开命中路径（AutoExpandOnFilter 默认 true）
            panel.ApplyFilter("检测");
            Assert.True(tree.ExpandAll);
            Assert.Equal(3, TreeItems(tree).Count());

            // 清空 → 还原全量 + 初始折叠（ExpandAll=false）
            panel.ApplyFilter(null);
            Assert.False(tree.ExpandAll);
            Assert.Equal(6, TreeItems(tree).Count());
        }
        finally { window.Close(); }
    }
}

/// <summary>个性化服务：按 Code 精确匹配（演示派生/匹配可整体替换，§3.3）。</summary>
internal sealed class ExactCodeProvider : Av.SelectTree.Search.IAvSelectTreeSearchProvider
{
    public System.Collections.Generic.IReadOnlyList<string> Derive(object data)
        => new[] { ((OrgNode)data).Code };

    public bool IsMatch(object data, string keyword)
        => string.Equals(((OrgNode)data).Code, keyword, StringComparison.OrdinalIgnoreCase);
}
