using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using AvNumberInput = Av.NumberInput.Controls.AvNumberInput;
using SelectControl = Av.Select.Select;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// 单元格填充契约回归测试（2026-09-04）。
/// 事实：DataGrid 宿主把整个 cell 高交给编辑控件（盒子随行高 34→58 撑满，宿主职责已尽）；
/// 内容组件的外壳是否跟随取决于其模板对容器高度的响应能力。
/// - AvTextBox（默认编辑控件）：模板 LayoutRoot 为 *,Auto，宿主解除固定高度 token 后外壳随行高增长（56px@行高60）。✔ 已修复
/// - Av.Select（自定义编辑模板）：原 Select.States.axaml 用下拉项高度 token（Av.Double.Select.Item.Height=32）
///   给 PART_MainBorder 同时设 Height+MinHeight+MaxHeight，把外壳锁死 32px、禁止增长；
///   移除 Height/MaxHeight（仅留 MinHeight）后外壳随行高增长（58px@行高60）。✔ 已修复
/// - AvNumberInput（自定义编辑模板）：:size-md 伪类默认锁定 Height=34，宿主 GetEditControl
///   在自定义 EditTemplate 分支解除固定高度（Height=NaN）后外壳随行高增长。✔ 已修复
/// 参考：项目记忆 datagrid-cell-fill-contract。
/// </summary>
[Collection("Avalonia")]
public class DataGridCellFillProbeTests
{
    private readonly ITestOutputHelper _output;
    public DataGridCellFillProbeTests(ITestOutputHelper output) => _output = output;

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

    /// <summary>回归锚（绿）：默认编辑控件 AvTextBox 外壳随行高增长（宿主解除固定高度后，*,Auto 模板弹性生效）。</summary>
    [AvaloniaFact]
    public void AvTextBox_Edit_Shell_Height_Follows_RowHeight()
    {
        var rows = new ObservableCollection<Row>
        {
            new() { Name = "张三", Dep = "研发部" },
            new() { Name = "李四", Dep = "产品部" }
        };

        var dg = new DataGrid
        {
            ItemsSource = rows,
            CurrentEditingRow = 0,
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel)
        };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });

        dg.Template = Template;
        var window = new Window { Width = 800, Height = 600, Content = dg };
        window.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.TextBox/Themes/Generic.axaml")));
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            double at36 = MeasureShell(window, "AvTextBox", new GridLength(36, GridUnitType.Pixel),
                c => c.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Root"));
            double at60 = MeasureShell(window, "AvTextBox", new GridLength(60, GridUnitType.Pixel),
                c => c.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Root"));

            Assert.True(at60 > at36 + 10, $"AvTextBox 外壳未随行高增长：@36={at36:F1}px, @60={at60:F1}px");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>回归锚（绿）：自定义编辑模板为 av:Select 时外壳随行高增长（移除 Height/MaxHeight 锁死后弹性生效）。</summary>
    [AvaloniaFact]
    public void Select_Edit_Shell_Height_Follows_RowHeight()
    {
        var rows = new ObservableCollection<Row>
        {
            new() { Name = "张三", Dep = "研发部" },
            new() { Name = "李四", Dep = "产品部" }
        };

        var depCol = new Column
        {
            Header = "部门",
            Binding = "Dep",
            EditTemplate = new FuncDataTemplate<Row>((_, _) => new SelectControl(), true)
        };

        var dg = new DataGrid
        {
            ItemsSource = rows,
            CurrentEditingRow = 0,
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel)
        };
        dg.Columns!.Add(depCol);
        dg.Columns.Add(new Column { Header = "名称", Binding = "Name" });

        dg.Template = Template;
        var window = new Window { Width = 800, Height = 600, Content = dg };
        window.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.Select/Themes/Generic.axaml")));
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            double at36 = MeasureShell(window, "Select", new GridLength(36, GridUnitType.Pixel),
                c => c.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_MainBorder"));
            double at60 = MeasureShell(window, "Select", new GridLength(60, GridUnitType.Pixel),
                c => c.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_MainBorder"));

            Assert.True(at60 > at36 + 10, $"Av.Select 外壳未随行高增长：@36={at36:F1}px, @60={at60:F1}px");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>回归锚（绿）：自定义编辑模板为 AvNumberInput 时外壳随行高增长（宿主解除 :size-* 固定高度后弹性生效）。</summary>
    [AvaloniaFact]
    public void NumberInput_Edit_Shell_Height_Follows_RowHeight()
    {
        var rows = new ObservableCollection<Row>
        {
            new() { Name = "张三", Dep = "研发部" },
            new() { Name = "李四", Dep = "产品部" }
        };

        var ageCol = new Column
        {
            Header = "年龄",
            Binding = "Dep",
            EditTemplate = new FuncDataTemplate<Row>((_, _) => new AvNumberInput(), true)
        };

        var dg = new DataGrid
        {
            ItemsSource = rows,
            CurrentEditingRow = 0,
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel)
        };
        dg.Columns!.Add(ageCol);
        dg.Columns.Add(new Column { Header = "名称", Binding = "Name" });

        dg.Template = Template;
        var window = new Window { Width = 800, Height = 600, Content = dg };
        // AvNumberInput 内部 PART_TextBox 是 AvTextBox，需同时加载 Av.TextBox 与 Av.NumberInput 主题
        window.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.TextBox/Themes/Generic.axaml")));
        window.Styles.Add((IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.NumberInput/Themes/Generic.axaml")));
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            double at36 = MeasureShell(window, "NumberInput", new GridLength(36, GridUnitType.Pixel),
                c => c.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Root"));
            double at60 = MeasureShell(window, "NumberInput", new GridLength(60, GridUnitType.Pixel),
                c => c.GetVisualDescendants().OfType<Border>().First(b => b.Name == "PART_Root"));

            Assert.True(at60 > at36 + 10, $"AvNumberInput 外壳未随行高增长：@36={at36:F1}px, @60={at60:F1}px");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>设置指定行高后测量第 0 行编辑控件视觉外壳高度。</summary>
    private double MeasureShell(Window window, string label, GridLength rowHeight, Func<Control, Border> shellFinder)
    {
        var dg = Assert.IsType<DataGrid>(window.Content);
        dg.BodyRowHeight = rowHeight;
        Dispatcher.UIThread.RunJobs();

        var mainGrid = GetMainGrid(dg);
        foreach (var child in mainGrid.Children)
        {
            if (Grid.GetRow(child) != 0 || child is not Border cellBorder) continue;
            var content = cellBorder.Child;
            double shell = shellFinder(content!).Bounds.Height;
            _output.WriteLine($"[{label}] Row={mainGrid.RowDefinitions[0].Height.Value:F1}px cell={cellBorder.Bounds.Height:F1}px 控件盒子={content!.Bounds.Height:F1}px 外壳={shell:F1}px");
            return shell;
        }
        throw new Xunit.Sdk.XunitException("找不到第 0 行单元格");
    }
}
