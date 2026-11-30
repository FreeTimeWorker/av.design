using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Av.Columns;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Tree 属性默认值契约测试。类名 Tree（无 Av 前缀），命名空间 Av.Tree。
/// 规格：Document/Av.Tree.md §2 + API 盘点报告 §30。
/// </summary>
[Collection("Avalonia")]
public class TreePropertyDefaultsTests
{
    [AvaloniaFact]
    public void ItemsSource_Defaults_To_Null()
    {
        var tree = new Tree();
        Assert.Null(tree.ItemsSource);
    }

    [AvaloniaFact]
    public void Columns_Is_Auto_Initialized_Empty()
    {
        var tree = new Tree();
        Assert.NotNull(tree.Columns);
        Assert.Empty(tree.Columns!);
    }

    [AvaloniaFact]
    public void Tree_Field_Properties_Default()
    {
        var tree = new Tree();
        Assert.Equal("Id", tree.IdField);
        Assert.Equal("ParentId", tree.ParentIdField);
        Assert.True(tree.ExpandAll);
        Assert.Null(tree.TreeCellBinding);
    }

    [AvaloniaFact]
    public void IndentWidth_Defaults_To_10()
    {
        // 代码默认 10（Av.Tree/Tree.Properties.cs）；文档 §2.2 写 20，与代码不符 —— 以代码为准并记录
        var tree = new Tree();
        Assert.Equal(10.0, tree.IndentWidth);
    }

    [AvaloniaFact]
    public void Tree_Icon_Defaults()
    {
        var tree = new Tree();
        Assert.Equal(16.0, tree.TreeIconSize);
        Assert.Null(tree.TreeIconBrush);
        Assert.Null(tree.TreeIconHoverBrush);
    }

    [AvaloniaFact]
    public void RenderHeader_And_Editable_Default_True()
    {
        var tree = new Tree();
        Assert.True(tree.RenderHeader);
        Assert.True(tree.Editable);
    }

    [AvaloniaFact]
    public void Header_And_Body_Row_Height_Defaults()
    {
        var tree = new Tree();
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(36, GridUnitType.Pixel), tree.BodyRowHeight);
    }

    [AvaloniaFact]
    public void Selection_Properties_Default()
    {
        var tree = new Tree();
        Assert.Equal(TreeSelectionMode.Independent, tree.SelectionMode);
        Assert.Equal(ConstrainedSelectionType.MaxCount, tree.ConstrainedSelectionType);
        Assert.Equal(int.MaxValue, tree.MaxSelectionCount);
        Assert.Equal(0, tree.SelectableSpecificLevel);
        Assert.False(tree.IsMultiple);
        Assert.Null(tree.SelectedItems);
        Assert.Equal(-1, tree.CurrentEditingRow);
    }

    [AvaloniaFact]
    public void SelectionColumnWidth_Defaults_To_32()
    {
        var tree = new Tree();
        Assert.Equal(new GridLength(32, GridUnitType.Pixel), tree.SelectionColumnWidth);
    }

    [AvaloniaFact]
    public void Sort_And_Reorder_Defaults()
    {
        var tree = new Tree();
        Assert.Equal(12.0, tree.SortIconSize);
        Assert.Null(tree.SortIconBrush);
        Assert.Null(tree.ActiveSortIconBrush);
        Assert.False(tree.CanUserReorderColumns);
    }

    [AvaloniaFact]
    public void Header_Style_Fallbacks_Match_Control_Defaults()
    {
        var tree = new Tree();
        // Control.FontSize 默认 12 → 继承
        Assert.Equal(12.0, tree.HeaderFontSize);
        Assert.Equal(FontFamily.Default, tree.HeaderFontFamily);
        Assert.Equal(FontWeight.SemiBold, tree.HeaderFontWeight);
        Assert.Equal(FontStyle.Normal, tree.HeaderFontStyle);
        Assert.Equal(HorizontalAlignment.Center, tree.HeaderHorizontalAlignment);
        Assert.Equal(VerticalAlignment.Center, tree.HeaderVerticalAlignment);
    }

    [AvaloniaFact]
    public void Body_Style_Fallbacks_Match_Control_Defaults()
    {
        var tree = new Tree();
        Assert.Equal(12.0, tree.BodyFontSize);
        Assert.Equal(FontFamily.Default, tree.BodyFontFamily);
        Assert.Equal(FontWeight.Normal, tree.BodyFontWeight);
        Assert.Equal(FontStyle.Normal, tree.BodyFontStyle);
    }

    [AvaloniaFact]
    public void Brush_Properties_Default_Values()
    {
        var tree = new Tree();
        // Control.Foreground 默认 Black → 继承
        Assert.Same(Brushes.Black, tree.HeaderForeground);
        Assert.Same(Brushes.Black, tree.BodyForeground);
        Assert.Null(tree.HeaderBackground);
        Assert.Null(tree.BodyBackground);
        Assert.Null(tree.CellBorderBrush);
        Assert.Null(tree.SelectedRowBackground);
    }

    [AvaloniaFact]
    public void ClickedRowIndexes_Default_To_Minus1()
    {
        var tree = new Tree();
        Assert.Equal(-1, tree.LastClickedRowIndex);
        Assert.Equal(-1, tree.CurrentClickedRowIndex);
    }

    [AvaloniaFact]
    public void Commands_Default_To_Null()
    {
        var tree = new Tree();
        Assert.Null(tree.RowClickCommand);
        Assert.Null(tree.ItemCheckStatusChangedCommand);
        Assert.Null(tree.AllItemCheckStatusChangedCommand);
    }

    [AvaloniaFact]
    public void Property_Setters_Persist()
    {
        var tree = new Tree
        {
            IdField = "NodeId",
            ParentIdField = "NodeParentId",
            ExpandAll = false,
            IndentWidth = 24,
            TreeCellBinding = "Name",
            TreeIconSize = 18,
            RenderHeader = false,
            Editable = false,
            SelectionMode = TreeSelectionMode.Cascading,
            ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel,
            MaxSelectionCount = 5,
            SelectableSpecificLevel = 2,
            IsMultiple = true,
            SelectionColumnWidth = new GridLength(40, GridUnitType.Pixel),
            CurrentEditingRow = 1,
            SortIconSize = 16,
            CanUserReorderColumns = true,
            HeaderRowHeight = new GridLength(44, GridUnitType.Pixel),
            BodyRowHeight = new GridLength(40, GridUnitType.Pixel),
        };

        Assert.Equal("NodeId", tree.IdField);
        Assert.Equal("NodeParentId", tree.ParentIdField);
        Assert.False(tree.ExpandAll);
        Assert.Equal(24.0, tree.IndentWidth);
        Assert.Equal("Name", tree.TreeCellBinding);
        Assert.Equal(18.0, tree.TreeIconSize);
        Assert.False(tree.RenderHeader);
        Assert.False(tree.Editable);
        Assert.Equal(TreeSelectionMode.Cascading, tree.SelectionMode);
        Assert.Equal(ConstrainedSelectionType.SpecificLevel, tree.ConstrainedSelectionType);
        Assert.Equal(5, tree.MaxSelectionCount);
        Assert.Equal(2, tree.SelectableSpecificLevel);
        Assert.True(tree.IsMultiple);
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), tree.SelectionColumnWidth);
        Assert.Equal(1, tree.CurrentEditingRow);
        Assert.Equal(16.0, tree.SortIconSize);
        Assert.True(tree.CanUserReorderColumns);
        Assert.Equal(new GridLength(44, GridUnitType.Pixel), tree.HeaderRowHeight);
        Assert.Equal(new GridLength(40, GridUnitType.Pixel), tree.BodyRowHeight);
    }
}
