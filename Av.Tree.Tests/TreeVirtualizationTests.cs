using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Av.Tree 行虚拟化（G0.2）回归测试（对齐 Av.DataGrid G0.1 方案）。
/// 策略：平铺节点数 ≥ 阈值（80）且 BodyRowHeight 为像素时，行内容只实例化
/// 「可视窗口 + 上下溢出缓冲」，滚动时增量回收/补进（Border 行池复用）。
/// 行号 = _flattenedNodes 平铺索引，行 Border 恒挂真实行号 → 点击/勾选映射天然兼容。
/// </summary>
[Collection("Avalonia")]
public class TreeVirtualizationTests
{
    private const int RowCount = 1000;
    private const int SelectionColIndex = 0;

    public sealed class Item
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Name { get; set; } = "";
        public bool IsSelected { get; set; }
    }

    /// <summary>扁平树：1000 个根节点（无层级），平铺行号 = Items 索引，行号映射可预测。</summary>
    private static (Tree tree, List<Item> items, Window window) Mount(int count, bool autoRowHeight = false)
    {
        var items = new List<Item>();
        for (int i = 0; i < count; i++)
        {
            items.Add(new Item { Id = i, ParentId = null, Name = $"行{i}" });
        }

        var tree = new Tree
        {
            ItemsSource = items,
            IsMultiple = true,
            RenderHeader = true,
            BodyRowHeight = autoRowHeight
                ? new GridLength(1, GridUnitType.Auto)
                : new GridLength(36, GridUnitType.Pixel),
            MinWidth = 400,
            MinHeight = 200
        };
        tree.Columns!.Add(new SelectionColumn { Width = new GridLength(32, GridUnitType.Pixel) });
        tree.Columns.Add(new Column { Header = "名称", Binding = "Name", Width = new GridLength(180, GridUnitType.Pixel) });
        tree.Columns.Add(new Column { Header = "描述", Binding = "Name", Width = GridLength.Star });

        var window = new Window { Width = 800, Height = 600, Content = tree };
        TreeTestTheme.Attach(window);
        return (tree, items, window);
    }

    private static Grid MainGrid(Tree tree)
        => tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");

    private static ScrollViewer ScrollViewer(Tree tree)
        => tree.GetVisualDescendants().OfType<ScrollViewer>().First();

    private static HashSet<int> MaterializedRows(Tree tree)
        => MainGrid(tree).Children.OfType<Border>().Select(Grid.GetRow).ToHashSet();

    private static CheckBox RowCheckBox(Tree tree, int row)
    {
        foreach (var child in MainGrid(tree).Children)
        {
            if (Grid.GetRow(child) == row && Grid.GetColumn(child) == SelectionColIndex && child is Border { Child: CheckBox cb })
            {
                return cb;
            }
        }
        throw new Xunit.Sdk.XunitException($"行 {row} 的勾选控件未实例化（在虚拟窗口之外？）");
    }

    private static void ScrollToRow(Tree tree, int row)
    {
        ScrollViewer(tree).Offset = new Vector(0, row * 36.0);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>大平铺树只实例化可视窗口；行定义全量撑起滚动 Extent。</summary>
    [AvaloniaFact]
    public void Virtualization_Instantiates_Only_Visible_Window()
    {
        var (tree, _, window) = Mount(RowCount);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var rows = MaterializedRows(tree);
            Assert.True(rows.Count < 60, $"可视窗口应远小于总行数：实例化 {rows.Count} 行 / 总 {RowCount}");
            Assert.True(rows.Count * 10 < RowCount, $"实例化行数 {rows.Count} 疑似退化全量渲染");
            Assert.Equal(RowCount, MainGrid(tree).RowDefinitions.Count);
            Assert.Equal(3, MainGrid(tree).Children.Count / rows.Count); // 每行 3 格
            Assert.Contains(0, rows);
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>滚动：窗口移动、旧行回收、新行绑定对应数据；回滚后回收。</summary>
    [AvaloniaFact]
    public void Virtualization_Scroll_Moves_Window_And_Binds_Correct_Data()
    {
        var (tree, items, window) = Mount(RowCount);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            items[900].Name = "目标行900";
            ScrollToRow(tree, 400);
            var rows400 = MaterializedRows(tree);
            Assert.Contains(400, rows400);
            Assert.DoesNotContain(0, rows400);
            Assert.DoesNotContain(900, rows400);

            ScrollToRow(tree, 900);
            var rows900 = MaterializedRows(tree);
            Assert.Contains(900, rows900);
            Assert.DoesNotContain(400, rows900);
            var texts = MainGrid(tree).GetVisualDescendants().OfType<TextBlock>()
                .Select(t => t.Text).Where(t => t is not null).ToHashSet();
            Assert.Contains("目标行900", texts);

            ScrollToRow(tree, 0);
            Assert.Contains(0, MaterializedRows(tree));
            Assert.DoesNotContain(900, MaterializedRows(tree));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>程序化选择（数据层节点状态）后滚动：新建行的勾选初值来自 TreeNode.IsSelected。</summary>
    [AvaloniaFact]
    public void Virtualization_Programmatic_Selection_Survives_Scroll()
    {
        var (tree, items, window) = Mount(RowCount);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // 可视行立即勾选（定向刷新路径）
            tree.SelectDataItem(items[3]);
            Dispatcher.UIThread.RunJobs();
            Assert.True(RowCheckBox(tree, 3).IsChecked);

            // 不可见行程序化选择 → 滚动后新建行勾选 = true；取消后滚动回来 = false
            tree.SelectDataItem(items[900]);
            Dispatcher.UIThread.RunJobs();
            ScrollToRow(tree, 900);
            Assert.True(RowCheckBox(tree, 900).IsChecked, "虚拟化新建行勾选应来自 TreeNode.IsSelected");

            tree.SelectDataItem(items[900], false);
            Dispatcher.UIThread.RunJobs();
            ScrollToRow(tree, 900);
            Assert.False(RowCheckBox(tree, 900).IsChecked, "取消选择后滚动回来应显示未勾选");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>ItemsSource 整体替换跨过虚拟化阈值（大 → 小 / 小 → 大）时正确切换渲染路径。</summary>
    [AvaloniaFact]
    public void ItemsSource_Switch_Crosses_Threshold_Switches_Path()
    {
        var (tree, _, window) = Mount(RowCount);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.True(MaterializedRows(tree).Count * 10 < RowCount, "大表应走虚拟化路径");

            // 降到阈值以下（30 行）→ 全量渲染
            var small = Enumerable.Range(0, 30).Select(i => new Item { Id = i, ParentId = null, Name = $"小{i}" }).ToList();
            tree.ItemsSource = small;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(30, MaterializedRows(tree).Count);
            Assert.Equal(30 * 3, MainGrid(tree).Children.Count);

            // 再升回大表 → 虚拟化窗口恢复
            tree.ItemsSource = Enumerable.Range(0, RowCount).Select(i => new Item { Id = i, ParentId = null, Name = $"行{i}" }).ToList();
            Dispatcher.UIThread.RunJobs();
            Assert.True(MaterializedRows(tree).Count * 10 < RowCount, "回大表应重新启用虚拟化");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>小树（< 阈值）走既有全量渲染。</summary>
    [AvaloniaFact]
    public void Small_Tree_Uses_Full_Render_Path()
    {
        var (tree, _, window) = Mount(50);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(50, MaterializedRows(tree).Count);
            Assert.Equal(50 * 3, MainGrid(tree).Children.Count);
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
        var (tree, _, window) = Mount(200, autoRowHeight: true);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(200, MaterializedRows(tree).Count);
        }
        finally
        {
            window.Close();
        }
    }
}
