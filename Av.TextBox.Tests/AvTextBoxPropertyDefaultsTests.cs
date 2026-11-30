using Av.TextBox.Controls;
using Av.TextBox.Enums;
using Avalonia.Layout;
using Avalonia.Media;
using Xunit;

namespace Av.TextBox.Tests;

/// <summary>
/// AvTextBox 属性默认值测试。
/// <para>使用纯 xUnit（不启动 Avalonia UI 线程），
/// 因为骨架实现仅涉及 AvaloniaProperty 读写与派生计算。</para>
/// </summary>
public class AvTextBoxPropertyDefaultsTests
{
    [Fact]
    public void Default_Text_Should_Be_Null()
    {
        var box = new AvTextBox();
        Assert.Null(box.Text);
    }

    [Fact]
    public void Default_Placeholder_Should_Be_Null()
    {
        var box = new AvTextBox();
        Assert.Null(box.Placeholder);
    }

    [Fact]
    public void Default_IsReadOnly_Should_Be_False()
    {
        var box = new AvTextBox();
        Assert.False(box.IsReadOnly);
    }

    [Fact]
    public void Default_IsClearable_Should_Be_False()
    {
        var box = new AvTextBox();
        Assert.False(box.IsClearable);
    }

    [Fact]
    public void Default_MaxLength_Should_Be_Zero()
    {
        var box = new AvTextBox();
        Assert.Equal(0, box.MaxLength);
    }

    [Fact]
    public void Default_InputType_Should_Be_Text()
    {
        var box = new AvTextBox();
        Assert.Equal(TextInputType.Text, box.InputType);
    }

    [Fact]
    public void Default_ShowCount_Should_Be_False()
    {
        var box = new AvTextBox();
        Assert.False(box.ShowCount);
    }

    [Fact]
    public void Default_HasError_Should_Be_False()
    {
        var box = new AvTextBox();
        Assert.False(box.HasError);
    }

    [Fact]
    public void Default_Size_Should_Be_MD()
    {
        var box = new AvTextBox();
        Assert.Equal(TextBoxSize.MD, box.Size);
    }

    [Fact]
    public void Default_Variant_Should_Be_Outline()
    {
        var box = new AvTextBox();
        Assert.Equal(TextBoxVariant.Outline, box.Variant);
    }

    [Fact]
    public void Default_DebounceDelay_Should_Be_Zero()
    {
        var box = new AvTextBox();
        Assert.Equal(0, box.DebounceDelay);
    }

    [Fact]
    public void Default_AcceptsReturn_Should_Be_False()
    {
        var box = new AvTextBox();
        Assert.False(box.AcceptsReturn);
    }

    [Fact]
    public void Default_TextWrapping_Should_Be_NoWrap()
    {
        var box = new AvTextBox();
        Assert.Equal(TextWrapping.NoWrap, box.TextWrapping);
    }

    [Fact]
    public void Default_CharCount_Should_Be_Zero()
    {
        var box = new AvTextBox();
        Assert.Equal(0, box.CharCount);
    }

    [Fact]
    public void Default_MultilineTextAlignment_Should_Be_Top()
    {
        var box = new AvTextBox();
        Assert.Equal(VerticalAlignment.Top, box.MultilineTextAlignment);
    }

    [Fact]
    public void Default_IsEmpty_Should_Be_True()
    {
        var box = new AvTextBox();
        Assert.True(box.IsEmpty);
    }

    [Fact]
    public void Default_HasFocus_Should_Be_False()
    {
        var box = new AvTextBox();
        Assert.False(box.HasFocus);
    }

    [Fact]
    public void Default_Prefix_Suffix_Icons_Should_Be_Null()
    {
        var box = new AvTextBox();
        Assert.Null(box.Prefix);
        Assert.Null(box.Suffix);
        Assert.Null(box.PrefixIcon);
        Assert.Null(box.SuffixIcon);
    }

    [Fact]
    public void Default_SelectionAndCaret_Should_Be_Zero()
    {
        var box = new AvTextBox();
        Assert.Equal(0, box.SelectionStart);
        Assert.Equal(0, box.SelectionEnd);
        Assert.Equal(0, box.CaretIndex);
    }
}
