using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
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
/// 只读文本可复制：**模板列**同样默认可选中（2026-09-13，用户诉求：
/// "第一列可以复制，第二列开始无法选中无法复制……非可编辑表格默认一定要可选择复制"）。
/// 根因：<c>ReadOnlyTemplate</c> 直接渲染模板内容，模板里写的是普通 <see cref="TextBlock"/>，
/// 没有选择能力——默认只读单元格（无模板）走 SelectableTextBlock，所以只有它列可复制。
/// 契约：<c>IsTextSelectable</c>（默认 true）对**模板内容里的纯文本 TextBlock** 一并生效，
/// 升级为 <see cref="SelectableTextBlock"/>（Text 绑定与本地属性/样式类都带过去）；
/// <c>IsTextSelectable=false</c> 时保持模板原样。非文本内容（Button/AvTag 等）与模板里
/// 自带的 SelectableTextBlock 不受影响；可编辑表格里"点一下就进编辑"的单元格也不改（避免抢编辑交互）。
/// </summary>
[Collection("Avalonia")]
public class DataGridTemplateTextCopyTests
{
    private sealed class Row : INotifyPropertyChanged
    {
        private string? _dep;
        private string? _name;
        public string? Name { get => _name; set { _name = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name))); } }
        public string? Dep { get => _dep; set { _dep = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Dep))); } }
        public int Age { get; set; } = 42;
        public string? Note { get; set; } = "备注";
        public event PropertyChangedEventHandler? PropertyChanged;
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

    private static Border CellBorder(DataGrid dg, int row, int col)
        => GetMainGrid(dg).Children.OfType<Border>().First(b => Grid.GetRow(b) == row && Grid.GetColumn(b) == col);

    /// <summary>三列普通列 + 追加列，全部在挂载前声明（列集在 Show 后变更会与渲染时序打架）。</summary>
    private static (DataGrid Grid, Window Window, ObservableCollection<Row> Rows) Mount(
        bool textSelectable = true, IEnumerable<BaseColumn>? extraColumns = null, bool editable = false)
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
        dg.Columns!.Add(new Column { Header = "备注", Binding = "Note" });
        if (extraColumns != null)
            foreach (var col in extraColumns) dg.Columns!.Add(col);

        var window = new Window { Width = 600, Height = 300, Content = dg };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (dg, window, rows);
    }

    /// <summary>真实指针拖选：在单元格内从左侧拖到右侧（headless 命中链）。</summary>
    private static void DragAcross(Window window, Border border)
    {
        double y = border.Bounds.Height / 2;
        var left = border.TranslatePoint(new Point(2, y), window)!.Value;
        var right = border.TranslatePoint(new Point(System.Math.Max(border.Bounds.Width - 2, 4), y), window)!.Value;
        window.MouseDown(left, MouseButton.Left);
        window.MouseMove(new Point((left.X + right.X) / 2, y), RawInputModifiers.LeftMouseButton);
        window.MouseMove(right, RawInputModifiers.LeftMouseButton);
        window.MouseUp(right, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Plain_Columns_After_First_Are_Drag_Selectable()
    {
        var (dg, window, _) = Mount();
        try
        {
            // 无模板的普通列（第 1 列之后同样）都必须可拖选
            for (int col = 0; col < 3; col++)
            {
                var cell = CellBorder(dg, 0, col).GetVisualDescendants().OfType<SelectableTextBlock>().Single();
                DragAcross(window, CellBorder(dg, 0, col));
                Assert.True(cell.SelectedText.Length > 0, $"第 {col + 1} 列普通只读单元格应可拖选");
            }
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Column_Plain_TextBlock_Is_Drag_Selectable_By_Default()
    {
        var templateCol = new Column
        {
            Header = "部门模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((row, _) => new TextBlock { Text = row.Dep }),
        };
        var (dg, window, _) = Mount(extraColumns: new BaseColumn[] { templateCol });
        try
        {
            var border = CellBorder(dg, 0, 3);
            var selectable = border.GetVisualDescendants().OfType<SelectableTextBlock>().FirstOrDefault();
            Assert.NotNull(selectable);
            Assert.Equal("研发部", selectable!.Text);

            DragAcross(window, border);
            Assert.True(selectable.SelectedText.Length > 0,
                $"模板列的只读文本也应可拖选，实际 SelectionStart={selectable.SelectionStart} SelectionEnd={selectable.SelectionEnd}");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Column_Upgrade_Keeps_Live_Binding_And_Local_Props()
    {
        var templateCol = new Column
        {
            Header = "部门模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((_, _) =>
            {
                // 文本嵌在 Border 里：列对齐作用在模板根上，内部 TextBlock 的本地对齐应原样保留
                var tb = new TextBlock { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center };
                tb.Classes.Add("probe");
                tb.Bind(TextBlock.TextProperty, new Binding(nameof(Row.Dep)));
                return new Border { Child = tb };
            }),
        };
        var (dg, window, rows) = Mount(extraColumns: new BaseColumn[] { templateCol });
        try
        {
            var selectable = CellBorder(dg, 0, 3).GetVisualDescendants().OfType<SelectableTextBlock>().First();
            Assert.Equal("研发部", selectable.Text);
            // 本地对齐/样式类随升级带过去
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Center, selectable.HorizontalAlignment);
            Assert.Contains("probe", selectable.Classes);

            // 升级后仍跟随数据项更新（不是一次性快照）
            rows[0].Dep = "产品部";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("产品部", selectable.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Column_Converted_Binding_Is_Copyable()
    {
        // 演示页/业务页常见写法：<TextBlock Text="{Binding Age}"/>（数字→文本由绑定转换器完成）
        var templateCol = new Column
        {
            Header = "年龄模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((_, _) =>
            {
                var tb = new TextBlock();
                tb.Bind(TextBlock.TextProperty, new Binding(nameof(Row.Age)));
                return tb;
            }),
        };
        var (dg, window, _) = Mount(extraColumns: new BaseColumn[] { templateCol });
        try
        {
            var border = CellBorder(dg, 0, 3);
            var selectable = Assert.IsType<SelectableTextBlock>(border.Child);
            Assert.Equal("42", selectable.Text);

            DragAcross(window, border);
            Assert.True(selectable.SelectedText.Length > 0, "转换后的模板文本同样可拖选复制");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Column_Click_Still_Selects_Row_And_Invokes_RowClickCommand()
    {
        // 升级后的 SelectableTextBlock 会把按下标记为已处理——行点击/选中/RowClickCommand 不能因此静默失效
        var templateCol = new Column
        {
            Header = "部门模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((row, _) => new TextBlock { Text = row.Dep }),
        };
        var (dg, window, rows) = Mount(extraColumns: new BaseColumn[] { templateCol });
        try
        {
            object? clicked = null;
            dg.RowClickCommand = new ProbeCommand(p => clicked = p);

            var border = CellBorder(dg, 1, 3);
            var center = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.NotNull(clicked);
            Assert.Same(rows[1], Assert.Single(dg.SelectedItems!));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Root_TextBlock_Still_Receives_Column_Alignment()
    {
        var templateCol = new Column
        {
            Header = "部门模板",
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            ReadOnlyTemplate = new FuncDataTemplate<Row>((row, _) => new TextBlock { Text = row.Dep }),
        };
        var (dg, window, _) = Mount(extraColumns: new BaseColumn[] { templateCol });
        try
        {
            // 模板根就是文本时，升级后仍按列对齐摆放（与升级前的 TextBlock 行为一致）
            var selectable = Assert.IsType<SelectableTextBlock>(CellBorder(dg, 0, 3).Child);
            Assert.Equal(Avalonia.Layout.HorizontalAlignment.Right, selectable.HorizontalAlignment);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_Column_Multiple_TextBlocks_All_Upgraded()
    {
        var templateCol = new Column
        {
            Header = "复合模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((row, _) =>
            {
                var panel = new StackPanel();
                panel.Children.Add(new TextBlock { Text = row.Name });
                panel.Children.Add(new TextBlock { Text = row.Dep });
                return panel;
            }),
        };
        var (dg, window, _) = Mount(extraColumns: new BaseColumn[] { templateCol });
        try
        {
            var texts = CellBorder(dg, 0, 3).GetVisualDescendants().OfType<SelectableTextBlock>()
                .Select(t => t.Text).ToList();
            Assert.Equal(new[] { "张三", "研发部" }, texts);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Template_NonText_Content_Is_Left_Alone()
    {
        var buttonCol = new Column
        {
            Header = "操作",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((_, _) => new Button { Content = "操作" }),
        };
        var ownSelectableCol = new Column
        {
            Header = "自带选择",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((_, _) => new SelectableTextBlock { Text = "已选" }),
        };
        var (dg, window, _) = Mount(extraColumns: new BaseColumn[] { buttonCol, ownSelectableCol });
        try
        {
            Assert.IsType<Button>(CellBorder(dg, 0, 3).Child);
            // 模板自带 SelectableTextBlock：不重复包裹，仍是原实例
            var own = Assert.IsType<SelectableTextBlock>(CellBorder(dg, 0, 4).Child);
            Assert.Equal("已选", own.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void IsTextSelectable_False_Keeps_Template_Content_Untouched()
    {
        var templateCol = new Column
        {
            Header = "部门模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((_, _) => new TextBlock { Text = "研发部" }),
        };
        var (dg, window, _) = Mount(textSelectable: false, extraColumns: new BaseColumn[] { templateCol });
        try
        {
            Assert.IsType<TextBlock>(CellBorder(dg, 0, 3).Child);
            Assert.Empty(CellBorder(dg, 0, 3).GetVisualDescendants().OfType<SelectableTextBlock>());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Editable_Grid_Clickable_Template_Cell_Still_Enters_Edit()
    {
        // 可编辑表格里"点一下就进编辑"的模板单元格不加选择能力，避免抢编辑交互
        var templateCol = new Column
        {
            Header = "部门模板",
            ReadOnlyTemplate = new FuncDataTemplate<Row>((_, _) => new TextBlock { Text = "研发部" }),
        };
        var (dg, window, _) = Mount(editable: true, extraColumns: new BaseColumn[] { templateCol });
        try
        {
            var border = CellBorder(dg, 0, 3);
            Assert.Empty(border.GetVisualDescendants().OfType<SelectableTextBlock>());

            var center = border.TranslatePoint(new Point(border.Bounds.Width / 2, border.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, dg.CurrentEditingRow); // 仍然进入该行编辑态
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class ProbeCommand : System.Windows.Input.ICommand
    {
        private readonly System.Action<object?> _execute;
        public ProbeCommand(System.Action<object?> execute) => _execute = execute;
        public event System.EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
    }
}
