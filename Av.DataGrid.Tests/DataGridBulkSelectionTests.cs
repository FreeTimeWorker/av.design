using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// 全选/批量勾选性能与状态一致性回归测试。
/// 背景：PlotInfoImport 在数据超 1000 条时点"全选"界面卡死。根因（2026-09-03 排查）：
/// Av.DataGrid 的 OnItemPropertyChanged 对每个数据项的每次属性变更都会 Post 一次并整行重建
/// （RenderRow 移除+重建该行全部单元格），无批处理合并；外部循环 f.IsSelected=true 一次产生 n 个
/// Post × n 次整行重建 × n 次全网格失效，界面被 UI 线程占死；且外部置位不写 SelectedItems，
/// 行 CheckBox 视觉态与数据态不一致。
/// 修复目标（组件层）：属性变更合并刷新 + 选中列定向更新（不整行重建）+ SelectedItems 镜像一致
/// + 公开 SetAllChecked(bool) 批量 API（表头 CheckBox 复用）。
/// 断言方式：以"行单元格控件实例是否被重建"作为确定性证据（headless 下无法用计时精确复现真实
/// 逐帧布局风暴，但实例替换 + 状态不一致 + 耗时量级均可作为回归判据）。
/// </summary>
[Collection("Avalonia")]
public class DataGridBulkSelectionTests
{
    /// <summary>与真实场景同量级的行数（超过 1000）。</summary>
    private const int RowCount = 1500;

    /// <summary>三列布局：0=自动插入的 SelectionColumn，1=名称，2=备注。</summary>
    private const int SelectionColIndex = 0;

    private static readonly FuncControlTemplate<DataGrid> Template = CreateTemplate();

    private static FuncControlTemplate<DataGrid> CreateTemplate()
    {
        return new FuncControlTemplate<DataGrid>((_, scope) =>
        {
            var root = new Grid { RowDefinitions = RowDefinitions.Parse("Auto,*") };
            var headerGrid = new Grid { Name = "HeaderGrid" };
            Grid.SetRow(headerGrid, 0);
            var mainGrid = new Grid { Name = "MainGrid", MinHeight = 20 };
            var scrollViewer = new ScrollViewer { Name = "PART_ScrollViewer", Content = mainGrid };
            Grid.SetRow(scrollViewer, 1);
            root.Children.Add(headerGrid);
            root.Children.Add(scrollViewer);
            scope.Register("HeaderGrid", headerGrid);
            scope.Register("MainGrid", mainGrid);
            scope.Register("PART_ScrollViewer", scrollViewer);
            return root;
        });
    }

    private sealed class TestRow : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value) return;
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }

        private string? _name;
        public string? Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
            }
        }

        private string? _remark;
        public string? Remark
        {
            get => _remark;
            set
            {
                if (_remark == value) return;
                _remark = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Remark)));
            }
        }
    }

    /// <summary>挂载含 n 行 3 列数据的 DataGrid（SelectionColumn 由 OnApplyTemplate 自动插入第 0 列）。</summary>
    /// <param name="fullRenderPath">
    /// true = 走既有全量渲染路径（行高 Auto，非像素 → 行虚拟化自动禁用），
    /// 用于验证与虚拟化无关的"批量机制"本身；false = 默认像素行高（大表触发虚拟化）。
    /// </param>
    private static (DataGrid dg, ObservableCollection<TestRow> rows, Window window) MountGrid(int count, bool fullRenderPath = false)
    {
        var rows = new ObservableCollection<TestRow>();
        for (int i = 0; i < count; i++)
        {
            rows.Add(new TestRow { Name = $"图斑{i}", Remark = $"备注{i}" });
        }

        var dg = new DataGrid
        {
            IsMultiple = true,
            // 非像素行高强制走全量渲染（EnsureVirtualizationState 判定），批量机制回归不受虚拟化窗口裁剪影响
            BodyRowHeight = fullRenderPath
                ? new GridLength(1, GridUnitType.Auto)
                : new GridLength(36, GridUnitType.Pixel),
            ItemsSource = rows
        };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });
        dg.Columns.Add(new Column { Header = "备注", Binding = "Remark" });

        dg.Template = Template;
        var window = new Window { Width = 800, Height = 600, Content = dg };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
        }
        catch (Exception ex)
        {
            try { window.Close(); } catch { /* 忽略 */ }
            throw new Xunit.Sdk.XunitException($"window.Show() 失败: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }
        return (dg, rows, window);
    }

    private static Grid GetMainGrid(DataGrid dg)
        => dg.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static Grid GetHeaderGrid(DataGrid dg)
        => dg.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "HeaderGrid");

    /// <summary>读取指定行列的单元格 Border 及其内容控件。</summary>
    private static (Border border, Control? content) GetCell(DataGrid dg, int row, int col)
    {
        var mainGrid = GetMainGrid(dg);
        foreach (var child in mainGrid.Children)
        {
            if (Grid.GetRow(child) == row && Grid.GetColumn(child) == col && child is Border b)
            {
                return (b, b.Child);
            }
        }
        throw new Xunit.Sdk.XunitException($"找不到 ({row},{col}) 单元格：行是否已被重建/移除？");
    }

    private static CheckBox GetRowCheckBox(DataGrid dg, int row)
    {
        var (_, content) = GetCell(dg, row, SelectionColIndex);
        return Assert.IsType<CheckBox>(content);
    }

    /// <summary>
    /// 【回归·Path A】外部循环逐条置位 IsSelected（工具栏"全选"的真实路径）后：
    /// 1) 行单元格不应被逐条整行重建（实例保持一致）；2) 行 CheckBox 勾选态与数据一致；
    /// 3) SelectedItems 镜像一致；4) 整个过程在合理时限内完成（不卡死）。
    /// 修复前：n 次 Post × n 次 RenderRow 重建，行控件实例全被替换，SelectedItems 为空，
    /// 全部勾选视觉丢失 —— 本用例在修复前失败。
    /// </summary>
    [AvaloniaFact]
    public void External_IsSelected_Bulk_Set_Does_Not_Rebuild_Rows_Or_Desync_Checkboxes()
    {
        var (dg, rows, window) = MountGrid(RowCount, fullRenderPath: true);
        try
        {
            // 修复前基线：数据列单元格与选中列 CheckBox 的实例
            var probeRows = new[] { 0, 1, 250, RowCount / 2, RowCount - 1 };
            var probes = probeRows.Select(r =>
            {
                var (border0, _) = GetCell(dg, r, 1); // 数据单元格 Border
                return (row: r, textCell: border0, checkbox: GetRowCheckBox(dg, r));
            }).ToArray();
            Assert.Equal(RowCount, GetMainGrid(dg).Children.Count / 3);

            // 模拟 PlotInfoImport MainWindowViewModel.SelectAll() 的逐条置位
            var sw = Stopwatch.StartNew();
            foreach (var f in rows) f.IsSelected = true;
            var setLoopMs = sw.Elapsed.TotalMilliseconds;

            Dispatcher.UIThread.RunJobs(); // 排空属性变更触发的排队回调
            var totalMs = sw.Elapsed.TotalMilliseconds;

            // 0) 时限兜底（headless 无真实逐帧布局，量级仅作慢回归护栏）
            Assert.True(totalMs < 5000, $"全选总耗时 {totalMs:F0}ms（置位循环 {setLoopMs:F0}ms），疑似未批量处理仍逐条整行重建");

            // 1) 行控件未被逐条重建（单元格 Border 与 CheckBox 实例保持原样）
            foreach (var p in probes)
            {
                var (cellAfter, _) = GetCell(dg, p.row, 1);
                Assert.True(ReferenceEquals(p.textCell, cellAfter), $"第 {p.row} 行数据单元格被重建");
                var cbAfter = GetRowCheckBox(dg, p.row);
                Assert.True(ReferenceEquals(p.checkbox, cbAfter), $"第 {p.row} 行 CheckBox 被重建");
            }

            // 2) 勾选态与数据一致
            for (int i = 0; i < RowCount; i += 97)
            {
                Assert.True(GetRowCheckBox(dg, i).IsChecked, $"第 {i} 行 CheckBox 应勾选");
            }

            // 3) SelectedItems 与数据镜像一致
            Assert.NotNull(dg.SelectedItems);
            Assert.Equal(RowCount, dg.SelectedItems!.Count);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 【回归·Path B】点表头全选 CheckBox（组件内部全选路径）后：
    /// 行控件不应被逐条重建、所有行勾选态与数据一致、SelectedItems 镜像一致、
    /// AllItemCheckStatusChanged 只触发一次。
    /// 修复前：表头 handler 内 n 次 SelectedItems.Add + n 次反射置位 → n 个 Post → n 次整行重建。
    /// </summary>
    [AvaloniaFact]
    public void Header_CheckBox_Select_All_Does_Not_Rebuild_Rows()
    {
        var (dg, rows, window) = MountGrid(RowCount, fullRenderPath: true);
        try
        {
            var allItemEvents = new List<bool>();
            dg.AllItemCheckStatusChanged += (_, e) => allItemEvents.Add(e.IsChecked);

            var probes = new[] { 0, 1, 500, RowCount / 2, RowCount - 1 };
            var probesSnapshot = probes.Select(r =>
            {
                var (border0, _) = GetCell(dg, r, 1);
                return (row: r, textCell: border0, checkbox: GetRowCheckBox(dg, r));
            }).ToArray();

            var headerCheckBox = GetHeaderGrid(dg).GetVisualDescendants().OfType<CheckBox>().First();

            var sw = Stopwatch.StartNew();
            headerCheckBox.IsChecked = true; // 模拟用户点击表头全选
            Dispatcher.UIThread.RunJobs();
            var totalMs = sw.Elapsed.TotalMilliseconds;

            Assert.True(totalMs < 5000, $"表头全选总耗时 {totalMs:F0}ms，疑似未走批量路径");

            foreach (var p in probesSnapshot)
            {
                var (cellAfter, _) = GetCell(dg, p.row, 1);
                Assert.True(ReferenceEquals(p.textCell, cellAfter), $"第 {p.row} 行数据单元格被重建");
                var cbAfter = GetRowCheckBox(dg, p.row);
                Assert.True(ReferenceEquals(p.checkbox, cbAfter), $"第 {p.row} 行 CheckBox 被重建");
            }
            for (int i = 0; i < RowCount; i += 97)
            {
                Assert.True(GetRowCheckBox(dg, i).IsChecked, $"第 {i} 行 CheckBox 应勾选");
            }
            Assert.NotNull(dg.SelectedItems);
            Assert.Equal(RowCount, dg.SelectedItems!.Count);
            Assert.True(rows.All(r => r.IsSelected));
            Assert.Single(allItemEvents);
            Assert.True(allItemEvents[0]);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 【新增 API】SetAllChecked 双向批量设置：状态、SelectedItems 镜像、行勾选视觉一致，
    /// AllItemCheckStatusChanged 仅触发一次，且不重建任何行单元格。
    /// </summary>
    [AvaloniaFact]
    public void SetAllChecked_Bulk_Api_Sets_State_Consistently()
    {
        var (dg, rows, window) = MountGrid(RowCount, fullRenderPath: true);
        try
        {
            var allItemEvents = new List<bool>();
            dg.AllItemCheckStatusChanged += (_, e) => allItemEvents.Add(e.IsChecked);

            var probes = new[] { 0, 300, RowCount - 1 };
            var snapshot = probes.Select(r => (row: r, checkbox: GetRowCheckBox(dg, r))).ToArray();

            dg.SetAllChecked(true);
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(dg.SelectedItems);
            Assert.Equal(RowCount, dg.SelectedItems!.Count);
            Assert.True(rows.All(r => r.IsSelected));
            Assert.True(GetRowCheckBox(dg, RowCount / 2).IsChecked);
            foreach (var p in snapshot)
            {
                var cbAfter = GetRowCheckBox(dg, p.row);
                Assert.True(ReferenceEquals(p.checkbox, cbAfter), $"第 {p.row} 行 CheckBox 不应被重建");
            }
            Assert.Single(allItemEvents);
            Assert.True(allItemEvents[0]);

            dg.SetAllChecked(false);
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(dg.SelectedItems!);
            Assert.True(rows.All(r => !r.IsSelected));
            Assert.False(GetRowCheckBox(dg, 1).IsChecked);
            Assert.Equal(2, allItemEvents.Count);
            Assert.False(allItemEvents[1]);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>
    /// 单项外部置位（模拟单行勾选另一来源写 IsSelected）只刷新该行勾选态，不重建该行其它单元格。
    /// </summary>
    [AvaloniaFact]
    public void External_Single_IsSelected_Write_Updates_Only_That_Rows_CheckBox()
    {
        var (dg, rows, window) = MountGrid(RowCount, fullRenderPath: true);
        try
        {
            var target = 700;
            var (borderBefore, _) = GetCell(dg, target, 1);
            var checkBefore = GetRowCheckBox(dg, target);
            var otherCheck = GetRowCheckBox(dg, 701);

            rows[target].IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            var (borderAfter, _) = GetCell(dg, target, 1);
            Assert.True(ReferenceEquals(borderBefore, borderAfter), "数据单元格不应被重建");
            Assert.True(ReferenceEquals(checkBefore, GetRowCheckBox(dg, target)), "目标行 CheckBox 实例应保持");
            Assert.True(GetRowCheckBox(dg, target).IsChecked);
            Assert.False(GetRowCheckBox(dg, 701).IsChecked);
            Assert.True(ReferenceEquals(otherCheck, GetRowCheckBox(dg, 701)));
            Assert.Contains(rows[target], dg.SelectedItems!);
            Assert.Single(dg.SelectedItems!);
        }
        finally
        {
            window.Close();
        }
    }
}
