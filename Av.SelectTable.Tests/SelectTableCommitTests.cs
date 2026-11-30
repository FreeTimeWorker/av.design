using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// AvSelectTable 提交语义与提交出口测试（v0.8，2026-09-19，契约 §18#13）：
/// ① 单选单击行即选中（写回外壳 + 收起弹层 + 走提交出口）；
/// ② 多选勾选即时写回外壳，CommitSelection 提交并收起；
/// ③ 提交出口（SelectionSubmitted 事件 / 命令）携带整行数据、ValueMember 值、显示文本；
/// ④ Query() 主动查询入口。
/// </summary>
public class SelectTableCommitTests
{
    private static SelectShell BuildShell(AvSelectTable panel, bool isMultiSelect)
        => new() { DropDownContent = panel, IsMultiSelect = isMultiSelect, Width = 280 };

    /// <summary>单选用例给一列数据列（无列时表格没有任何单元格可点）；列 0 = 名称。</summary>
    private static AvSelectTable PanelWithNameColumn(IEnumerable<Material> rows)
        => new()
        {
            ItemsSource = rows,
            Columns = new ObservableCollection<BaseColumn> { new Column { Header = "名称", Binding = "Name", IsReadOnly = true } },
        };

    private static void RealClick(Window w, Control target)
    {
        var p = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), w)!.Value;
        w.MouseMove(p, RawInputModifiers.None);
        w.MouseDown(p, MouseButton.Left, RawInputModifiers.None);
        w.MouseUp(p, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static Border Cell(Window window, int row, int col)
    {
        var grid = window.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");
        return grid.Children.OfType<Border>().First(b => Grid.GetRow(b) == row && Grid.GetColumn(b) == col);
    }

    // ---------- ① 单选：单击行即选中，并带出整行数据 ----------

    [AvaloniaFact]
    public void Single_Click_Commits_Writes_Shell_And_Raises_Whole_Row()
    {
        var rows = Material.Samples();
        var panel = PanelWithNameColumn(rows);
        var select = BuildShell(panel, isMultiSelect: false);
        select.DisplayMember = "Name";
        select.ValueMember = "Code";
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            SelectTableSelectionSubmittedEventArgs? args = null;
            panel.SelectionSubmitted += (_, e) => args = e;

            select.IsDropDownOpen = true;
            TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();

            RealClick(window, Cell(window, 2, 0)); // 单击第 2 行 = 选中
            Dispatcher.UIThread.RunJobs();        // 外壳 SelectedValue 派生走 Background 优先级回投

            Assert.Same(rows[2], select.SelectedItem);
            Assert.Equal("QK-101", select.SelectedValue);   // ValueMember 派生
            Assert.False(select.IsDropDownOpen, "单选单击后应收起弹层");
            Assert.Same(rows[2], panel.SelectedRow);        // 已选行快照（整行对象，含未显示列）

            Assert.NotNull(args);
            Assert.False(args!.IsMultiSelect);
            Assert.Same(rows[2], args.Row);
            Assert.Same(rows[2], Assert.Single(args.Rows));
            Assert.Equal("QK-101", args.Value);
            Assert.Equal("磷酸二氢钾", args.DisplayText);    // DisplayMember 文本
        }
        finally { window.Close(); }
    }

    /// <summary>单选也可用「确定」按钮出口：打开面板时高亮定位到外壳当前值，不换行直接确定 = 保持原值并收起。</summary>
    [AvaloniaFact]
    public void Single_CommitSelection_Keeps_Current_Value_And_Closes()
    {
        var rows = Material.Samples();
        var panel = PanelWithNameColumn(rows);
        var select = BuildShell(panel, isMultiSelect: false);
        select.SelectedItem = rows[1];
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(1, grid.CurrentEditingRow); // 打开时定位到当前值行
            Assert.True(panel.CommitSelection());
            Dispatcher.UIThread.RunJobs();

            Assert.Same(rows[1], select.SelectedItem);
            Assert.False(select.IsDropDownOpen, "确定后应收起弹层");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Single_CommitSelection_Without_Highlight_Returns_False()
    {
        var rows = Material.Samples();
        var panel = PanelWithNameColumn(rows);
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.False(panel.CommitSelection(), "无高亮行（外壳无当前值且未点任何一行）时不应提交");
            Assert.Null(select.SelectedItem);
            Assert.True(select.IsDropDownOpen, "提交失败不应收起弹层");
        }
        finally { window.Close(); }
    }

    // ---------- ② 多选：勾选即时写回，CommitSelection 提交并收起 ----------

    [AvaloniaFact]
    public void Multi_CommitSelection_Reports_All_Checked_Rows_And_Closes()
    {
        var rows = Material.Samples();
        var panel = new AvSelectTable { ItemsSource = rows, IsMultiple = true };
        var select = BuildShell(panel, isMultiSelect: true);
        select.DisplayMember = "Name";
        select.ValueMember = "Code";
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            SelectTableSelectionSubmittedEventArgs? args = null;
            panel.SelectionSubmitted += (_, e) => args = e;

            select.IsDropDownOpen = true;
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => grid.Columns!.Any(c => c is SelectionColumn), "多选勾选列应托管");

            TestHost.RaiseItemCheckStatusChanged(grid, rows[0], isChecked: true);
            TestHost.RaiseItemCheckStatusChanged(grid, rows[2], isChecked: true);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(2, panel.SelectedRows.Count); // 勾选即时反映到已选行快照
            Assert.True(panel.CommitSelection());

            Assert.False(select.IsDropDownOpen, "多选提交后应收起弹层");
            Assert.NotNull(args);
            Assert.True(args!.IsMultiSelect);
            Assert.Equal(new object[] { rows[0], rows[2] }, args.Rows);
            Assert.Equal(new object?[] { "QC-001", "QK-101" }, args.Values);
            Assert.Equal("尿素、磷酸二氢钾", args.DisplayText);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Multi_CommitSelection_With_Nothing_Checked_Submits_Empty_And_Closes()
    {
        var rows = Material.Samples();
        var panel = new AvSelectTable { ItemsSource = rows, IsMultiple = true };
        var select = BuildShell(panel, isMultiSelect: true);
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            SelectTableSelectionSubmittedEventArgs? args = null;
            panel.SelectionSubmitted += (_, e) => args = e;

            select.IsDropDownOpen = true;
            TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => select.IsDropDownOpen, "弹层已打开");

            Assert.True(panel.CommitSelection(), "多选空提交 = 清空语义，应成功");
            Assert.NotNull(args);
            Assert.Empty(args!.Rows);
            Assert.False(select.IsDropDownOpen);
        }
        finally { window.Close(); }
    }

    // ---------- ③ SelectionSubmittedCommand ----------

    [AvaloniaFact]
    public void SelectionSubmittedCommand_Receives_Args()
    {
        var rows = Material.Samples();
        var panel = PanelWithNameColumn(rows);
        var select = BuildShell(panel, isMultiSelect: false);
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            object? received = null;
            panel.SelectionSubmittedCommand = new TestCommand(p => received = p);

            select.IsDropDownOpen = true;
            TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();
            RealClick(window, Cell(window, 0, 0)); // 单选单击即提交

            var args = Assert.IsType<SelectTableSelectionSubmittedEventArgs>(received);
            Assert.Same(rows[0], args.Row);
        }
        finally { window.Close(); }
    }

    // ---------- ④ 显示文本 formatter（问题③） ----------

    [AvaloniaFact]
    public void DisplayFormatter_Drives_Shell_Display_Text_And_Submit_Text()
    {
        var rows = Material.Samples();
        var panel = PanelWithNameColumn(rows);
        var select = BuildShell(panel, isMultiSelect: false);
        select.DisplayMember = "Name";
        select.DisplayFormatter = item => item is Material m ? $"{m.Name}（{m.Code}·{m.Category}）" : null;
        var window = TestHost.Mount(select, 900, 600);
        try
        {
            SelectTableSelectionSubmittedEventArgs? args = null;
            panel.SelectionSubmitted += (_, e) => args = e;

            select.IsDropDownOpen = true;
            TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();
            RealClick(window, Cell(window, 0, 0)); // 单选单击即提交

            Assert.Equal("尿素（QC-001·氮肥）", args!.DisplayText);
            Assert.Equal("尿素（QC-001·氮肥）", select.GetItemDisplayText(rows[0]));

            // formatter 返回 null → 回退 DisplayMember
            select.DisplayFormatter = _ => null;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("复合肥", select.GetItemDisplayText(rows[1]));
        }
        finally { window.Close(); }
    }

    // ---------- ⑤ Query() 主动查询入口 ----------

    [AvaloniaFact]
    public void Query_Reloads_Page_Zero_With_Current_Keyword_And_Conditions()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            ItemsLoader = async (q, ct) =>
            {
                await Task.Yield();
                ct.ThrowIfCancellationRequested();
                log.Add(q);
                return new AvSelectTableResult
                {
                    Items = new List<object> { new Material { Code = "S-1", Name = "服务端行" } },
                    TotalCount = 1,
                };
            },
        };
        var window = TestHost.Mount(panel, 800, 500);
        try
        {
            panel.OnDropDownOpening();
            TestHost.WaitUntil(() => log.Count == 1, "首屏加载页 0");

            panel.ApplyFilter("尿素");
            TestHost.WaitUntil(() => log.Count == 2, "关键字即时重查");
            Assert.Equal("尿素", log[1].FilterText);

            panel.Conditions = new List<AvSelectTableCondition>
            {
                new() { Member = "Category", Operator = AvSelectTableFilterOperator.Equals, Value = "氮肥" },
            };
            TestHost.WaitUntil(() => log.Count == 3, "条件替换即重查");

            // 「查询」按钮语义：主动触发一次页 0 重查（沿用当前关键字 + 条件）
            panel.Query();
            TestHost.WaitUntil(() => log.Count == 4, "Query() 应立即重查页 0");
            Assert.Equal(0, log[3].PageIndex);
            Assert.Equal("尿素", log[3].FilterText);
            Assert.Equal("氮肥", Assert.Single(log[3].Conditions).Value);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Query_Without_Loader_Enters_Error_State()
    {
        var panel = new AvSelectTable { FilterMode = SelectTableFilterMode.Server };
        var window = TestHost.Mount(panel, 800, 500);
        try
        {
            panel.Query();
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(panel.LoadError);
        }
        finally { window.Close(); }
    }

    private sealed class TestCommand : System.Windows.Input.ICommand
    {
        private readonly Action<object?> _execute;
        public TestCommand(Action<object?> execute) => _execute = execute;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
    }
}
