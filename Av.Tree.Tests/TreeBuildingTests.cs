using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Tree 建树逻辑契约测试（ItemsSource 属性回调建树，无需模板）。
/// 建树入口：Av.Tree/Tree.cs OnItemsSourceChanged → BuildTreeStructure（非 OnApplyTemplate）。
/// 平铺顺序经真实主题（Generic.axaml）+ headless 窗口的行渲染观察。
/// </summary>
[Collection("Avalonia")]
public class TreeBuildingTests
{
    // ---------- 通过公共选择 API 观察树结构（无需模板） ----------

    [AvaloniaFact]
    public void ItemsSource_Set_Builds_Hierarchy_Cascading_Select_Root_Selects_Descendants()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.R1, true);

        // R1 的子节点 C1/C2 与孙节点 GC1 全部被级联选中（证明父子挂接成功）
        Assert.Equal(4, tree.SelectedItems!.Count);
        Assert.Contains(TreeTestData.R1, tree.SelectedItems);
        Assert.Contains(TreeTestData.C1, tree.SelectedItems);
        Assert.Contains(TreeTestData.C2, tree.SelectedItems);
        Assert.Contains(TreeTestData.GC1, tree.SelectedItems);
        Assert.DoesNotContain(TreeTestData.R2, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void SelectedItems_Follow_Flattened_PreOrder()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.R1, true);

        // 平铺顺序（先展开状态再平铺，前序）：R1 → C1 → GC1 → C2（R2 未选中）
        Assert.Equal(
            new object[] { TreeTestData.R1, TreeTestData.C1, TreeTestData.GC1, TreeTestData.C2 },
            tree.SelectedItems!.ToArray());
    }

    [AvaloniaFact]
    public void Parent_Child_Attachment_Cascading_Select_Child_Selects_Its_Descendants_Only()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.C1, true);

        Assert.Equal(2, tree.SelectedItems!.Count); // C1 + GC1
        Assert.Contains(TreeTestData.C1, tree.SelectedItems);
        Assert.Contains(TreeTestData.GC1, tree.SelectedItems);
        Assert.DoesNotContain(TreeTestData.C2, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Level_Assignment_Root_Is_0_Child_Is_1_Grandchild_Is_2()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel,
            SelectableSpecificLevel = 1,
        };

        tree.SelectDataItem(TreeTestData.R1, true);  // Level 0 → 拒绝
        Assert.Null(tree.SelectedItems);

        tree.SelectDataItem(TreeTestData.C1, true);  // Level 1 → 允许
        Assert.Single(tree.SelectedItems!);
        Assert.Contains(TreeTestData.C1, tree.SelectedItems);

        tree.SelectDataItem(TreeTestData.GC1, true); // Level 2 → 拒绝
        Assert.Single(tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Exactly_Two_Roots_Are_Level_Zero()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel,
            SelectableSpecificLevel = 0,
        };

        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.R2, true);
        tree.SelectDataItem(TreeTestData.C1, true); // Level 1 → 拒绝

        Assert.Equal(2, tree.SelectedItems!.Count);
        Assert.Contains(TreeTestData.R1, tree.SelectedItems);
        Assert.Contains(TreeTestData.R2, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Flattened_List_Contains_All_Nodes_With_ExpandAll()
    {
        // MaxCount=3：扁平列表至少含 4 个节点（全部展开时）
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.MaxCount,
            MaxSelectionCount = 3,
        };

        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.C1, true);
        tree.SelectDataItem(TreeTestData.GC1, true);
        tree.SelectDataItem(TreeTestData.R2, true); // 第 4 个 → 超过上限拒绝

        Assert.Equal(3, tree.SelectedItems!.Count);
        Assert.DoesNotContain(TreeTestData.R2, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Custom_IdField_ParentIdField_Are_Used_For_Building()
    {
        var items = new List<CustomTreeItem>
        {
            new() { NodeId = 10, NodeParentId = null, Name = "A" },
            new() { NodeId = 11, NodeParentId = 10, Name = "B" },
            new() { NodeId = 12, NodeParentId = 10, Name = "C" },
            new() { NodeId = 20, NodeParentId = null, Name = "D" },
        };
        var tree = new Tree
        {
            ItemsSource = items,
            IdField = "NodeId",
            ParentIdField = "NodeParentId",
            SelectionMode = TreeSelectionMode.Cascading,
            IsMultiple = true,
        };

        tree.SelectDataItem(items[0], true); // 根 A → 级联选 B、C

        Assert.Equal(3, tree.SelectedItems!.Count);
        Assert.Contains(items[0], tree.SelectedItems);
        Assert.Contains(items[1], tree.SelectedItems);
        Assert.Contains(items[2], tree.SelectedItems);
        Assert.DoesNotContain(items[3], tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Rendered_Rows_Follow_Flattened_PreOrder_With_ExpandAll()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            Columns = { new Column { Binding = "Name" } },
            ExpandAll = true,
        };
        Mount(tree);

        var texts = GetRowTexts(tree);
        Assert.Equal(new[] { "R1", "C1", "GC1", "C2", "R2" }, texts);
    }

    [AvaloniaFact]
    public void ExpandAll_False_Renders_Only_Roots()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            Columns = { new Column { Binding = "Name" } },
            ExpandAll = false,
        };
        Mount(tree);

        var texts = GetRowTexts(tree);
        Assert.Equal(new[] { "R1", "R2" }, texts);
    }

    [AvaloniaFact]
    public void Toggle_Icon_Button_Collapses_And_ReExpands_Rows()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            Columns = { new Column { Binding = "Name" } },
            ExpandAll = true,
        };
        Mount(tree);
        Assert.Equal(new[] { "R1", "C1", "GC1", "C2", "R2" }, GetRowTexts(tree));

        // 点击 R1 的展开/折叠按钮 → 折叠 → 只剩根行
        ClickFirstRowToggle(tree);
        Assert.Equal(new[] { "R1", "R2" }, GetRowTexts(tree));

        // 再次点击 → 重新展开
        ClickFirstRowToggle(tree);
        Assert.Equal(new[] { "R1", "C1", "GC1", "C2", "R2" }, GetRowTexts(tree));
    }

    [AvaloniaFact]
    public void IsMultiple_True_Inserts_SelectionColumn_On_Template_Apply()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            Columns = { new Column { Binding = "Name" } },
            IsMultiple = true,
        };
        Mount(tree);

        Assert.NotNull(tree.Template);
        Assert.NotEmpty(tree.Columns!);
        Assert.IsType<SelectionColumn>(tree.Columns![0]);
        var sel = (SelectionColumn)tree.Columns![0];
        Assert.Equal(string.Empty, sel.Header);
        Assert.Equal(tree.SelectionColumnWidth, sel.Width);
        Assert.Equal(2, tree.Columns.Count);
    }

    [AvaloniaFact]
    public void IsMultiple_False_Does_Not_Insert_SelectionColumn_On_Template_Apply()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            Columns = { new Column { Binding = "Name" } },
            IsMultiple = false,
        };
        Mount(tree);

        Assert.Empty(tree.Columns!.OfType<SelectionColumn>());
        Assert.Single(tree.Columns);
    }

    // ---------- 辅助 ----------

    private static void Mount(Tree tree)
    {
        var window = new Window { Width = 600, Height = 400, Content = tree };
        TreeTestTheme.Attach(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>读取 MainGrid 各行第一个 TextBlock 文本（平铺顺序）。</summary>
    private static string[] GetRowTexts(Tree tree)
    {
        var mainGrid = tree.GetVisualDescendants().OfType<Grid>().FirstOrDefault(g => g.Name == "MainGrid");
        Assert.NotNull(mainGrid);

        var rows = mainGrid!.Children.OfType<Border>().OrderBy(b => Grid.GetRow(b)).ToList();
        Assert.NotEmpty(rows);

        return rows
            .Select(b => FindTextBlock(b.Child)?.Text ?? "<null>")
            .ToArray();
    }

    private static TextBlock? FindTextBlock(Control? control)
    {
        switch (control)
        {
            case TextBlock tb:
                return tb;
            case Panel panel:
                return panel.Children.OfType<Control>().Select(FindTextBlock).FirstOrDefault(x => x != null);
            case Border border when border.Child is Control child:
                return FindTextBlock(child);
            default:
                return null;
        }
    }

    /// <summary>点击第一行（R1）的展开/折叠图标按钮。</summary>
    private static void ClickFirstRowToggle(Tree tree)
    {
        var mainGrid = tree.GetVisualDescendants().OfType<Grid>().FirstOrDefault(g => g.Name == "MainGrid");
        Assert.NotNull(mainGrid);
        var firstRow = mainGrid!.Children.OfType<Border>().OrderBy(b => Grid.GetRow(b)).First();
        var toggle = firstRow.GetVisualDescendants().OfType<Button>().FirstOrDefault();
        Assert.NotNull(toggle);

        toggle!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }
}
