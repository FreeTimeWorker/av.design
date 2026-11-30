using System.Collections.ObjectModel;
using System.ComponentModel;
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
/// Av.DataGrid 行虚拟化（G0.1）回归测试。
/// 虚拟化策略：数据行数 ≥ 阈值（80）且 BodyRowHeight 为像素时，行内容只实例化
/// 「可视窗口 + 上下溢出缓冲」，滚动时增量补进/回收；小表与非像素行高走既有全量渲染。
/// 行 Border 始终挂真实数据行号 → 行点击反查/勾选定向刷新/脏行合并机制天然兼容。
/// </summary>
[Collection("Avalonia")]
public class DataGridVirtualizationTests
{
    private const int RowCount = 1500;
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
    }

    /// <summary>
    /// 挂载 3 列（Selection 自动插 0 列 + Name + Remark）DataGrid。
    /// </summary>
    private static (DataGrid dg, ObservableCollection<TestRow> rows, Window window) MountGrid(int count, bool autoRowHeight = false)
    {
        var rows = new ObservableCollection<TestRow>();
        for (int i = 0; i < count; i++)
        {
            rows.Add(new TestRow { Name = $"行{i}", IsSelected = false });
        }

        var dg = new DataGrid
        {
            IsMultiple = true,
            BodyRowHeight = autoRowHeight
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

    private static ScrollViewer GetScrollViewer(DataGrid dg)
        => dg.GetVisualDescendants().OfType<ScrollViewer>().First();

    /// <summary>当前实例化在 MainGrid 上的行号集合（行号 = 数据索引）。</summary>
    private static HashSet<int> GetMaterializedRows(DataGrid dg)
    {
        var mainGrid = GetMainGrid(dg);
        return mainGrid.Children
            .OfType<Border>()
            .Select(Grid.GetRow)
            .ToHashSet();
    }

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
        throw new Xunit.Sdk.XunitException($"行 {row} 未实例化（在虚拟窗口之外？）");
    }

    private static CheckBox GetRowCheckBox(DataGrid dg, int row)
    {
        var (_, content) = GetCell(dg, row, SelectionColIndex);
        return Assert.IsType<CheckBox>(content);
    }

    private static void ScrollToRow(DataGrid dg, int row)
    {
        var sv = GetScrollViewer(dg);
        sv.Offset = new Vector(0, row * 36.0);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>大表（1500 行 × 像素行高）只实例化可视窗口，行定义全量撑起滚动 Extent。</summary>
    [AvaloniaFact]
    public void Virtualization_Instantiates_Only_Visible_Window()
    {
        var (dg, rows, window) = MountGrid(RowCount);
        try
        {
            var mainGrid = GetMainGrid(dg);
            var materializedRows = GetMaterializedRows(dg);

            // 可视窗口 + 上下缓冲 ≈ 视口 600px/36 + 2×6 缓冲 ≈ 30 行内；绝不允许全量实例化
            Assert.True(materializedRows.Count < 60,
                $"可视窗口应远小于总行数：实例化 {materializedRows.Count} 行 / 总 {RowCount} 行");
            Assert.True(materializedRows.Count * 10 < RowCount,
                $"实例化行数 {materializedRows.Count} 疑似退化全量渲染");

            // 行定义全量存在（ScrollViewer Extent = 行数 × 行高，滚动条正确）
            Assert.Equal(RowCount, mainGrid.RowDefinitions.Count);
            Assert.Equal(3, mainGrid.Children.Count / materializedRows.Count); // 每行 3 格

            // 首屏顶部行已实例化且数据正确
            var (_, content) = GetCell(dg, 0, 1);
            Assert.NotNull(content);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>滚动到深处：新窗口行实例化、离开窗口的旧行被回收、数据绑定正确。</summary>
    [AvaloniaFact]
    public void Virtualization_Scroll_Moves_Window_And_Binds_Correct_Data()
    {
        var (dg, rows, window) = MountGrid(RowCount);
        try
        {
            // 预置一个深处行的唯一文本，滚动到该区域后应可见
            rows[1200].Name = "目标行1200";

            ScrollToRow(dg, 500);
            var rowsAfterScroll = GetMaterializedRows(dg);

            Assert.Contains(500, rowsAfterScroll);
            Assert.DoesNotContain(0, rowsAfterScroll); // 顶部行已被回收
            Assert.DoesNotContain(1200, rowsAfterScroll); // 1200 仍在窗口外（500±缓冲）

            // 滚动后实例化行渲染的是对应数据
            var texts = GetMainGrid(dg).GetVisualDescendants().OfType<TextBlock>()
                .Select(t => t.Text).Where(t => t is not null).ToHashSet();
            Assert.Contains("行500", texts);

            // 滚动到 1200：目标行进入窗口且绑定正确
            ScrollToRow(dg, 1200);
            var rowsDeep = GetMaterializedRows(dg);
            Assert.Contains(1200, rowsDeep);
            Assert.DoesNotContain(500, rowsDeep);
            var deepTexts = GetMainGrid(dg).GetVisualDescendants().OfType<TextBlock>()
                .Select(t => t.Text).Where(t => t is not null).ToHashSet();
            Assert.Contains("目标行1200", deepTexts);

            // 回滚顶部后深处行被回收
            ScrollToRow(dg, 0);
            Assert.Contains(0, GetMaterializedRows(dg));
            Assert.DoesNotContain(1200, GetMaterializedRows(dg));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>滚动新建行的勾选初值来自数据真相（外部先置位不可见行的 IsSelected）。</summary>
    [AvaloniaFact]
    public void Virtualization_NewWindow_RowCheckBox_Reads_DataTruth()
    {
        var (dg, rows, window) = MountGrid(RowCount);
        try
        {
            // 不可见行的数据先置位（此时无控件）
            rows[1200].IsSelected = true;
            Dispatcher.UIThread.RunJobs();

            // 滚动到该行：新建勾选控件应从数据读取初值 = 勾选
            ScrollToRow(dg, 1200);
            Assert.True(GetRowCheckBox(dg, 1200).IsChecked, "虚拟化新建行勾选应来自数据真相");

            // 滚动到其它区域：该行控件被回收，数据态保留
            ScrollToRow(dg, 0);
            rows[1200].IsSelected = false;
            Dispatcher.UIThread.RunJobs();
            ScrollToRow(dg, 1200);
            Assert.False(GetRowCheckBox(dg, 1200).IsChecked, "数据解除勾选后滚动回来应显示未勾选");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>可见行属性变更 → 只重建该行内容；不可见行属性变更 → 无控件不重建、不抛异常。
    /// 注意：Border 走行池复用（实例不变是预期），断言重建的证据 = 内容控件必然是新实例。</summary>
    [AvaloniaFact]
    public void Virtualization_DirtyFlush_Rebuilds_Visible_Row_Only()
    {
        var (dg, rows, window) = MountGrid(RowCount);
        try
        {
            var visibleContent = GetCell(dg, 5, 1).content;
            var neighborContent = GetCell(dg, 6, 1).content;

            rows[5].Name = "行5已改"; // 可见行：应整行重建（内容实例替换）
            rows[1400].Name = "不可见行改动"; // 不可见行：无控件，flush 不应抛异常
            Dispatcher.UIThread.RunJobs();

            var visibleContentAfter = GetCell(dg, 5, 1).content;
            Assert.False(ReferenceEquals(visibleContent, visibleContentAfter), "可见行内容应被重建");
            Assert.True(ReferenceEquals(neighborContent, GetCell(dg, 6, 1).content), "相邻行不应被波及");

            // 可见行文本已更新
            var texts = GetMainGrid(dg).GetVisualDescendants().OfType<TextBlock>()
                .Select(t => t.Text).Where(t => t is not null).ToHashSet();
            Assert.Contains("行5已改", texts);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>虚拟化 × 批量：SetAllChecked 数据/镜像全量一致，可视行勾选即时、滚动后仍一致。</summary>
    [AvaloniaFact]
    public void Virtualization_SetAllChecked_Keeps_State_Consistent()
    {
        var (dg, rows, window) = MountGrid(RowCount);
        try
        {
            dg.SetAllChecked(true);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(RowCount, dg.SelectedItems!.Count);
            Assert.True(rows.All(r => r.IsSelected));
            Assert.True(GetRowCheckBox(dg, 0).IsChecked);

            // 滚动到尾部：新建行勾选同样为 true
            ScrollToRow(dg, RowCount - 50);
            Assert.True(GetRowCheckBox(dg, RowCount - 50).IsChecked);

            dg.SetAllChecked(false);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(dg.SelectedItems!);
            Assert.True(rows.All(r => !r.IsSelected));
            Assert.False(GetRowCheckBox(dg, RowCount - 50).IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>小表（< 阈值）走既有全量渲染：全部行实例化。</summary>
    [AvaloniaFact]
    public void Small_Table_Uses_Full_Render_Path()
    {
        var (dg, rows, window) = MountGrid(50);
        try
        {
            Assert.Equal(50, GetMaterializedRows(dg).Count);
            Assert.Equal(50 * 3, GetMainGrid(dg).Children.Count);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>非像素（Auto）行高无法精确计算可视窗口 → 禁用虚拟化，走全量渲染。</summary>
    [AvaloniaFact]
    public void Auto_Row_Height_Disables_Virtualization()
    {
        var (dg, rows, window) = MountGrid(200, autoRowHeight: true);
        try
        {
            // Auto 行高：每行内容自适应，窗口数学不成立 → 全部实例化
            Assert.Equal(200, GetMaterializedRows(dg).Count);
        }
        finally
        {
            window.Close();
        }
    }
}
