using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// 用户反馈回归（2026-09-05）：多选（MultiShell + AvSelectTable 面板）真实鼠标勾选第二个复选框时弹层被关闭。
/// 桥接层（RaiseItemCheckStatusChanged）测试全绿但用户实测异常 → 走真实输入管线复现（MouseDown/Up 命中测试 +
/// 路由），与 Av.Breadcrumb 回归测试同一手法。
/// </summary>
public class MultiSelectClickRegressionTests
{
    /// <summary>行勾选框 = 最近带 Grid.Row 的 Border 祖先的 CheckBox（行 Border 直挂数据行号）；
    /// 排除表头全选框（其绝对 Y 落在表头带内）。</summary>
    private static int RowIndexOf(CheckBox box)
    {
        var current = box.GetVisualParent();
        while (current != null)
        {
            if (current is Border { } b && Grid.GetRow(b) >= 0) return Grid.GetRow(b);
            current = current.GetVisualParent();
        }
        return -1;
    }

    private static Point CenterOf(Control c, Window w) =>
        c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value;

    private static void RealClick(Window w, Point p)
    {
        w.MouseMove(p, RawInputModifiers.None);
        w.MouseDown(p, MouseButton.Left, RawInputModifiers.None);
        w.MouseUp(p, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static CheckBox RowBoxOf(Window window, int row)
    {
        var boxes = window.GetVisualDescendants().OfType<CheckBox>().ToList();
        double headerBottom = boxes.Count == 0 ? 0 : boxes.Min(b => CenterOf(b, window).Y) + 20;
        TestHost.WaitUntil(
            () => window.GetVisualDescendants().OfType<CheckBox>().Any(b =>
                RowIndexOf(b) == row && b.Bounds.Width > 0 && CenterOf(b, window).Y > headerBottom),
            $"第 {row} 行勾选框未渲染（表头带之上视为表头全选框）");
        return window.GetVisualDescendants().OfType<CheckBox>().First(b =>
            RowIndexOf(b) == row && CenterOf(b, window).Y > headerBottom);
    }

    [AvaloniaFact]
    public void Multi_Second_Real_Check_Click_Keeps_DropDown_Open()
    {
        var rows = Material.Samples();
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

            // 诊断：记录勾选上报序列与外壳事件
            var reports = new System.Collections.Generic.List<string>();
            grid.ItemCheckStatusChanged += (_, e) =>
                reports.Add($"report:{((Material)e.RowData!).Code}:{(e.IsChecked ? "T" : "F")}");
            int shellChanged = 0;
            select.SelectionChanged += (_, _) => shellChanged++;

            // 第一次真实点击行 0 勾选框：应勾选且弹层保持打开
            var box0 = RowBoxOf(window, 0);
            RealClick(window, CenterOf(box0, window));
            Assert.True(select.IsDropDownOpen && rows[0].IsSelected && select.SelectedItems!.Contains(rows[0]),
                $"第一次点击后状态异常：Open={select.IsDropDownOpen} IsSelected0={rows[0].IsSelected} " +
                $"shell.Count={select.SelectedItems!.Count} shellChanged={shellChanged} seq=[{string.Join(" | ", reports)}]");

            // 第二次真实点击行 1 勾选框：应追加勾选且弹层保持打开（用户反馈：此处弹层被关闭）
            reports.Clear();
            var box1 = RowBoxOf(window, 1);
            RealClick(window, CenterOf(box1, window));
            Assert.True(select.IsDropDownOpen && rows[1].IsSelected && select.SelectedItems!.Contains(rows[1]),
                $"第二次点击后状态异常：Open={select.IsDropDownOpen} IsSelected1={rows[1].IsSelected} " +
                $"shell.Count={select.SelectedItems!.Count} shellChanged={shellChanged} seq=[{string.Join(" | ", reports)}]");

            // 第三次取消勾选行 0：弹层仍保持打开
            reports.Clear();
            RealClick(window, CenterOf(box0, window));
            Assert.True(select.IsDropDownOpen && !rows[0].IsSelected && !select.SelectedItems!.Contains(rows[0]),
                $"第三次点击（取消）后状态异常：Open={select.IsDropDownOpen} IsSelected0={rows[0].IsSelected} " +
                $"shell.Count={select.SelectedItems!.Count} shellChanged={shellChanged} seq=[{string.Join(" | ", reports)}]");
        }
        finally { window.Close(); }
    }
}
