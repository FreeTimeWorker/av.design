using Av.Columns;
using Xunit;

namespace Av.Columns.Tests;

/// <summary>
/// SortCommandParameter（排序命令参数）与 SortDirection 枚举契约测试。
/// 规格：Document/Av.DataGrid.md §6 —— Column + Direction 参数对象。
/// </summary>
public class SortCommandParameterTests
{
    [Fact]
    public void Default_Column_Is_Null_And_Direction_Is_Ascending()
    {
        var param = new SortCommandParameter();
        Assert.Null(param.Column);
        Assert.Equal(SortDirection.Ascending, param.Direction);
    }

    [Fact]
    public void Column_And_Direction_Settable_Roundtrip()
    {
        var col = new Column { Header = "名称", IsSortable = true };
        var param = new SortCommandParameter
        {
            Column = col,
            Direction = SortDirection.Descending,
        };

        Assert.Same(col, param.Column);
        Assert.Equal(SortDirection.Descending, param.Direction);

        param.Direction = SortDirection.Ascending;
        Assert.Equal(SortDirection.Ascending, param.Direction);
    }

    [Fact]
    public void SortDirection_Enum_Value_Order()
    {
        Assert.Equal(0, (int)SortDirection.Ascending);
        Assert.Equal(1, (int)SortDirection.Descending);
    }

    [Fact]
    public void SortDirection_Accepts_Both_Enum_Members()
    {
        var values = Enum.GetValues<SortDirection>();
        Assert.Equal(new[] { SortDirection.Ascending, SortDirection.Descending }, values);
    }
}
