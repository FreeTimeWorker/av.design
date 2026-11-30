using Avalonia;
using Avalonia.Controls;
using Av.Space.Controls;
using Av.Space.Enums;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Divider.Tests;

/// <summary>
/// AvSpacePanel 布局逻辑测试（Measure / Arrange）。
/// <para>详细规格：<c>Av.Space.md</c> §6.3 / §8 —— Wrap=false 等价带间距 StackPanel；
/// Wrap=true 仿 WrapPanel，行间距 = 行内间距 = Spacing。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSpacePanelTests
{
    /// <summary>固定尺寸子元素（确定性 DesiredSize，规避字体/主题测量差异）。</summary>
    private sealed class FixedSizeElement : Control
    {
        private readonly Size _size;
        public FixedSizeElement(double width, double height) => _size = new Size(width, height);
        protected override Size MeasureOverride(Size availableSize) => _size;
    }

    #region 默认值

    [AvaloniaFact]
    public void Defaults_Are_Horizontal_ZeroSpacing_NoWrap()
    {
        var panel = new AvSpacePanel();
        Assert.Equal(SpaceDirection.Horizontal, panel.Direction);
        Assert.Equal(0d, panel.Spacing);
        Assert.False(panel.Wrap);
    }

    #endregion

    #region Measure（Wrap=false）

    [AvaloniaFact]
    public void Measure_Horizontal_NoWrap_Accumulates_Width_With_Spacing()
    {
        var panel = new AvSpacePanel { Spacing = 10 };
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));

        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Assert.Equal(new Size(170, 30), panel.DesiredSize); // 50*3 + 10*2
    }

    [AvaloniaFact]
    public void Measure_Vertical_NoWrap_Accumulates_Height_With_Spacing()
    {
        var panel = new AvSpacePanel { Direction = SpaceDirection.Vertical, Spacing = 10 };
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));

        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Assert.Equal(new Size(50, 110), panel.DesiredSize); // 30*3 + 10*2
    }

    [AvaloniaFact]
    public void Measure_Horizontal_NoWrap_CrossAxis_Is_Max_Child()
    {
        var panel = new AvSpacePanel();
        panel.Children.Add(new FixedSizeElement(50, 20));
        panel.Children.Add(new FixedSizeElement(50, 40));

        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        Assert.Equal(new Size(100, 40), panel.DesiredSize);
    }

    #endregion

    #region Measure（Wrap=true）

    [AvaloniaFact]
    public void Measure_Wrap_True_Adds_Line_Height_For_Wrapped_Row()
    {
        var panel = new AvSpacePanel { Spacing = 10, Wrap = true };
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));

        // 可用宽度 120：两个 50 + 间距 10 = 110 放得下，第三个放不下 → 换行
        panel.Measure(new Size(120, double.PositiveInfinity));

        // 行1 宽 110、行2 宽 50 → 总宽 110；高 = 30 + 10（行距） + 30 = 70
        Assert.Equal(new Size(110, 70), panel.DesiredSize);
    }

    [AvaloniaFact]
    public void Measure_Wrap_True_Fits_All_In_One_Line_When_Wide_Enough()
    {
        var panel = new AvSpacePanel { Spacing = 10, Wrap = true };
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));
        panel.Children.Add(new FixedSizeElement(50, 30));

        panel.Measure(new Size(300, double.PositiveInfinity));

        Assert.Equal(new Size(170, 30), panel.DesiredSize);
    }

    [AvaloniaFact]
    public void Measure_Wrap_True_Vertical_Wraps_On_Height()
    {
        var panel = new AvSpacePanel { Direction = SpaceDirection.Vertical, Spacing = 5, Wrap = true };
        panel.Children.Add(new FixedSizeElement(40, 30));
        panel.Children.Add(new FixedSizeElement(40, 30));
        panel.Children.Add(new FixedSizeElement(40, 30));

        // 可用高度 70：30+5+30=65 放得下两个，第三个放不下 → 换行
        panel.Measure(new Size(double.PositiveInfinity, 70));

        // 行1 高 65、行2 高 30 → 总高 65；宽 = 40 + 5（列距） + 40 = 85
        Assert.Equal(new Size(85, 65), panel.DesiredSize);
    }

    #endregion

    #region Arrange（Wrap=false）

    [AvaloniaFact]
    public void Arrange_Horizontal_NoWrap_Positions_Children_Sequentially()
    {
        var panel = new AvSpacePanel { Spacing = 10 };
        var a = new FixedSizeElement(50, 30);
        var b = new FixedSizeElement(50, 30);
        var c = new FixedSizeElement(50, 30);
        panel.Children.Add(a);
        panel.Children.Add(b);
        panel.Children.Add(c);

        panel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        panel.Arrange(new Rect(0, 0, 200, 30));

        Assert.Equal(0d, a.Bounds.X);
        Assert.Equal(60d, b.Bounds.X);
        Assert.Equal(120d, c.Bounds.X);
    }

    #endregion
}
