using Avalonia.Controls;
using Avalonia.Layout;
using Av.Columns;
using Xunit;

namespace Av.Columns.Tests;

/// <summary>
/// SelectionColumn（选择列）契约测试。
/// 规格：Document/Av.DataGrid.md §3.3 —— BindingPath="IsSelected"、强制居中、禁止拖拽重排。
/// </summary>
public class SelectionColumnTests
{
    [Fact]
    public void BindingPath_Defaults_To_IsSelected()
    {
        var col = new SelectionColumn();
        Assert.Equal("IsSelected", col.BindingPath);
    }

    [Fact]
    public void BindingPath_Settable_Roundtrip()
    {
        var col = new SelectionColumn { BindingPath = "Checked" };
        Assert.Equal("Checked", col.BindingPath);

        col.BindingPath = null;
        Assert.Null(col.BindingPath);
    }

    [Fact]
    public void HorizontalAlignment_Defaults_To_Center_Override()
    {
        var col = new SelectionColumn();
        Assert.Equal(HorizontalAlignment.Center, col.HorizontalAlignment);
    }

    [Fact]
    public void Base_HorizontalAlignment_Remains_Left_Under_New_Keyword()
    {
        var col = new SelectionColumn();
        // new 关键字隐藏基类属性：基类视图仍是 Left
        Assert.Equal(HorizontalAlignment.Left, ((BaseColumn)col).HorizontalAlignment);
    }

    [Fact]
    public void CanUserReorder_Defaults_To_False_Override()
    {
        var col = new SelectionColumn();
        Assert.False(col.CanUserReorder);
    }

    [Fact]
    public void Inherited_BaseColumn_Defaults_Still_Apply()
    {
        var col = new SelectionColumn();
        Assert.Equal(new GridLength(1, GridUnitType.Star), col.Width);
        Assert.Null(col.MinWidth);
        Assert.False(col.IsSortable);
        Assert.Null(col.SortDirection);
        Assert.Equal(-1, col.DisplayIndex);
        Assert.False(col.IsReadOnly);
        Assert.NotNull(col.Extends);
        Assert.Empty(col.Extends);
    }
}
