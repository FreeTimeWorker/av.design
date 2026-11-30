using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Columns;
using SelectShell = Av.Select.Select;
using TreeControl = Av.Tree.Tree;
using TreeNode = Av.Tree.TreeNode;
using Xunit;

namespace Av.SelectTree.Tests;

/// <summary>
/// AvSelectTree 与 Select 外壳集成测试（G2.2）：Select.Host 注入 / 单选桥接收起 /
/// 多选勾选桥接 Tag 同步 / §18#3 行点击同勾选（RowClickCommand 中继）/ 开面板复勾外壳已选 / 单选×级联强制。
/// 规格：Document/Av.SelectTree.md §8/§9/§16。规格/事件触发 = Av.Tree 公共 API（SelectDataItem 等），
/// 真实点击由 Tree 自身测试覆盖；此处验证面板桥接语义。
/// </summary>
public class SelectTreeShellIntegrationTests
{
    private static OrgNode[] Rows() => OrgSamples.All();

    private static Column NameColumn() => new() { Header = "名称", Binding = "Name", IsReadOnly = true };

    private static SelectShell BuildShell(AvSelectTree panel, bool isMultiSelect)
        => new()
        {
            DropDownContent = panel,
            IsMultiSelect = isMultiSelect,
            Width = 280,
        };

    private static List<object> ShellItems(SelectShell select)
        => select.SelectedItems?.Cast<object>().ToList() ?? new List<object>();

    // ---------- Select.Host 注入 ----------

    [AvaloniaFact]
    public void Host_Is_Injected_When_Mounted_And_Cleared_On_Unmount()
    {
        var panel = new AvSelectTree();
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(select, SelectShell.GetHost(panel));

            select.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();
            select.DropDownContent = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Null(SelectShell.GetHost(panel));
        }
        finally { window.Close(); }
    }

    // ---------- 单选：行选择桥接收起（§8.1） ----------

    [AvaloniaFact]
    public void Single_Select_Data_Bridges_To_Shell_SelectSingleItem_And_Closes()
    {
        var rows = Rows();
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            Dispatcher.UIThread.RunJobs();

            // Tree 行选择上报（等价于用户点行）→ 外壳 SelectSingleItem 回显并收起
            tree.SelectDataItem(rows[1], true);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(rows[1], select.SelectedItem);
            Assert.False(select.IsDropDownOpen, "单选选中后外壳应收起弹层");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Single_Shell_With_Cascading_Panel_Forces_Independent()
    {
        var rows = Rows();
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
            SelectionMode = Av.Tree.TreeSelectionMode.Cascading,
        };
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            // §9：单选与级联冲突 → 强制 Independent
            Assert.Equal(Av.Tree.TreeSelectionMode.Independent, tree.SelectionMode);
        }
        finally { window.Close(); }
    }

    // ---------- 多选：外壳 IsMultiSelect 为准 + 勾选桥接（§8.2） ----------

    [AvaloniaFact]
    public void Multi_Host_Wins_And_Adds_SelectionColumn()
    {
        var rows = Rows();
        // 面板 IsMultiple 与外壳不一致（false vs true）→ 外壳为准并出现勾选列
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            IsMultiple = false,
        };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            Assert.True(tree.IsMultiple, "多选最终行为以外壳 IsMultiSelect 为准（契约 §4.2）");
            Assert.Contains(panel.Columns!, c => c is SelectionColumn);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Multi_Select_Data_Bridges_To_Shell_Toggle_SelectedItems()
    {
        var rows = Rows();
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            Dispatcher.UIThread.RunJobs();

            tree.SelectDataItem(rows[0], true);
            tree.SelectDataItem(rows[2], true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new object[] { rows[0], rows[2] }, ShellItems(select));

            tree.SelectDataItem(rows[0], false);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain<object>(rows[0], ShellItems(select));
            Assert.Contains<object>(rows[2], ShellItems(select));
        }
        finally { window.Close(); }
    }

    // ---------- §18#3 多选行点击同勾选（RowClickCommand 中继） ----------

    [AvaloniaFact]
    public void Multi_Row_Click_On_Non_Check_Column_Toggles_Selection()
    {
        var rows = Rows();
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            Dispatcher.UIThread.RunJobs();

            var nameColumn = panel.Columns![1]; // [0]=SelectionColumn（托管插入）
            Assert.IsType<Column>(nameColumn);

            // 行点击参数契约 = Tree 匿名对象 { RowData, Column, TreeNode }（反射读取，见 OnRowClickExecuted）
            var rowClickParam = new RowClickParamStub { RowData = rows[0], Column = nameColumn, TreeNode = new TreeNode { Data = rows[0] } };
            tree.RowClickCommand!.Execute(rowClickParam);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains<object>(rows[0], ShellItems(select)); // 行点击（非勾选列）应同勾选上报外壳

            // 再点（此刻节点已选中）→ 取消
            rowClickParam.TreeNode.IsSelected = true; // 反射路径只读 IsSelected 决定目标态
            tree.RowClickCommand!.Execute(rowClickParam);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain<object>(rows[0], ShellItems(select));
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Multi_Row_Click_On_Selection_Column_Does_Not_Double_Toggle()
    {
        var rows = Rows();
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            Dispatcher.UIThread.RunJobs();

            var selectionColumn = panel.Columns![0];
            Assert.IsType<SelectionColumn>(selectionColumn);

            // 勾选列自身路径由 Tree 切换并上报，面板中继应放行（不重复 toggle）
            var param = new RowClickParamStub { RowData = rows[0], Column = selectionColumn, TreeNode = new TreeNode { Data = rows[0] } };
            tree.RowClickCommand!.Execute(param);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(ShellItems(select));
        }
        finally { window.Close(); }
    }

    // ---------- 开面板复勾外壳已选（多选） ----------

    [AvaloniaFact]
    public void Reopen_Restores_Shell_Selection_Checks_On_Tree()
    {
        var rows = Rows();
        var panel = new AvSelectTree
        {
            ItemsSource = rows,
            Columns = new() { NameColumn() },
            TreeCellBinding = "Name",
        };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var tree = TestHost.TreeOf(window);
            Dispatcher.UIThread.RunJobs();

            tree.SelectDataItem(rows[1], true);
            tree.SelectDataItem(rows[3], true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, ShellItems(select).Count);

            // 关闭再打开：Tree 重建（ItemsSource 新实例）后按外壳 SelectedItems 复勾
            select.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var reopened = TestHost.TreeOf(window);
            Assert.NotNull(reopened.SelectedItems);
            Assert.Equal(2, reopened.SelectedItems!.Count);
            Assert.Contains<object>(rows[1], reopened.SelectedItems!.Cast<object>());
            Assert.Contains<object>(rows[3], reopened.SelectedItems!.Cast<object>());
        }
        finally { window.Close(); }
    }
}

/// <summary>行点击参数桩：与 Tree 行点击匿名对象同构（面板经反射读 RowData/Column/TreeNode 三个公共属性）。</summary>
internal sealed class RowClickParamStub
{
    public object RowData { get; set; } = new();
    public BaseColumn Column { get; set; } = null!;
    public TreeNode TreeNode { get; set; } = null!;
}
