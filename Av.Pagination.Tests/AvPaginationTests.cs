using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Pagination.Controls;
using Av.Pagination.Enums;
using Av.Pagination.Events;
using Av.Pagination.Models;
using Xunit;

namespace Av.Pagination.Tests;

/// <summary>
/// Av.Pagination 逻辑测试（文档 §15 用例 1~12 / 14~15，不依赖模板）：
/// 属性默认值、派生量、页码钳制、页号窗口算法、事件与命令通道、开关属性、尺寸伪类。
/// </summary>
[Collection("Avalonia")]
public class AvPaginationTests
{
    private static List<PaginationEntry> Window(int total, int pageSize, int pageIndex, int maxVisible)
    {
        var pg = new AvPagination { TotalCount = total, PageSize = pageSize, MaxVisiblePages = maxVisible };
        pg.PageIndex = pageIndex;
        return pg.VisiblePages.ToList();
    }

    private static string Render(IEnumerable<PaginationEntry> entries)
        => string.Join(' ', entries.Select(e => e.IsEllipsis ? "…" : e.PageIndex.ToString()));

    #region 默认值与派生量

    [AvaloniaFact]
    public void Defaults_Match_Document()
    {
        var pg = new AvPagination();

        Assert.Equal(0, pg.TotalCount);
        Assert.Equal(10, pg.PageSize);
        Assert.Equal(1, pg.PageIndex);
        Assert.Equal(7, pg.MaxVisiblePages);
        Assert.True(pg.ShowTotal);
        Assert.True(pg.ShowSizeChanger);
        Assert.False(pg.ShowQuickJumper);
        Assert.False(pg.IsDisabled);
        Assert.Equal(PaginationSize.MD, pg.Size);
        Assert.Null(pg.PageChangedCommand);
        Assert.Equal(new[] { 10, 20, 50, 100 }, pg.PageSizeOptions);
    }

    [AvaloniaFact]
    public void PageSizeOptions_Are_Per_Instance()
    {
        var a = new AvPagination();
        var b = new AvPagination();

        a.PageSizeOptions.Add(200); // 不得串扰到 b（默认值曾是共享静态实例）
        Assert.DoesNotContain(200, b.PageSizeOptions);
    }

    [AvaloniaTheory]
    [InlineData(128, 10, 13)]
    [InlineData(0, 10, 0)]
    [InlineData(1, 10, 1)]
    [InlineData(10, 3, 4)]
    [InlineData(20, 10, 2)]
    public void PageCount_Is_Ceiling(int total, int pageSize, int expected)
    {
        var pg = new AvPagination { TotalCount = total, PageSize = pageSize };
        Assert.Equal(expected, pg.PageCount);
    }

    [AvaloniaFact]
    public void HasPrev_Next_Follow_PageIndex_Bounds()
    {
        var pg = new AvPagination { TotalCount = 30, PageSize = 10 };
        Assert.False(pg.HasPrevPage);
        Assert.True(pg.HasNextPage);

        pg.PageIndex = 2;
        Assert.True(pg.HasPrevPage);
        Assert.True(pg.HasNextPage);

        pg.PageIndex = 3;
        Assert.True(pg.HasPrevPage);
        Assert.False(pg.HasNextPage);
    }

    #endregion

    #region 钳制与容错

    [AvaloniaFact]
    public void PageIndex_Is_Clamped_Into_Range()
    {
        var pg = new AvPagination { TotalCount = 30, PageSize = 10 };

        pg.PageIndex = 0;
        Assert.Equal(1, pg.PageIndex);

        pg.PageIndex = -5;
        Assert.Equal(1, pg.PageIndex);

        pg.PageIndex = 99;
        Assert.Equal(3, pg.PageIndex); // 总 3 页
    }

    [AvaloniaFact]
    public void Empty_Data_Forces_First_Page()
    {
        var pg = new AvPagination { TotalCount = 0, PageSize = 10, PageIndex = 5 };
        Assert.Equal(1, pg.PageIndex);
        Assert.Equal(0, pg.PageCount);
        Assert.Empty(pg.VisiblePages);
    }

    [AvaloniaFact]
    public void Invalid_PageSize_Falls_Back_To_One()
    {
        var pg = new AvPagination { TotalCount = 5, PageSize = 0 };
        Assert.Equal(1, pg.PageSize); // 容错写回 1
        Assert.Equal(5, pg.PageCount);

        var pg2 = new AvPagination { TotalCount = 5, PageSize = -3 };
        Assert.Equal(1, pg2.PageSize);
        Assert.Equal(5, pg2.PageCount);
    }

    [AvaloniaFact]
    public void TotalCount_Shrink_Clamps_PageIndex_Without_Raising_Event()
    {
        var pg = new AvPagination { TotalCount = 100, PageSize = 10 };
        pg.PageIndex = 10;

        var raised = 0;
        pg.PageChanged += (_, _) => raised++;

        pg.TotalCount = 20; // 只剩 2 页 → 回钳到 2
        Assert.Equal(2, pg.PageIndex);
        Assert.Equal(0, raised); // §4.1：数据量变化不触发事件（避免回环）
    }

    #endregion

    #region 页号窗口算法（文档 §4.2）

    [AvaloniaFact]
    public void Window_Shows_All_Pages_When_Within_Max()
    {
        Assert.Equal("1 2 3 4 5", Render(Window(50, 10, 3, 7))); // 5 页 ≤ 7
    }

    [AvaloniaTheory]
    [InlineData(200, 10, 1, "1 2 3 4 … 20")]
    [InlineData(200, 10, 10, "1 … 9 10 11 … 20")]
    [InlineData(200, 10, 20, "1 … 17 18 19 20")]
    [InlineData(200, 10, 19, "1 … 17 18 19 20")]
    [InlineData(200, 10, 2, "1 2 3 4 … 20")]
    [InlineData(10, 10, 1, "1")]
    public void Window_Uses_Ellipsis_Beyond_Max(int total, int pageSize, int pageIndex, string expected)
    {
        Assert.Equal(expected, Render(Window(total, pageSize, pageIndex, 7)));
    }

    [AvaloniaTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(20)]
    public void Window_Always_Contains_First_Last_And_Current(int totalPages)
    {
        for (var page = 1; page <= totalPages; page++)
        {
            var entries = Window(totalPages * 10, 10, page, 7);
            var pages = entries.Where(e => !e.IsEllipsis).Select(e => e.PageIndex).ToList();

            Assert.Contains(1, pages);
            Assert.Contains(totalPages, pages);
            Assert.Contains(page, pages);
            Assert.True(entries.Count <= 7, $"窗口条目数 {entries.Count} 超上限：{Render(entries)}");

            // 省略号不重复出现
            var ellipsisRuns = string.Concat(entries.Select(e => e.IsEllipsis ? "E" : "P"));
            Assert.DoesNotContain("EE", ellipsisRuns);
        }
    }

    [AvaloniaFact]
    public void Window_Respects_MaxVisiblePages_Bounds()
    {
        // < 5 按下界 5 处理
        var pg = new AvPagination { TotalCount = 200, PageSize = 10, MaxVisiblePages = 3 };
        pg.PageIndex = 10;
        Assert.True(pg.VisiblePages.Count <= 5);

        // 上限放宽 → 窗口条目变多
        pg.MaxVisiblePages = 9;
        Assert.Equal(9, pg.VisiblePages.Count);
    }

    [AvaloniaFact]
    public void MaxVisiblePages_Change_Is_Applied_Without_Event()
    {
        var pg = new AvPagination { TotalCount = 200, PageSize = 10 };
        var raised = 0;
        pg.PageChanged += (_, _) => raised++;

        pg.MaxVisiblePages = 9;
        Assert.Equal(0, raised);
        Assert.Equal(8, pg.VisiblePages.Count); // 首页：1 + 2..6 + … + 20（无前导省略号）

        pg.PageIndex = 10;
        Assert.Equal(9, pg.VisiblePages.Count); // 中间页：1 + … + 8..12 + … + 20（窗口满员）
    }

    #endregion

    #region 事件与命令（文档 §5）

    [AvaloniaFact]
    public void PageIndex_Write_Raises_Event_With_Reason_Page()
    {
        var pg = new AvPagination { TotalCount = 100, PageSize = 10 };
        PaginationChangedEventArgs? captured = null;
        pg.PageChanged += (_, e) => captured = e;

        pg.PageIndex = 4;

        Assert.NotNull(captured);
        Assert.Equal(1, captured!.OldPageIndex);
        Assert.Equal(4, captured.NewPageIndex);
        Assert.Equal(PaginationChangeReason.Page, captured.Reason);
        Assert.Equal(10, captured.NewPageSize);
    }

    [AvaloniaFact]
    public void PageSize_Change_Raises_Event_With_Reason_PageSize()
    {
        var pg = new AvPagination { TotalCount = 100, PageSize = 10 };
        PaginationChangedEventArgs? captured = null;
        pg.PageChanged += (_, e) => captured = e;

        pg.PageSize = 20;

        Assert.NotNull(captured);
        Assert.Equal(PaginationChangeReason.PageSize, captured!.Reason);
        Assert.Equal(10, captured.OldPageSize);
        Assert.Equal(20, captured.NewPageSize);
        Assert.Equal(1, captured.NewPageIndex); // 页码保持
        Assert.Equal(5, pg.PageCount);
    }

    [AvaloniaFact]
    public void Same_Value_Writes_Do_Not_Raise()
    {
        var pg = new AvPagination { TotalCount = 100, PageSize = 10 };
        pg.PageIndex = 3;
        pg.PageSize = 20;

        var raised = 0;
        pg.PageChanged += (_, _) => raised++;

        pg.PageIndex = 3;
        pg.PageSize = 20;
        Assert.Equal(0, raised);

        // 越界回钳到当前值（20 条/页 → 5 页）：99 → 5 是真实变化，需触发
        pg.PageIndex = 99;
        Assert.Equal(1, raised);
        Assert.Equal(5, pg.PageIndex);
    }

    [AvaloniaFact]
    public void Command_Channel_Fires_With_Same_Args()
    {
        var pg = new AvPagination { TotalCount = 100, PageSize = 10 };
        var command = new CapturingCommand();
        pg.PageChangedCommand = command;

        pg.PageIndex = 2;

        Assert.Single(command.Executed);
        Assert.Equal(2, Assert.IsType<PaginationChangedEventArgs>(command.Executed[0]).NewPageIndex);
    }

    #endregion

    #region 伪类（文档 §8）

    [AvaloniaFact]
    public void PseudoClasses_Track_State()
    {
        var pg = new AvPagination { TotalCount = 30, PageSize = 10 };

        Assert.Contains(":first-page", pg.Classes);
        Assert.DoesNotContain(":last-page", pg.Classes);
        Assert.Contains(":size-md", pg.Classes);
        Assert.DoesNotContain(":disabled", pg.Classes);

        pg.PageIndex = 3;
        Assert.DoesNotContain(":first-page", pg.Classes);
        Assert.Contains(":last-page", pg.Classes);

        pg.Size = PaginationSize.LG;
        Assert.Contains(":size-lg", pg.Classes);
        Assert.DoesNotContain(":size-md", pg.Classes);

        pg.IsDisabled = true;
        Assert.Contains(":disabled", pg.Classes);

        pg.TotalCount = 0;
        Assert.Contains(":empty", pg.Classes);
    }

    #endregion

    private sealed class CapturingCommand : System.Windows.Input.ICommand
    {
        public List<object?> Executed { get; } = new();

        public event System.EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => Executed.Add(parameter);
    }
}
