using Avalonia;
using Avalonia.Controls.Templates;
using Avalonia.Controls;
using Avalonia.Layout;
using Av.Columns;
using Xunit;

namespace Av.Columns.Tests;

/// <summary>
/// 测试用最小 IDataTemplate 实现（仅验证 BaseColumn 模板属性的存取，不进入构建）。
/// </summary>
internal sealed class DummyTemplate : IDataTemplate
{
    public Control? Build(object? param) => new TextBlock();
    public bool Match(object? data) => true;
}

/// <summary>
/// BaseColumn（抽象基类）默认值与行为契约测试。
/// 规格：Document/Av.DataGrid.md §3.1 + API 盘点报告 §6。
/// </summary>
public class BaseColumnTests
{
    [Fact]
    public void Width_Defaults_To_1_Star()
    {
        var col = new Column();
        Assert.Equal(new GridLength(1, GridUnitType.Star), col.Width);
    }

    [Fact]
    public void MinWidth_Defaults_To_Null()
    {
        var col = new Column();
        Assert.Null(col.MinWidth);
    }

    [Fact]
    public void HorizontalAlignment_Defaults_To_Left()
    {
        var col = new Column();
        Assert.Equal(HorizontalAlignment.Left, col.HorizontalAlignment);
    }

    [Fact]
    public void VerticalAlignment_Defaults_To_Center()
    {
        var col = new Column();
        Assert.Equal(VerticalAlignment.Center, col.VerticalAlignment);
    }

    [Fact]
    public void IsSortable_Defaults_To_False()
    {
        var col = new Column();
        Assert.False(col.IsSortable);
    }

    [Fact]
    public void SortDirection_Defaults_To_Null()
    {
        var col = new Column();
        Assert.Null(col.SortDirection);
    }

    [Fact]
    public void SortCommand_Defaults_To_Null()
    {
        var col = new Column();
        Assert.Null(col.SortCommand);
    }

    [Fact]
    public void DisplayIndex_Defaults_To_Minus1()
    {
        var col = new Column();
        Assert.Equal(-1, col.DisplayIndex);
    }

    [Fact]
    public void CanUserReorder_Defaults_To_True()
    {
        var col = new Column();
        Assert.True(col.CanUserReorder);
    }

    [Fact]
    public void Extends_Is_Non_Null_And_Empty_By_Default()
    {
        var col = new Column();
        Assert.NotNull(col.Extends);
        Assert.Empty(col.Extends);
    }

    [Fact]
    public void Extends_Collection_Accepts_And_Orders_Items()
    {
        var col = new Column();
        var e1 = new ColumnHeaderExtend();
        var e2 = new ColumnHeaderExtend();
        col.Extends.Add(e1);
        col.Extends.Add(e2);

        Assert.Equal(2, col.Extends.Count);
        Assert.Same(e1, col.Extends[0]);
        Assert.Same(e2, col.Extends[1]);

        col.Extends.Insert(0, new ColumnHeaderExtend());
        Assert.Equal(3, col.Extends.Count);
        Assert.Same(e1, col.Extends[1]);

        col.Extends.Remove(e1);
        Assert.Equal(2, col.Extends.Count);
    }

    [Fact]
    public void Header_IsReadOnly_ActualWidth_Default_Null_Or_False()
    {
        var col = new Column();
        Assert.Null(col.Header);
        Assert.False(col.IsReadOnly);
        Assert.Null(col.ReadOnlyTemplate);
        Assert.Null(col.EditTemplate);
        Assert.Null(col.ActualWidth);
    }

    [Fact]
    public void GetEditTemplate_Returns_EditTemplate_By_Default()
    {
        var col = new Column();
        Assert.Null(col.GetEditTemplate());

        var tpl = new DummyTemplate();
        col.EditTemplate = tpl;
        Assert.Same(tpl, col.GetEditTemplate());
    }

    [Fact]
    public void GetReadOnlyTemplate_Returns_ReadOnlyTemplate_By_Default()
    {
        var col = new Column();
        Assert.Null(col.GetReadOnlyTemplate());

        var tpl = new DummyTemplate();
        col.ReadOnlyTemplate = tpl;
        Assert.Same(tpl, col.GetReadOnlyTemplate());
    }

    [Fact]
    public void Width_MinWidth_ActualWidth_DisplayIndex_Settable()
    {
        var col = new Column
        {
            Width = new GridLength(200, GridUnitType.Pixel),
            MinWidth = 80,
            ActualWidth = 120,
            DisplayIndex = 3,
        };

        Assert.Equal(new GridLength(200, GridUnitType.Pixel), col.Width);
        Assert.Equal(80, col.MinWidth);
        Assert.Equal(120, col.ActualWidth);
        Assert.Equal(3, col.DisplayIndex);
    }

    [Fact]
    public void Sortable_Column_Props_Roundtrip()
    {
        var col = new Column
        {
            IsSortable = true,
            SortDirection = SortDirection.Ascending,
            SortCommand = new StubCommand(),
        };

        Assert.True(col.IsSortable);
        Assert.Equal(SortDirection.Ascending, col.SortDirection);
        Assert.NotNull(col.SortCommand);

        col.SortDirection = SortDirection.Descending;
        Assert.Equal(SortDirection.Descending, col.SortDirection);
    }

    [Fact]
    public void CanUserReorder_Is_Virtual_And_Overridable()
    {
        var noReorder = new NoReorderColumn();
        Assert.False(noReorder.CanUserReorder);

        var plain = new Column();
        plain.CanUserReorder = false;
        Assert.False(plain.CanUserReorder);
        plain.CanUserReorder = true;
        Assert.True(plain.CanUserReorder);
    }

    /// <summary>验证子类可覆盖 CanUserReorder（基类 virtual）。</summary>
    private sealed class NoReorderColumn : Column
    {
        public override bool CanUserReorder { get; set; } = false;
    }
}
