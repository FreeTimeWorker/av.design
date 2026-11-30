using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Av.Tree 节点可选性契约测试（2026-09-19 新增）：数据级禁用（IsSelectableMember / SelectablePredicate）、
/// 结构级不可选（Constrained 的 LeafNodesOnly / SpecificLevel）统一纳入 IsNodeSelectable，
/// 以及禁用节点在 点击 / 全选 / 级联 上的参与域与行文字置灰视觉。
/// <para>语义口径：禁用节点不进入"选择域"——不被选中、不被全选、不被级联选中、不阻塞父节点自动全选；
/// 但已选中的禁用节点总是可被取消（与内置约束一致）。</para>
/// </summary>
[Collection("Avalonia")]
public class TreeNodeSelectabilityTests
{
    /// <summary>R1(C1(GC1), C2) + R2；CanSelect=false 即数据级禁用。</summary>
    public sealed class Item
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = "";
        public bool CanSelect { get; set; } = true;
        public bool IsSelected { get; set; }
    }

    private static List<Item> Rows() => new()
    {
        new() { Id = 1, Name = "R1" },
        new() { Id = 2, ParentId = 1, Name = "C1" },
        new() { Id = 3, ParentId = 1, Name = "C2" },
        new() { Id = 4, ParentId = 2, Name = "GC1" },
        new() { Id = 5, Name = "R2" },
    };

    private static List<Item> RowsWithDisabled(params string[] names)
    {
        var items = Rows();
        foreach (var item in items.Where(i => names.Contains(i.Name))) item.CanSelect = false;
        return items;
    }

    private static Item Node(List<Item> items, string name) => items.First(i => i.Name == name);

    private static TreeNode Wrap(object data, int level = 0)
        => new() { Data = data, Level = level };

    /// <summary>带子节点的包装（TreeNode.IsLeaf 由 Children 推导，须真实挂子节点）。</summary>
    private static TreeNode WrapParent(object data, int level = 0)
    {
        var node = Wrap(data, level);
        node.Children.Add(Wrap(new Item { Id = 9001 }));
        return node;
    }

    // ================= 数据级禁用：IsSelectableMember =================

    [AvaloniaFact]
    public void IsNodeSelectable_True_By_Default()
    {
        var tree = new Tree { ItemsSource = Rows() };
        Assert.True(tree.IsNodeSelectable(Wrap(new Item { Id = 1 })));
        Assert.True(tree.CanSelectNode(Wrap(new Item { Id = 1 })));
    }

    [AvaloniaFact]
    public void IsSelectableMember_False_Disables_Node()
    {
        var tree = new Tree { IsSelectableMember = "CanSelect" };

        Assert.True(tree.IsNodeSelectable(Wrap(new Item { Id = 1, CanSelect = true })));
        Assert.False(tree.IsNodeSelectable(Wrap(new Item { Id = 2, CanSelect = false })));
        Assert.False(tree.CanSelectNode(Wrap(new Item { Id = 2, CanSelect = false })));
    }

    [AvaloniaFact]
    public void IsSelectableMember_Missing_Or_NonBool_Keeps_Selectable()
    {
        var tree = new Tree { IsSelectableMember = "NoSuchMember" };
        Assert.True(tree.IsNodeSelectable(Wrap(new Item { Id = 1 })), "成员缺失 = 不做数据级判定（宽容）");

        var nonBool = new Tree { IsSelectableMember = "Name" };
        Assert.True(nonBool.IsNodeSelectable(Wrap(new Item { Id = 1, Name = "x" })), "非布尔值不算禁用");
    }

    [AvaloniaFact]
    public void IsSelectableMember_Supports_One_Level_Path()
    {
        var tree = new Tree { IsSelectableMember = "Flag.CanSelect" };

        Assert.False(tree.IsNodeSelectable(Wrap(new NestedItem { Flag = new Flag { CanSelect = false } })));
        Assert.True(tree.IsNodeSelectable(Wrap(new NestedItem { Flag = new Flag { CanSelect = true } })));
        Assert.True(tree.IsNodeSelectable(Wrap(new NestedItem { Flag = null })), "路径末端为 null = 不做判定");
    }

    public sealed class NestedItem
    {
        public int Id { get; set; }
        public Flag? Flag { get; set; }
    }

    public sealed class Flag
    {
        public bool CanSelect { get; set; } = true;
    }

    // ================= 数据级禁用：SelectablePredicate =================

    [AvaloniaFact]
    public void SelectablePredicate_False_Disables_Node()
    {
        var tree = new Tree { SelectablePredicate = data => data is Item { Id: > 1 } };

        Assert.False(tree.IsNodeSelectable(Wrap(new Item { Id = 1 })));
        Assert.True(tree.IsNodeSelectable(Wrap(new Item { Id = 2 })));
    }

    [AvaloniaFact]
    public void SelectablePredicate_And_Member_Are_And_Combined()
    {
        var tree = new Tree
        {
            IsSelectableMember = "CanSelect",
            SelectablePredicate = data => data is Item { Id: < 3 },
        };

        Assert.True(tree.IsNodeSelectable(Wrap(new Item { Id = 1, CanSelect = true })));
        Assert.False(tree.IsNodeSelectable(Wrap(new Item { Id = 1, CanSelect = false })), "字段判否即禁用");
        Assert.False(tree.IsNodeSelectable(Wrap(new Item { Id = 3, CanSelect = true })), "谓词判否即禁用");
    }

    // ================= CanSelectNode / 程序化选择 =================

    [AvaloniaFact]
    public void Disabled_Node_Selection_Is_Rejected_And_Silent()
    {
        var items = RowsWithDisabled("C2");
        var tree = new Tree
        {
            ItemsSource = items,
            IsMultiple = true,
            IsSelectableMember = "CanSelect",
        };
        var command = new CaptureCommand();
        tree.ItemCheckStatusChangedCommand = command;
        object? eventRow = null;
        tree.ItemCheckStatusChanged += (_, e) => eventRow = e.RowData;

        tree.SelectDataItem(Node(items, "C2"), true);

        Assert.Null(tree.SelectedItems);
        Assert.Null(eventRow);
        Assert.Empty(command.ExecutedParameters);
    }

    [AvaloniaFact]
    public void Disabled_Node_Already_Selected_Can_Be_Deselected()
    {
        var tree = new Tree { IsSelectableMember = "CanSelect" };
        var node = Wrap(new Item { Id = 9, CanSelect = false });
        node.IsSelected = true;

        Assert.True(tree.CanSelectNode(node), "已选中的禁用节点总是可以取消选择（值不会被锁死）");
        tree.SelectNode(node, false);
        Assert.False(node.IsSelected);
    }

    [AvaloniaFact]
    public void Structural_Constraints_Flow_Into_IsNodeSelectable()
    {
        var parent = WrapParent(new Item { Id = 1 });
        var leaf = Wrap(new Item { Id = 2 });
        var leafOnly = new Tree
        {
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly,
        };

        Assert.False(leafOnly.IsNodeSelectable(parent), "LeafNodesOnly：非叶节点在节点级即不可选（用于置灰/拦截）");
        Assert.True(leafOnly.IsNodeSelectable(leaf));
        Assert.False(leafOnly.CanSelectNode(parent));
        Assert.True(leafOnly.CanSelectNode(leaf));

        var level1 = new Tree
        {
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel,
            SelectableSpecificLevel = 1,
        };
        Assert.False(level1.IsNodeSelectable(Wrap(new Item { Id = 3 }, level: 0)));
        Assert.True(level1.IsNodeSelectable(Wrap(new Item { Id = 4 }, level: 1)));
    }

    [AvaloniaFact]
    public void MaxCount_Is_State_Constraint_Not_Node_Unselectable()
    {
        var tree = new Tree
        {
            SelectionMode = TreeSelectionMode.Constrained,
            ConstrainedSelectionType = ConstrainedSelectionType.MaxCount,
            MaxSelectionCount = 0,
        };

        var node = Wrap(new Item { Id = 1 });
        Assert.False(tree.CanSelectNode(node), "达上限 → 本次选择被拒");
        Assert.True(tree.IsNodeSelectable(node), "但节点本身并非不可选（不参与置灰/结构拦截）");
    }

    // ================= 全选 / 级联的参与域 =================

    [AvaloniaFact]
    public void SelectAll_Skips_Disabled_Nodes()
    {
        var items = RowsWithDisabled("C2");
        var tree = Mount(items, isMultiple: true, renderHeader: true);
        try
        {
            SelectAllCheckBox(tree).IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(4, tree.SelectedItems!.Count);
            Assert.DoesNotContain(Node(items, "C2"), tree.SelectedItems);
        }
        finally { Close(tree); }
    }

    [AvaloniaFact]
    public void Cascading_Select_Parent_Skips_Disabled_Descendant()
    {
        var items = RowsWithDisabled("C2");
        var tree = new Tree
        {
            ItemsSource = items,
            IsMultiple = true,
            SelectionMode = TreeSelectionMode.Cascading,
            IsSelectableMember = "CanSelect",
        };

        tree.SelectDataItem(Node(items, "R1"), true);

        // R1 + C1 + GC1（禁用子节点 C2 不参与级联选中）
        Assert.Equal(3, tree.SelectedItems!.Count);
        Assert.DoesNotContain(Node(items, "C2"), tree.SelectedItems);
        Assert.Contains(Node(items, "GC1"), tree.SelectedItems);
    }

    [AvaloniaFact]
    public void Cascading_Disabled_Child_Does_Not_Block_Parent_Auto_Select()
    {
        var items = RowsWithDisabled("C2");
        var tree = new Tree
        {
            ItemsSource = items,
            IsMultiple = true,
            SelectionMode = TreeSelectionMode.Cascading,
            IsSelectableMember = "CanSelect",
        };

        tree.SelectDataItem(Node(items, "C1"), true); // C1 + GC1；可选子节点全选 → R1 自动选中

        Assert.Contains(Node(items, "R1"), tree.SelectedItems!);
    }

    // ================= 渲染 + 点击路径（真实模板） =================

    [AvaloniaFact]
    public void Disabled_Row_Text_Is_Greyed_And_CheckBox_Disabled()
    {
        var items = RowsWithDisabled("C2");
        var tree = Mount(items, isMultiple: true, nodeDisabledForeground: Brushes.Red);
        try
        {
            Assert.Equal(Brushes.Red, CellText(tree, "C2").Foreground);
            Assert.NotEqual(Brushes.Red, CellText(tree, "C1").Foreground);

            Assert.False(RowCheckBox(tree, "C2").IsEnabled, "多选：禁用节点勾选框不可用");
            Assert.True(RowCheckBox(tree, "C1").IsEnabled);
        }
        finally { Close(tree); }
    }

    [AvaloniaFact]
    public void Disabled_CheckBox_IsChecked_Change_Is_Rolled_Back()
    {
        var items = RowsWithDisabled("C2");
        var tree = Mount(items, isMultiple: true);
        try
        {
            var enabled = RowCheckBox(tree, "C1");
            enabled.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(Node(items, "C1"), Assert.Single(tree.SelectedItems!));

            var disabled = RowCheckBox(tree, "C2");
            disabled.IsChecked = true; // 程序化勾选禁用节点 → 拒绝并回滚
            Dispatcher.UIThread.RunJobs();
            Assert.False(disabled.IsChecked);
            Assert.Equal(Node(items, "C1"), Assert.Single(tree.SelectedItems!));
        }
        finally { Close(tree); }
    }

    [AvaloniaFact]
    public void Single_Select_Click_On_Disabled_Leaf_Keeps_Selection_Untouched()
    {
        var items = RowsWithDisabled("C2");
        var tree = Mount(items, isMultiple: false);
        try
        {
            PressLeft(CellText(tree, "C1"), tree);
            Assert.Equal(Node(items, "C1"), Assert.Single(tree.SelectedItems!));

            PressLeft(CellText(tree, "C2"), tree); // 禁用叶节点：不改变选中
            Assert.Equal(Node(items, "C1"), Assert.Single(tree.SelectedItems!));
        }
        finally { Close(tree); }
    }

    [AvaloniaFact]
    public void Single_Select_Click_On_Disabled_NonLeaf_Toggles_Expansion()
    {
        var items = RowsWithDisabled("C1");
        var tree = Mount(items, isMultiple: false);
        try
        {
            Assert.NotNull(RowBorder(tree, "GC1")); // 初始全展开

            PressLeft(CellText(tree, "C1"), tree);

            Assert.Null(tree.SelectedItems);     // 未选中
            Assert.Null(RowBorder(tree, "GC1")); // 退化为折叠
        }
        finally { Close(tree); }
    }

    [AvaloniaFact]
    public void Multi_Select_Click_On_Disabled_NonLeaf_Toggles_Expansion()
    {
        var items = RowsWithDisabled("C1");
        var tree = Mount(items, isMultiple: true);
        try
        {
            PressLeft(CellText(tree, "C1"), tree); // 多选非勾选列点击：禁用 → 不切换勾选

            Assert.Null(tree.SelectedItems);
            Assert.Null(RowBorder(tree, "GC1"));
        }
        finally { Close(tree); }
    }

    // ================= 挂载 / 视觉树工具 =================

    private static Tree Mount(
        List<Item> items,
        bool isMultiple,
        bool renderHeader = false,
        IBrush? nodeDisabledForeground = null)
    {
        var tree = new Tree
        {
            ItemsSource = items,
            IsMultiple = isMultiple,
            RenderHeader = renderHeader,
            IsSelectableMember = "CanSelect",
            TreeCellBinding = "Name",
            NodeDisabledForeground = nodeDisabledForeground,
            MinWidth = 400,
            MinHeight = 200,
        };
        // 多选时 Tree 在 OnApplyTemplate 自行插入 SelectionColumn（勿重复添加）
        tree.Columns!.Add(new Column { Header = "名称", Binding = "Name", IsReadOnly = true, Width = GridLength.Star });

        var window = new Window { Width = 640, Height = 420, Content = tree };
        TreeTestTheme.Attach(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return tree;
    }

    private static void Close(Tree tree) => (TopLevel.GetTopLevel(tree) as Window)?.Close();

    private static Grid MainGrid(Tree tree)
        => tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static CheckBox SelectAllCheckBox(Tree tree)
        => tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "HeaderGrid")
            .GetVisualDescendants().OfType<CheckBox>().First();

    private static TextBlock CellText(Tree tree, string text)
        => MainGrid(tree).GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == text);

    private static Border? RowBorder(Tree tree, string text)
        => MainGrid(tree).Children.OfType<Border>()
            .FirstOrDefault(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text));

    private static CheckBox RowCheckBox(Tree tree, string text)
    {
        var border = RowBorder(tree, text) ?? throw new Xunit.Sdk.XunitException($"未找到行：{text}");
        int row = Grid.GetRow(border);
        var cell = MainGrid(tree).Children.OfType<Border>()
            .FirstOrDefault(b => Grid.GetRow(b) == row && b.Child is CheckBox);
        return (CheckBox?)cell?.Child ?? throw new Xunit.Sdk.XunitException($"行 {row} 的勾选框未找到");
    }

    /// <summary>向目标控件合成一次左键按下（PointerPressed 冒泡到 MainGrid 的行点击处理器）。</summary>
    private static void PressLeft(Control target, Tree tree)
    {
        var args = new PointerPressedEventArgs(
            source: target,
            pointer: Mouse,
            rootVisual: TopLevel.GetTopLevel(tree) as Control ?? tree,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: LeftPress,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        target.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }

    private static readonly IPointer Mouse = new Pointer(1, PointerType.Mouse, isPrimary: true);

    private static readonly PointerPointProperties LeftPress =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

    /// <summary>记录 Execute 参数的 ICommand 桩。</summary>
    private sealed class CaptureCommand : System.Windows.Input.ICommand
    {
        public List<object?> ExecutedParameters { get; } = new();
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => ExecutedParameters.Add(parameter);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
