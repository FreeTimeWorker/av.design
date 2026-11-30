using Avalonia.Headless.XUnit;
using Av.DataGrid;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid 事件参数与事件触发契约测试。
/// 规格：Document/Av.DataGrid.md §5 —— ItemCheckStatusChanged(RowData/IsChecked)、
/// AllItemCheckStatusChanged(IsChecked)，基类为 EventArgs。
/// </summary>
public class DataGridEventTests
{
    // ---------- 事件参数（纯逻辑，无需 Avalonia 会话） ----------

    [Fact]
    public void ItemCheckStatusChangedEventArgs_Exposes_RowData_And_IsChecked()
    {
        var row = new object();
        var args = new ItemCheckStatusChangedEventArgs(row, true);

        Assert.Same(row, args.RowData);
        Assert.True(args.IsChecked);
        Assert.IsAssignableFrom<EventArgs>(args);
    }

    [Fact]
    public void ItemCheckStatusChangedEventArgs_IsChecked_False_Variant()
    {
        var row = new object();
        var args = new ItemCheckStatusChangedEventArgs(row, false);
        Assert.Same(row, args.RowData);
        Assert.False(args.IsChecked);
    }

    [Fact]
    public void AllItemCheckStatusChangedEventArgs_Exposes_IsChecked()
    {
        Assert.True(new AllItemCheckStatusChangedEventArgs(true).IsChecked);
        Assert.False(new AllItemCheckStatusChangedEventArgs(false).IsChecked);
        Assert.IsAssignableFrom<EventArgs>(new AllItemCheckStatusChangedEventArgs(true));
    }

    // ---------- 事件触发（经子类暴露 protected On* 方法） ----------

    [AvaloniaFact]
    public void ItemCheckStatusChanged_Fires_With_RowData_And_IsChecked()
    {
        var dg = new ExposedDataGrid();
        ItemCheckStatusChangedEventArgs? captured = null;
        dg.ItemCheckStatusChanged += (_, e) => captured = e;

        var row = new object();
        dg.RaiseItemCheckStatusChanged(row, true);

        Assert.NotNull(captured);
        Assert.Same(row, captured!.RowData);
        Assert.True(captured.IsChecked);
    }

    [AvaloniaFact]
    public void ItemCheckStatusChanged_Fires_With_Unchecked()
    {
        var dg = new ExposedDataGrid();
        ItemCheckStatusChangedEventArgs? captured = null;
        dg.ItemCheckStatusChanged += (_, e) => captured = e;

        dg.RaiseItemCheckStatusChanged(new object(), false);

        Assert.NotNull(captured);
        Assert.False(captured!.IsChecked);
    }

    [AvaloniaFact]
    public void AllItemCheckStatusChanged_Fires_With_IsChecked()
    {
        var dg = new ExposedDataGrid();
        var received = new List<bool>();
        dg.AllItemCheckStatusChanged += (_, e) => received.Add(e.IsChecked);

        dg.RaiseAllItemCheckStatusChanged(true);
        dg.RaiseAllItemCheckStatusChanged(false);

        Assert.Equal(new[] { true, false }, received);
    }

    [AvaloniaFact]
    public void Events_Do_Not_Fire_Without_Subscribers()
    {
        var dg = new ExposedDataGrid();
        // 不抛异常即可（无订阅者时 On* 调用安全）
        dg.RaiseItemCheckStatusChanged(new object(), true);
        dg.RaiseAllItemCheckStatusChanged(true);
    }

    /// <summary>暴露 protected OnItemCheckStatusChanged / OnAllItemCheckStatusChanged 供测试触发。</summary>
    private sealed class ExposedDataGrid : DataGrid
    {
        public void RaiseItemCheckStatusChanged(object rowData, bool isChecked) => OnItemCheckStatusChanged(rowData, isChecked);
        public void RaiseAllItemCheckStatusChanged(bool isChecked) => OnAllItemCheckStatusChanged(isChecked);
    }
}
