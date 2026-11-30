using Avalonia.Animation.Easings;
using Av.Theme.Tokens;
using Xunit;

namespace Av.Theme.Tests;

/// <summary>
/// MotionTokens.MaterializeEasing 物化契约测试。
/// 规格来源：代码意图 —— 名称先走 Easing.Parse，失败后按主题系统常用名映射，最终回退 CubicEaseInOut。
/// </summary>
public class MotionTokensTests
{
    [Fact]
    public void Linear_Produces_LinearEasing()
    {
        Assert.IsType<LinearEasing>(MotionTokens.MaterializeEasing("Linear"));
    }

    [Fact]
    public void CubicOut_Produces_CubicEaseOut()
    {
        Assert.IsType<CubicEaseOut>(MotionTokens.MaterializeEasing("CubicOut"));
    }

    [Fact]
    public void Decelerate_Produces_CubicEaseOut()
    {
        Assert.IsType<CubicEaseOut>(MotionTokens.MaterializeEasing("Decelerate"));
    }

    [Fact]
    public void Accelerate_Produces_CubicEaseIn()
    {
        Assert.IsType<CubicEaseIn>(MotionTokens.MaterializeEasing("Accelerate"));
    }

    [Fact]
    public void CubicInOut_Produces_CubicEaseInOut()
    {
        Assert.IsType<CubicEaseInOut>(MotionTokens.MaterializeEasing("CubicInOut"));
    }

    [Fact]
    public void Standard_Produces_CubicEaseInOut()
    {
        Assert.IsType<CubicEaseInOut>(MotionTokens.MaterializeEasing("Standard"));
    }

    [Fact]
    public void Emphasized_Produces_BackEaseOut()
    {
        Assert.IsType<BackEaseOut>(MotionTokens.MaterializeEasing("Emphasized"));
    }

    [Fact]
    public void Unknown_Name_Falls_Back_To_CubicEaseInOut_Without_Throwing()
    {
        var result = MotionTokens.MaterializeEasing("NopeThisIsNotAnEasing");
        Assert.IsType<CubicEaseInOut>(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Empty_Or_Null_Falls_Back_To_CubicEaseInOut(string? raw)
    {
        Assert.IsType<CubicEaseInOut>(MotionTokens.MaterializeEasing(raw!));
    }

    [Fact]
    public void All_Results_Are_Easing_Instances()
    {
        foreach (var name in new[] { "Linear", "CubicIn", "CubicOut", "CubicInOut", "BackIn", "BackOut", "Standard", "Emphasized" })
        {
            Assert.IsAssignableFrom<Easing>(MotionTokens.MaterializeEasing(name));
        }
    }
}
