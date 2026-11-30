using Avalonia;
using Av.Progress.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>
/// CircleProgressView（圆形进度绘制控件）契约测试。
/// <para>详细规格：<c>Av.Progress.md</c> §2.4 / §11.4 / §15 用例 13-14 ——
/// Percent 绘制时钳制 [0,100]；StrokeWidth 参与测量（<c>StrokeWidth * 2 + 10</c>）。</para>
/// </summary>
[Collection("Avalonia")]
public class CircleProgressViewTests
{
    [AvaloniaFact]
    public void Percent_Default_Is_Zero()
    {
        var v = new CircleProgressView();
        Assert.Equal(0d, v.Percent);
    }

    [AvaloniaFact]
    public void StrokeWidth_Default_Is_Six()
    {
        var v = new CircleProgressView();
        Assert.Equal(6d, v.StrokeWidth);
    }

    [AvaloniaFact]
    public void TrackBrush_Default_Is_Null()
    {
        var v = new CircleProgressView();
        Assert.Null(v.TrackBrush);
    }

    [AvaloniaFact]
    public void FillBrush_Default_Is_Null()
    {
        var v = new CircleProgressView();
        Assert.Null(v.FillBrush);
    }

    [AvaloniaFact]
    public void Percent_Set_Persists()
    {
        var v = new CircleProgressView { Percent = 75 };
        Assert.Equal(75d, v.Percent);
    }

    [AvaloniaFact]
    public void StrokeWidth_Set_Persists()
    {
        var v = new CircleProgressView { StrokeWidth = 10 };
        Assert.Equal(10d, v.StrokeWidth);
    }

    [AvaloniaFact]
    public void Measure_Returns_StrokeWidth_Times_Two_Plus_Ten()
    {
        var v = new CircleProgressView { StrokeWidth = 6 };
        v.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.Equal(new Size(22, 22), v.DesiredSize);
    }

    [AvaloniaFact]
    public void Measure_Updates_When_StrokeWidth_Changes()
    {
        var v = new CircleProgressView();
        v.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.Equal(new Size(22, 22), v.DesiredSize);

        v.StrokeWidth = 10;
        v.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.Equal(new Size(30, 30), v.DesiredSize);
    }

    [AvaloniaFact]
    public void Measure_With_Zero_StrokeWidth_Returns_Ten()
    {
        var v = new CircleProgressView { StrokeWidth = 0 };
        v.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.Equal(new Size(10, 10), v.DesiredSize);
    }
}
