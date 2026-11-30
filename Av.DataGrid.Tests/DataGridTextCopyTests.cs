using System.Collections.ObjectModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// 只读单元格文本可选中/复制回归（2026-09-12，用户诉求："不可编辑时文字没法复制，很多场合很不方便"）。
/// 契约：
/// 1. <c>Editable=false</c> / 非编辑行 / 列只读 的默认单元格用 <see cref="SelectableTextBlock"/>（可拖选 + Ctrl+C）；
///    <c>IsTextSelectable=false</c> 可退回普通 TextBlock。
/// 2. 只读表里点单元格**不重建该行**——重建会换掉 SelectableTextBlock 实例，用户刚拖出的选择立刻丢失。
/// 3. 只读单元格的按下被 SelectableTextBlock 标记为已处理，DataGrid 仍须收到（handledEventsToo）
///    否则行点击/选中/RowClickCommand 在只读表里静默失效。
/// 注：DataGrid 官方主题在 headless 下应用即抛 InvalidCastException（double→GridLength，见项目记忆），
/// 故模板走程序化 FuncControlTemplate（与 DataGridCellFillProbeTests 同款）。
/// </summary>
[Collection("Avalonia")]
public class DataGridTextCopyTests
{
    private sealed class Row
    {
        public string? Name { get; set; }
        public string? Dep { get; set; }
    }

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

    private static Grid GetMainGrid(DataGrid dg)
        => dg.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static (DataGrid Grid, Window Window, ObservableCollection<Row> Rows) Mount(bool editable, bool textSelectable = true)
    {
        var rows = new ObservableCollection<Row>
        {
            new() { Name = "张三", Dep = "研发部" },
            new() { Name = "李四", Dep = "产品部" },
        };

        var dg = new DataGrid
        {
            ItemsSource = rows,
            Editable = editable,
            IsTextSelectable = textSelectable,
            SelectedRowBackground = Brushes.LightBlue,
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel),
            Template = Template,
        };
        dg.Columns!.Add(new Column { Header = "姓名", Binding = "Name" });
        dg.Columns!.Add(new Column { Header = "部门", Binding = "Dep" });

        var window = new Window { Width = 600, Height = 300, Content = dg };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (dg, window, rows);
    }

    private static SelectableTextBlock CellText(DataGrid dg, int row, string text)
        => GetMainGrid(dg).GetVisualDescendants().OfType<SelectableTextBlock>()
            .First(t => t.Text == text && Grid.GetRow(t.GetVisualAncestors().OfType<Border>().First()) == row);

    private static Border CellBorder(Control content)
        => content.GetVisualAncestors().OfType<Border>().First();

    [AvaloniaFact]
    public void ReadOnly_Cells_Use_SelectableTextBlock_By_Default()
    {
        var (dg, window, _) = Mount(editable: false);
        try
        {
            var texts = GetMainGrid(dg).GetVisualDescendants().OfType<SelectableTextBlock>().ToList();
            Assert.Equal(4, texts.Count); // 2 行 × 2 列
            Assert.Contains(texts, t => t.Text == "张三");
            Assert.DoesNotContain(GetMainGrid(dg).GetVisualDescendants().OfType<TextBlock>(),
                t => t is not SelectableTextBlock && t.Text == "张三");

            var cell = CellText(dg, 0, "张三");
            cell.Focus();
            Dispatcher.UIThread.RunJobs();
            cell.SelectAll();

            // 复制链路：选中文本 + CanCopy（Ctrl+C 的执行条件）
            Assert.Equal("张三", cell.SelectedText);
            Assert.True(cell.CanCopy, "只读单元格文本应可用于复制");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void IsTextSelectable_False_Falls_Back_To_Plain_TextBlock()
    {
        var (dg, window, _) = Mount(editable: false, textSelectable: false);
        try
        {
            Assert.Empty(GetMainGrid(dg).GetVisualDescendants().OfType<SelectableTextBlock>());
            Assert.Contains(GetMainGrid(dg).GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "张三");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ReadOnly_Text_Can_Be_Selected_By_Real_Drag()
    {
        var (dg, window, _) = Mount(editable: false);
        try
        {
            var cell = CellText(dg, 0, "研发部");
            var border = CellBorder(cell);
            var topLeft = border.TranslatePoint(new Point(2, border.Bounds.Height / 2), window)!.Value;
            var bottomRight = border.TranslatePoint(
                new Point(System.Math.Max(border.Bounds.Width - 2, 4), border.Bounds.Height / 2), window)!.Value;

            // 真实指针拖选（headless 命中链）：按下 → 拖动 → 抬起
            window.MouseDown(topLeft, MouseButton.Left);
            window.MouseMove(new Point((topLeft.X + bottomRight.X) / 2, topLeft.Y), RawInputModifiers.LeftMouseButton);
            window.MouseMove(bottomRight, RawInputModifiers.LeftMouseButton);
            window.MouseUp(bottomRight, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(cell.SelectedText.Length > 0,
                $"拖选后应有选中文本，实际 SelectionStart={cell.SelectionStart} SelectionEnd={cell.SelectionEnd}");
            Assert.True(cell.CanCopy);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clicking_ReadOnly_Cell_Keeps_Cell_Instance_And_Selection()
    {
        var (dg, window, rows) = Mount(editable: false);
        try
        {
            var cell = CellText(dg, 0, "张三");
            cell.Focus();
            Dispatcher.UIThread.RunJobs();
            cell.SelectAll();
            var selectedBefore = cell.SelectedText;

            var center = CellBorder(cell).TranslatePoint(
                new Point(CellBorder(cell).Bounds.Width / 2, CellBorder(cell).Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            // 单元格内容实例未被重建（选择不丢）
            Assert.Same(cell, CellText(dg, 0, "张三"));
            Assert.Equal(selectedBefore, cell.SelectedText);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clicking_ReadOnly_Cell_Still_Selects_Row_And_Paints_Highlight()
    {
        var (dg, window, rows) = Mount(editable: false);
        try
        {
            // 点第 2 行（李四）
            var cell = CellText(dg, 1, "李四");
            var border = CellBorder(cell);
            var center = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            // 行选中（单选）与选中底色仍生效（SelectableTextBlock 处理过 PointerPressed 也不丢行点击）
            Assert.NotNull(dg.SelectedItems);
            Assert.Same(rows[1], Assert.Single(dg.SelectedItems!));
            Assert.Equal(1, dg.CurrentEditingRow);
            Assert.Equal(Brushes.LightBlue.Color,
                Assert.IsAssignableFrom<ISolidColorBrush>(CellBorder(CellText(dg, 1, "李四")).Background).Color);
            // 上一行底色已还原
            Assert.NotEqual(Brushes.LightBlue.Color,
                Assert.IsAssignableFrom<ISolidColorBrush>(CellBorder(CellText(dg, 0, "张三")).Background).Color);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clicking_ReadOnly_Cell_Still_Invokes_RowClickCommand()
    {
        var (dg, window, _) = Mount(editable: false);
        try
        {
            object? clicked = null;
            dg.RowClickCommand = new RelayCommand(p => clicked = p);

            var cell = CellText(dg, 0, "张三");
            var border = CellBorder(cell);
            var center = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(clicked); // RowClickCommand 在只读表里仍然触发
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class RelayCommand : System.Windows.Input.ICommand
    {
        private readonly System.Action<object?> _execute;
        public RelayCommand(System.Action<object?> execute) => _execute = execute;
        public event System.EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
    }
}
