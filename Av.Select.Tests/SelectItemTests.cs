using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Av.Select;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// SelectItem 组件属性测试。
/// 详细规格：Av.Select.md §3 —— IsSelected / Text / ShowCheckBox / HoverBackground /
/// PressedBackground / ContentAlignment / CornerRadius。
/// 注：SelectItem 源码未注册任何伪类联动（无 static ctor 属性监听），
/// 因此仅验证属性默认值与读写，伪类不在本组件实现范围内。
/// </summary>
[Collection("Avalonia")]
public class SelectItemPropertyTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var item = new SelectItem();
        Assert.False(item.IsSelected);
        Assert.Null(item.Text);
        Assert.False(item.ShowCheckBox);
        Assert.Null(item.HoverBackground);
        Assert.Null(item.PressedBackground);
        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Left, item.ContentAlignment);
        Assert.Equal(new CornerRadius(4), item.CornerRadius);
    }

    [AvaloniaFact]
    public void Property_Setters_Persist()
    {
        var item = new SelectItem
        {
            IsSelected = true,
            Text = "Option A",
            ShowCheckBox = true,
            HoverBackground = Brushes.LightGray,
            PressedBackground = Brushes.Gray,
            ContentAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            CornerRadius = new CornerRadius(8),
        };

        Assert.True(item.IsSelected);
        Assert.Equal("Option A", item.Text);
        Assert.True(item.ShowCheckBox);
        Assert.Equal(Brushes.LightGray, item.HoverBackground);
        Assert.Equal(Brushes.Gray, item.PressedBackground);
        Assert.Equal(Avalonia.Layout.HorizontalAlignment.Center, item.ContentAlignment);
        Assert.Equal(new CornerRadius(8), item.CornerRadius);
    }

    [AvaloniaFact]
    public void Select_Can_Be_Instantiated_With_Default_Constructor()
    {
        var select = new Select();
        Assert.NotNull(select);
        Assert.False(select.IsMultiSelect);
    }
}
