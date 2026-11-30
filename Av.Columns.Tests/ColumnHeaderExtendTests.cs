using Avalonia.Controls;
using Av.Columns;
using Xunit;

namespace Av.Columns.Tests;

/// <summary>
/// ColumnHeaderExtend（列头扩展）契约测试。
/// 规格：Document/Av.DataGrid.md §4 —— Content/Position，默认 Right。
/// </summary>
public class ColumnHeaderExtendTests
{
    [Fact]
    public void Content_Defaults_To_Null()
    {
        var ext = new ColumnHeaderExtend();
        Assert.Null(ext.Content);
    }

    [Fact]
    public void Position_Defaults_To_Right()
    {
        var ext = new ColumnHeaderExtend();
        Assert.Equal(ColumnHeaderExtendPosition.Right, ext.Position);
    }

    [Fact]
    public void Content_Settable_Roundtrip()
    {
        var ext = new ColumnHeaderExtend();
        var control = new TextBlock { Text = "?" };

        ext.Content = control;
        Assert.Same(control, ext.Content);

        ext.Content = null;
        Assert.Null(ext.Content);
    }

    [Fact]
    public void Position_All_Enum_Values_Settable()
    {
        var expected = new[]
        {
            ColumnHeaderExtendPosition.Left,
            ColumnHeaderExtendPosition.Right,
            ColumnHeaderExtendPosition.Top,
            ColumnHeaderExtendPosition.Bottom,
            ColumnHeaderExtendPosition.LeftTop,
            ColumnHeaderExtendPosition.RightTop,
            ColumnHeaderExtendPosition.LeftBottom,
            ColumnHeaderExtendPosition.RightBottom,
        };

        var ext = new ColumnHeaderExtend();
        foreach (var pos in expected)
        {
            ext.Position = pos;
            Assert.Equal(pos, ext.Position);
        }
    }

    [Fact]
    public void ColumnHeaderExtendPosition_Enum_Value_Order()
    {
        // 8 个位置，值序与声明一致（0 基）
        Assert.Equal(0, (int)ColumnHeaderExtendPosition.Left);
        Assert.Equal(1, (int)ColumnHeaderExtendPosition.Right);
        Assert.Equal(2, (int)ColumnHeaderExtendPosition.Top);
        Assert.Equal(3, (int)ColumnHeaderExtendPosition.Bottom);
        Assert.Equal(4, (int)ColumnHeaderExtendPosition.LeftTop);
        Assert.Equal(5, (int)ColumnHeaderExtendPosition.RightTop);
        Assert.Equal(6, (int)ColumnHeaderExtendPosition.LeftBottom);
        Assert.Equal(7, (int)ColumnHeaderExtendPosition.RightBottom);
        Assert.Equal(8, Enum.GetValues<ColumnHeaderExtendPosition>().Length);
    }
}
