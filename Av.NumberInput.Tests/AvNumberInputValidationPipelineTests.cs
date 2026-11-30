using System.Globalization;
using Av.NumberInput.Controls;
using Xunit;

namespace Av.NumberInput.Tests;

/// <summary>
/// AvNumberInput 验证管道测试：TryParse / ClampValue / RoundToPrecision / FormatValue / GetFormatString。
/// <para>详细规格参见 <c>Av.NumberInput.md</c> §10（验证管道：Parser → Clamp → Precision → Formatter）。</para>
/// </summary>
public class AvNumberInputValidationPipelineTests
{
    #region TryParse

    [Fact]
    public void TryParse_Default_Should_Use_InvariantCulture()
    {
        var input = new AvNumberInput();
        // 英文/欧式 "3.14" 走 Invariant
        Assert.True(input.TryParse("3.14", out var v));
        Assert.Equal(3.14, v, 6);
    }

    [Fact]
    public void TryParse_Negative_Should_Work()
    {
        var input = new AvNumberInput();
        Assert.True(input.TryParse("-42.5", out var v));
        Assert.Equal(-42.5, v, 6);
    }

    [Fact]
    public void TryParse_With_Leading_Trailing_Whitespace_Should_Work()
    {
        var input = new AvNumberInput();
        Assert.True(input.TryParse("  7  ", out var v));
        Assert.Equal(7d, v);
    }

    [Fact]
    public void TryParse_Empty_String_Should_Fail()
    {
        var input = new AvNumberInput();
        Assert.False(input.TryParse("", out _));
    }

    [Fact]
    public void TryParse_Whitespace_Only_Should_Fail()
    {
        var input = new AvNumberInput();
        Assert.False(input.TryParse("   ", out _));
    }

    [Fact]
    public void TryParse_Invalid_String_Should_Fail()
    {
        var input = new AvNumberInput();
        Assert.False(input.TryParse("abc", out _));
        Assert.False(input.TryParse("1.2.3", out _));
        Assert.False(input.TryParse("--5", out _));
    }

    [Fact]
    public void TryParse_Custom_Parser_Takes_Priority()
    {
        var input = new AvNumberInput
        {
            Parser = s => s.StartsWith("$") && double.TryParse(s.Substring(1), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null
        };
        Assert.True(input.TryParse("$99.5", out var v));
        Assert.Equal(99.5, v, 6);
        Assert.False(input.TryParse("99.5", out _)); // 同样字符串在自定义 Parser 下应失败
    }

    [Fact]
    public void TryParse_Custom_Parser_Returning_Null_Signals_Failure()
    {
        var input = new AvNumberInput { Parser = _ => null };
        Assert.False(input.TryParse("3.14", out _));
    }

    #endregion

    #region ClampValue

    [Fact]
    public void ClampValue_Below_Min_Should_Clamp_Up()
    {
        var input = new AvNumberInput { Min = 0d, Max = 100d };
        Assert.Equal(0d, input.ClampValue(-5d));
    }

    [Fact]
    public void ClampValue_Above_Max_Should_Clamp_Down()
    {
        var input = new AvNumberInput { Min = 0d, Max = 100d };
        Assert.Equal(100d, input.ClampValue(150d));
    }

    [Fact]
    public void ClampValue_Within_Range_Should_Pass_Through()
    {
        var input = new AvNumberInput { Min = 0d, Max = 100d };
        Assert.Equal(50d, input.ClampValue(50d));
    }

    [Fact]
    public void ClampValue_Without_Min_Max_Should_Pass_Through()
    {
        var input = new AvNumberInput();
        Assert.Equal(123.456, input.ClampValue(123.456));
        Assert.Equal(-999.0, input.ClampValue(-999.0));
    }

    [Fact]
    public void ClampValue_Min_Greater_Than_Max_Should_Return_Original_And_Not_Throw()
    {
        // 异常配置：不抛异常，原值返回（容错）
        var input = new AvNumberInput { Min = 100d, Max = 50d };
        var original = 75d;
        var clamped = input.ClampValue(original);
        Assert.Equal(original, clamped);
    }

    [Fact]
    public void ClampValue_At_Min_Boundary_Should_Return_Min()
    {
        var input = new AvNumberInput { Min = 0d };
        Assert.Equal(0d, input.ClampValue(0d));
    }

    [Fact]
    public void ClampValue_At_Max_Boundary_Should_Return_Max()
    {
        var input = new AvNumberInput { Max = 100d };
        Assert.Equal(100d, input.ClampValue(100d));
    }

    #endregion

    #region RoundToPrecision

    [Fact]
    public void RoundToPrecision_MinusOne_Should_Pass_Through()
    {
        var input = new AvNumberInput { Precision = -1 };
        Assert.Equal(3.14159265, input.RoundToPrecision(3.14159265));
    }

    [Fact]
    public void RoundToPrecision_Zero_Should_Round_To_Integer()
    {
        var input = new AvNumberInput { Precision = 0 };
        Assert.Equal(3d, input.RoundToPrecision(3.4d));
        Assert.Equal(4d, input.RoundToPrecision(3.6d));
    }

    [Fact]
    public void RoundToPrecision_Two_Should_Round_Two_Decimals()
    {
        var input = new AvNumberInput { Precision = 2 };
        Assert.Equal(3.14d, input.RoundToPrecision(3.141d));
        Assert.Equal(3.15d, input.RoundToPrecision(3.145d)); // AwayFromZero
    }

    [Fact]
    public void RoundToPrecision_Negative_Values_Should_Round_Symmetrically()
    {
        var input = new AvNumberInput { Precision = 0 };
        Assert.Equal(-4d, input.RoundToPrecision(-3.6d));
        Assert.Equal(-3d, input.RoundToPrecision(-3.4d));
    }

    #endregion

    #region GetFormatString

    [Fact]
    public void GetFormatString_MinusOne_Should_Be_G()
    {
        var input = new AvNumberInput { Precision = -1 };
        Assert.Equal("G", input.GetFormatString());
    }

    [Fact]
    public void GetFormatString_Zero_Should_Be_F0()
    {
        var input = new AvNumberInput { Precision = 0 };
        Assert.Equal("F0", input.GetFormatString());
    }

    [Fact]
    public void GetFormatString_Two_Should_Be_F2()
    {
        var input = new AvNumberInput { Precision = 2 };
        Assert.Equal("F2", input.GetFormatString());
    }

    [Fact]
    public void GetFormatString_Four_Should_Be_F4()
    {
        var input = new AvNumberInput { Precision = 4 };
        Assert.Equal("F4", input.GetFormatString());
    }

    #endregion

    #region FormatValue

    [Fact]
    public void FormatValue_Default_Precision_MinusOne_Should_Use_G()
    {
        var input = new AvNumberInput { Value = 1234.5678 };
        Assert.Equal("1234.5678", input.FormatValue(1234.5678));
    }

    [Fact]
    public void FormatValue_Precision_Zero_Should_Use_F0()
    {
        var input = new AvNumberInput { Precision = 0 };
        Assert.Equal("5", input.FormatValue(5.4d));
    }

    [Fact]
    public void FormatValue_Precision_Two_Should_Use_F2()
    {
        var input = new AvNumberInput { Precision = 2 };
        Assert.Equal("3.14", input.FormatValue(3.14159d));
    }

    [Fact]
    public void FormatValue_Custom_Formatter_Should_Override_Default()
    {
        var input = new AvNumberInput
        {
            Formatter = v => $"${v:F2}"
        };
        Assert.Equal("$12.50", input.FormatValue(12.5d));
    }

    [Fact]
    public void FormatValue_Negative_Should_Preserve_Sign()
    {
        var input = new AvNumberInput { Precision = 1 };
        Assert.Equal("-3.1", input.FormatValue(-3.14d));
    }

    #endregion
}
