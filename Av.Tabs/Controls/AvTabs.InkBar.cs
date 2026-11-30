using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Av.Tabs.Enums;
using Av.Theme.Runtime;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabs 指示条滑动动画（Av.Tabs.md §12）：宽度测量 Bounds.Width + TranslatePoint 位移 +
/// TranslateX/Width 双动画 + ReducedMotion 降级。Line 变体为主色指示条，Segment 变体复用同一套逻辑（白色胶囊）。
/// </summary>
public partial class AvTabs
{
    #region 状态字段

    /// <summary>首次布局标志：模板应用 / 首帧布局时直跳定位，不播放动画（§12.4）。</summary>
    private bool _firstInkBarLayout = true;

    /// <summary>待重定位标志（项未布局 / 尺寸变化待 LayoutUpdated 补位）。</summary>
    private bool _inkBarPending;

    /// <summary>待重定位是否播放动画。</summary>
    private bool _inkBarPendingAnimate;

    /// <summary>当前指示条动画取消源（新动画 / 卸载时取消旧动画）。</summary>
    private CancellationTokenSource? _inkBarAnimationCts;

    #endregion

    #region 轴向

    /// <summary>
    /// 横向位置（Top/Bottom）：动画 Width + TranslateX；纵向（Left/Right）：动画 Height + TranslateY。
    /// </summary>
    private bool IsHorizontalPosition => Position is TabsPosition.Top or TabsPosition.Bottom;

    /// <summary>
    /// 获取指示条 TranslateTransform（模板未提供时兜底创建）。
    /// </summary>
    private TranslateTransform GetInkBarTransform()
    {
        if (_partInkBar is null) return new TranslateTransform();
        if (_partInkBar.RenderTransform is TranslateTransform tt) return tt;

        var created = new TranslateTransform();
        _partInkBar.RenderTransform = created;
        return created;
    }

    #endregion

    #region 调度

    /// <summary>
    /// 请求重定位指示条。项尚未布局（Bounds 为 0）时挂起，由 LayoutUpdated 补一次定位（§12.2）。
    /// </summary>
    private void ScheduleInkBarUpdate(bool animate)
    {
        if (_partInkBar is null) return;
        UpdateInkBar(animate);
    }

    /// <summary>
    /// 布局完成后补定位：挂起请求优先处理；否则跟随容器/窗口尺寸变化（§12.5）。
    /// </summary>
    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (_partInkBar is null) return;

        if (_inkBarPending)
        {
            _inkBarPending = false;
            var animate = _inkBarPendingAnimate;
            _inkBarPendingAnimate = false;
            UpdateInkBar(animate);
            return;
        }

        // 容器/窗口尺寸变化 → 项宽变化 → 跟随重定位（动画）
        UpdateInkBar(!_firstInkBarLayout);
    }

    #endregion

    #region 测量与执行

    /// <summary>
    /// 测量目标项的实际布局宽度与相对 TabList 的位移，并按需播放动画（§12.2 / §12.3）。
    /// </summary>
    private void UpdateInkBar(bool animate)
    {
        if (_partInkBar is null || _partTabList is null) return;

        // Card 变体无指示条；无选中隐藏
        if (Variant == TabsVariant.Card || SelectedIndex < 0 || Items.Count == 0)
        {
            CancelInkBarAnimation();
            _partInkBar.IsVisible = false;
            return;
        }

        if (ContainerFromIndex(SelectedIndex) is not AvTabItem target)
        {
            // 容器尚未生成：挂起重试
            _inkBarPending = true;
            _inkBarPendingAnimate = animate;
            return;
        }

        var size = target.Bounds.Size;
        if (size.Width <= 0 || size.Height <= 0)
        {
            // 项刚生成 / 未布局：挂起重试，避免首次切换跳到 0 宽（§12.2 测量时机）
            _inkBarPending = true;
            _inkBarPendingAnimate = animate;
            return;
        }

        // 位移：以 PART_ItemsPresenter 为参照（与指示条同处项层网格、原点一致），
        // 天然扣除 TabList 内边距与滚动偏移（§12.1 坐标一致原则）；ItemsPresenter 缺失时回退 PART_TabList。
        var reference = (Visual?)_partItemsPresenter ?? _partTabList;
        var p = target.TranslatePoint(new Point(0, 0), reference);
        if (p is null)
        {
            // 项尚未接入布局（容器刚生成 / ItemsPresenter 面板重建）：挂起重试，
            // 由 LayoutUpdated 补定位（§12.2）。不可回退 (0,0)——会让指示条停在首项位置。
            _inkBarPending = true;
            _inkBarPendingAnimate = animate;
            // 兜底：容器位置变化未必级联触发父级（AvTabs）的 LayoutUpdated，
            // 延迟一帧主动补定位，避免指示条滞留上一位置。
            Dispatcher.UIThread.Post(() =>
            {
                if (_partInkBar is null) return;
                if (!_inkBarPending) return; // 已被 LayoutUpdated 处理
                _inkBarPending = false;
                var a = _inkBarPendingAnimate;
                _inkBarPendingAnimate = false;
                UpdateInkBar(a);
            }, DispatcherPriority.Background);
            return;
        }
        var pt = p.Value;
        double targetLength;
        double targetOffset;
        if (IsHorizontalPosition)
        {
            targetLength = size.Width;   // 横向：动画 Width
            targetOffset = pt.X;         // 位移：TranslateX
        }
        else
        {
            targetLength = size.Height;  // 纵向：动画 Height
            targetOffset = pt.Y;         // 位移：TranslateY
        }

        // 取整：指示条与项同处自动尺寸网格，小数宽度会经布局取整每帧上浮 1px 形成死循环；
        // 取整后为不动点，且视觉无感知差异（§12.3 位移/宽度按整像素落位）
        targetLength = Math.Round(targetLength, MidpointRounding.AwayFromZero);
        targetOffset = Math.Round(targetOffset, MidpointRounding.AwayFromZero);

        var translate = GetInkBarTransform();

        // 厚度轴位置：指示条位于 Canvas 内，而 Canvas 忽略子元素的
        // VerticalAlignment/HorizontalAlignment（定位仅由 Canvas.Left/Top 决定，默认贴 (0,0)），
        // 因此贴边/贴底位置必须由代码控制（Top 贴底 / Bottom 贴顶 / Left 贴右 / Right 贴左）。
        ApplyInkBarThicknessPosition(translate);

        var currentLength = IsHorizontalPosition ? _partInkBar.Width : _partInkBar.Height;
        var currentOffset = IsHorizontalPosition ? translate.X : translate.Y;

        // 目标无变化：跳过（避免每帧 LayoutUpdated 重复动画）
        if (Math.Abs(targetLength - currentLength) < 0.5 && Math.Abs(targetOffset - currentOffset) < 0.5)
        {
            _firstInkBarLayout = false;
            return;
        }

        // ReducedMotion（MotionScale == 0）或首次布局：直跳，不播放动画（§12.4 / §12.6）
        var motionScale = ThemeManager.Instance.MotionScale;
        var shouldAnimate = animate && motionScale > 0 && !_firstInkBarLayout;

        if (!shouldAnimate)
        {
            CancelInkBarAnimation();
            ApplyInkBarTarget(targetLength, targetOffset);
        }
        else
        {
            PlayInkBarAnimation(targetLength, targetOffset, motionScale);
        }

        _firstInkBarLayout = false;
    }

    /// <summary>
    /// 直接写入终点值（首帧直跳 / ReducedMotion 降级 / 动画结束回写，§12.4）。
    /// </summary>
    private void ApplyInkBarTarget(double targetLength, double targetOffset)
    {
        if (_partInkBar is null) return;

        var translate = GetInkBarTransform();
        _partInkBar.IsVisible = true;

        if (IsHorizontalPosition)
        {
            _partInkBar.SetCurrentValue(Layoutable.WidthProperty, targetLength);
            translate.SetCurrentValue(TranslateTransform.XProperty, targetOffset);
        }
        else
        {
            _partInkBar.SetCurrentValue(Layoutable.HeightProperty, targetLength);
            translate.SetCurrentValue(TranslateTransform.YProperty, targetOffset);
        }
    }

    /// <summary>
    /// 指示条厚度轴位置：Top 贴底 / Bottom 贴顶 / Left 贴右 / Right 贴左，Segment 胶囊厚度轴居中。
    /// 指示条位于 Canvas 内（隔离测量，避免宽度反哺自动尺寸网格，§12.1），而 Canvas 忽略子元素
    /// 的 VerticalAlignment/HorizontalAlignment——定位仅由 Canvas.Left/Top 附加属性决定，默认贴 (0,0)，
    /// 因此贴边位置须由代码控制。以 ItemsPresenter（与指示条所在 Canvas 同格同尺寸）的 Bounds 为基准。
    /// </summary>
    private void ApplyInkBarThicknessPosition(TranslateTransform translate)
    {
        if (_partInkBar is null || _partItemsPresenter is null) return;

        var host = _partItemsPresenter.Bounds;
        if (host.Width <= 0 || host.Height <= 0) return; // 未布局：等下次 LayoutUpdated

        if (Variant == TabsVariant.Segment)
        {
            // Segment 胶囊：厚度轴居中（Top/Bottom 垂直居中，Left/Right 水平居中）
            if (IsHorizontalPosition)
            {
                translate.SetCurrentValue(TranslateTransform.YProperty, Math.Max(0, (host.Height - _partInkBar.Height) / 2));
            }
            else
            {
                translate.SetCurrentValue(TranslateTransform.XProperty, Math.Max(0, (host.Width - _partInkBar.Width) / 2));
            }
            return;
        }

        switch (Position)
        {
            case TabsPosition.Top:
                translate.SetCurrentValue(TranslateTransform.YProperty, Math.Max(0, host.Height - _partInkBar.Height));
                break;
            case TabsPosition.Bottom:
                translate.SetCurrentValue(TranslateTransform.YProperty, 0);
                break;
            case TabsPosition.Left:
                translate.SetCurrentValue(TranslateTransform.XProperty, Math.Max(0, host.Width - _partInkBar.Width));
                break;
            case TabsPosition.Right:
                translate.SetCurrentValue(TranslateTransform.XProperty, 0);
                break;
        }
    }

    #endregion

    #region 滑动动画（TranslateX/Width 双动画，§12.4）

    /// <summary>
    /// 播放 TranslateX + Width（或 TranslateY + Height）双动画。
    /// 时长 / 缓动运行时读取 Av.Duration.Tabs.InkBar.Slide / Av.Easing.Tabs.InkBar.Slide 令牌，并按 MotionScale 缩放时长。
    /// </summary>
    private void PlayInkBarAnimation(double targetLength, double targetOffset, double motionScale)
    {
        CancelInkBarAnimation();

        var duration = GetDuration("Av.Duration.Tabs.InkBar.Slide", 200);
        duration = TimeSpan.FromMilliseconds(duration.TotalMilliseconds * motionScale);
        var easing = GetEasing("Av.Easing.Tabs.InkBar.Slide", "CubicEaseOut");

        if (duration <= TimeSpan.Zero)
        {
            ApplyInkBarTarget(targetLength, targetOffset);
            return;
        }

        var translate = GetInkBarTransform();
        var fromLength = IsHorizontalPosition ? _partInkBar!.Width : _partInkBar!.Height;

        // 位移轴直跳：Avalonia 12 的 Animation.RunAsync 仅支持 Visual 目标，
        // TranslateTransform 会抛 InvalidCastException（实测），故位移不参与动画；
        // 长度轴（Width/Height）为 Visual 属性，保留滑动动画。
        if (IsHorizontalPosition)
        {
            translate.SetCurrentValue(TranslateTransform.XProperty, targetOffset);
        }
        else
        {
            translate.SetCurrentValue(TranslateTransform.YProperty, targetOffset);
        }

        var cts = new CancellationTokenSource();
        _inkBarAnimationCts = cts;

        // 长度轴动画（Layoutable.Width / Height）
        var lengthProperty = IsHorizontalPosition ? Layoutable.WidthProperty : Layoutable.HeightProperty;
        _ = RunInkBarAxisAsync(_partInkBar, lengthProperty, fromLength, targetLength, duration, easing, cts.Token, writeBack: true);
    }

    /// <summary>
    /// 单轴动画执行：KeyFrame 双关键帧 + RunAsync；完成后回写终点值，避免残留中间态（§12.4）。
    /// </summary>
    private static async Task RunInkBarAxisAsync(
        Animatable target, AvaloniaProperty property, double from, double to,
        TimeSpan duration, Easing easing, CancellationToken ct, bool writeBack)
    {
        try
        {
            // 注：Avalonia.Animation.Animation 必须全限定（命名空间 Av.Animation 与类型同名会遮蔽简单名）
            var animation = new Avalonia.Animation.Animation
            {
                Duration = duration,
                Easing = easing,
                FillMode = FillMode.Forward
            };
            animation.Children.Add(new KeyFrame
            {
                KeyTime = TimeSpan.Zero,
                Setters = { new Setter(property, from) }
            });
            animation.Children.Add(new KeyFrame
            {
                KeyTime = duration,
                Setters = { new Setter(property, to) }
            });

            await animation.RunAsync(target, ct);

            // 动画结束回写终点（未被取消 / 取代时）
            if (writeBack && !ct.IsCancellationRequested)
            {
                target.SetCurrentValue(property, to);
            }
        }
        catch (OperationCanceledException)
        {
            // 被新动画或卸载取消：终点由新动画 / 直跳接管
        }
        catch (Exception)
        {
            // 动画异常不阻断组件（如模板重建期间）
        }
    }

    /// <summary>
    /// 取消当前滑动动画（新动画开始 / 卸载 / 直跳前调用）。
    /// </summary>
    private void CancelInkBarAnimation()
    {
        _inkBarAnimationCts?.Cancel();
        _inkBarAnimationCts?.Dispose();
        _inkBarAnimationCts = null;
    }

    /// <summary>
    /// MotionScale → 0（ReducedMotion）时立即完成当前动画并落位（§12.6）。
    /// </summary>
    private void CompleteInkBarAnimationNow()
    {
        CancelInkBarAnimation();
        if (_partInkBar is null) return;
        UpdateInkBar(false);
    }

    #endregion
}
