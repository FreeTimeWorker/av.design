using Avalonia.Controls;
using Av.Columns;
using Xunit;

namespace Av.Columns.Tests;

/// <summary>
/// Column（数据列）契约测试。
/// 规格：Document/Av.DataGrid.md §3.2 —— Binding 数据属性绑定路径。
/// </summary>
public class ColumnTests
{
    [Fact]
    public void Binding_Defaults_To_Null()
    {
        var col = new Column();
        Assert.Null(col.Binding);
    }

    [Fact]
    public void Binding_Settable_Roundtrip()
    {
        var col = new Column { Binding = "Name" };
        Assert.Equal("Name", col.Binding);

        col.Binding = "Age";
        Assert.Equal("Age", col.Binding);

        col.Binding = null;
        Assert.Null(col.Binding);
    }

    [Fact]
    public void Column_Is_A_BaseColumn()
    {
        var col = new Column();
        Assert.IsAssignableFrom<BaseColumn>(col);
        // 继承的基类默认值仍然成立
        Assert.Equal(new GridLength(1, GridUnitType.Star), col.Width);
        Assert.Equal(-1, col.DisplayIndex);
    }
}
