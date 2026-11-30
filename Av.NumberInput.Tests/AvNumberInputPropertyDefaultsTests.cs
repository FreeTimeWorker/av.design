using Av.NumberInput.Controls;
using Av.NumberInput.Enums;
using Av.NumberInput.Events;
using Av.TextBox.Enums;
using Xunit;

namespace Av.NumberInput.Tests;

/// <summary>
/// AvNumberInput 属性默认值测试。
/// <para>详细规格参见 <c>Av.NumberInput.md</c> §4 / §5。</para>
/// </summary>
public class AvNumberInputPropertyDefaultsTests
{
    [Fact]
    public void Value_Default_Should_Be_Zero()
    {
        var input = new AvNumberInput();
        Assert.Equal(0d, input.Value);
    }

    [Fact]
    public void Min_Default_Should_Be_Null()
    {
        var input = new AvNumberInput();
        Assert.Null(input.Min);
    }

    [Fact]
    public void Max_Default_Should_Be_Null()
    {
        var input = new AvNumberInput();
        Assert.Null(input.Max);
    }

    [Fact]
    public void Step_Default_Should_Be_One()
    {
        var input = new AvNumberInput();
        Assert.Equal(1d, input.Step);
    }

    [Fact]
    public void Precision_Default_Should_Be_MinusOne()
    {
        var input = new AvNumberInput();
        Assert.Equal(-1, input.Precision);
    }

    [Fact]
    public void Formatter_Default_Should_Be_Null()
    {
        var input = new AvNumberInput();
        Assert.Null(input.Formatter);
    }

    [Fact]
    public void Parser_Default_Should_Be_Null()
    {
        var input = new AvNumberInput();
        Assert.Null(input.Parser);
    }

    [Fact]
    public void ShowStepper_Default_Should_Be_True()
    {
        var input = new AvNumberInput();
        Assert.True(input.ShowStepper);
    }

    [Fact]
    public void Size_Default_Should_Be_MD()
    {
        var input = new AvNumberInput();
        Assert.Equal(TextBoxSize.MD, input.Size);
    }

    [Fact]
    public void Variant_Default_Should_Be_Outline()
    {
        var input = new AvNumberInput();
        Assert.Equal(TextBoxVariant.Outline, input.Variant);
    }

    [Fact]
    public void IsReadOnly_Default_Should_Be_False()
    {
        var input = new AvNumberInput();
        Assert.False(input.IsReadOnly);
    }

    [Fact]
    public void IsClearable_Default_Should_Be_False()
    {
        var input = new AvNumberInput();
        Assert.False(input.IsClearable);
    }

    [Fact]
    public void Placeholder_Default_Should_Be_Null()
    {
        var input = new AvNumberInput();
        Assert.Null(input.Placeholder);
    }

    [Fact]
    public void DebounceDelay_Default_Should_Be_Zero()
    {
        var input = new AvNumberInput();
        Assert.Equal(0, input.DebounceDelay);
    }

    [Fact]
    public void HasError_Default_Should_Be_False()
    {
        var input = new AvNumberInput();
        Assert.False(input.HasError);
    }

    [Fact]
    public void ErrorMessage_Default_Should_Be_Null()
    {
        var input = new AvNumberInput();
        Assert.Null(input.ErrorMessage);
    }

    [Fact]
    public void IsAtMin_Default_Should_Be_False_When_Min_Null()
    {
        var input = new AvNumberInput();
        Assert.False(input.IsAtMin);
    }

    [Fact]
    public void IsAtMax_Default_Should_Be_False_When_Max_Null()
    {
        var input = new AvNumberInput();
        Assert.False(input.IsAtMax);
    }

    [Fact]
    public void CommittedValue_Default_Should_Be_Zero_When_No_Commit_Happens()
    {
        // CommittedValue 反映"最近一次成功提交（失焦/Enter）的 Value"，
        // ctor 里不发生 commit，故为 0；只有 TryCommitValue 才会更新它。
        var input = new AvNumberInput();
        Assert.Equal(0d, input.CommittedValue);
    }

    [Fact]
    public void DisplayText_Default_Should_Be_Zero()
    {
        var input = new AvNumberInput();
        Assert.Equal("0", input.DisplayText);
    }
}
