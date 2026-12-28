using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid 无障碍名称/行列信息与表头排序按钮键盘触发测试（M14）。
/// </summary>
[Collection("Avalonia")]
public class DataGridAccessibilityTests
{
    private static readonly FuncControlTemplate<DataGrid> Template = new FuncControlTemplate<DataGrid>((_, scope) =>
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

    private sealed class Row
    {
        public string Name { get; set; } = "";
        public int Qty { get; set; }
    }

    private sealed class RecordingCommand : ICommand
    {
        public int ExecuteCount { get; private set; }
        public object? LastParameter { get; private set; }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter)
        {
            ExecuteCount++;
            LastParameter = parameter;
        }
        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }
    }

    private static (DataGrid dg, Window window) Mount(bool sortable = false, ICommand? sortCommand = null)
    {
        var rows = new ObservableCollection<Row>
        {
            new() { Name = "苹果", Qty = 10 },
            new() { Name = "香蕉", Qty = 20 },
        };
        var dg = new DataGrid
        {
            Editable = false,
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel),
            ItemsSource = rows,
            Template = Template,
        };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name", IsSortable = sortable, SortCommand = sortCommand });
        dg.Columns.Add(new Column { Header = "数量", Binding = "Qty" });

        var window = new Window { Width = 640, Height = 420, Content = dg };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (dg, window);
    }

    private static Grid HeaderGrid(DataGrid dg)
        => dg.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "HeaderGrid");

    private static Grid MainGrid(DataGrid dg)
        => dg.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static Border Cell(DataGrid dg, int row, int col)
        => MainGrid(dg).Children.OfType<Border>().First(b => Grid.GetRow(b) == row && Grid.GetColumn(b) == col);

    private static void PressKey(Control target, Key key)
    {
        target.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            Source = target,
        });
        target.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyUpEvent,
            Key = key,
            Source = target,
        });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Automation_Name_And_Cell_RowColumn_Metadata()
    {
        var (dg, window) = Mount();
        try
        {
            Assert.Equal("数据表格", AutomationProperties.GetName(dg));

            var firstCell = Cell(dg, 0, 0);
            Assert.Equal("名称：苹果", AutomationProperties.GetName(firstCell));
            Assert.Equal("第 1 行，第 1 列", AutomationProperties.GetHelpText(firstCell));

            var secondCell = Cell(dg, 1, 1);
            Assert.Equal("数量：20", AutomationProperties.GetName(secondCell));
            Assert.Equal("第 2 行，第 2 列", AutomationProperties.GetHelpText(secondCell));

            var headerCellGrid = HeaderGrid(dg).Children.OfType<Border>().First().Child as Grid;
            Assert.NotNull(headerCellGrid);
            Assert.Equal("名称", AutomationProperties.GetName(headerCellGrid!));
            Assert.Equal("第 1 列", AutomationProperties.GetHelpText(headerCellGrid!));
        }
        finally { window.Close(); }

        var explicitNameGrid = new DataGrid();
        AutomationProperties.SetName(explicitNameGrid, "订单表格");
        var explicitWindow = new Window { Width = 400, Height = 300, Content = explicitNameGrid };
        explicitWindow.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.Equal("订单表格", AutomationProperties.GetName(explicitNameGrid));
        }
        finally { explicitWindow.Close(); }
    }

    [AvaloniaFact]
    public void Header_Sort_Buttons_Expose_Names_And_Activate_By_Keyboard()
    {
        var command = new RecordingCommand();
        var (dg, window) = Mount(sortable: true, sortCommand: command);
        try
        {
            var buttons = HeaderGrid(dg).GetVisualDescendants().OfType<Button>()
                .Where(b => b.Classes.Contains("SortButton"))
                .ToList();
            Assert.Equal(2, buttons.Count);

            var ascending = buttons.First(b => AutomationProperties.GetName(b) == "名称 升序排序");
            var descending = buttons.First(b => AutomationProperties.GetName(b) == "名称 降序排序");
            Assert.Equal("按升序排序", AutomationProperties.GetHelpText(ascending));
            Assert.Equal("按降序排序", AutomationProperties.GetHelpText(descending));
            Assert.True(ascending.Focusable);
            Assert.True(ascending.IsTabStop);

            Assert.True(ascending.Focus(), "测试前置：排序按钮应能获得焦点");
            PressKey(ascending, Key.Enter);
            Assert.Equal(1, command.ExecuteCount);
            var param = Assert.IsType<SortCommandParameter>(command.LastParameter);
            Assert.Equal(SortDirection.Ascending, param.Direction);
            Assert.Same(dg.Columns![0], param.Column);

            Assert.True(descending.Focus());
            PressKey(descending, Key.Space);
            Assert.Equal(2, command.ExecuteCount);
            var downParam = Assert.IsType<SortCommandParameter>(command.LastParameter);
            Assert.Equal(SortDirection.Descending, downParam.Direction);
        }
        finally { window.Close(); }
    }
}
