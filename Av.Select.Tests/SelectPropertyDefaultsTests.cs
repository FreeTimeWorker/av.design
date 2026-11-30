using Avalonia;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Av.Select;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// Select 控件属性默认值测试。
/// 详细规格：Av.Select.md §2 —— 数据绑定 / 选择 / 下拉框 / 项样式 / 筛选 / 清除 / 标签样式属性。
/// </summary>
[Collection("Avalonia")]
public class SelectPropertyDefaultsTests
{
    [AvaloniaFact]
    public void DataBinding_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.Null(select.ItemsSource);
        Assert.Null(select.DisplayMember);
        Assert.Null(select.ValueMember);
        Assert.Null(select.ItemTemplate);
        Assert.Equal("请选择...", select.Placeholder);
        Assert.Equal(BindingMode.TwoWay, Select.ItemsSourceProperty.GetMetadata(typeof(Select)).DefaultBindingMode);
    }

    [AvaloniaFact]
    public void Selection_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.False(select.IsMultiSelect);
        Assert.Null(select.SelectedItem);
        Assert.Null(select.SelectedValue);
        Assert.NotNull(select.SelectedItems);
        Assert.Empty(select.SelectedItems!);
        Assert.NotNull(select.SelectedValues);
        Assert.Empty(select.SelectedValues!);
        Assert.Equal(BindingMode.TwoWay, Select.SelectedItemProperty.GetMetadata(typeof(Select)).DefaultBindingMode);
        Assert.Equal(BindingMode.TwoWay, Select.SelectedValueProperty.GetMetadata(typeof(Select)).DefaultBindingMode);
        Assert.Equal(BindingMode.TwoWay, Select.SelectedItemsProperty.GetMetadata(typeof(Select)).DefaultBindingMode);
        Assert.Equal(BindingMode.TwoWay, Select.SelectedValuesProperty.GetMetadata(typeof(Select)).DefaultBindingMode);
    }

    [AvaloniaFact]
    public void DropDown_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.False(select.IsDropDownOpen);
        Assert.True(double.IsNaN(select.DropDownWidth));
        Assert.Equal(300d, select.MaxDropDownHeight);
        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Left, select.DropDownHorizontalAlignment);
        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Left, select.DropDownContentAlignment);
        Assert.Equal(0d, select.DropDownHorizontalOffset);
        Assert.Equal(0d, select.DropDownVerticalOffset);
    }

    [AvaloniaFact]
    public void ItemStyle_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.Equal(32d, select.ItemHeight);
        Assert.Equal(14d, select.ItemFontSize);
        Assert.Equal(FontFamily.Default, select.ItemFontFamily);
        Assert.Equal(FontWeight.Normal, select.ItemFontWeight);
        Assert.Equal(new Thickness(12, 6), select.ItemPadding);
        Assert.Equal(new Thickness(0, 1), select.ItemMargin);
        AssertBrushColor(Brushes.Transparent, select.ItemBackground);
        AssertBrushColor(new SolidColorBrush(Color.FromArgb(30, 0, 120, 215)), select.ItemHoverBackground);
        AssertBrushColor(new SolidColorBrush(Color.FromArgb(50, 0, 120, 215)), select.ItemSelectedBackground);
        AssertBrushColor(Brushes.Black, select.ItemForeground);
        AssertBrushColor(new SolidColorBrush(Color.FromArgb(255, 238, 238, 238)), select.ItemSeparatorBrush);
        Assert.Equal(0d, select.ItemSeparatorThickness);
        AssertBrushColor(new SolidColorBrush(Color.FromArgb(80, 0, 120, 215)), select.KeyboardHighlightBackground);
    }

    [AvaloniaFact]
    public void Filter_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.True(select.IsFilterEnabled);
        Assert.Null(select.FilterText);
        Assert.Equal(BindingMode.TwoWay, Select.FilterTextProperty.GetMetadata(typeof(Select)).DefaultBindingMode);
    }

    [AvaloniaFact]
    public void ClearAndTag_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.True(select.IsClearEnabled);
        AssertBrushColor(Brushes.Gray, select.ClearIconBrush);
        AssertBrushColor(new SolidColorBrush(Color.Parse("#FFCCCCCC")), select.TagBorderBrush);
        AssertBrushColor(new SolidColorBrush(Color.Parse("#FFF5F5F5")), select.TagBackgroundBrush);
        AssertBrushColor(new SolidColorBrush(Color.Parse("#FF333333")), select.TagForegroundBrush);
        AssertBrushColor(new SolidColorBrush(Color.Parse("#FF888888")), select.TagCloseButtonForegroundBrush);
        AssertBrushColor(new SolidColorBrush(Color.Parse("#22000000")), select.TagCloseButtonPointerOverBackgroundBrush);
    }

    [AvaloniaFact]
    public void Command_Defaults_Are_Consistent()
    {
        var select = new Select();
        Assert.Null(select.SelectionChangedCommand);
        Assert.Null(select.SelectionChangedCommandParameter);
    }

    private static void AssertBrushColor(IBrush expected, IBrush? actual)
    {
        // 静态画刷（Brushes.Transparent / Gray / Black）是 ImmutableSolidColorBrush，
        // 统一按 ISolidColorBrush 接口取颜色比较。
        Assert.NotNull(actual);
        var expectedColor = ((ISolidColorBrush)expected).Color;
        var actualColor = ((ISolidColorBrush)actual!).Color;
        Assert.Equal(expectedColor, actualColor);
    }
}
