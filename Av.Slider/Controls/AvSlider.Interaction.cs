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
/// AvSlider 的交互逻辑：模板应用、键盘 / 鼠标 / 拖拽事件、Clamp / Snap-to-Tick 工具方法。
/// <para>详细说明见 <c>Av.Slider.md</c> §11 / §12 / §13。</para>
/// </summary>
public partial class AvSlider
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

        // 解绑旧 PART 引用的事件（防 OnApplyTemplate 多次调用泄漏）
        if (_partTrack is not null)
        {
            _partTrack.RemoveHandler(PointerPressedEvent, OnTrackPointerPressed);
        }
        if (_partThumb is not null)
        {
            _partThumb.RemoveHandler(Thumb.DragStartedEvent, OnThumbDragStarted);
            _partThumb.RemoveHandler(Thumb.DragDeltaEvent, OnThumbDragDelta);
            _partThumb.RemoveHandler(Thumb.DragCompletedEvent, OnThumbDragCompleted);
        }

        // 绑定新 PART 引用
        // 注：模板里 PART_Track 实际是 Border（含嵌套的 PART_TrackFill），
        // 而非 Avalonia.Controls.Primitives.Track。Border 仍可作为坐标系与 PointerPressed 接收者。
        _partTrack = e.NameScope.Find<Border>("PART_Track");
        _partThumb = e.NameScope.Find<Thumb>("PART_Thumb");
        _partTooltip = e.NameScope.Find<Border>("PART_Tooltip");
        _partTooltipText = e.NameScope.Find<TextBlock>("PART_TooltipText");
        _partTrackPanel = e.NameScope.Find<Canvas>("PART_TrackPanel");
        _partTrackFill = e.NameScope.Find<Border>("PART_TrackFill");
        _partTickBar = e.NameScope.Find<Canvas>("PART_TickBar");

        if (_partTrack is not null)
        {
            _partTrack.AddHandler(PointerPressedEvent, OnTrackPointerPressed, handledEventsToo: false);
        }
        if (_partThumb is not null)
        {
            _partThumb.AddHandler(Thumb.DragStartedEvent, OnThumbDragStarted, handledEventsToo: false);
            _partThumb.AddHandler(Thumb.DragDeltaEvent, OnThumbDragDelta, handledEventsToo: false);
            _partThumb.AddHandler(Thumb.DragCompletedEvent, OnThumbDragCompleted, handledEventsToo: false);
        }

        // 订阅 LostFocus → 触发 ValueCommitted(LostFocus)
        AddHandler(LostFocusEvent, OnLostFocusHandler);

        // 模板已就绪 → 第一次同步布局
        UpdateLayoutPositions();
        UpdateTooltipText();
        RefreshTickBar();
    }

    #endregion

    #region Layout

    /// <summary>Override:容器尺寸变化时重算 Thumb / Fill / Tooltip 位置。</summary>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdateLayoutPositions();
    }

    /// <summary>把 Thumb / TrackFill / Tooltip 放到正确的像素坐标上（按 Orientation + Value）。</summary>
    private void UpdateLayoutPositions()
    {
        if (_partThumb is null || _partTrackPanel is null) return;

        // 等待控件加载完成
        if (!IsLoaded)
        {
            // 延迟执行，确保布局完成
            Avalonia.Threading.Dispatcher.UIThread.Post(() => UpdateLayoutPositions(), Avalonia.Threading.DispatcherPriority.Loaded);
            return;
        }

        // 获取可用尺寸：优先使用 Canvas 的 Bounds，其次使用控件的 Bounds
        var trackW = _partTrackPanel.Bounds.Width;
        var trackH = _partTrackPanel.Bounds.Height;

        // 如果 Canvas Bounds 无效，尝试使用控件的 Bounds
        if (trackW <= 0 || trackH <= 0)
        {
            trackW = Bounds.Width;
            trackH = Bounds.Height;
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

        var ratio = ComputeRatio();
        if (Orientation == SliderOrientation.Horizontal)
        {
            // TrackFill：起点 = 0，长度止于 Thumb 左边缘
            if (_partTrackFill is not null)
            {
                var trackTop = trackH - thumbD + (thumbD - trackThickness) / 2;
                Canvas.SetLeft(_partTrackFill, 0);
                Canvas.SetTop(_partTrackFill, trackTop);
                _partTrackFill.Width = ratio * (trackW - thumbD);
                _partTrackFill.Height = trackThickness;
            }

            // Thumb：水平居中于点击点，垂直方向在底部对齐
            var thumbX = ratio * (trackW - thumbD);
            var thumbY = trackH - thumbD;
            Canvas.SetLeft(_partThumb, thumbX);
            Canvas.SetTop(_partThumb, thumbY);
            _partThumb.Width = thumbD;
            _partThumb.Height = thumbD;

            // Tooltip：跟随 Thumb 上方
            UpdateTooltipPosition(thumbX, thumbY, thumbD, horizontal: true);
        }
        else
        {
            // 垂直方向：底 = Min，顶 = Max
            // Thumb 位置
            var thumbY = (1 - ratio) * (trackH - thumbD);
            var thumbX = (trackW - thumbD) / 2;

            if (_partTrackFill is not null)
            {
                // TrackFill：从底部延伸到 Thumb 底边缘（不覆盖 Thumb）
                Canvas.SetLeft(_partTrackFill, (trackW - trackThickness) / 2);
                Canvas.SetTop(_partTrackFill, thumbY + thumbD);
                _partTrackFill.Width = trackThickness;
                _partTrackFill.Height = trackH - thumbY - thumbD;
            }

            Canvas.SetLeft(_partThumb, thumbX);
            Canvas.SetTop(_partThumb, thumbY);
            _partThumb.Width = thumbD;
            _partThumb.Height = thumbD;

            UpdateTooltipPosition(thumbX, thumbY, thumbD, horizontal: false);
        }

        // 同步 Tooltip 显示文本
        UpdateTooltipText();
    }

    /// <summary>把 PART_Tooltip 放到 Thumb 上方/右侧,水平居中(垂直模式放左侧)。</summary>
    private void UpdateTooltipPosition(double thumbPos, double thumbCross, double thumbD, bool horizontal)
    {
        if (_partTooltip is null) return;

        // 测量一次 Tooltip 自身大小
        _partTooltip.Measure(global::Avalonia.Size.Infinity);
        var ttW = _partTooltip.DesiredSize.Width;
        var ttH = _partTooltip.DesiredSize.Height;

        if (horizontal)
        {
            // 水平 Slider → Tooltip 放在 Thumb 正上方,横向居中
            var left = thumbPos + thumbD / 2 - ttW / 2;
            var top = thumbCross - ttH - 8;
            Canvas.SetLeft(_partTooltip, left);
            Canvas.SetTop(_partTooltip, Math.Max(0, top));
        }
        else
        {
            // 垂直 Slider → Tooltip 放在 Thumb 右侧,纵向居中
            var left = thumbCross + thumbD + 8;
            var top = thumbPos + thumbD / 2 - ttH / 2;
            Canvas.SetLeft(_partTooltip, left);
            Canvas.SetTop(_partTooltip, Math.Max(0, top));
        }
    }

    /// <summary>当前 Value 归一化到 [0,1]。</summary>
    private double ComputeRatio()
    {
        var min = Min;
        var max = Max;
        if (Math.Abs(max - min) < Epsilon) return 0d;
        return Math.Clamp((Value - min) / (max - min), 0d, 1d);
    }

    /// <summary>更新 PART_TooltipText 的文本（使用 TooltipFormat 格式化当前 Value）。</summary>
    private void UpdateTooltipText()
    {
        if (_partTooltipText is null) return;
        var fmt = string.IsNullOrEmpty(TooltipFormat) ? "G" : TooltipFormat;
        _partTooltipText.Text = Value.ToString(fmt);
    }

    /// <summary>重建 PART_TickBar 中的 Tick 标记。TickPlacement=None 时清空。</summary>
    private void RefreshTickBar()
    {
        if (_partTickBar is null) return;
        _partTickBar.Children.Clear();

        if (TickPlacement == SliderTickPlacement.None) return;

        // 生成 Tick 位置列表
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
        var tickLen = trackThickness + 4; // Tick 突出轨道 4px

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
                // 默认 TopLeft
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
                var usableH = _partTickBar.Bounds.Height > 0 ? _partTickBar.Bounds.Height : 0;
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

        if (IsReadOnly || !IsEnabled)
        {
            return;
        }

        var step = Step > 0 ? Step : 1d; // Step=0 时键盘增量回退到 1
        var largeStep = step * LargeStepMultiplier;
        var handled = true;

        switch (e.Key)
        {
            case Key.Left:
            case Key.Down:
                ApplyDelta(-step, SliderValueChangeSource.Keyboard);
                break;
            case Key.Right:
            case Key.Up:
                ApplyDelta(step, SliderValueChangeSource.Keyboard);
                break;
            case Key.PageUp:
                ApplyDelta(largeStep, SliderValueChangeSource.Keyboard);
                break;
            case Key.PageDown:
                ApplyDelta(-largeStep, SliderValueChangeSource.Keyboard);
                break;
            case Key.Home:
                SetValueCore(Min, SliderValueChangeSource.Keyboard);
                break;
            case Key.End:
                SetValueCore(Max, SliderValueChangeSource.Keyboard);
                break;
            case Key.Enter:
                CommitValue(SliderValueCommitSource.Enter, isUserInitiated: true);
                break;
            case Key.Escape:
                // Escape 还原到 _committedValue，触发 ValueCommitted(Escape)
                if (Math.Abs(Value - _committedValue) >= Epsilon)
                {
                    SetValueCore(_committedValue, SliderValueChangeSource.Keyboard);
                }
                CommitValue(SliderValueCommitSource.Escape, isUserInitiated: true);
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

    #region Pointer — Track Click

    private void OnTrackPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;

        var props = e.GetCurrentPoint(this).Properties;
        if (!props.IsLeftButtonPressed) return;

        // 点击 Track → Thumb 跳到点击位置
        var track = _partTrack;
        if (track is null) return;

        // 计算点击位置对应的 Value
        var point = e.GetPosition(track);
        var trackLength = Orientation == SliderOrientation.Horizontal
            ? track.Bounds.Width
            : track.Bounds.Height;
        if (trackLength <= 0) return;

        var ratio = Orientation == SliderOrientation.Horizontal
            ? point.X / trackLength
            : 1.0 - (point.Y / trackLength);  // 垂直方向：底=Min，顶=Max
        ratio = Math.Clamp(ratio, 0.0, 1.0);

        var min = Min;
        var max = Max;
        var raw = min + (max - min) * ratio;
        var snapped = SnapToAllowed(raw);
        SetValueCore(snapped, SliderValueChangeSource.TrackClick);

        e.Handled = true;
    }

    #endregion

    #region Thumb Drag (Avalonia Thumb.DragDelta)

    private void OnThumbDragStarted(object? sender, VectorEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;

        _isDragging = true;
        _committedValue = Value;
        RefreshIsDragging();
        RaiseEvent(new RoutedEventArgs(DragStartedEvent, this));
    }

    private void OnThumbDragDelta(object? sender, VectorEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        if (_partTrackPanel is null) return;

        // 获取可用尺寸：优先使用 Canvas 的 Bounds，其次使用控件的 Bounds
        var trackW = _partTrackPanel.Bounds.Width;
        var trackH = _partTrackPanel.Bounds.Height;

        // 如果 Canvas Bounds 无效，尝试使用控件的 Bounds
        if (trackW <= 0 || trackH <= 0)
        {
            trackW = Bounds.Width;
            trackH = Bounds.Height;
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

        var currentRatio = ComputeRatio();
        var currentPx = Orientation == SliderOrientation.Horizontal
            ? currentRatio * trackLength
            : (1 - currentRatio) * trackLength;

        // 水平：X 即为 track 上的位移；垂直：Canvas Y 向下为增,Vector.Y 向下为正,
        // 直接累加 newPx = currentPx + e.Vector.Y 即可与 pointer 同步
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
        SetValueCore(snapped, SliderValueChangeSource.Pointer);
    }

    private void OnThumbDragCompleted(object? sender, VectorEventArgs e)
    {
        if (!_isDragging) return;

        _isDragging = false;
        RefreshIsDragging();
        RaiseEvent(new RoutedEventArgs(DragCompletedEvent, this));
        CommitValue(SliderValueCommitSource.DragCompleted, isUserInitiated: true);
    }

    #endregion

    #region Focus

    /// <summary>失焦处理函数：触发 ValueCommitted(LostFocus)。</summary>
    private void OnLostFocusHandler(object? sender, RoutedEventArgs e)
    {
        if (!Equals(sender, this)) return;
        CommitValue(SliderValueCommitSource.LostFocus, isUserInitiated: false);
    }

    /// <summary>失焦时仅检查拖拽状态提交（OnApplyTemplate 之前的事件处理）。</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        // 控件脱离视觉树时强制结束拖拽并提交
        if (_isDragging)
        {
            _isDragging = false;
            RefreshIsDragging();
            RaiseEvent(new RoutedEventArgs(DragCompletedEvent, this));
            CommitValue(SliderValueCommitSource.DragCompleted, isUserInitiated: false);
        }
    }

    #endregion

    #region 工具方法

    /// <summary>
    /// 应用相对增量：delta = Step / -Step / 滚轮幅度，自动 Clamp + Step 对齐 + Snap-to-Tick。
    /// </summary>
    private void ApplyDelta(double delta, SliderValueChangeSource source)
    {
        var newVal = SnapToAllowed(Value + delta);
        SetValueCore(newVal, source);
    }

    /// <summary>
    /// 直接设置 Value 并触发 ValueChanged 事件（不通过 SetValue 避免重复触发 OnValueOrBoundaryChanged）。
    /// </summary>
    private void SetValueCore(double newVal, SliderValueChangeSource source)
    {
        var clamped = Clamp(newVal);
        var oldV = Value;
        if (Math.Abs(clamped - oldV) < Epsilon) return;

        // 把 source 暂存到下一次 OnValueOrBoundaryChanged 消费,避免 Unknown
        _pendingChangeSource = source;

        // 直接调用 SetValue，让 OnValueOrBoundaryChanged 处理后续
        SetValue(ValueProperty, clamped);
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
    /// Step 对齐 + Snap-to-Tick。先做 Step 对齐（如果 Step > 0），再做 Snap-to-Tick（如果 IsSnapToTick = true）。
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

    /// <summary>提交当前值（更新 CommittedValue 并触发 ValueCommitted）。</summary>
    private void CommitValue(SliderValueCommitSource source, bool isUserInitiated)
    {
        var oldCommitted = _committedValueCache;
        _committedValue = Value;
        if (Math.Abs(_committedValue - _committedValueCache) >= Epsilon)
        {
            _committedValueCache = _committedValue;
            RaisePropertyChanged(CommittedValueProperty, oldCommitted, _committedValueCache);
        }
        RaiseEvent(new SliderValueCommitEventArgs(
            ValueCommittedEvent,
            this,
            _committedValue,
            source,
            isUserInitiated));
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
