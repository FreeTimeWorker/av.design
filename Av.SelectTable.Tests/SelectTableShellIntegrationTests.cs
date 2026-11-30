using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Columns;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// AvSelectTable 与 Select 外壳集成测试（G1.2②）：Select.Host 回调注入 / 单选行点击桥接收起回显 /
/// 多选勾选桥接 Tag 同步 / 打开高亮当前值行（SelectedRowVisual）。
/// 规格：Document/Av.SelectTable.md §3.1/§4.3/§8；桥接单通道 = DataGrid.ItemCheckStatusChanged。
/// </summary>
public class SelectTableShellIntegrationTests
{
    private static SelectShell BuildShell(AvSelectTable panel, bool isMultiSelect)
        => new()
        {
            DropDownContent = panel,
            IsMultiSelect = isMultiSelect,
            Width = 260,
        };

    // ---------- Select.Host 注入 ----------

    [AvaloniaFact]
    public void Host_Is_Injected_When_Mounted_And_Cleared_On_Unmount()
    {
        var panel = new AvSelectTable();
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select);
        try
        {
            // 打开弹层 → 内容挂载 → Select.Host 指向外壳
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(select, SelectShell.GetHost(panel));

            // 关闭并卸载内容（置空 DropDownContent）→ Host 清除，避免悬空引用
            select.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();
            select.DropDownContent = null;
            Dispatcher.UIThread.RunJobs();
            Assert.Null(SelectShell.GetHost(panel));
        }
        finally { window.Close(); }
    }

    // ---------- 单选：打开高亮 + 行点击桥接（§4.3/§8.1） ----------

    [AvaloniaFact]
    public void Single_Open_Highlights_Current_Value_Row()
    {
        var rows = Material.Samples();
        var panel = new AvSelectTable { ItemsSource = rows };
        var select = BuildShell(panel, isMultiSelect: false);
        select.SelectedItem = rows[2];
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);
            // 外壳当前选中值 → DataGrid.CurrentEditingRow（§18#2 免改策略：它就是单选高亮机制）
            Assert.Equal(2, grid.CurrentEditingRow);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Single_Row_Action_Bridges_To_Shell_SelectSingleItem()
    {
        var rows = Material.Samples();
        var panel = new AvSelectTable { ItemsSource = rows };
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select);
        try
        {
            SelectTableSelectionSubmittedEventArgs? args = null;
            panel.SelectionSubmitted += (_, e) => args = e;

            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);

            // 面板上报行动作 → 外壳选中/回显/收起（SelectSingleItem 语义，v0.8 起同时走提交出口）
            TestHost.RaiseItemCheckStatusChanged(grid, rows[1], isChecked: true);
            Dispatcher.UIThread.RunJobs();

            Assert.Same(rows[1], select.SelectedItem);
            Assert.False(select.IsDropDownOpen, "单选选中后外壳应收起弹层");
            Assert.Same(rows[1], panel.SelectedRow); // 提交出口/已选行快照拿得到整行对象
            Assert.NotNull(args);
            Assert.Same(rows[1], args!.Row);
        }
        finally { window.Close(); }
    }

    // ---------- 多选：外壳 IsMultiSelect 为准 + 勾选桥接（§8.2/§18#12） ----------

    [AvaloniaFact]
    public void Multi_Mode_Syncs_DataGrid_And_Adds_SelectionColumn()
    {
        var rows = Material.Samples();
        // 面板 IsMultiple 与外壳不一致（false vs true）→ 外壳为准并出现勾选列
        var panel = new AvSelectTable { ItemsSource = rows, IsMultiple = false };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => grid.Columns!.Any(c => c is SelectionColumn),
                "多选打开后 DataGrid 应自动托管 SelectionColumn");

            Assert.True(grid.IsMultiple, "多选最终行为以外壳 IsMultiSelect 为准（契约 §4.2）");
            Assert.Contains(grid.Columns!, c => c is SelectionColumn);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Multi_Check_Action_Bridges_To_Shell_ToggleItemSelection()
    {
        var rows = Material.Samples();
        var panel = new AvSelectTable { ItemsSource = rows };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();

            // 勾选列切换上报（DataGrid 已写数据 IsSelected，外壳同步 Tag/SelectedItems）
            TestHost.RaiseItemCheckStatusChanged(grid, rows[0], isChecked: true);
            TestHost.RaiseItemCheckStatusChanged(grid, rows[2], isChecked: true);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new object[] { rows[0], rows[2] }, select.SelectedItems!.Cast<object>());

            // 取消勾选 → 移出
            TestHost.RaiseItemCheckStatusChanged(grid, rows[0], isChecked: false);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(rows[0], select.SelectedItems!);
            Assert.Contains(rows[2], select.SelectedItems!);
        }
        finally { window.Close(); }
    }

    // ---------- 面板级行为经外壳生命周期转发（IAvSelectDropDownPanel） ----------

    [AvaloniaFact]
    public void Open_And_Close_Forwarded_To_Panel_Reset_Filter()
    {
        var rows = Material.Samples();
        var panel = new AvSelectTable { ItemsSource = rows };
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select);
        try
        {
            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();

            // 打开期间键入过滤 → 结果集缩小
            panel.ApplyFilter("尿素");
            Dispatcher.UIThread.RunJobs();
            Assert.Single(grid.ItemsSource!.Cast<object>());

            // 关闭 → 过滤清空恢复全量（面板契约 OnDropDownClosed）
            select.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(4, grid.ItemsSource!.Cast<object>().Count());

            // 再打开 → 高亮已清（无当前值）
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(-1, grid.CurrentEditingRow);
            Assert.Equal(4, grid.ItemsSource!.Cast<object>().Count());
        }
        finally { window.Close(); }
    }
}
