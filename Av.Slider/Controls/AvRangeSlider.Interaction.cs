using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Slider.Enums;
using Av.Slider.Events;

namespace Av.Slider.Controls;

/// <summary>
/// AvRangeSlider 的交互逻辑：模板应用、键盘 / 鼠标 / 双 Thumb 拖拽事件、ClampRange / Snap-to-Tick 工具方法。
/// <para>详细说明见 <c>Av.RangeSlider.md</c> §11 / §12 / §13。</para>
/// </summary>
public partial class AvRangeSlider
{
    #region Constants

    /// <summary>大跳跃步长倍率（PageUp / PageDown）。</summary>
    private const double LargeStepMultiplier = 10.0;

    /// <summary>浮点容差。</summary>
    private const double Epsilon = 1e-10;

    #endregion

    #region Template

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 取消旧的 LostFocus 订阅
        RemoveHandler(LostFocusEvent, OnLostFocusHandler);

        base.OnApplyTemplate(e);

        // 解绑旧 PART 引用的事件
        if (_partTrack is not null)
        {
            _partTrack.RemoveHandler(PointerPressedEvent, OnTrackPointerPressed);
        }
        if (_partLowerThumb is not null)
        {
            _partLowerThumb.RemoveHandler(Thumb.DragStartedEvent, OnLowerThumbDragStarted);
            _partLowerThumb.RemoveHandler(Thumb.DragDeltaEvent, OnLowerThumbDragDelta);
            _partLowerThumb.RemoveHandler(Thumb.DragCompletedEvent, OnLowerThumbDragCompleted);
        }
        if (_partUpperThumb is not null)
        {
            _partUpperThumb.RemoveHandler(Thumb.DragStartedEvent, OnUpperThumbDragStarted);
            _partUpperThumb.RemoveHandler(Thumb.DragDeltaEvent, OnUpperThumbDragDelta);
            _partUpperThumb.RemoveHandler(Thumb.DragCompletedEvent, OnUpperThumbDragCompleted);
        }

        // 绑定新 PART 引用
        // 注：模板里 PART_Track 实际是 Border（含嵌套的 PART_SelectedTrack），
        // 而非 Avalonia.Controls.Primitives.Track。Border 仍可作为坐标系与 PointerPressed 接收者。
        _partTrack = e.NameScope.Find<Border>("PART_Track");
        _partSelectedTrack = e.NameScope.Find<Border>("PART_SelectedTrack");
        _partLowerThumb = e.NameScope.Find<Thumb>("PART_LowerThumb");
        _partUpperThumb = e.NameScope.Find<Thumb>("PART_UpperThumb");
        _partLowerTooltip = e.NameScope.Find<Border>("PART_LowerTooltip");
        _partUpperTooltip = e.NameScope.Find<Border>("PART_UpperTooltip");
        _partLowerTooltipText = e.NameScope.Find<TextBlock>("PART_LowerTooltipText");
        _partUpperTooltipText = e.NameScope.Find<TextBlock>("PART_UpperTooltipText");
        _partTrackPanel = e.NameScope.Find<Canvas>("PART_TrackPanel");
        _partTickBar = e.NameScope.Find<Canvas>("PART_TickBar");

        if (_partTrack is not null)
        {
            _partTrack.AddHandler(PointerPressedEvent, OnTrackPointerPressed, handledEventsToo: false);
        }
        if (_partLowerThumb is not null)
        {
            _partLowerThumb.AddHandler(Thumb.DragStartedEvent, OnLowerThumbDragStarted, handledEventsToo: false);
            _partLowerThumb.AddHandler(Thumb.DragDeltaEvent, OnLowerThumbDragDelta, handledEventsToo: false);
            _partLowerThumb.AddHandler(Thumb.DragCompletedEvent, OnLowerThumbDragCompleted, handledEventsToo: false);
        }
        if (_partUpperThumb is not null)
        {
            _partUpperThumb.AddHandler(Thumb.DragStartedEvent, OnUpperThumbDragStarted, handledEventsToo: false);
            _partUpperThumb.AddHandler(Thumb.DragDeltaEvent, OnUpperThumbDragDelta, handledEventsToo: false);
            _partUpperThumb.AddHandler(Thumb.DragCompletedEvent, OnUpperThumbDragCompleted, handledEventsToo: false);
        }

        // 订阅 LostFocus
        AddHandler(LostFocusEvent, OnLostFocusHandler);

        // 模板已就绪 → 第一次同步布局
        UpdateLayoutPositions();
        UpdateTooltipTexts();
        RefreshTickBar();
    }

    #endregion

    #region Layout

    /// <summary>Override:容器尺寸变化时重算所有 Thumb / SelectedTrack / Tooltip 位置。</summary>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateLayoutPositions();
    }

    /// <summary>把 LowerThumb / UpperThumb / SelectedTrack / 两个 Tooltip 放到正确的像素坐标上。</summary>
    private void UpdateLayoutPositions()
    {
        if (_partLowerThumb is null || _partUpperThumb is null || _partTrackPanel is null) return;

        // 等待控件加载完成
        if (!IsLoaded)
        {
            // 延迟执行，确保布局完成
            Avalonia.Threading.Dispatcher.UIThread.Post(() => UpdateLayoutPositions(), Avalonia.Threading.DispatcherPriority.Loaded);
            return;
        }

        // 使用控件自身的 Bounds（扣除 Margin 后）
        var controlW = Bounds.Width;
        var controlH = Bounds.Height;

        // 对于水平 Slider：trackW = 宽度, trackH = 高度
        // 对于垂直 Slider：trackW = 宽度（窄）, trackH = 高度（高）
        var trackW = controlW;
        var trackH = controlH;

        // 如果控件 Bounds 无效，尝试从 Canvas 获取
        if (trackW <= 0 || trackH <= 0)
        {
            trackW = _partTrackPanel.Bounds.Width;
            trackH = _partTrackPanel.Bounds.Height;
        }

        // 最后尝试强制布局
        if (trackW <= 0 || trackH <= 0)
        {
            _partTrackPanel.Measure(global::Avalonia.Size.Infinity);
            _partTrackPanel.Arrange(new Rect(_partTrackPanel.DesiredSize));
            trackW = _partTrackPanel.Bounds.Width;
            trackH = _partTrackPanel.Bounds.Height;
            if (trackW <= 0 || trackH <= 0) return;
        }

        var thumbD = GetThumbDiameterBySize(Size);
        var trackThickness = GetTrackHeightBySize(Size);

        // 设置 PART_Track 的尺寸和位置
        if (_partTrack is not null)
        {
            if (Orientation == SliderOrientation.Horizontal)
            {
                // 水平模式：Track 和 Thumb 在底部对齐（thumbD 高度区域）
                var trackTop = trackH - thumbD + (thumbD - trackThickness) / 2;
                Canvas.SetLeft(_partTrack, 0);
                Canvas.SetTop(_partTrack, trackTop);
                _partTrack.Width = trackW;
                _partTrack.Height = trackThickness;
            }
            else
            {
                Canvas.SetLeft(_partTrack, (trackW - trackThickness) / 2);
                Canvas.SetTop(_partTrack, 0);
                _partTrack.Width = trackThickness;
                _partTrack.Height = trackH;
            }
        }

        var lowerRatio = ComputeLowerRatio();
        var upperRatio = ComputeUpperRatio();

        if (Orientation == SliderOrientation.Horizontal)
        {
            var trackTop = trackH - thumbD + (thumbD - trackThickness) / 2;
            var usableW = trackW - thumbD;
            var lowerX = lowerRatio * usableW;
            var upperX = upperRatio * usableW;

            // SelectedTrack:Lower-Upper 之间,含 Thumb 中心半宽
            if (_partSelectedTrack is not null)
            {
                Canvas.SetLeft(_partSelectedTrack, lowerX + thumbD / 2);
                Canvas.SetTop(_partSelectedTrack, trackTop);
                _partSelectedTrack.Width = Math.Max(0, upperX - lowerX);
                _partSelectedTrack.Height = trackThickness;
            }

            // Lower / Upper Thumb：垂直方向在底部对齐
            var thumbY = trackH - thumbD;
            Canvas.SetLeft(_partLowerThumb, lowerX);
            Canvas.SetTop(_partLowerThumb, thumbY);
            _partLowerThumb.Width = thumbD;
            _partLowerThumb.Height = thumbD;
            Canvas.SetLeft(_partUpperThumb, upperX);
            Canvas.SetTop(_partUpperThumb, thumbY);
            _partUpperThumb.Width = thumbD;
            _partUpperThumb.Height = thumbD;

            // Tooltip
            UpdateTooltipPosition(_partLowerTooltip, lowerX, thumbY, thumbD, horizontal: true);
            UpdateTooltipPosition(_partUpperTooltip, upperX, thumbY, thumbD, horizontal: true);
        }
        else
        {
            // 垂直方向:底 = Min,顶 = Max
            var trackLeft = (trackW - trackThickness) / 2;
            var usableH = trackH - thumbD;
            var lowerY = (1 - lowerRatio) * usableH;
            var upperY = (1 - upperRatio) * usableH;

            if (_partSelectedTrack is not null)
            {
                Canvas.SetLeft(_partSelectedTrack, trackLeft);
                Canvas.SetTop(_partSelectedTrack, upperY + thumbD / 2);
                _partSelectedTrack.Width = trackThickness;
                _partSelectedTrack.Height = Math.Max(0, lowerY - upperY);
            }

            var thumbX = (trackW - thumbD) / 2;
            Canvas.SetLeft(_partLowerThumb, thumbX);
            Canvas.SetTop(_partLowerThumb, lowerY);
            _partLowerThumb.Width = thumbD;
            _partLowerThumb.Height = thumbD;
            Canvas.SetLeft(_partUpperThumb, thumbX);
            Canvas.SetTop(_partUpperThumb, upperY);
            _partUpperThumb.Width = thumbD;
            _partUpperThumb.Height = thumbD;

            UpdateTooltipPosition(_partLowerTooltip, thumbX, lowerY, thumbD, horizontal: false);
            UpdateTooltipPosition(_partUpperTooltip, thumbX, upperY, thumbD, horizontal: false);
        }

        // 同步 Tooltip 显示文本
        UpdateTooltipTexts();
    }

    /// <summary>把 Tooltip 放到 Thumb 上方/右侧,水平居中(垂直模式放左侧)。</summary>
    private void UpdateTooltipPosition(Border? tooltip, double thumbPos, double thumbCross, double thumbD, bool horizontal)
    {
        if (tooltip is null) return;
        tooltip.Measure(global::Avalonia.Size.Infinity);
        var ttW = tooltip.DesiredSize.Width;
        var ttH = tooltip.DesiredSize.Height;
        if (horizontal)
        {
            var left = thumbPos + thumbD / 2 - ttW / 2;
            var top = thumbCross - ttH - 8;
            Canvas.SetLeft(tooltip, left);
            Canvas.SetTop(tooltip, Math.Max(0, top));
        }
        else
        {
            var left = thumbCross + thumbD + 8;
            var top = thumbPos + thumbD / 2 - ttH / 2;
            Canvas.SetLeft(tooltip, left);
            Canvas.SetTop(tooltip, Math.Max(0, top));
        }
    }

    /// <summary>当前 LowerValue 归一化到 [0,1]。</summary>
    private double ComputeLowerRatio()
    {
        var min = Min;
        var max = Max;
        if (Math.Abs(max - min) < Epsilon) return 0d;
        return Math.Clamp((LowerValue - min) / (max - min), 0d, 1d);
    }

    /// <summary>当前 UpperValue 归一化到 [0,1]。</summary>
    private double ComputeUpperRatio()
    {
        var min = Min;
        var max = Max;
        if (Math.Abs(max - min) < Epsilon) return 0d;
        return Math.Clamp((UpperValue - min) / (max - min), 0d, 1d);
    }

    /// <summary>更新 Lower / Upper Tooltip 的文本（使用 TooltipFormat 格式化）。</summary>
    private void UpdateTooltipTexts()
    {
        var fmt = string.IsNullOrEmpty(TooltipFormat) ? "G" : TooltipFormat;
        _partLowerTooltipText?.SetValue(TextBlock.TextProperty, LowerValue.ToString(fmt));
        _partUpperTooltipText?.SetValue(TextBlock.TextProperty, UpperValue.ToString(fmt));
    }

    /// <summary>重建 PART_TickBar 中的 Tick 标记。TickPlacement=None 时清空。</summary>
    private void RefreshTickBar()
    {
        if (_partTickBar is null) return;
        _partTickBar.Children.Clear();

        if (TickPlacement == SliderTickPlacement.None) return;

        var min = Min;
        var max = Max;
        var ticks = new System.Collections.Generic.List<double>();
        var explicitTicks = Ticks;
        if (explicitTicks is not null)
        {
            foreach (var t in explicitTicks)
            {
                if (t >= min - Epsilon && t <= max + Epsilon) ticks.Add(t);
            }
        }
        else if (TickFrequency > 0)
        {
            for (var v = min; v <= max + Epsilon; v += TickFrequency)
            {
                ticks.Add(v);
            }
        }

        var thumbD = GetThumbDiameterBySize(Size);
        var trackThickness = GetTrackHeightBySize(Size);
        var tickLen = trackThickness + 4;

        foreach (var tickValue in ticks)
        {
            var ratio = Math.Abs(max - min) < Epsilon
                ? 0d
                : Math.Clamp((tickValue - min) / (max - min), 0d, 1d);
            var tick = new Border
            {
                Width = 2,
                Height = tickLen,
                CornerRadius = new CornerRadius(2),
                Classes = { "tick" },
            };

            if (Orientation == SliderOrientation.Horizontal)
            {
                tick.Width = 2;
                tick.Height = tickLen;
                var usableW = _partTrackPanel?.Bounds.Width ?? 0;
                Canvas.SetLeft(tick, ratio * (usableW - thumbD) + thumbD / 2 - 1);
                Canvas.SetTop(tick, -tickLen - 2);
                switch (TickPlacement)
                {
                    case SliderTickPlacement.BottomRight:
                        Canvas.SetTop(tick, trackThickness + 2);
                        break;
                    case SliderTickPlacement.Outside:
                        tick.Height = tickLen * 2 + trackThickness + 4;
                        Canvas.SetTop(tick, -tickLen - 2);
                        break;
                    case SliderTickPlacement.Inside:
                        tick.Height = trackThickness;
                        Canvas.SetTop(tick, 0);
                        break;
                }
            }
            else
            {
                tick.Width = tickLen;
                tick.Height = 2;
                var trackH = _partTrackPanel?.Bounds.Height ?? 0;
                Canvas.SetTop(tick, (1 - ratio) * (trackH - thumbD) + thumbD / 2 - 1);
                Canvas.SetLeft(tick, -tickLen - 2);
                switch (TickPlacement)
                {
                    case SliderTickPlacement.BottomRight:
                        Canvas.SetLeft(tick, trackThickness + 2);
                        break;
                    case SliderTickPlacement.Outside:
                        tick.Width = tickLen * 2 + trackThickness + 4;
                        Canvas.SetLeft(tick, -tickLen - 2);
                        break;
                    case SliderTickPlacement.Inside:
                        tick.Width = trackThickness;
                        Canvas.SetLeft(tick, 0);
                        break;
                }
            }

            _partTickBar.Children.Add(tick);
        }
    }

    #endregion

    #region Keyboard

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (IsReadOnly || !IsEnabled) return;

        var step = Step > 0 ? Step : 1d;
        var largeStep = step * LargeStepMultiplier;
        var handled = true;

        switch (e.Key)
        {
            case Key.Left:
            case Key.Down:
                // 方向键 → 移动 Lower
                ApplyDelta(-step, RangeThumb.Lower, SliderValueChangeSource.Keyboard);
                break;
            case Key.Right:
            case Key.Up:
                ApplyDelta(step, RangeThumb.Upper, SliderValueChangeSource.Keyboard);
                break;
            case Key.PageUp:
                ApplyDelta(largeStep, RangeThumb.Upper, SliderValueChangeSource.Keyboard);
                break;
            case Key.PageDown:
                ApplyDelta(-largeStep, RangeThumb.Lower, SliderValueChangeSource.Keyboard);
                break;
            case Key.Home:
                SetValueCore(Min, RangeThumb.Lower, SliderValueChangeSource.Keyboard);
                break;
            case Key.End:
                SetValueCore(Max, RangeThumb.Upper, SliderValueChangeSource.Keyboard);
                break;
            case Key.Enter:
                CommitRange(SliderValueCommitSource.Enter, isUserInitiated: true);
                break;
            case Key.Escape:
                // Escape 还原到 _committedLower / _committedUpper
                SetValueCore(_committedLower, RangeThumb.Lower, SliderValueChangeSource.Keyboard);
                SetValueCore(_committedUpper, RangeThumb.Upper, SliderValueChangeSource.Keyboard);
                CommitRange(SliderValueCommitSource.Escape, isUserInitiated: true);
                _suppressKeyDown = true;
                break;
            default:
                handled = false;
                break;
        }

        if (handled) e.Handled = true;
        if (_suppressKeyDown)
        {
            e.Handled = true;
            _suppressKeyDown = false;
        }
    }

    #endregion

    #region Pointer — Track Click (近端优先)

    private void OnTrackPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;

        var props = e.GetCurrentPoint(this).Properties;
        if (!props.IsLeftButtonPressed) return;

        var track = _partTrack;
        if (track is null) return;

        var point = e.GetPosition(track);
        var trackLength = Orientation == SliderOrientation.Horizontal
            ? track.Bounds.Width
            : track.Bounds.Height;
        if (trackLength <= 0) return;

        var ratio = Orientation == SliderOrientation.Horizontal
            ? point.X / trackLength
            : 1.0 - (point.Y / trackLength);
        ratio = Math.Clamp(ratio, 0.0, 1.0);

        var min = Min;
        var max = Max;
        var rawValue = min + (max - min) * ratio;

        // 近端优先：哪一侧 Thumb 距离点击位置更近，就移动哪一侧
        var distToLower = Math.Abs(rawValue - LowerValue);
        var distToUpper = Math.Abs(rawValue - UpperValue);
        var changedThumb = distToLower <= distToUpper ? RangeThumb.Lower : RangeThumb.Upper;
        var snapped = SnapToAllowed(rawValue);
        SetValueCore(snapped, changedThumb, SliderValueChangeSource.TrackClick);

        e.Handled = true;
    }

    #endregion

    #region LowerThumb Drag (Avalonia Thumb.DragDelta)

    private void OnLowerThumbDragStarted(object? sender, VectorEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;

        _isLowerDragging = true;
        _committedLower = LowerValue;
        _committedUpper = UpperValue;
        RefreshIsDraggingFlags();
        RaiseEvent(new RoutedEventArgs(LowerDragStartedEvent, this));
    }

    private void OnLowerThumbDragDelta(object? sender, VectorEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        if (_partTrackPanel is null) return;

        // 使用控件自身的 Bounds，因为 Canvas 的 Bounds 可能尚未就绪
        // 对于水平和垂直：trackW = 控件宽度, trackH = 控件高度
        var trackW = Bounds.Width;
        var trackH = Bounds.Height;

        // 如果 Bounds 无效，尝试从 Canvas 获取
        if (trackW <= 0 || trackH <= 0)
        {
            trackW = _partTrackPanel.Bounds.Width;
            trackH = _partTrackPanel.Bounds.Height;
        }

        // 最后尝试强制布局
        if (trackW <= 0 || trackH <= 0)
        {
            _partTrackPanel.Measure(global::Avalonia.Size.Infinity);
            _partTrackPanel.Arrange(new Rect(_partTrackPanel.DesiredSize));
            trackW = _partTrackPanel.Bounds.Width;
            trackH = _partTrackPanel.Bounds.Height;
            if (trackW <= 0 || trackH <= 0) return;
        }

        var thumbD = GetThumbDiameterBySize(Size);
        var trackLength = Orientation == SliderOrientation.Horizontal
            ? trackW - thumbD
            : trackH - thumbD;
        if (trackLength <= 0) return;

        var currentRatio = ComputeLowerRatio();
        var currentPx = Orientation == SliderOrientation.Horizontal
            ? currentRatio * trackLength
            : (1 - currentRatio) * trackLength;
        var deltaPx = Orientation == SliderOrientation.Horizontal
            ? e.Vector.X
            : e.Vector.Y;
        var newPx = currentPx + deltaPx;
        var newRatio = Orientation == SliderOrientation.Horizontal
            ? newPx / trackLength
            : 1.0 - (newPx / trackLength);
        newRatio = Math.Clamp(newRatio, 0.0, 1.0);

        var min = Min;
        var max = Max;
        var raw = min + (max - min) * newRatio;
        var snapped = SnapToAllowed(raw);
        SetValueCore(snapped, RangeThumb.Lower, SliderValueChangeSource.Pointer);
    }

    private void OnLowerThumbDragCompleted(object? sender, VectorEventArgs e)
    {
        if (!_isLowerDragging) return;

        _isLowerDragging = false;
        RefreshIsDraggingFlags();
        RaiseEvent(new RoutedEventArgs(LowerDragCompletedEvent, this));
        CommitRange(SliderValueCommitSource.DragCompleted, isUserInitiated: true);
    }

    #endregion

    #region UpperThumb Drag (Avalonia Thumb.DragDelta)

    private void OnUpperThumbDragStarted(object? sender, VectorEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;

        _isUpperDragging = true;
        _committedLower = LowerValue;
        _committedUpper = UpperValue;
        RefreshIsDraggingFlags();
        RaiseEvent(new RoutedEventArgs(UpperDragStartedEvent, this));
    }

    private void OnUpperThumbDragDelta(object? sender, VectorEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        if (_partTrackPanel is null) return;

        // 使用控件自身的 Bounds，因为 Canvas 的 Bounds 可能尚未就绪
        // 对于水平和垂直：trackW = 控件宽度, trackH = 控件高度
        var trackW = Bounds.Width;
        var trackH = Bounds.Height;

        // 如果 Bounds 无效，尝试从 Canvas 获取
        if (trackW <= 0 || trackH <= 0)
        {
            trackW = _partTrackPanel.Bounds.Width;
            trackH = _partTrackPanel.Bounds.Height;
        }

        // 最后尝试强制布局
        if (trackW <= 0 || trackH <= 0)
        {
            _partTrackPanel.Measure(global::Avalonia.Size.Infinity);
            _partTrackPanel.Arrange(new Rect(_partTrackPanel.DesiredSize));
            trackW = _partTrackPanel.Bounds.Width;
            trackH = _partTrackPanel.Bounds.Height;
            if (trackW <= 0 || trackH <= 0) return;
        }

        var thumbD = GetThumbDiameterBySize(Size);
        var trackLength = Orientation == SliderOrientation.Horizontal
            ? trackW - thumbD
            : trackH - thumbD;
        if (trackLength <= 0) return;

        var currentRatio = ComputeUpperRatio();
        var currentPx = Orientation == SliderOrientation.Horizontal
            ? currentRatio * trackLength
            : (1 - currentRatio) * trackLength;
        var deltaPx = Orientation == SliderOrientation.Horizontal
            ? e.Vector.X
            : e.Vector.Y;
        var newPx = currentPx + deltaPx;
        var newRatio = Orientation == SliderOrientation.Horizontal
            ? newPx / trackLength
            : 1.0 - (newPx / trackLength);
        newRatio = Math.Clamp(newRatio, 0.0, 1.0);

        var min = Min;
        var max = Max;
        var raw = min + (max - min) * newRatio;
        var snapped = SnapToAllowed(raw);
        SetValueCore(snapped, RangeThumb.Upper, SliderValueChangeSource.Pointer);
    }

    private void OnUpperThumbDragCompleted(object? sender, VectorEventArgs e)
    {
        if (!_isUpperDragging) return;

        _isUpperDragging = false;
        RefreshIsDraggingFlags();
        RaiseEvent(new RoutedEventArgs(UpperDragCompletedEvent, this));
        CommitRange(SliderValueCommitSource.DragCompleted, isUserInitiated: true);
    }

    #endregion

    #region Focus

    /// <summary>失焦处理函数：触发 RangeCommitted(LostFocus)。</summary>
    private void OnLostFocusHandler(object? sender, RoutedEventArgs e)
    {
        if (!Equals(sender, this)) return;
        CommitRange(SliderValueCommitSource.LostFocus, isUserInitiated: false);
    }

    /// <summary>控件脱离视觉树时强制结束拖拽并提交。</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_isLowerDragging)
        {
            _isLowerDragging = false;
            RefreshIsDraggingFlags();
            RaiseEvent(new RoutedEventArgs(LowerDragCompletedEvent, this));
            CommitRange(SliderValueCommitSource.DragCompleted, isUserInitiated: false);
        }
        if (_isUpperDragging)
        {
            _isUpperDragging = false;
            RefreshIsDraggingFlags();
            RaiseEvent(new RoutedEventArgs(UpperDragCompletedEvent, this));
            CommitRange(SliderValueCommitSource.DragCompleted, isUserInitiated: false);
        }
    }

    #endregion

    #region 工具方法

    /// <summary>
    /// 应用相对增量到指定 Thumb，自动 Clamp + Step 对齐 + Snap-to-Tick + RangeOverlap 修正。
    /// </summary>
    private void ApplyDelta(double delta, RangeThumb thumb, SliderValueChangeSource source)
    {
        var current = thumb == RangeThumb.Lower ? LowerValue : UpperValue;
        var newVal = SnapToAllowed(current + delta);
        SetValueCore(newVal, thumb, source);
    }

    /// <summary>
    /// 直接设置 LowerValue 或 UpperValue 并触发 RangeChanged 事件。
    /// 先 Clamp 到 [Min,Max]，再用 ClampRange 做 MinRange/MaxRange/AllowOverlap 约束。
    /// </summary>
    private void SetValueCore(double newVal, RangeThumb thumb, SliderValueChangeSource source)
    {
        var clamped = Clamp(newVal);
        var currentLower = LowerValue;
        var currentUpper = UpperValue;

        // 用 ClampRange 对 (lower, upper) 做联合约束
        var (newLower, newUpper) = thumb == RangeThumb.Lower
            ? ClampRange(clamped, currentUpper)
            : ClampRange(currentLower, clamped);

        _pendingChangeSource = source;
        if (thumb == RangeThumb.Lower)
        {
            if (Math.Abs(newLower - currentLower) >= Epsilon)
                SetValue(LowerValueProperty, newLower);
            // ClampRange 可能连带调整了 upper
            if (Math.Abs(newUpper - currentUpper) >= Epsilon)
                SetValue(UpperValueProperty, newUpper);
        }
        else
        {
            if (Math.Abs(newUpper - currentUpper) >= Epsilon)
                SetValue(UpperValueProperty, newUpper);
            if (Math.Abs(newLower - currentLower) >= Epsilon)
                SetValue(LowerValueProperty, newLower);
        }
    }

    /// <summary>
    /// Clamp 到 [Min, Max] 范围。
    /// </summary>
    public double Clamp(double value)
    {
        if (value < Min) return Min;
        if (value > Max) return Max;
        return value;
    }

    /// <summary>
    /// 修正后的 Range 重叠 / 最小最大范围约束（核心算法 ClampRange）。
    /// </summary>
    public (double lower, double upper) ClampRange(double newLower, double newUpper)
    {
        var lower = Clamp(newLower);
        var upper = Clamp(newUpper);

        if (AllowOverlap)
        {
            return (lower, upper);
        }

        // 不允许重叠 → 强制 lower ≤ upper
        if (lower > upper)
        {
            // 哪一侧更接近原值？
            var newLowerDist = Math.Abs(lower - LowerValue);
            var newUpperDist = Math.Abs(upper - UpperValue);
            if (newLowerDist <= newUpperDist)
            {
                lower = upper;
            }
            else
            {
                upper = lower;
            }
        }

        // MinRange 强制：|upper - lower| ≥ minR
        if (MinRange is double minR && (upper - lower) < minR - Epsilon)
        {
            var min = Min;
            var max = Max;

            // 尝试保持中点扩展；若中点扩展后越界，则贴边并保证另一侧满足 minR
            var mid = (upper + lower) / 2;
            var candidateLower = mid - minR / 2;
            var candidateUpper = mid + minR / 2;

            if (candidateLower >= min && candidateUpper <= max)
            {
                lower = candidateLower;
                upper = candidateUpper;
            }
            else if (candidateLower < min)
            {
                // 贴下界：lower = min，upper = min + minR（若越上界则上界优先）
                lower = min;
                upper = Math.Min(max, min + minR);
            }
            else // candidateUpper > max
            {
                upper = max;
                lower = Math.Max(min, max - minR);
            }
        }

        // MaxRange 强制：|upper - lower| ≤ maxR
        if (MaxRange is double maxR && (upper - lower) > maxR + Epsilon)
        {
            var min = Min;
            var max = Max;

            var mid = (upper + lower) / 2;
            var candidateLower = mid - maxR / 2;
            var candidateUpper = mid + maxR / 2;

            if (candidateLower >= min && candidateUpper <= max)
            {
                lower = candidateLower;
                upper = candidateUpper;
            }
            else if (candidateLower < min)
            {
                lower = min;
                upper = min + maxR;
            }
            else // candidateUpper > max
            {
                upper = max;
                lower = max - maxR;
            }
        }

        return (lower, upper);
    }

    /// <summary>
    /// Step 对齐 + Snap-to-Tick。先做 Step 对齐，再做 Snap-to-Tick。
    /// Step=0 表示连续模式（不进行 Step 对齐）。
    /// </summary>
    public double SnapToAllowed(double value)
    {
        var clamped = Clamp(value);
        var snapped = clamped;
        if (Step > 0)
        {
            snapped = Math.Round((clamped - (Min)) / Step) * Step + (Min);
            snapped = Clamp(snapped);
        }

        if (IsSnapToTick)
        {
            var explicitTicks = Ticks;
            if (explicitTicks is not null)
            {
                snapped = SnapToNearest(clamped, explicitTicks);
            }
            else if (TickFrequency > 0)
            {
                var origin = Min;
                var step2 = TickFrequency;
                snapped = Math.Round((clamped - origin) / step2) * step2 + origin;
                snapped = Clamp(snapped);
            }
        }

        return snapped;
    }

    /// <summary>从给定 tick 集合中找最接近 value 的 tick。</summary>
    private static double SnapToNearest(double value, System.Collections.Generic.IEnumerable<double> ticks)
    {
        double? best = null;
        double bestDist = double.PositiveInfinity;
        foreach (var t in ticks)
        {
            var d = Math.Abs(t - value);
            if (d < bestDist)
            {
                bestDist = d;
                best = t;
            }
        }
        return best ?? value;
    }

    /// <summary>提交当前范围（更新 CommittedLower/Upper 并触发 RangeCommitted）。</summary>
    private void CommitRange(SliderValueCommitSource source, bool isUserInitiated)
    {
        var oldCommittedLower = _committedLowerCache;
        var oldCommittedUpper = _committedUpperCache;
        _committedLower = LowerValue;
        _committedUpper = UpperValue;
        if (Math.Abs(_committedLower - _committedLowerCache) >= Epsilon)
        {
            _committedLowerCache = _committedLower;
            RaisePropertyChanged(CommittedLowerValueProperty, oldCommittedLower, _committedLowerCache);
        }
        if (Math.Abs(_committedUpper - _committedUpperCache) >= Epsilon)
        {
            _committedUpperCache = _committedUpper;
            RaisePropertyChanged(CommittedUpperValueProperty, oldCommittedUpper, _committedUpperCache);
        }
        RaiseEvent(new RangeValueChangeEventArgs(
            RangeCommittedEvent,
            this,
            oldCommittedLower,
            _committedLowerCache,
            oldCommittedUpper,
            _committedUpperCache,
            RangeThumb.Lower,  // 提交时 Lower 优先（无明确变化方）
            SliderValueChangeSource.Unknown));
    }

    /// <summary>按 Size 枚举返回 Track 厚度（px）。</summary>
    private static double GetTrackHeightBySize(SliderSize size) => size switch
    {
        SliderSize.SM => 3d,
        SliderSize.MD => 4d,
        SliderSize.LG => 6d,
        _ => 4d,
    };

    /// <summary>按 Size 枚举返回 Thumb 直径（px）。</summary>
    private static double GetThumbDiameterBySize(SliderSize size) => size switch
    {
        SliderSize.SM => 14d,
        SliderSize.MD => 18d,
        SliderSize.LG => 22d,
        _ => 18d,
    };

    #endregion
}
