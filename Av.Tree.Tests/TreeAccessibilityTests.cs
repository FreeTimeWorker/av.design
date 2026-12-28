using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Tree 节点无障碍状态（展开/选中）与方向键导航测试（M14）。
/// </summary>
[Collection("Avalonia")]
public class TreeAccessibilityTests
{
    private static (Tree tree, Window window) Mount(bool expandAll = false)
    {
        var tree = new Tree
        {
            ItemsSource = TreeTestData.Items,
            Columns = { new Column { Binding = "Name" } },
            ExpandAll = expandAll,
        };
        var window = new Window { Width = 600, Height = 400, Content = tree };
        TreeTestTheme.Attach(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (tree, window);
    }

    private static Grid MainGrid(Tree tree)
        => tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static List<Border> RowBorders(Tree tree, int col = 0)
        => MainGrid(tree).Children.OfType<Border>()
            .Where(b => Grid.GetColumn(b) == col)
            .OrderBy(Grid.GetRow)
            .ToList();

    private static void PressKey(Window window, Tree tree, Key key)
    {
        var target = (window.FocusManager?.GetFocusedElement() as Control) ?? tree;
        target.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            Source = target,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Tree_And_Node_Automation_Metadata_Reflects_Expand_And_Select_State()
    {
        var (tree, window) = Mount(expandAll: true);
        try
        {
            Assert.Equal("树形表格", AutomationProperties.GetName(tree));

            var firstRow = RowBorders(tree)[0];
            Assert.Equal("R1", AutomationProperties.GetName(firstRow));
            Assert.Equal("第 1 行，第 1 列", AutomationProperties.GetHelpText(firstRow));
            Assert.Equal("已展开，未选中", AutomationProperties.GetItemStatus(firstRow));

            var expandButton = firstRow.GetVisualDescendants().OfType<Button>()
                .FirstOrDefault(b => AutomationProperties.GetName(b)?.Contains("R1") == true);
            Assert.NotNull(expandButton);
            Assert.Equal("R1 折叠", AutomationProperties.GetName(expandButton!));
            Assert.Equal("已展开", AutomationProperties.GetItemStatus(expandButton!));

            tree.SelectDataItem(TreeTestData.R1, true);
            Dispatcher.UIThread.RunJobs();
            var selectedRow = RowBorders(tree)[0];
            Assert.Contains("已选中", AutomationProperties.GetItemStatus(selectedRow));

            var explicitNameTree = new Tree();
            AutomationProperties.SetName(explicitNameTree, "组织架构");
            var explicitWindow = new Window { Width = 400, Height = 300, Content = explicitNameTree };
            TreeTestTheme.Attach(explicitWindow);
            explicitWindow.Show();
            Dispatcher.UIThread.RunJobs();
            try
            {
                Assert.Equal("组织架构", AutomationProperties.GetName(explicitNameTree));
            }
            finally { explicitWindow.Close(); }
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Arrow_Keys_Move_Focus_Expand_Collapse_And_Enter_Selects()
    {
        var (tree, window) = Mount(expandAll: false);
        try
        {
            Assert.True(tree.Focus(), "测试前置：Tree 应可获得焦点");
            Dispatcher.UIThread.RunJobs();

            // 初始折叠：R1、R2 两行
            Assert.Equal(2, RowBorders(tree).Count);
            PressKey(window, tree, Key.Down);
            var focused1 = window.FocusManager?.GetFocusedElement() as Border;
            Assert.NotNull(focused1);
            Assert.Equal(1, Grid.GetRow(focused1!)); // 焦点移动到 R2

            PressKey(window, tree, Key.Up);
            var focused0 = window.FocusManager?.GetFocusedElement() as Border;
            Assert.NotNull(focused0);
            Assert.Equal(0, Grid.GetRow(focused0!)); // 焦点回到 R1

            // 右方向键展开 R1
            PressKey(window, tree, Key.Right);
            Assert.Equal(4, RowBorders(tree).Count); // R1、C1、C2、R2
            var focusedAfterExpand = window.FocusManager?.GetFocusedElement() as Border;
            Assert.NotNull(focusedAfterExpand);
            Assert.Equal(0, Grid.GetRow(focusedAfterExpand!));
            var expandButton = RowBorders(tree)[0].GetVisualDescendants().OfType<Button>().First();
            Assert.Equal("已展开", AutomationProperties.GetItemStatus(expandButton));

            // 再按右方向键进入第一个子节点 C1
            PressKey(window, tree, Key.Right);
            var focusedChild = window.FocusManager?.GetFocusedElement() as Border;
            Assert.NotNull(focusedChild);
            Assert.Equal(1, Grid.GetRow(focusedChild!));

            // Enter 选中 C1
            PressKey(window, tree, Key.Enter);
            Assert.NotNull(tree.SelectedItems);
            Assert.Single(tree.SelectedItems!);
            Assert.Contains(TreeTestData.C1, tree.SelectedItems!);
            var childRow = RowBorders(tree)[1];
            Assert.Contains("已选中", AutomationProperties.GetItemStatus(childRow));

            // 左方向键回到父节点 R1，再左折叠
            PressKey(window, tree, Key.Left);
            var focusedParent = window.FocusManager?.GetFocusedElement() as Border;
            Assert.NotNull(focusedParent);
            Assert.Equal(0, Grid.GetRow(focusedParent!));

            PressKey(window, tree, Key.Left);
            Assert.Equal(2, RowBorders(tree).Count); // 折叠回 R1、R2
            var collapsedButton = RowBorders(tree)[0].GetVisualDescendants().OfType<Button>().First();
            Assert.Equal("已折叠", AutomationProperties.GetItemStatus(collapsedButton));
        }
        finally { window.Close(); }
    }
}
