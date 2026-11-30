using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// 渲染属性实时生效 + SelectionColumn 组件托管回归测试。
/// 背景（2026-09-04）：DataGrid 表头/表体是手写 Grid 布局，此前渲染相关属性
/// （BodyRowHeight/字号/颜色/IsMultiple/Editable/CanUserReorderColumns 等）均无属性变更订阅，
/// demo 里切换均不实时生效；SelectionColumn 在 IsMultiple=false 时残留为普通"列1"占位列。
/// 修复：渲染属性 → 合并重渲染（行高轻量更新行定义）；IsMultiple → 增删/恢复 SelectionColumn。
/// 规格：以代码行为准（Av.DataGrid/DataGrid.cs: static ctor / ApplySelectionColumnPolicy）。
/// </summary>
[Collection("Avalonia")]
public class DataGridLiveUpdateTests
{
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

    /// <summary>挂载 DataGrid（3 行数据 + 名称/备注 2 个数据列），触发 OnApplyTemplate。</summary>
    private static (DataGrid dg, ObservableCollection<TestRow> rows, Window window) Mount(
        bool isMultiple = false,
        SelectionColumn? declaredSelection = null)
    {
        var rows = new ObservableCollection<TestRow>
        {
            new() { Name = "张三" },
            new() { Name = "李四" },
            new() { Name = "王五" }
        };

        var dg = new DataGrid
        {
            IsMultiple = isMultiple,
            ItemsSource = rows
        };
        if (declaredSelection != null)
        {
            dg.Columns!.Add(declaredSelection);
        }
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
        throw new Xunit.Sdk.XunitException($"找不到 ({row},{col}) 单元格");
    }

    private static TextBlock FindHeaderTextBlock(DataGrid dg, string header)
    {
        var headerGrid = GetHeaderGrid(dg);
        foreach (var tb in headerGrid.GetVisualDescendants().OfType<TextBlock>())
        {
            if (tb.Text == header) return tb;
        }
        throw new Xunit.Sdk.XunitException($"找不到表头 TextBlock: {header}");
    }

    // ---------- A：渲染属性变化实时生效 ----------

    [AvaloniaFact]
    public void IsMultiple_Toggle_Inserts_Then_Removes_SelectionColumn()
    {
        var (dg, rows, window) = Mount();
        try
        {
            // 初始 IsMultiple=false：不残留 SelectionColumn 占位列
            Assert.Empty(dg.Columns!.OfType<SelectionColumn>());

            dg.IsMultiple = true;
            Dispatcher.UIThread.RunJobs();
            Assert.IsType<SelectionColumn>(dg.Columns![0]);
            Assert.Equal(3, dg.Columns!.Count); // 多选列 + 2 数据列

            dg.IsMultiple = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(dg.Columns!.OfType<SelectionColumn>());
            Assert.Equal(2, dg.Columns!.Count);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Toggle_Keeps_Declared_SelectionColumn_With_Custom_Config()
    {
        // 模拟 demo：XAML 声明 SelectionColumn（自定义 BindingPath/Width），初始 IsMultiple=false
        var declared = new SelectionColumn { Width = new GridLength(48, GridUnitType.Pixel), BindingPath = "SelectedFlag" };
        var (dg, rows, window) = Mount(declaredSelection: declared);
        try
        {
            Assert.Empty(dg.Columns!.OfType<SelectionColumn>());

            dg.IsMultiple = true;
            Dispatcher.UIThread.RunJobs();
            var restored = Assert.IsType<SelectionColumn>(dg.Columns![0]);
            Assert.Same(declared, restored); // 恢复的是原实例，自定义配置不丢失
            Assert.Equal("SelectedFlag", restored.BindingPath);
            Assert.Equal(48, restored.Width!.Value.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BodyRowHeight_Change_Updates_RowDefinitions_Without_Rebuilding_Rows()
    {
        var (dg, rows, window) = Mount();
        try
        {
            var (border0, _) = GetCell(dg, 0, 0);
            Assert.Equal(36, GetMainGrid(dg).RowDefinitions[0].Height.Value);

            dg.BodyRowHeight = new GridLength(60, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(60, GetMainGrid(dg).RowDefinitions[0].Height.Value);
            Assert.Equal(60, GetMainGrid(dg).RowDefinitions[2].Height.Value);
            // 轻量路径：行内容不重建（border 实例一致）
            var (border0After, _) = GetCell(dg, 0, 0);
            Assert.Same(border0, border0After);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void HeaderRowHeight_Change_Updates_Header_Definition()
    {
        var (dg, rows, window) = Mount();
        try
        {
            dg.HeaderRowHeight = new GridLength(52, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(52, GetHeaderGrid(dg).RowDefinitions[0].Height.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void HeaderFontSize_And_Foreground_Change_Refresh_Header()
    {
        var (dg, rows, window) = Mount();
        try
        {
            var nameTb = FindHeaderTextBlock(dg, "名称");
            Assert.Equal(14, nameTb.FontSize);

            dg.HeaderFontSize = 20;
            var newColor = new SolidColorBrush(Color.Parse("#FF0000"));
            dg.HeaderForeground = newColor;
            Dispatcher.UIThread.RunJobs();

            nameTb = FindHeaderTextBlock(dg, "名称");
            Assert.Equal(20, nameTb.FontSize);
            Assert.Equal(newColor.Color, ((SolidColorBrush)nameTb.Foreground!).Color);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BodyFontSize_And_Foreground_Change_Refresh_Cells()
    {
        var (dg, rows, window) = Mount();
        try
        {
            dg.BodyFontSize = 18;
            var newColor = new SolidColorBrush(Color.Parse("#0000FF"));
            dg.BodyForeground = newColor;
            Dispatcher.UIThread.RunJobs();

            var (_, content) = GetCell(dg, 1, 0);
            // 默认只读单元格 = SelectableTextBlock（IsTextSelectable 默认 true，文本可选中复制），仍是 TextBlock 派生
            var tb = Assert.IsAssignableFrom<TextBlock>(content);
            Assert.IsType<Avalonia.Controls.SelectableTextBlock>(content);
            Assert.Equal(18, tb.FontSize);
            Assert.Equal(newColor.Color, ((SolidColorBrush)tb.Foreground!).Color);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BodyRowHeight_Star_Defaults_To_Auto_Definition()
    {
        var (dg, rows, window) = Mount();
        try
        {
            dg.BodyRowHeight = new GridLength(1, GridUnitType.Auto);
            Dispatcher.UIThread.RunJobs();
            Assert.True(GetMainGrid(dg).RowDefinitions[0].Height.IsAuto);
        }
        finally
        {
            window.Close();
        }
    }

    // ---------- B：SelectionColumn 宽度治理 + Columns 动态增删 ----------

    [AvaloniaFact]
    public void Declared_SelectionColumn_Without_Width_Falls_Back_To_SelectionColumnWidth()
    {
        // XAML 里 <cols:SelectionColumn/> 不写 Width：BaseColumn 默认 1*，应回退为 SelectionColumnWidth（40）
        var declared = new SelectionColumn(); // Width 默认 Star
        var (dg, rows, window) = Mount(isMultiple: true, declaredSelection: declared);
        try
        {
            var headerDef = GetHeaderGrid(dg).ColumnDefinitions[0];
            Assert.Equal(GridUnitType.Pixel, headerDef.Width.GridUnitType);
            Assert.Equal(40, headerDef.Width.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SelectionColumnWidth_Change_Updates_Rendered_Column()
    {
        var declared = new SelectionColumn(); // 不设宽 → 回退 SelectionColumnWidth
        var (dg, rows, window) = Mount(isMultiple: true, declaredSelection: declared);
        try
        {
            dg.SelectionColumnWidth = new GridLength(48, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(48, GetHeaderGrid(dg).ColumnDefinitions[0].Width.Value);
            Assert.Equal(48, GetMainGrid(dg).ColumnDefinitions[0].Width.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Column_Added_At_Runtime_Refreshes_Header_And_Body()
    {
        var (dg, rows, window) = Mount();
        try
        {
            Assert.Equal(2, GetHeaderGrid(dg).ColumnDefinitions.Count);

            dg.Columns!.Add(new Column { Header = "年龄", Binding = "Age" });
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(3, GetHeaderGrid(dg).ColumnDefinitions.Count);
            var (border, _) = GetCell(dg, 0, 2); // 新增列单元格已渲染
            Assert.NotNull(border);
            var nameTb = FindHeaderTextBlock(dg, "年龄");
            Assert.NotNull(nameTb);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void IsMultiple_False_Clears_SelectionMirror()
    {
        var (dg, rows, window) = Mount(isMultiple: true);
        try
        {
            dg.SetAllChecked(true);
            Assert.Equal(3, dg.SelectedItems!.Count);
            Assert.All(rows, r => Assert.True(r.IsSelected));

            dg.IsMultiple = false;
            Dispatcher.UIThread.RunJobs();

            Assert.Empty(dg.SelectedItems!);
            // 多选关只清镜像，数据勾选状态保留（重开多选时按数据真相恢复）
            Assert.True(rows[0].IsSelected);
        }
        finally
        {
            window.Close();
        }
    }
}
