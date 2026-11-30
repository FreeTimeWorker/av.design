using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Tree 表头行高/表体行高实时生效回归（2026-09-04）。
/// demo（TreeDemoView）把表头/表体行高滑杆经 VM 映射到 Tree.HeaderRowHeight/BodyRowHeight。
/// 根因（已修复）：Tree 原无任何渲染属性变更订阅，行高锁死在渲染时写入的固定值
/// （表体 border.Height / 表头 HeaderGrid 显式 Height）→ 属性变化后视觉完全不动。
/// 修复：静态 ctor 注册 HeaderRowHeight/BodyRowHeight → 轻量改写 RowDefinition 高度；
/// 模板 HeaderGrid 不再锁显式 Height；行高改由行定义承载。
/// 规格以代码行为准；真实主题挂载验证。
/// </summary>
[Collection("Avalonia")]
public class TreeRowHeightLiveUpdateTests
{
    public sealed class Item
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = "";
        public bool IsSelected { get; set; }
    }

    private static readonly List<Item> Items = new()
    {
        new() { Id = 1, ParentId = null, Name = "R1" },
        new() { Id = 2, ParentId = 1, Name = "C1" },
        new() { Id = 3, ParentId = 1, Name = "C2" },
        new() { Id = 4, ParentId = 2, Name = "GC1" },
        new() { Id = 5, ParentId = null, Name = "R2" },
    };

    private static (Tree tree, Window window) Mount()
    {
        var tree = new Tree
        {
            ItemsSource = Items,
            RenderHeader = true,
            HeaderRowHeight = new GridLength(40, GridUnitType.Pixel),
            BodyRowHeight = new GridLength(36, GridUnitType.Pixel),
            MinWidth = 400,
            MinHeight = 200
        };
        tree.Columns!.Add(new SelectionColumn { Width = new GridLength(32, GridUnitType.Pixel) });
        tree.Columns.Add(new Column { Header = "名称", Binding = "Name", Width = new GridLength(180, GridUnitType.Pixel) });
        tree.Columns.Add(new Column { Header = "描述", Binding = "Name", Width = GridLength.Star });

        var window = new Window { Width = 800, Height = 600, Content = tree };
        TreeTestTheme.Attach(window);
        return (tree, window);
    }

    private static Grid HeaderGrid(Tree tree)
        => tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "HeaderGrid");

    private static Grid MainGrid(Tree tree)
        => tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    /// <summary>回归锚（绿）：表头行高 40→80 时 HeaderGrid 视觉高度同步增长。</summary>
    [AvaloniaFact]
    public void HeaderRowHeight_Change_Resizes_Visible_Header()
    {
        var (tree, window) = Mount();
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            double at40 = HeaderGrid(tree).Bounds.Height;

            tree.HeaderRowHeight = new GridLength(80, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            double at80 = HeaderGrid(tree).Bounds.Height;

            Assert.True(at80 > at40 + 10, $"Tree 表头行高未实时生效：40→{at40:F1}px, 80→{at80:F1}px");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>回归锚（绿）：表体行高 36→60 时第 0 行视觉高度同步增长（轻量路径，行定义改写）。</summary>
    [AvaloniaFact]
    public void BodyRowHeight_Change_Resizes_Visible_Rows()
    {
        var (tree, window) = Mount();
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            double Row0Height()
            {
                var mainGrid = MainGrid(tree);
                foreach (var child in mainGrid.Children)
                {
                    if (Grid.GetRow(child) == 0 && child is Border b)
                        return b.Bounds.Height;
                }
                throw new Xunit.Sdk.XunitException("找不到第 0 行单元格");
            }

            double at36 = Row0Height();
            tree.BodyRowHeight = new GridLength(60, GridUnitType.Pixel);
            Dispatcher.UIThread.RunJobs();
            double at60 = Row0Height();

            Assert.True(at60 > at36 + 10, $"Tree 表体行高未实时生效：36→{at36:F1}px, 60→{at60:F1}px");
        }
        finally
        {
            window.Close();
        }
    }
}
