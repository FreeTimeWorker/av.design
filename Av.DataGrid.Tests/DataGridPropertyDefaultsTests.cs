using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Av.Columns;
using Xunit;

namespace Av.DataGrid.Tests;

/// <summary>
/// DataGrid 属性默认值契约测试。
/// 规格：Document/Av.DataGrid.md §2 + API 盘点报告 §7。类名 DataGrid（无 Av 前缀），命名空间 Av.DataGrid。
/// </summary>
[Collection("Avalonia")]
public class DataGridPropertyDefaultsTests
{
    [AvaloniaFact]
    public void CornerRadius_Defaults_To_4()
    {
        var dg = new DataGrid();
        Assert.Equal(new CornerRadius(4), dg.CornerRadius);
    }

    [AvaloniaFact]
    public void Editable_Defaults_To_True()
    {
        var dg = new DataGrid();
        Assert.True(dg.Editable);
    }

    [AvaloniaFact]
    public void HeaderRowHeight_Defaults_To_40()
    {
        var dg = new DataGrid();
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), dg.HeaderRowHeight);
    }

    [AvaloniaFact]
    public void BodyRowHeight_Defaults_To_36()
    {
        var dg = new DataGrid();
        Assert.Equal(new GridLength(36, GridUnitType.Pixel), dg.BodyRowHeight);
    }

    [AvaloniaFact]
    public void CurrentEditingRow_Defaults_To_Minus1()
    {
        var dg = new DataGrid();
        Assert.Equal(-1, dg.CurrentEditingRow);
    }

    [AvaloniaFact]
    public void IsMultiple_Defaults_To_False()
    {
        var dg = new DataGrid();
        Assert.False(dg.IsMultiple);
    }

    [AvaloniaFact]
    public void SortIconSize_Defaults_To_12()
    {
        var dg = new DataGrid();
        Assert.Equal(12.0, dg.SortIconSize);
    }

    [AvaloniaFact]
    public void CanUserReorderColumns_Defaults_To_False()
    {
        var dg = new DataGrid();
        Assert.False(dg.CanUserReorderColumns);
    }

    [AvaloniaFact]
    public void HeaderHorizontalAlignment_Defaults_To_Center()
    {
        var dg = new DataGrid();
        Assert.Equal(HorizontalAlignment.Center, dg.HeaderHorizontalAlignment);
    }

    [AvaloniaFact]
    public void HeaderVerticalAlignment_Defaults_To_Center()
    {
        var dg = new DataGrid();
        Assert.Equal(VerticalAlignment.Center, dg.HeaderVerticalAlignment);
    }

    [AvaloniaFact]
    public void SelectionColumnWidth_Defaults_To_40()
    {
        var dg = new DataGrid();
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), dg.SelectionColumnWidth);
    }

    [AvaloniaFact]
    public void Columns_Is_Auto_Initialized_Empty_Collection()
    {
        var dg = new DataGrid();
        Assert.NotNull(dg.Columns);
        Assert.Empty(dg.Columns!);
    }

    [AvaloniaFact]
    public void Columns_Accepts_Column_Definitions()
    {
        var dg = new DataGrid();
        dg.Columns!.Add(new Column { Header = "名称", Binding = "Name" });
        dg.Columns.Add(new SelectionColumn());

        Assert.Equal(2, dg.Columns.Count);
        Assert.IsType<Column>(dg.Columns[0]);
        Assert.IsType<SelectionColumn>(dg.Columns[1]);
    }

    [AvaloniaFact]
    public void ItemsSource_Defaults_To_Null()
    {
        var dg = new DataGrid();
        Assert.Null(dg.ItemsSource);
    }

    [AvaloniaFact]
    public void SelectedItems_Defaults_To_Null()
    {
        var dg = new DataGrid();
        Assert.Null(dg.SelectedItems);
    }

    [AvaloniaFact]
    public void Commands_Default_To_Null()
    {
        var dg = new DataGrid();
        Assert.Null(dg.RowClickCommand);
        Assert.Null(dg.ItemCheckStatusChangedCommand);
        Assert.Null(dg.AllItemCheckStatusChangedCommand);
    }

    [AvaloniaFact]
    public void Brush_Properties_Default_To_Null()
    {
        var dg = new DataGrid();
        Assert.Null(dg.SelectedRowBackground);
        Assert.Null(dg.SortIconBrush);
        Assert.Null(dg.ActiveSortIconBrush);
    }

    [AvaloniaFact]
    public void ClickedRowIndexes_Default_To_Minus1()
    {
        var dg = new DataGrid();
        Assert.Equal(-1, dg.LastClickedRowIndex);
        Assert.Equal(-1, dg.CurrentClickedRowIndex);
    }

    [AvaloniaFact]
    public void Property_Setters_Persist()
    {
        var dg = new DataGrid
        {
            CornerRadius = new CornerRadius(8),
            Editable = false,
            HeaderRowHeight = new GridLength(44, GridUnitType.Pixel),
            BodyRowHeight = new GridLength(40, GridUnitType.Pixel),
            CurrentEditingRow = 2,
            IsMultiple = true,
            SortIconSize = 16,
            CanUserReorderColumns = true,
            HeaderHorizontalAlignment = HorizontalAlignment.Left,
            HeaderVerticalAlignment = VerticalAlignment.Top,
            SelectionColumnWidth = new GridLength(48, GridUnitType.Pixel),
            ItemsSource = new List<string> { "a", "b" },
        };

        Assert.Equal(new CornerRadius(8), dg.CornerRadius);
        Assert.False(dg.Editable);
        Assert.Equal(new GridLength(44, GridUnitType.Pixel), dg.HeaderRowHeight);
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), dg.BodyRowHeight);
        Assert.Equal(2, dg.CurrentEditingRow);
        Assert.True(dg.IsMultiple);
        Assert.Equal(16.0, dg.SortIconSize);
        Assert.True(dg.CanUserReorderColumns);
        Assert.Equal(HorizontalAlignment.Left, dg.HeaderHorizontalAlignment);
        Assert.Equal(VerticalAlignment.Top, dg.HeaderVerticalAlignment);
        Assert.Equal(new GridLength(48, GridUnitType.Pixel), dg.SelectionColumnWidth);
        Assert.NotNull(dg.ItemsSource);
    }

    [AvaloniaFact]
    public void Setting_ItemsSource_Without_Template_Does_Not_Throw()
    {
        // OnItemsSourceChanged → RenderRows 在 _mainGrid==null 时安全返回（无模板场景）
        var dg = new DataGrid();
        dg.ItemsSource = new List<string> { "a", "b", "c" };
        Assert.NotNull(dg.ItemsSource);
        Assert.Null(dg.Template);
    }
}
