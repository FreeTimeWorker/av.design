using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Styling;
using Av.Theme.Runtime;

namespace Av.Card.Controls;

/// <summary>
/// AvCard 折叠动画（文档 §8.3）：PART_Content 的 Height + Padding 双属性过渡。
/// <para>终态管理：Avalonia 12.0.5 的 AnimationInstance.ApplyFinalFill 在动画完成后以 <b>本地值</b>
/// （SetValue）写入末帧值，会遮蔽样式——因此折叠方向保留该本地值（Height=0 / Padding=0 持久化折叠态），
/// 展开方向在动画完成后 ClearValue 清除本地值，交还 :size-* 样式驱动（Auto / 令牌内边距）。
/// 折叠动画起点（折叠前的高度/内边距）在伪类更新前采样（CaptureCollapseOrigin）。</para>
/// </summary>
public partial class AvCard
{
    /// <summary>折叠动画起点：折叠前 PART_Content 的测量高度。</summary>
    private double _collapseOriginHeight;

    /// <summary>折叠动画起点：折叠前 PART_Content 的内边距（:size-* 样式值）。</summary>
    private Thickness _collapseOriginPadding;

    /// <summary>进行中的折叠动画取消令牌。</summary>
    private CancellationTokenSource? _collapseCts;

    /// <summary>
    /// 采样折叠动画起点（§8.3「折叠动画取当前 Bounds.Height」）。
    /// 必须在伪类更新（:collapsed 样式即时生效）之前调用。
    /// </summary>
    private void CaptureCollapseOrigin()
    {
        _collapseOriginHeight = _partContent?.Bounds.Height ?? 0;
        _collapseOriginPadding = _partContent?.Padding ?? default;
    }

    /// <summary>取消进行中的折叠动画（新动画启动 / 模板重应用时调用）。</summary>
    private void CancelCollapseAnimation()
    {
        _collapseCts?.Cancel();
        _collapseCts?.Dispose();
        _collapseCts = null;
    }

    /// <summary>
    /// 启动折叠/展开动画（§8.3）。无模板（PART 未命中）时静默降级：属性/事件照常，仅视觉/动画不生效（§6.4）。
    /// </summary>
    private void AnimateCollapse(bool collapsed)
    {
        if (_partContent is null)
        {
            return; // §6.4：无模板降级
        }

        CancelCollapseAnimation();

        // §8.3 读屏：展开动画开始前恢复 presenter 可见（§12.4）
        if (!collapsed && _partContentPresenter is not null)
        {
            _partContentPresenter.IsVisible = true;
        }

        // §8.3 ReducedMotion：MotionScale == 0 时跳过动画，瞬时切换
        var motionScale = ThemeManager.Instance.MotionScale;
        if (motionScale <= 0)
        {
            ApplyCollapseInstant(collapsed);
            return;
        }

        var duration = TimeSpan.FromMilliseconds(GetTokenMs("Av.Duration.Card.Collapse", 200) * motionScale);
        if (duration <= TimeSpan.Zero)
        {
            ApplyCollapseInstant(collapsed);
            return;
        }

        var easing = GetTokenEasing("Av.Easing.Card.Collapse", "CubicEaseOut");

        if (collapsed)
        {
            // 折叠：起点 = 折叠前采样值，终点 = 0（动画完成后由 ApplyFinalFill 写入本地 0，持久化折叠态）
            var fromHeight = _collapseOriginHeight;
            var fromPadding = _collapseOriginPadding;

            // 同步落位起点：覆盖 :collapsed 样式即时置 0，避免启动间隙一帧闪烁
            _partContent.Height = fromHeight;
            _partContent.Padding = fromPadding;

            _ = StartCollapseAnimation(fromHeight, 0, fromPadding, new Thickness(0), duration, easing, collapsed);
        }
        else
        {
            // 展开：清除折叠态本地值（ApplyFinalFill 写入的 0 / 动画期间值）→ 交还样式驱动（Auto / 令牌内边距）
            _partContent.ClearValue(Layoutable.HeightProperty);
            _partContent.ClearValue(Decorator.PaddingProperty);

            // §8.3：重新测量目标高度（Height 已恢复 Auto 后取 DesiredSize.Height）
            var measureWidth = _partContent.Bounds.Width > 0
                ? _partContent.Bounds.Width
                : double.PositiveInfinity;
            _partContent.Measure(new Size(measureWidth, double.PositiveInfinity));

            var toHeight = _partContent.DesiredSize.Height;
            var toPadding = _partContent.Padding;

            // 同步落位起点（0）：避免样式恢复后、动画首帧前的一帧闪烁
            _partContent.Height = 0;
            _partContent.Padding = new Thickness(0);

            _ = StartCollapseAnimation(0, toHeight, new Thickness(0), toPadding, duration, easing, collapsed);
        }
    }

    /// <summary>
    /// 执行 Height + Padding 双属性过渡（§8.3）。
    /// 注：外层命名空间 Av 含 Av.Animation，简单名 Animation 会绑定到命名空间，须用全限定名
    /// Avalonia.Animation.Animation（Avalonia 12.0.5 实测清单）；Setter 为 Avalonia.Styling.Setter。
    /// </summary>
    private async Task StartCollapseAnimation(
        double fromHeight, double toHeight,
        Thickness fromPadding, Thickness toPadding,
        TimeSpan duration, Easing easing, bool collapsed)
    {
        var cts = new CancellationTokenSource();
        _collapseCts = cts;
        var token = cts.Token;

        try
        {
            var animation = new Avalonia.Animation.Animation
            {
                Duration = duration,
                Easing = easing,
                FillMode = FillMode.Forward,
            };
            animation.Children.Add(new KeyFrame
            {
                KeyTime = TimeSpan.Zero,
                Setters =
                {
                    new Setter(Layoutable.HeightProperty, fromHeight),
                    new Setter(Decorator.PaddingProperty, fromPadding),
                },
            });
            animation.Children.Add(new KeyFrame
            {
                KeyTime = duration,
                Setters =
                {
                    new Setter(Layoutable.HeightProperty, toHeight),
                    new Setter(Decorator.PaddingProperty, toPadding),
                },
            });

            await animation.RunAsync(_partContent!, token);

            if (token.IsCancellationRequested)
            {
                return;
            }

            // 动画完成后（ApplyFinalFill 已写入本地末帧值）：
            // 折叠方向 → 保留本地 0（持久化折叠态，样式被本地值遮蔽无碍）；
            // 展开方向 → 清除本地值，交还样式驱动（Auto / 令牌内边距），保证窗口缩放时内容可回流
            // 注：OnApplyTemplate 会取消动画并重挂 _partContent，此路径下 token 必已取消（早返回），故 _partContent 仍有效
            if (!collapsed)
            {
                _partContent!.ClearValue(Layoutable.HeightProperty);
                _partContent.ClearValue(Decorator.PaddingProperty);
            }

            // §8.3 / §12.4 读屏：折叠动画结束后隐藏 presenter，读屏不再朗读已折叠内容
            if (collapsed && _partContentPresenter is not null)
            {
                _partContentPresenter.IsVisible = false;
            }
        }
        catch (OperationCanceledException)
        {
            // 动画被新动画取代 / 组件卸载
        }
        catch
        {
            // 模板/布局异常：静默降级，不影响属性与事件（§6.4）
        }
        finally
        {
            cts.Dispose();
        }
    }

    /// <summary>
    /// ReducedMotion（MotionScale == 0）瞬时切换（§8.3）：
    /// 折叠 → 高度/内边距由 :collapsed 样式驱动归零，仅隐藏 presenter 读屏可见性；
    /// 展开 → 清除本地值交还样式，恢复 presenter 可见。
    /// </summary>
    private void ApplyCollapseInstant(bool collapsed)
    {
        if (_partContent is null)
        {
            return;
        }

        if (collapsed)
        {
            // 高度/内边距已由 :collapsed 样式置 0（ReducedMotion 场景无历史本地值残留）
            if (_partContentPresenter is not null)
            {
                _partContentPresenter.IsVisible = false;
            }
        }
        else
        {
            _partContent.ClearValue(Layoutable.HeightProperty);
            _partContent.ClearValue(Decorator.PaddingProperty);
            if (_partContentPresenter is not null)
            {
                _partContentPresenter.IsVisible = true;
            }
        }
    }

    /// <summary>
    /// 非折叠场景复位（§8.2 边界 / 模板重应用）：清除 PART_Content 本地 Height/Padding，交还样式驱动并恢复 presenter 可见。
    /// </summary>
    private void ResetContentToStyleState()
    {
        if (_partContent is null)
        {
            return;
        }

        _partContent.ClearValue(Layoutable.HeightProperty);
        _partContent.ClearValue(Decorator.PaddingProperty);
        if (_partContentPresenter is not null)
        {
            _partContentPresenter.IsVisible = true;
        }
    }

    #region 令牌读取（时长 / 缓动）

    /// <summary>从资源链（控件 → 应用资源）读取令牌，找不到返回 null。</summary>
    private object? TryGetToken(string key)
    {
        if (Resources is { } resources && resources.TryGetResource(key, null, out var value))
        {
            return value;
        }

        return null;
    }

    /// <summary>读取 Av.Duration.* 令牌（毫秒），失败时使用文档默认值（§5.5：Collapse = 200ms）。</summary>
    private double GetTokenMs(string key, double fallbackMs)
    {
        if (TryGetToken(key) is TimeSpan ts)
        {
            return ts.TotalMilliseconds;
        }

        if (TryGetToken(key) is string s && TimeSpan.TryParse(s, out var parsed))
        {
            return parsed.TotalMilliseconds;
        }

        if (TryGetToken(key) is double d)
        {
            return d;
        }

        if (TryGetToken(key) is int ms)
        {
            return ms;
        }

        return fallbackMs;
    }

    /// <summary>读取 Av.Easing.* 令牌（Easing 实例或缓动名字符串），失败时使用文档默认值（§5.5：CubicOut）。</summary>
    private Easing GetTokenEasing(string key, string fallbackName)
    {
        if (TryGetToken(key) is Easing easing)
        {
            return easing;
        }

        if (TryGetToken(key) is string name && !string.IsNullOrEmpty(name))
        {
            try
            {
                return Easing.Parse(name);
            }
            catch
            {
                // 非法缓动名 → 回退默认
            }
        }

        try
        {
            return Easing.Parse(fallbackName);
        }
        catch
        {
            return new CubicEaseOut();
        }
    }

    #endregion
}
