using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// 展开/折叠图标与文字间距回归（2026-09-04）。
/// 需求：图标与文字"挨得太近"——最小左右间距进主题（Av.Double.Tree.Icon.LeftSpacing/RightSpacing），
/// 列宽较大时右侧适度放宽。实现：Tree.IconSpacingLeft/Right 属性 + 图标/占位统一槽位宽与间距。
/// 真实主题挂载，按图标右缘→文字左缘的实际像素间距断言。
/// </summary>
[Collection("Avalonia")]
public class TreeIconSpacingTests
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

    private static (Tree tree, Window window) Mount(double nameColWidth)
    {
        var tree = new Tree { ItemsSource = Items, MinWidth = 400, MinHeight = 200 };
        tree.Columns!.Add(new Column { Header = "名称", Binding = "Name", Width = new GridLength(nameColWidth, GridUnitType.Pixel) });
        tree.Columns.Add(new Column { Header = "描述", Binding = "Name", Width = GridLength.Star });

        var window = new Window { Width = 800, Height = 600, Content = tree };
        TreeTestTheme.Attach(window);
        return (tree, window);
    }

    /// <summary>取第 rowIndex 行树列（列 0）的（图标右缘, 文字左缘）；无图标返回 null。</summary>
    private static (double iconRight, double textLeft)? IconTextEdge(Tree tree, int rowIndex)
    {
        var mainGrid = tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");
        foreach (var child in mainGrid.Children)
        {
            if (Grid.GetRow(child) != rowIndex || Grid.GetColumn(child) != 0 || child is not Border b) continue;
            var root = b.Child!;
            var icon = root.GetVisualDescendants().OfType<Button>().FirstOrDefault();
            var text = root.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault();
            if (text == null) return null;
            if (icon != null) return (icon.Bounds.Right, text.Bounds.Left);
            return null;
        }
        return null;
    }

    private static double TextLeft(Tree tree, int rowIndex)
    {
        var mainGrid = tree.GetVisualDescendants().OfType<Grid>().First(g => g.Name == "MainGrid");
        foreach (var child in mainGrid.Children)
        {
            if (Grid.GetRow(child) != rowIndex || Grid.GetColumn(child) != 0 || child is not Border b) continue;
            var text = b.Child!.GetVisualDescendants().OfType<TextBlock>().First();
            return text.Bounds.Left;
        }
        throw new Xunit.Sdk.XunitException($"找不到第 {rowIndex} 行树列文本");
    }

    [AvaloniaFact]
    public void Icon_Text_Gap_Meets_Theme_Minimum()
    {
        var (tree, window) = Mount(200);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // 主题令牌生效到属性（Tree.Base 经 DynamicResource 引用 Av.Double.Tree.Icon.*）
            Assert.Equal(4, tree.TreeIconSpacingLeft);
            Assert.Equal(8, tree.TreeIconSpacingRight);

            var edge = IconTextEdge(tree, 1 /* C1，有子节点 → 有图标 */);
            Assert.NotNull(edge);
            double gap = edge!.Value.textLeft - edge.Value.iconRight;
            Assert.True(gap >= 7.5, $"图标→文字间距小于主题最小值：gap={gap:F2}px（期望 ≥8px）");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Leaf_Row_Text_Aligns_With_Icon_Row_Same_Level()
    {
        var (tree, window) = Mount(200);
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // 平铺顺序：R1(0)→C1(1,有子节点→图标)→GC1(2)→C2(3,叶子→占位)→R2(4)。
            // C1 与 C2 同 level1：文字左缘应一致
            double c1 = TextLeft(tree, 1);
            double c2 = TextLeft(tree, 3);
            Assert.True(Math.Abs(c1 - c2) <= 1, $"同层叶子/图标行文字未对齐：C1={c1:F2}px, C2={c2:F2}px");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Wider_Column_Adds_More_Right_Breathing_Room()
    {
        var (treeNarrow, windowNarrow) = Mount(200);
        var (treeWide, windowWide) = Mount(520);
        try
        {
            windowNarrow.Show();
            windowWide.Show();
            Dispatcher.UIThread.RunJobs();

            var narrow = IconTextEdge(treeNarrow, 1)!.Value;
            var wide = IconTextEdge(treeWide, 1)!.Value;
            double gapNarrow = narrow.textLeft - narrow.iconRight;
            double gapWide = wide.textLeft - wide.iconRight;

            Assert.True(gapWide > gapNarrow + 4,
                $"宽列未增加呼吸空间：200px 列 gap={gapNarrow:F2}px, 520px 列 gap={gapWide:F2}px");
        }
        finally
        {
            windowNarrow.Close();
            windowWide.Close();
        }
    }
}
