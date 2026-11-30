using Avalonia.Headless.XUnit;
using System.Windows.Input;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Tree 选择逻辑契约测试（公共 API：SelectNode/SelectDataItem/ClearAllSelection/CanSelectNode/HandleNodeSelectionChanged）。
/// 规格：Document/Av.Tree.md §6 —— Independent/Cascading/Constrained 三种模式。
/// </summary>
[Collection("Avalonia")]
public class TreeSelectionTests
{
    // ---------- Independent（独立模式） ----------

    [AvaloniaFact]
    public void Independent_Selects_Only_Target_Node()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Independent, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.C1, true);

        Assert.Single(tree.SelectedItems!);
        Assert.Contains(TreeTestData.C1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Independent_Multiple_Selections_Are_Independent()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Independent, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.C2, true);

        Assert.Equal(2, tree.SelectedItems!.Count);
        // 父节点的选择不影响子节点，反之亦然
        Assert.DoesNotContain(TreeTestData.C1, tree.SelectedItems);
        Assert.DoesNotContain(TreeTestData.GC1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Independent_Unselect_Removes_Only_Target()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Independent, IsMultiple = true };
        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.C1, true);

        tree.SelectDataItem(TreeTestData.R1, false);

        Assert.Single(tree.SelectedItems!);
        Assert.Contains(TreeTestData.C1, tree.SelectedItems);
    }

    // ---------- Cascading（级联模式） ----------

    [AvaloniaFact]
    public void Cascading_Select_Parent_Selects_All_Descendants()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.R1, true);

        Assert.Equal(4, tree.SelectedItems!.Count);
        Assert.Contains(TreeTestData.GC1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Cascading_Unselect_Parent_Clears_All_Descendants()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };
        tree.SelectDataItem(TreeTestData.R1, true);
        Assert.Equal(4, tree.SelectedItems!.Count);

        tree.SelectDataItem(TreeTestData.R1, false);

        Assert.Empty(tree.SelectedItems!);
    }

    [AvaloniaFact]
    public void Cascading_Partial_Child_Selection_Leaves_Parent_Unselected()
    {
        // 规格：部分子节点选中 → 父节点进入半选状态；TreeNode 无半选实现，实际保持未选中（以代码为准）。
        // 选中 C1 会级联选中其子孙 GC1（2 项），但 R1 仍未被选中（部分选中）。
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.C1, true);

        Assert.Equal(2, tree.SelectedItems!.Count); // C1 + GC1
        Assert.DoesNotContain(TreeTestData.R1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Cascading_All_Children_Selected_Auto_Selects_Parent()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.C1, true); // C1 + GC1
        tree.SelectDataItem(TreeTestData.C2, true); // C2；R1 的两个子节点全选 → R1 自动选中

        // R1 + C1 + GC1 + C2
        Assert.Equal(4, tree.SelectedItems!.Count);
        Assert.Contains(TreeTestData.R1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Cascading_Unselect_One_Child_Keeps_Parent_Selected()
    {
        // 规格提到半选；实现为"部分选中时父节点保持当前状态"，无 Indeterminate —— 按代码断言父节点仍选中
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };
        tree.SelectDataItem(TreeTestData.C1, true);
        tree.SelectDataItem(TreeTestData.C2, true);
        Assert.Contains(TreeTestData.R1, tree.SelectedItems!);

        tree.SelectDataItem(TreeTestData.C1, false);

        Assert.Contains(TreeTestData.R1, tree.SelectedItems); // 半选态未实现：父节点保持选中
        Assert.DoesNotContain(TreeTestData.C1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Cascading_Unselect_All_Children_Unselects_Parent()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };
        tree.SelectDataItem(TreeTestData.C1, true);
        tree.SelectDataItem(TreeTestData.C2, true);

        tree.SelectDataItem(TreeTestData.C1, false);
        tree.SelectDataItem(TreeTestData.C2, false);

        Assert.DoesNotContain(TreeTestData.R1, tree.SelectedItems!);
    }

    [AvaloniaFact]
    public void Cascading_Selecting_Grandchild_Updates_Ancestors_When_Fully_Selected()
    {
        // 选中 GC1 → C1 的子节点全部选中（只有一个）→ C1 自动选中；R1 部分选中保持未选中
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };

        tree.SelectDataItem(TreeTestData.GC1, true);

        Assert.Contains(TreeTestData.C1, tree.SelectedItems!);
        Assert.DoesNotContain(TreeTestData.R1, tree.SelectedItems);
    }

    // ---------- Constrained / MaxCount ----------

    [AvaloniaFact]
    public void MaxCount_Rejects_Selection_Beyond_Limit()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.MaxCount,
            MaxSelectionCount = 2,
        };

        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.R2, true);
        tree.SelectDataItem(TreeTestData.C1, true); // 超限 → 拒绝

        Assert.Equal(2, tree.SelectedItems!.Count);
        Assert.DoesNotContain(TreeTestData.C1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void MaxCount_Selected_Node_Can_Always_Be_Deselected()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.MaxCount,
            MaxSelectionCount = 2,
        };
        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.R2, true);

        tree.SelectDataItem(TreeTestData.R1, false);

        Assert.Single(tree.SelectedItems!);
        Assert.DoesNotContain(TreeTestData.R1, tree.SelectedItems);
    }

    [AvaloniaFact]
    public void MaxCount_Freed_Slot_Allows_New_Selection()
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.MaxCount,
            MaxSelectionCount = 2,
        };
        tree.SelectDataItem(TreeTestData.R1, true);
        tree.SelectDataItem(TreeTestData.R2, true);
        tree.SelectDataItem(TreeTestData.R1, false);

        tree.SelectDataItem(TreeTestData.C1, true);

        Assert.Equal(2, tree.SelectedItems!.Count);
        Assert.Contains(TreeTestData.C1, tree.SelectedItems);
    }

    // ---------- Constrained / LeafNodesOnly ----------

    [AvaloniaFact]
    public void LeafNodesOnly_Rejects_Non_Leaf_Selection()
    {
        var leaf = new TreeNode { Data = new TreeTestItem { Id = 100 } };
        var parent = new TreeNode { Data = new TreeTestItem { Id = 101 } };
        parent.Children.Add(new TreeNode { Data = new TreeTestItem { Id = 102 } });

        var tree = new Tree { SelectionMode = TreeSelectionMode.Constrained, ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly };

        Assert.True(tree.CanSelectNode(leaf));
        Assert.False(tree.CanSelectNode(parent));

        tree.SelectNode(parent, true);
        Assert.False(parent.IsSelected);
    }

    [AvaloniaFact]
    public void LeafNodesOnly_Allows_Leaf_Selection()
    {
        var leaf = new TreeNode { Data = new TreeTestItem { Id = 100 } };
        var tree = new Tree { SelectionMode = TreeSelectionMode.Constrained, ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly };

        tree.SelectNode(leaf, true);

        Assert.True(leaf.IsSelected);
    }

    /// <summary>
    /// LeafNodesOnly 约束下，程序化取消选择已选中的非叶子节点应被放行（"已选中的节点总是可以取消选择"）。
    /// 2026-09-19 修复：原 CanSelectNodeInConstrainedMode 只在 MaxCount 分支放行已选节点，
    /// LeafNodesOnly/SpecificLevel 分支漏了；现统一上提为 CanSelectNode 的首个判定。
    /// </summary>
    [AvaloniaFact]
    public void LeafNodesOnly_Selected_Non_Leaf_Can_Be_Deselected()
    {
        var parent = new TreeNode { Data = new TreeTestItem { Id = 101 }, IsSelected = true };
        parent.Children.Add(new TreeNode { Data = new TreeTestItem { Id = 102 } });

        var tree = new Tree { SelectionMode = TreeSelectionMode.Constrained, ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly };

        // 已选中的节点总是可以取消选择
        Assert.True(tree.CanSelectNode(parent));
        tree.SelectNode(parent, false);
        Assert.False(parent.IsSelected);
    }

    /// <summary>
    /// SpecificLevel 约束下同样：已选中的非目标层级节点可程序化取消选择（2026-09-19 同上修复）。
    /// </summary>
    [AvaloniaFact]
    public void SpecificLevel_Selected_Node_Can_Be_Deselected()
    {
        var node = new TreeNode { Data = new TreeTestItem { Id = 300 }, Level = 0, IsSelected = true };
        var tree = new Tree
        {
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel,
            SelectableSpecificLevel = 1,
        };

        // 已选中的节点总是可以取消选择（源码注释意图）
        Assert.True(tree.CanSelectNode(node));
        tree.SelectNode(node, false);
        Assert.False(node.IsSelected);
    }

    // ---------- Constrained / SpecificLevel ----------

    [AvaloniaFact]
    public void SpecificLevel_Allows_Only_Matching_Level()
    {
        var level1 = new TreeNode { Data = new TreeTestItem { Id = 200 }, Level = 1 };
        var level0 = new TreeNode { Data = new TreeTestItem { Id = 201 }, Level = 0 };
        var tree = new Tree
        {
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel,
            SelectableSpecificLevel = 1,
        };

        Assert.True(tree.CanSelectNode(level1));
        Assert.False(tree.CanSelectNode(level0));

        tree.SelectNode(level0, true);
        Assert.False(level0.IsSelected);
    }

    // ---------- CanSelectNode / 程序化选择 ----------

    [AvaloniaFact]
    public void CanSelectNode_Returns_False_For_Null_Data()
    {
        var tree = new Tree();
        Assert.False(tree.CanSelectNode(new TreeNode()));
    }

    [AvaloniaFact]
    public void CanSelectNode_Always_True_In_Independent_And_Cascading()
    {
        var node = new TreeNode { Data = new TreeTestItem { Id = 1 } };
        var independent = new Tree { SelectionMode = TreeSelectionMode.Independent };
        var cascading = new Tree { SelectionMode = TreeSelectionMode.Cascading };
        Assert.True(independent.CanSelectNode(node));
        Assert.True(cascading.CanSelectNode(node));
    }

    [AvaloniaFact]
    public void SelectNode_Fires_Event_And_Command()
    {
        var tree = new Tree { IsMultiple = true }; // Independent 默认
        var node = new TreeNode { Data = new TreeTestItem { Id = 300 } };
        var command = new CaptureCommand();
        tree.ItemCheckStatusChangedCommand = command;

        object? eventRow = null;
        bool? eventChecked = null;
        tree.ItemCheckStatusChanged += (_, e) => { eventRow = e.RowData; eventChecked = e.IsChecked; };

        tree.SelectNode(node, true);

        Assert.True(node.IsSelected);
        Assert.Same(node.Data, eventRow);
        Assert.True(eventChecked);
        Assert.Single(command.ExecutedParameters);
        Assert.Same(node.Data, command.ExecutedParameters[0]);
    }

    [AvaloniaFact]
    public void SelectNode_Does_Not_Fire_When_Not_Selectable()
    {
        var parent = new TreeNode { Data = new TreeTestItem { Id = 400 } };
        parent.Children.Add(new TreeNode { Data = new TreeTestItem { Id = 401 } });
        var tree = new Tree { SelectionMode = TreeSelectionMode.Constrained, ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly };
        var command = new CaptureCommand();
        tree.ItemCheckStatusChangedCommand = command;

        tree.SelectNode(parent, true);

        Assert.False(parent.IsSelected);
        Assert.Empty(command.ExecutedParameters);
    }

    [AvaloniaFact]
    public void SelectDataItem_For_Unknown_Item_Is_NoOp()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, IsMultiple = true };
        tree.SelectDataItem(new TreeTestItem { Id = 999 }, true);

        Assert.Null(tree.SelectedItems);
    }

    [AvaloniaFact]
    public void HandleNodeSelectionChanged_With_Null_Data_Is_NoOp()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, IsMultiple = true };
        tree.HandleNodeSelectionChanged(new TreeNode(), true);
        Assert.Null(tree.SelectedItems); // 未触发任何选择
    }

    [AvaloniaFact]
    public void ClearAllSelection_Clears_Nodes_And_SelectedItems()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Cascading, IsMultiple = true };
        tree.SelectDataItem(TreeTestData.R1, true);
        Assert.Equal(4, tree.SelectedItems!.Count);

        tree.ClearAllSelection();

        Assert.Empty(tree.SelectedItems!);
    }

    [AvaloniaFact]
    public void ClearAllSelection_On_Empty_Tree_Does_Not_Throw()
    {
        var tree = new Tree();
        tree.ClearAllSelection(); // 不抛异常即可
    }

    [AvaloniaFact]
    public void SelectedItems_ReAggregated_After_Selection_Changes()
    {
        var tree = new Tree { ItemsSource = TreeTestData.Items, SelectionMode = TreeSelectionMode.Independent, IsMultiple = true };
        tree.SelectDataItem(TreeTestData.C1, true);
        tree.SelectDataItem(TreeTestData.C2, true);

        // 再次选中同一个节点（幂等）
        tree.SelectDataItem(TreeTestData.C1, true);

        Assert.Equal(2, tree.SelectedItems!.Count);
    }

    // ---------- 事件参数 / AllItemCheckStatusChanged ----------

    [AvaloniaFact]
    public void ItemCheckStatusChangedEventArgs_Exposes_RowData_And_IsChecked()
    {
        var row = new TreeTestItem { Id = 1 };
        var args = new ItemCheckStatusChangedEventArgs(row, true);
        Assert.Same(row, args.RowData);
        Assert.True(args.IsChecked);
        Assert.IsAssignableFrom<EventArgs>(args);
    }

    [AvaloniaFact]
    public void AllItemCheckStatusChangedEventArgs_Exposes_IsChecked()
    {
        Assert.True(new AllItemCheckStatusChangedEventArgs(true).IsChecked);
        Assert.False(new AllItemCheckStatusChangedEventArgs(false).IsChecked);
    }

    [AvaloniaFact]
    public void AllItemCheckStatusChanged_Fires_With_IsChecked()
    {
        var tree = new ExposedTree();
        var received = new List<bool>();
        tree.AllItemCheckStatusChanged += (_, e) => received.Add(e.IsChecked);

        tree.RaiseAllItemCheckStatusChanged(true);
        tree.RaiseAllItemCheckStatusChanged(false);

        Assert.Equal(new[] { true, false }, received);
    }

    /// <summary>暴露 protected OnAllItemCheckStatusChanged 供测试触发。</summary>
    private sealed class ExposedTree : Tree
    {
        public void RaiseAllItemCheckStatusChanged(bool isChecked) => OnAllItemCheckStatusChanged(isChecked);
    }

    /// <summary>记录 Execute 参数的 ICommand 桩。</summary>
    private sealed class CaptureCommand : ICommand
    {
        public List<object?> ExecutedParameters { get; } = new();
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => ExecutedParameters.Add(parameter);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
