using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Av.Columns;
using Av.Tree;
using TreeControl = Av.Tree.Tree;
using Xunit;

namespace Av.SelectTree.Tests;

/// <summary>
/// AvSelectTree 选择约束与节点可选性集成测试（2026-09-19 新增）：
/// ① 约束属性直通（ConstrainedSelectionType / MaxSelectionCount / SelectableSpecificLevel /
/// IsSelectableMember / SelectablePredicate）；② 单选外壳下仅 Cascading 被强制 Independent，
/// Constrained（禁用非叶等）照常生效；③ 禁用节点在面板内真实渲染/点击路径上的表现。
/// <para>裸面板形态（无外壳）即可覆盖：面板模板内部承载真实 Av.Tree。</para>
/// </summary>
public class SelectTreeNodeSelectabilityTests
{
    private const string NameC1 = "农产品质量安全监管科"; // 非叶（子：质量检测中心）
    private const string NameC2 = "农资监管科";           // 叶
    private const string NameGC1 = "质量检测中心";        // 叶，C1 的子节点

    private static OrgNode[] Rows() => OrgSamples.All();

    private static Column NameColumn() => new() { Header = "名称", Binding = "Name", IsReadOnly = true };

    private static AvSelectTree Mount(
        OrgNode[] rows,
        bool isMultiple,
        Func<object, bool>? selectablePredicate = null)
    {
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
            IsMultiple = isMultiple,
            SelectablePredicate = selectablePredicate,
        };
        TestHost.Mount(panel);
        return panel;
    }

    // ---------- 约束属性直通 ----------

    [AvaloniaFact]
    public void Constraint_Properties_Flow_To_Inner_Tree()
    {
        var panel = Mount(Rows(), isMultiple: true);
        try
        {
            panel.SelectionMode = TreeSelectionMode.Constrained;
            panel.ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly;
            panel.MaxSelectionCount = 3;
            panel.SelectableSpecificLevel = 1;
            panel.IsSelectableMember = "IsSelected";
            panel.SelectablePredicate = data => true;

            var tree = TestHost.TreeOf(panel);
            Assert.Equal(TreeSelectionMode.Constrained, tree.SelectionMode);
            Assert.Equal(ConstrainedSelectionType.LeafNodesOnly, tree.ConstrainedSelectionType);
            Assert.Equal(3, tree.MaxSelectionCount);
            Assert.Equal(1, tree.SelectableSpecificLevel);
            Assert.Equal("IsSelected", tree.IsSelectableMember);
            Assert.NotNull(tree.SelectablePredicate);
        }
        finally { Close(panel); }
    }

    [AvaloniaFact]
    public void Defaults_Match_Tree_Contract()
    {
        var panel = new AvSelectTree();
        Assert.Equal(ConstrainedSelectionType.MaxCount, panel.ConstrainedSelectionType);
        Assert.Equal(int.MaxValue, panel.MaxSelectionCount);
        Assert.Equal(0, panel.SelectableSpecificLevel);
        Assert.Null(panel.IsSelectableMember);
        Assert.Null(panel.SelectablePredicate);
    }

    // ---------- 单选外壳的选择模式冲突判定（原缺陷：Constrained 被误判为冲突） ----------

    [AvaloniaFact]
    public void Single_Select_Keeps_Constrained_Mode()
    {
        var panel = Mount(Rows(), isMultiple: false);
        try
        {
            panel.SelectionMode = TreeSelectionMode.Constrained;
            panel.ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly;

            var tree = TestHost.TreeOf(panel);
            Assert.Equal(TreeSelectionMode.Constrained, tree.SelectionMode);
            Assert.Equal(ConstrainedSelectionType.LeafNodesOnly, tree.ConstrainedSelectionType);
        }
        finally { Close(panel); }
    }

    [AvaloniaFact]
    public void Single_Select_Forces_Independent_Only_For_Cascading()
    {
        var panel = Mount(Rows(), isMultiple: false);
        try
        {
            panel.SelectionMode = TreeSelectionMode.Cascading;

            Assert.Equal(TreeSelectionMode.Independent, TestHost.TreeOf(panel).SelectionMode);
        }
        finally { Close(panel); }
    }

    // ---------- 禁用节点在真实渲染/点击路径上的表现 ----------

    [AvaloniaFact]
    public void Disabled_Node_Is_Greyed_And_Click_Does_Not_Select()
    {
        // C1 非叶且被禁用；禁用即行文字置灰（主题键 Av.Brush.Tree.Node.Disabled.Foreground）
        var panel = Mount(Rows(), isMultiple: false, selectablePredicate: data => data is not OrgNode { Id: "C1" });
        try
        {
            var tree = TestHost.TreeOf(panel);
            Assert.NotNull(tree.NodeDisabledForeground); // 主题令牌已接线（否则置灰静默失效）

            Assert.NotEqual(CellText(panel, NameC2).Foreground, CellText(panel, NameC1).Foreground);
            Assert.NotNull(RowBorder(panel, NameGC1));

            TestHost.PressLeft(CellText(panel, NameC1), Root(panel));

            Assert.Null(tree.SelectedItems);        // 禁用非叶：点击不选中
            Assert.Null(RowBorder(panel, NameGC1)); // 退化为折叠
        }
        finally { Close(panel); }
    }

    [AvaloniaFact]
    public void Enabled_Leaf_Click_Still_Selects_When_Sibling_Disabled()
    {
        var panel = Mount(Rows(), isMultiple: false, selectablePredicate: data => data is not OrgNode { Id: "C1" });
        try
        {
            var tree = TestHost.TreeOf(panel);

            TestHost.PressLeft(CellText(panel, NameC2), Root(panel)); // C2 为叶且未禁用

            Assert.Equal("C2", ((OrgNode)Assert.Single(tree.SelectedItems!)).Id);
        }
        finally { Close(panel); }
    }

    // ---------- 视觉树工具 ----------

    private static Control Root(Control panel)
        => TopLevel.GetTopLevel(panel) as Control ?? panel;

    private static void Close(Control panel) => (TopLevel.GetTopLevel(panel) as Window)?.Close();

    private static Grid MainGrid(Control panel)
        => panel.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static TextBlock CellText(Control panel, string text)
        => MainGrid(panel).GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == text);

    private static Border? RowBorder(Control panel, string text)
        => MainGrid(panel).Children.OfType<Border>()
            .FirstOrDefault(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text));

    private static TreeControl TreeOf(Control panel) => TestHost.TreeOf(panel);
}
