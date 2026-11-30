using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// 用户反馈回归（2026-09-19）：多选下勾选任意一行的复选框，第一行（首行）的勾选态也被连带切换
/// （"选中其他复选框后再选一个 → 首行取消；再选一个 → 首行又选中"）。走真实鼠标管线复现。
/// 根因两处，均在 Av.DataGrid（详见 DataGrid/DataGrid.cs 的 FindCellBorder / IsInsideCheckBox 注释）：
/// ① 命中解析取"最近 Border 祖先"→ 复选框模板 Border 默认 (0,0) 被当成首行勾选列；
/// ② 命中勾选框时按下路径与 CheckBox 自身切换各切一次（双击切换 = 点不动），①掩盖了②。
/// </summary>
public class MultiSelectCheckboxCrossRowTests
{
    private static readonly string[] Names = { "尿素", "氯化钾", "复合肥", "磷酸一铵", "有机肥" };

    private static List<Material> MakeRows()
        => Names.Select((n, i) => new Material { Code = $"M-{i + 1:D3}", Name = n, Category = "氮肥" }).ToList();

    private static Point CenterOf(Control c, Window w) =>
        c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value;

    private static void RealClick(Window w, Point p)
    {
        w.MouseMove(p, RawInputModifiers.None);
        w.MouseDown(p, MouseButton.Left, RawInputModifiers.None);
        w.MouseUp(p, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>行号 = 最近的"直挂 MainGrid 的单元格 Border"上的 Grid.Row（与生产解析口径一致；
    /// 表头全选框挂在另一个 Grid 上，因此解析不到行号而被排除）。</summary>
    private static int RowIndexOf(CheckBox box)
    {
        for (Visual? current = box.GetVisualParent(); current != null; current = current.GetVisualParent())
        {
            if (current is Border b && b.GetVisualParent() is Grid g && g.Name == "MainGrid") return Grid.GetRow(b);
        }
        return -1;
    }

    private static CheckBox RowBox(Window window, int row)
        => window.GetVisualDescendants().OfType<CheckBox>().First(b => RowIndexOf(b) == row);

    private static string Dump(List<Material> rows, Window window)
    {
        var visual = window.GetVisualDescendants().OfType<CheckBox>()
            .Where(b => RowIndexOf(b) >= 0)
            .ToDictionary(b => RowIndexOf(b), b => b.IsChecked == true);
        return string.Join(" | ", rows.Select((r, i) =>
            $"[{i}]{r.Name}: data={(r.IsSelected ? "T" : "F")} visual={(visual.TryGetValue(i, out var v) ? (v ? "T" : "F") : "?")}"));
    }

    [AvaloniaFact]
    public void Checking_Another_Row_Does_Not_Toggle_First_Row()
    {
        var rows = MakeRows();
        var panel = new AvSelectTable { ItemsSource = rows, IsMultiple = true };
        var select = new SelectShell { DropDownContent = panel, IsMultiSelect = true, Width = 300 };
        var window = TestHost.Mount(select, 900, 700);
        try
        {
            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            var grid = TestHost.DataGridOf(window);
            TestHost.WaitUntil(() => grid.Columns!.OfType<SelectionColumn>().Any(),
                "多选打开后 DataGrid 应自动托管 SelectionColumn");

            RealClick(window, CenterOf(RowBox(window, 1), window));
            Assert.True(rows[1].IsSelected, $"点击第 1 行勾选框后该行未勾选：{Dump(rows, window)}");
            Assert.False(rows[0].IsSelected,
                $"勾选第 1 行不应影响第 0 行（首行被连带切换）：{Dump(rows, window)}");

            RealClick(window, CenterOf(RowBox(window, 2), window));
            Assert.True(rows[2].IsSelected, $"第 2 行应勾选：{Dump(rows, window)}");
            Assert.False(rows[0].IsSelected,
                $"勾选第 2 行不应影响第 0 行（首行被连带切换）：{Dump(rows, window)}");

            // 取消勾选仍应只影响被点行，且可视态与数据一致
            RealClick(window, CenterOf(RowBox(window, 1), window));
            Assert.False(rows[1].IsSelected, $"再点第 1 行应取消勾选：{Dump(rows, window)}");
            Assert.True(rows[2].IsSelected, $"第 2 行应保持勾选：{Dump(rows, window)}");
            Assert.False(RowBox(window, 0).IsChecked == true, "第 0 行勾选框可视态不应变化");
            Assert.True(RowBox(window, 2).IsChecked == true, "第 2 行勾选框可视态应与数据一致");
        }
        finally { window.Close(); }
    }
}
