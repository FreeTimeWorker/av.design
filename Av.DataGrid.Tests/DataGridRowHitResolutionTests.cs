using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// 行命中解析回归（2026-09-19，用户反馈）：
/// 勾选任意一行的复选框时，<b>首行会被连带切换</b>。
/// 根因：<c>MainGrid_PointerPressed</c> 原来取"命中元素最近的 Border 祖先"反推行/列号，而复选框自身模板里的 Border
/// 不带行列号（Grid.Row/Column 默认 0）→ 被解析成 (行0, 勾选列)，于是每次点击都会额外切换首行。
/// 修复：只认直挂 MainGrid 的单元格 Border（<c>FindCellBorder</c>）。
/// 规格：Av.DataGrid/DataGrid.cs MainGrid_PointerPressed / FindCellBorder。
/// </summary>
[Collection("Avalonia")]
public class DataGridRowHitResolutionTests
{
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

    private sealed class Row
    {
        public string Name { get; set; } = "";
        public bool IsSelected { get; set; }
    }

    private static (DataGrid dg, ObservableCollection<Row> rows, Window window) Mount(int count = 4)
    {
        var rows = new ObservableCollection<Row>();
        for (int i = 0; i < count; i++) rows.Add(new Row { Name = $"行{i}" });

        var dg = new DataGrid
        {
            IsMultiple = true,
            Editable = false,
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel),
            // 表体底色显式给白色：真实应用里由主题键 Av.Brush.DataGrid.Body.Background 提供（亮色 = #FFFFFF），
            // 测试工程只挂 FluentTheme 拿不到该键。不给的话底色兜底成 Transparent，就复现不出
            // "只读文本铺一层不透明底盖住行高亮"（底色为透明时铺不铺都一样）。
            BodyBackground = Avalonia.Media.Brushes.White,
            SelectedRowBackground = Avalonia.Media.Brushes.LightBlue,
            ItemsSource = rows,
            Template = Template,
        };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });

        var window = new Window { Width = 700, Height = 500, Content = dg };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        // SelectionColumn 由 IsMultiple 托管、延迟一帧插入
        for (int i = 0; i < 20 && !dg.Columns!.OfType<SelectionColumn>().Any(); i++) Dispatcher.UIThread.RunJobs();
        return (dg, rows, window);
    }

    private static Grid GetMainGrid(DataGrid dg)
        => dg.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static Border Cell(DataGrid dg, int row, int col)
        => GetMainGrid(dg).Children.OfType<Border>()
            .First(b => Grid.GetRow(b) == row && Grid.GetColumn(b) == col);

    private static CheckBox RowCheckBox(DataGrid dg, int row)
        => Assert.IsType<CheckBox>(Cell(dg, row, SelectionColIndex).Child);

    private static void RealClick(Window window, Control target)
    {
        var center = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseMove(center, RawInputModifiers.None);
        window.MouseDown(center, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(center, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>用户反馈回归：真实点击第 1 / 第 2 行的复选框，只应切换被点的那一行（首行不受影响）。</summary>
    [AvaloniaFact]
    public void Real_CheckBox_Click_Toggles_Only_Clicked_Row()
    {
        var (dg, rows, window) = Mount();
        try
        {
            var seq = new List<string>();
            dg.ItemCheckStatusChanged += (_, e) => seq.Add($"{(e.RowData as Row)?.Name}:{(e.IsChecked ? "T" : "F")}");
            var box = RowCheckBox(dg, 1);
            RealClick(window, box);
            Assert.True(rows[1].IsSelected,
                $"被点击的第 1 行应勾选（单击应恰好切换一次）| seq=[{string.Join(" | ", seq)}] box={box.IsChecked}");
            Assert.False(rows[0].IsSelected, "第 0 行不应被连带勾选（命中解析误判成首行勾选列）");
            Assert.True(RowCheckBox(dg, 1).IsChecked, "第 1 行勾选框可视态应勾选");
            Assert.False(RowCheckBox(dg, 0).IsChecked, "第 0 行勾选框可视态不应变化");

            RealClick(window, RowCheckBox(dg, 2));
            Assert.True(rows[2].IsSelected, "被点击的第 2 行应勾选");
            Assert.False(rows[0].IsSelected, "第 0 行不应被连带切换");
            Assert.False(RowCheckBox(dg, 0).IsChecked, "第 0 行勾选框可视态不应变化");
        }
        finally { window.Close(); }
    }

    /// <summary>点击勾选列的空白处（未命中勾选框）仍应切换该行勾选（原有"点单元格即勾选"能力不能丢）。</summary>
    [AvaloniaFact]
    public void Real_Click_On_Selection_Cell_Blank_Area_Toggles_Row()
    {
        var (dg, rows, window) = Mount();
        try
        {
            var cell = Cell(dg, 2, SelectionColIndex);
            var point = cell.TranslatePoint(new Point(2, cell.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point, RawInputModifiers.None);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.True(rows[2].IsSelected, "点击勾选列空白处应勾选该行");
            Assert.False(rows[0].IsSelected, "不应连带影响首行");
        }
        finally { window.Close(); }
    }

    /// <summary>只读单元格文本不得铺不透明底：否则选中行高亮被文本块整块盖住（"文字带白底"用户反馈）。</summary>
    [AvaloniaFact]
    public void ReadOnly_Text_Does_Not_Cover_Row_Highlight()
    {
        var (dg, rows, window) = Mount();
        try
        {
            // 点第 1 行数据格 → 行高亮
            RealClick(window, Cell(dg, 1, 1));
            Assert.Equal(1, dg.CurrentEditingRow);
            Assert.Equal(Avalonia.Media.Brushes.LightBlue.Color,
                Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(Cell(dg, 1, 1).Background).Color);

            var text = Assert.IsAssignableFrom<SelectableTextBlock>(Cell(dg, 1, 1).Child);
            Assert.False(
                text.Background is Avalonia.Media.ISolidColorBrush { Color.A: 255 },
                "只读文本背景必须透明，否则会盖住单元格的行高亮底色" +
                $"（行底色 = 选中行底色 LightBlue，实际文本背景 = {text.Background}）");
        }
        finally { window.Close(); }
    }
}
