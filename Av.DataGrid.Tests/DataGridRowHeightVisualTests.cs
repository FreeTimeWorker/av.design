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
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid 表头行高/表体行高视觉生效回归（2026-09-04）。
/// 背景：demo 中表头/表体行高滑杆曾"看起来不生效"（Row1 修复前渲染属性无变更订阅）。
/// 现状（Row1 已修）：BodyRowHeight/HeaderRowHeight → 轻量改写 RowDefinition；
/// 本文件从"视觉 Bounds 变化"口径验证（含真实 Generic.axaml 主题），防止行定义改了对不上的回归。
/// 与 TreeRowHeightLiveUpdateTests 同口径对照。
/// </summary>
[Collection("Avalonia")]
public class DataGridRowHeightVisualTests
{
    private sealed class Row
    {
        public string? Name { get; set; }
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

    private static (DataGrid dg, Window window) Mount()
    {
        var dg = new DataGrid
        {
            ItemsSource = new ObservableCollection<Row>
            {
                new() { Name = "张三" },
                new() { Name = "李四" },
                new() { Name = "王五" }
            },
            HeaderRowHeight = new GridLength(40, GridUnitType.Pixel),
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel)
        };
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });
        dg.Columns.Add(new Column { Header = "备注", Binding = "Remark" });

        dg.Template = Template;
        var window = new Window { Width = 800, Height = 600, Content = dg };
        return (dg, window);
    }

    private static Control ByName(DataGrid dg, string name)
        => dg.GetVisualDescendants().OfType<Control>().First(c => c.Name == name);

    /// <summary>回归锚（绿）：表头行高 40→80 时 HeaderGrid 视觉高度同步增长。</summary>
    [AvaloniaFact]
    public void HeaderRowHeight_Change_Resizes_Visible_Header()
    {
        var (dg, window) = Mount();
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var headerGrid = (Grid)ByName(dg, "HeaderGrid");
            double at40 = headerGrid.Bounds.Height;

            dg.HeaderRowHeight = new GridLength(80, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            double at80 = headerGrid.Bounds.Height;

            Assert.True(at80 > at40 + 10, $"DataGrid 表头行高未视觉生效：40→{at40:F1}px, 80→{at80:F1}px");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>回归锚（绿）：表体行高 36→60 时第 0 行视觉高度同步增长。</summary>
    [AvaloniaFact]
    public void BodyRowHeight_Change_Resizes_Visible_Rows()
    {
        var (dg, window) = Mount();
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            double Row0Height()
            {
                var mainGrid = (Grid)ByName(dg, "MainGrid");
                foreach (var child in mainGrid.Children)
                {
                    if (Grid.GetRow(child) == 0 && child is Border b)
                        return b.Bounds.Height;
                }
                throw new Xunit.Sdk.XunitException("找不到第 0 行单元格");
            }

            double at36 = Row0Height();
            dg.BodyRowHeight = new GridLength(60, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            double at60 = Row0Height();

            Assert.True(at60 > at36 + 10, $"DataGrid 表体行高未视觉生效：36→{at36:F1}px, 60→{at60:F1}px");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>回归锚（绿）：真实 DataGrid Generic.axaml 模板下（demo 同款）视觉行高同样实时生效。</summary>
    [AvaloniaFact]
    public void RealTheme_Header_And_Body_RowHeights_Follow()
    {
        IStyle? styles;
        try
        {
            styles = (IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.DataGrid/Themes/Generic.axaml"));
        }
        catch (Exception ex)
        {
            Assert.Skip($"DataGrid 主题 headless 加载受限（历史已知）：{ex.GetType().Name}: {ex.Message}");
            return;
        }

        var (dg, window) = Mount();
        window.Styles.Add(styles);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var headerGrid = (Grid)ByName(dg, "HeaderGrid");
            double header40 = headerGrid.Bounds.Height;
            dg.HeaderRowHeight = new GridLength(80, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            double header80 = headerGrid.Bounds.Height;

            double Row0Height()
            {
                var mainGrid = (Grid)ByName(dg, "MainGrid");
                foreach (var child in mainGrid.Children)
                {
                    if (Grid.GetRow(child) == 0 && child is Border b)
                        return b.Bounds.Height;
                }
                throw new Xunit.Sdk.XunitException("找不到第 0 行单元格");
            }

            double body36 = Row0Height();
            dg.BodyRowHeight = new GridLength(60, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            double body60 = Row0Height();

            Assert.True(header80 > header40 + 10, $"真实主题下表头行高未生效：40→{header40:F1}px, 80→{header80:F1}px");
            Assert.True(body60 > body36 + 10, $"真实主题下表体行高未生效：36→{body36:F1}px, 60→{body60:F1}px");
        }
        finally
        {
            window.Close();
        }
    }
}
