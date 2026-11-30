using Av.Divider.Controls;
using Av.Divider.Enums;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Divider.Tests;

/// <summary>
/// AvDivider 契约测试：默认值、伪类、Content 属性。
/// <para>详细规格：<c>Av.Divider.md</c> §2.1 / §7.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDividerTests
{
    #region 默认值

    [AvaloniaFact]
    public void Orientation_Default_Is_Horizontal()
    {
        var d = new AvDivider();
        Assert.Equal(DividerOrientation.Horizontal, d.Orientation);
    }

    [AvaloniaFact]
    public void Content_Default_Is_Null()
    {
        var d = new AvDivider();
        Assert.Null(d.Content);
    }

    [AvaloniaFact]
    public void ContentPosition_Default_Is_Center()
    {
        var d = new AvDivider();
        Assert.Equal(DividerContentPosition.Center, d.ContentPosition);
    }

    [AvaloniaFact]
    public void Variant_Default_Is_Solid()
    {
        var d = new AvDivider();
        Assert.Equal(DividerVariant.Solid, d.Variant);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void Default_PseudoClasses()
    {
        var d = new AvDivider();
        Assert.Contains(":orientation-horizontal", d.Classes);
        Assert.Contains(":position-center", d.Classes);
        Assert.Contains(":variant-solid", d.Classes);
        Assert.DoesNotContain(":orientation-vertical", d.Classes);
        Assert.DoesNotContain(":position-left", d.Classes);
        Assert.DoesNotContain(":position-right", d.Classes);
        Assert.DoesNotContain(":variant-dashed", d.Classes);
        Assert.DoesNotContain(":variant-dotted", d.Classes);
        Assert.DoesNotContain(":has-content", d.Classes);
    }

    [AvaloniaFact]
    public void Orientation_Vertical_Switches_PseudoClasses()
    {
        var d = new AvDivider { Orientation = DividerOrientation.Vertical };
        Assert.Contains(":orientation-vertical", d.Classes);
        Assert.DoesNotContain(":orientation-horizontal", d.Classes);

        d.Orientation = DividerOrientation.Horizontal;
        Assert.Contains(":orientation-horizontal", d.Classes);
        Assert.DoesNotContain(":orientation-vertical", d.Classes);
    }

    [AvaloniaFact]
    public void ContentPosition_Left_Switches_PseudoClasses()
    {
        var d = new AvDivider { ContentPosition = DividerContentPosition.Left };
        Assert.Contains(":position-left", d.Classes);
        Assert.DoesNotContain(":position-center", d.Classes);

        d.ContentPosition = DividerContentPosition.Right;
        Assert.Contains(":position-right", d.Classes);
        Assert.DoesNotContain(":position-left", d.Classes);
    }

    [AvaloniaFact]
    public void Variant_Dashed_Switches_PseudoClasses()
    {
        var d = new AvDivider { Variant = DividerVariant.Dashed };
        Assert.Contains(":variant-dashed", d.Classes);
        Assert.DoesNotContain(":variant-solid", d.Classes);

        d.Variant = DividerVariant.Dotted;
        Assert.Contains(":variant-dotted", d.Classes);
        Assert.DoesNotContain(":variant-dashed", d.Classes);
    }

    #endregion

    #region Content / :has-content

    [AvaloniaFact]
    public void Content_NonNull_Sets_HasContent_PseudoClass()
    {
        var d = new AvDivider { Content = "分组" };
        Assert.Contains(":has-content", d.Classes);
    }

    [AvaloniaFact]
    public void Content_Null_Removes_HasContent_PseudoClass()
    {
        var d = new AvDivider { Content = "分组" };
        d.Content = null;
        Assert.DoesNotContain(":has-content", d.Classes);
    }

    [AvaloniaFact]
    public void Empty_String_Content_Is_Content()
    {
        // §2.1：Content == null 是"是否有内容"的唯一判定标准，空串也属于有内容
        var d = new AvDivider { Content = string.Empty };
        Assert.Contains(":has-content", d.Classes);
    }

    [AvaloniaFact]
    public void Content_Set_Persists()
    {
        var d = new AvDivider { Content = "标题" };
        Assert.Equal("标题", d.Content);
    }

    [AvaloniaFact]
    public void Content_Can_Be_Any_Object()
    {
        var textBlock = new TextBlock { Text = "自定义内容" };
        var d = new AvDivider { Content = textBlock };
        Assert.Same(textBlock, d.Content);
        Assert.Contains(":has-content", d.Classes);
    }

    #endregion
}
