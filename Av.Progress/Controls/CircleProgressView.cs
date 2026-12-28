using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Av.Progress.Controls;

/// <summary>
/// CircleProgressView：圆形进度条绘制控件。
/// 使用 DrawingContext 绘制背景圆弧和前景圆弧。
/// </summary>
public class CircleProgressView : Control
{
    #region Styled Properties

    /// <summary>
    /// 进度百分比（0~100）的样式属性。
    /// </summary>
    public static readonly StyledProperty<double> PercentProperty =
        AvaloniaProperty.Register<CircleProgressView, double>(nameof(Percent));

    /// <summary>
    /// 圆弧线宽（像素）的样式属性，默认 <c>6</c>。
    /// </summary>
    public static readonly StyledProperty<double> StrokeWidthProperty =
        AvaloniaProperty.Register<CircleProgressView, double>(nameof(StrokeWidth), 6);

    /// <summary>
    /// 底环画刷的样式属性。
    /// </summary>
    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<CircleProgressView, IBrush?>(nameof(TrackBrush));

    /// <summary>
    /// 前景弧画刷的样式属性。
    /// </summary>
    public static readonly StyledProperty<IBrush?> FillBrushProperty =
        AvaloniaProperty.Register<CircleProgressView, IBrush?>(nameof(FillBrush));

    #endregion

    static CircleProgressView()
    {
        PercentProperty.Changed.AddClassHandler<CircleProgressView>((o, _) => o.InvalidateVisual());
        StrokeWidthProperty.Changed.AddClassHandler<CircleProgressView>((o, _) => o.InvalidateMeasure());
        TrackBrushProperty.Changed.AddClassHandler<CircleProgressView>((o, _) => o.InvalidateVisual());
        FillBrushProperty.Changed.AddClassHandler<CircleProgressView>((o, _) => o.InvalidateVisual());
        AffectsMeasure<CircleProgressView>(StrokeWidthProperty);
    }

    /// <summary>
    /// 进度值，单位是<b>百分比数值</b>（<c>0</c>–<c>100</c>，不是 0–1 的归一化比例）。默认 <c>0</c>。
    /// 绘制时用 <c>Math.Clamp(Percent, 0, 100)</c> 夹取，超出范围不会画错但也无额外提示；
    /// 小于等于 0 时不绘制前景弧（只画底环）。变更会触发 <c>InvalidateVisual</c>。
    /// 通常不直接设置本控件，而是由 <c>AvProgress.Percent</c> 通过模板绑定传入。
    /// </summary>
    public double Percent
    {
        get => GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    /// <summary>
    /// 圆弧线宽（像素）。默认 <c>6</c>。
    /// 同时决定控件期望尺寸（<c>MeasureOverride</c> 返回 <c>StrokeWidth * 2 + 10</c> 的正方形，并经 <c>AffectsMeasure</c> 触发重新测量）
    /// 与圆弧半径（<c>min(宽,高) / 2 - StrokeWidth / 2</c>）；半径算出来小于等于 0 时整个控件不绘制任何内容。
    /// </summary>
    public double StrokeWidth
    {
        get => GetValue(StrokeWidthProperty);
        set => SetValue(StrokeWidthProperty, value);
    }

    /// <summary>
    /// 底环（完整 360° 轨道）画刷。默认 <c>null</c>，即<b>不绘制底环</b>（Avalonia 默认主题把外层 <c>AvProgress</c> 绑定到
    /// <c>Av.Brush.Progress.CircleTrackBg</c>）。变更触发 <c>InvalidateVisual</c>。
    /// </summary>
    public IBrush? TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    /// <summary>
    /// 前景弧（从 12 点位置顺时针扫过 <see cref="Percent"/> 对应的角度、圆头线帽）画刷。默认 <c>null</c>，即<b>不绘制前景弧</b>。
    /// 变更触发 <c>InvalidateVisual</c>；<c>AvProgress</c> 会按 <c>:status-*</c> 伪类把它改成成功/警告/错误色。
    /// </summary>
    public IBrush? FillBrush
    {
        get => GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    /// <summary>
    /// 计算期望尺寸：返回边长为 <c>StrokeWidth * 2 + 10</c> 的正方形。
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = StrokeWidth * 2 + 10;
        return new Size(size, size);
    }

    /// <summary>
    /// 立即重绘：先按 <see cref="TrackBrush"/> 画一整圈底环，再按 <see cref="FillBrush"/> 从 12 点位置<b>顺时针</b>
    /// 扫过 <see cref="Percent"/> 对应的角度画前景弧。
    /// 圆心与半径取控件实际尺寸（<c>min(宽,高)/2</c>，再内缩半个 <see cref="StrokeWidth"/>），因此控件非正方形时按短边作圆；
    /// 半径小于等于 0 时直接返回、不绘制任何内容。前景弧用 <c>StreamGeometry</c> 单次构建，
    /// 扫过角度超过 180° 时置 <c>isLargeArc=true</c>。该方法只读属性、无副作用，由 Avalonia 渲染管线调用。
    /// </summary>
    public override void Render(DrawingContext context)
    {
        var stroke = StrokeWidth;
        var size = Math.Min(Bounds.Width, Bounds.Height);
        var center = size / 2;
        var radius = center - stroke / 2;

        if (radius <= 0) return;

        // 背景圆弧
        if (TrackBrush is not null)
        {
            context.DrawEllipse(
                null,
                new Pen(TrackBrush, stroke),
                new Avalonia.Point(center, center),
                radius, radius);
        }

        // 前景圆弧
        var percent = Math.Clamp(Percent, 0, 100);
        if (percent > 0 && FillBrush is not null)
        {
            var startAngle = 90.0; // 从顶部开始
            var sweepAngle = -percent / 100.0 * 360.0; // 顺时针

            var startRad = startAngle * Math.PI / 180.0;
            var endRad = (startAngle + sweepAngle) * Math.PI / 180.0;

            var startX = center + radius * Math.Cos(startRad);
            var startY = center - radius * Math.Sin(startRad);
            var endX = center + radius * Math.Cos(endRad);
            var endY = center - radius * Math.Sin(endRad);

            var isLargeArc = Math.Abs(sweepAngle) > 180;

            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(new Avalonia.Point(startX, startY), false);
                ctx.ArcTo(
                    new Avalonia.Point(endX, endY),
                    new Size(radius, radius),
                    0,
                    isLargeArc,
                    SweepDirection.Clockwise);
            }

            context.DrawGeometry(
                null,
                new Pen(FillBrush, stroke, null, PenLineCap.Round),
                geometry);
        }
    }
}
