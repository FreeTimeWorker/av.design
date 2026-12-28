using System;
using System.Globalization;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Animation;
using Av.Animation.Core.Model;
using Av.NavMenu.Enums;
using Av.NavMenu.Models;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.NavMenu.Controls;

/// <summary>
/// AvNavMenuItem 交互部分：模板挂载 / 图标与标题渲染 / 展开折叠动画 / 指针输入。
/// </summary>
public partial class AvNavMenuItem
{
    #region 模板

    /// <summary>
    /// 应用控件模板：定位项根容器、图标/标题/箭头/子项宿主，并刷新缩进、内容与展开态。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _itemRoot = e.NameScope.Get<Border>(NavMenuItemParts.ItemRoot);
        _iconPresenter = e.NameScope.Get<ContentPresenter>(NavMenuItemParts.ItemIcon);
        _titlePresenter = e.NameScope.Get<ContentPresenter>(NavMenuItemParts.ItemTitle);
        _arrow = e.NameScope.Get<Path>(NavMenuItemParts.ItemArrow);
        _childrenHost = e.NameScope.Get<Panel>(NavMenuItemParts.ItemChildrenHost);

        // 箭头方向由 UpdateArrow 切换几何 Data（▸/▾ 数据级旋转，绕几何中心 (6,6)），
        // 不设控件 RenderTransform——旋转轴心恒等于几何中心，切换零偏移。

        UpdateIndent();
        UpdateIcon();
        UpdateContent();
        UpdateArrow();

        // 预置展开态（openKeys 预展开）：模板挂载发生在 Measure 途中——若在此同步构建并手动
        // Measure 子级，子级模板会在测量中途应用，触发级联重测/模板重应用，甚至无限递归。
        // 统一延后到布局帧外收敛（ConvergeOpenSubtree 幂等 + desired<=0 多帧重试兜底）。
        if (IsOpen && Item?.HasChildren() == true && Mode == NavMenuMode.Inline && !IsContainerCollapsed)
        {
            Dispatcher.UIThread.Post(ConvergeOpenSubtree);
        }

        UpdatePseudoClasses();
    }

    /// <summary>
    /// 布局帧外收敛展开态：构建/重挂载子级并测量宿主高度（幂等）。
    /// 模板重应用换新宿主时由 ExpandChildren → BuildChildren 的失配恢复重新挂载子级。
    /// </summary>
    private void ConvergeOpenSubtree()
    {
        if (!IsOpen || Mode == NavMenuMode.Vertical || IsContainerCollapsed) return;
        if (Item?.HasChildren() != true || _childrenHost == null) return;
        ExpandChildren(animate: false);
    }

    #endregion

    #region 图标 / 标题 / 箭头

    /// <summary>
    /// 默认图标分派（§6.3）：Geometry → Path；string → 字体图标文本；IImage → Image；其他不渲染。
    /// 颜色一律走主题类样式（Path.navmenu-icon / TextBlock.navmenu-icon），保证主题热切换。
    /// 无图标项在折叠态回退为标题首字符图标（§13.3），避免图标条整列空白。
    /// </summary>
    private void UpdateIcon()
    {
        if (_iconPresenter == null) return;
        var item = Item;

        if (IconTemplate != null)
        {
            // 自定义图标模板：DataContext = Item.Icon
            _iconPresenter.ContentTemplate = IconTemplate;
            _iconPresenter.Content = item?.Icon;
            _iconPresenter.IsVisible = item?.Icon != null;
            return;
        }

        _iconPresenter.ContentTemplate = null;
        var icon = BuildDefaultIcon(item?.Icon);
        if (icon == null && FallbackToTextIcon && IsContainerCollapsed)
        {
            icon = BuildTextFallbackIcon(item?.Title);
        }
        _iconPresenter.Content = icon;
        // 无图标时不占位：模板图标 presenter 带固定 Width+IconMargin，留空会把标题推到右侧（TopMenu 同款修复）
        _iconPresenter.IsVisible = icon != null;
    }

    /// <summary>
    /// 无图标项的折叠态兜底图标：取标题**首个文本元素**（汉字即第一个汉字；代理对/组合字符按字素簇取，
    /// 不会截出半个字符）放大显示，使图标条可辨识。
    /// </summary>
    private static Control? BuildTextFallbackIcon(string? title)
    {
        var text = FirstTextElement(title);
        if (text == null) return null;
        return new TextBlock
        {
            Text = text,
            Classes = { "navmenu-texticon" },
        };
    }

    private static string? FirstTextElement(string? title)
    {
        if (string.IsNullOrEmpty(title)) return null;
        return StringInfo.GetNextTextElement(title);
    }

    private static Control? BuildDefaultIcon(object? icon)
    {
        switch (icon)
        {
            case null:
                return null;
            case Geometry geometry:
                return new Path
                {
                    Data = geometry,
                    Stretch = Stretch.Uniform,
                    Classes = { "navmenu-icon" },
                };
            case string text:
                return new TextBlock
                {
                    Text = text,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Classes = { "navmenu-icon" },
                };
            case IImage image:
                return new Image
                {
                    Source = image,
                    Stretch = Stretch.Uniform,
                    Classes = { "navmenu-icon" },
                };
            default:
                return null;
        }
    }

    private void UpdateContent()
    {
        if (_titlePresenter == null) return;
        var item = Item;

        if (ItemTemplate != null)
        {
            // 自定义整项内容模板：DataContext = IHierarchicalMenuItem
            _titlePresenter.ContentTemplate = ItemTemplate;
            _titlePresenter.Content = item;
            Classes.Add("no-icon");
            Classes.Add("no-arrow");
        }
        else
        {
            _titlePresenter.ContentTemplate = null;
            _titlePresenter.Content = item?.Title;
            Classes.Remove("no-icon");
            Classes.Remove("no-arrow");
        }
    }

    private void UpdateArrow()
    {
        if (_arrow == null) return;

        // ▾ 源几何 0°=展开；▸ = 源几何绕 (6,6) 旋转 90°（数据级，见 NavMenu.Resources.axaml）。
        // 切换 Data 而非旋转控件：旋转轴心恒为几何中心，两状态零偏移。
        var key = IsOpen ? "NavMenuArrowGeometry" : "NavMenuArrowCollapsedGeometry";
        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is Geometry geometry)
        {
            _arrow.Data = geometry;
        }
    }

    private void UpdateIndent()
    {
        if (_itemRoot == null) return;
        var indent = (IndentWidth ?? 0) * Depth;
        _itemRoot.Margin = new Thickness(indent, 0, 0, 0);
    }

    #endregion

    #region 展开 / 折叠（Inline 模式 Height 动画）

    /// <summary>
    /// 展开子级：构建子项 → 测量 DesiredHeight → Height 0→desired 动画（§13.1）。
    /// 展开动画开始时触发 SubMenuExpanded；ReducedMotion 时直接跳变。
    /// </summary>
    private void ExpandChildren(bool animate)
    {
        var item = Item;
        if (item == null || !item.HasChildren() || _childrenHost == null) return;

        // Vertical / 折叠态：子级由飞出面板承载，不构建内联
        if (Mode == NavMenuMode.Vertical || IsContainerCollapsed)
        {
            _childrenHost.IsVisible = false;
            return;
        }

        BuildChildren();
        if (_childrenHost.Children.Count == 0) return;

        _childrenHost.IsVisible = true;
        var desired = MeasureChildrenHeight();

        // 子项样式/模板尚未就绪（预展开 / 点击即时展开时首次 Measure 拿不到高度）：
        // 多帧重试直到拿到高度，避免宿主高度锁死为 0 导致子项被 ClipToBounds 裁掉。
        // 嵌套展开（如第三级）在父级展开动画期间子项模板可能需多帧才就绪，单帧重试会失败。
        if (desired <= 0 && _expandRetryCount < MaxExpandRetries)
        {
            _expandRetryCount++;
            Dispatcher.UIThread.Post(() =>
            {
                if (IsOpen && _childrenHost is { IsVisible: true })
                {
                    ExpandChildren(animate);
                }
            });
            return;
        }
        _expandRetryCount = 0;

        var duration = GetExpandDuration();
        if (!animate || duration <= TimeSpan.Zero)
        {
            _childrenHost.Height = desired;
            OnExpandCompleted(animate);
            return;
        }

        // 动画期间子项不可聚焦（§9③）
        _isAnimatingOpen = true;
        _childrenHost.IsHitTestVisible = false;
        Owner?.RaiseSubMenuExpanded(item);

        var easing = GetEasing("Av.Easing.NavMenu.Expand", new CubicEaseOut());
        AnimateHeight(0, desired, duration, easing, () =>
        {
            _isAnimatingOpen = false;
            _childrenHost.IsHitTestVisible = true;
            OnExpandCompleted(animate);
        });
    }

    /// <summary>
    /// 测量子级宿主的目标高度。先清除显式 Height 再 Measure：
    /// Height=0 会作为测量约束，导致 DesiredSize 恒为 0（P0：预展开子项全部不可见）。
    /// 另需先失效**整棵子级子树**的测量缓存：子级 DesiredSize 是上一轮布局的结果，当本次测量约束与
    /// 上一轮相同时（横向可滚动的容器把无限宽透传下来，子级缓存约束即 (∞,∞)）且子级仍标记测量有效，
    /// <c>Measure</c> 会直接复用缓存，拿不到"更深层宿主刚变化的高度"——实测三级预展开时祖先宿主
    /// 卡在 80（少一级宿主高度），第三级行被祖先宿主 ClipToBounds 裁掉且不可命中。
    /// </summary>
    private double MeasureChildrenHeight()
    {
        var host = _childrenHost!;
        host.Height = double.NaN;
        host.InvalidateMeasure();
        foreach (var child in host.Children)
        {
            InvalidateMeasureRecursive(child);
        }

        host.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var desired = host.DesiredSize.Height;
        host.Height = 0;
        return desired;
    }

    /// <summary>递归失效子树测量缓存（配合 <see cref="MeasureChildrenHeight"/> 的同步测量）。</summary>
    private static void InvalidateMeasureRecursive(Control control)
    {
        control.InvalidateMeasure();
        foreach (var child in control.GetVisualChildren())
        {
            if (child is Control descendant)
            {
                InvalidateMeasureRecursive(descendant);
            }
        }
    }

    /// <summary>
    /// 折叠子级：Height 当前值→0 动画（§13.1），完成后隐藏并清理子项。
    /// 折叠动画完成时触发 SubMenuCollapsed；ReducedMotion 时直接跳变。
    /// </summary>
    private void CollapseChildren(bool animate)
    {
        if (_childrenHost == null) return;

        if (!_childrenHost.IsVisible || _childrenHost.Children.Count == 0)
        {
            _childrenHost.IsVisible = false;
            ClearChildren();
            // 无实际内容（未展开过 / 子级由飞出面板承载）：总高未变，不上溯、也不触发 SubMenuCollapsed——
            // 飞出面板的关闭事件由容器统一触发（容器侧 CloseAllPopups/CleanupPopupState），
            // 两边都发会让同一父项的折叠事件连发两次。
            OnCollapseCompleted(animate, notifyParent: false, raiseEvent: false);
            return;
        }

        var duration = GetCollapseDuration();
        if (!animate || duration <= TimeSpan.Zero)
        {
            _childrenHost.Height = 0;
            _childrenHost.IsVisible = false;
            ClearChildren();
            OnCollapseCompleted(animate, notifyParent: true);
            return;
        }

        _childrenHost.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var current = Math.Max(_childrenHost.DesiredSize.Height, 0);
        _childrenHost.IsHitTestVisible = false;

        var easing = GetEasing("Av.Easing.NavMenu.Collapse", new CubicEaseIn());
        AnimateHeight(current, 0, duration, easing, () =>
        {
            _childrenHost.IsHitTestVisible = true;
            _childrenHost.IsVisible = false;
            ClearChildren();
            OnCollapseCompleted(animate, notifyParent: true);
        });
    }

    /// <summary>
    /// 展开收敛完成：动画期间可能又有更深层子级就绪/展开（宿主动画中上溯被跳过），
    /// 完成后重新收敛一次宿主高度，再沿父链上溯校正祖先宿主（多级内联展开的核心）。
    /// </summary>
    private void OnExpandCompleted(bool animate)
    {
        if (_childrenHost is { IsVisible: true })
        {
            var recheck = MeasureChildrenHeight();
            if (recheck > 0) _childrenHost.Height = recheck;
        }
        Owner?.RefreshFocusCandidates();
        ParentItem?.NotifyDescendantHeightChanged(animate);
    }

    private void OnCollapseCompleted(bool animate, bool notifyParent, bool raiseEvent = true)
    {
        if (raiseEvent)
        {
            Owner?.RaiseSubMenuCollapsed(Item);
        }
        if (notifyParent)
        {
            ParentItem?.NotifyDescendantHeightChanged(animate);
        }
    }

    /// <summary>
    /// 子级总高度变化后的宿主高度上溯校正（三级菜单展开的根基）：
    /// 本项子级宿主若处于展开态，重测其内容自然高度并应用（宿主动画中跳过——清除 Height 会打断动画，
    /// 交由该宿主动画的完成回调重新收敛）；宿主高度变化会使本项总高变化，继续上溯通知父级。
    /// </summary>
    internal void NotifyDescendantHeightChanged(bool animate)
    {
        if (Mode == NavMenuMode.Vertical || IsContainerCollapsed || !IsOpen) return;
        if (_childrenHost is not { } host || !host.IsVisible || host.Children.Count == 0) return;

        if (_isAnimatingOpen) return;

        var desired = MeasureChildrenHeight();
        if (desired <= 0) return;

        var current = double.IsNaN(host.Height) ? 0 : host.Height;
        if (Math.Abs(current - desired) < 0.5)
        {
            host.Height = desired; // 收敛钳制（数值漂移防护）
            return;
        }

        var duration = GetExpandDuration();
        if (!animate || duration <= TimeSpan.Zero)
        {
            host.Height = desired;
            ParentItem?.NotifyDescendantHeightChanged(animate);
            return;
        }

        _isAnimatingOpen = true;
        AnimateHeight(current, desired, duration,
            GetEasing("Av.Easing.NavMenu.Expand", new CubicEaseOut()),
            () =>
            {
                _isAnimatingOpen = false;
                // 动画期间可能有更深层子级变化被跳过 → 完成后再次收敛再上溯
                if (host is { IsVisible: true } && host.Children.Count > 0)
                {
                    var recheck = MeasureChildrenHeight();
                    if (recheck > 0) host.Height = recheck;
                }
                ParentItem?.NotifyDescendantHeightChanged(animate);
            });
    }

    private void BuildChildren()
    {
        if (Item?.Children == null || Item.Children.Count == 0) return;
        if (_childrenHost == null) return;

        if (ChildControls.Count == 0)
        {
            foreach (var child in Item.Children)
            {
                var control = Owner?.CreateItemControl(child, Depth + 1);
                if (control == null) continue;
                control.ParentItem = this; // 子级高度上溯链（三级展开校正祖先宿主）
                ChildControls.Add(control);
                _childrenHost.Children.Add(control);
            }
            return;
        }

        // 宿主与子级失配：PART_ItemChildrenHost 可能在模板重应用时被替换（旧宿主随旧模板脱离），
        // 已建子级控件仍挂在旧宿主下；此时若受 ChildControls.Count>0 挡住不再挂载，
        // 嵌套项将永远停在"开了却没子级"。恢复：把仍挂在其他 Panel 下的子级先摘除，再补齐当前宿主。
        for (int i = _childrenHost.Children.Count - 1; i >= 0; i--)
        {
            if (!ChildControls.Contains(_childrenHost.Children[i]))
            {
                _childrenHost.Children.RemoveAt(i);
            }
        }
        foreach (var child in ChildControls)
        {
            if (child.GetVisualParent() is { } current && !ReferenceEquals(current, _childrenHost))
            {
                if (current is Panel panel) panel.Children.Remove(child);
            }
            if (!_childrenHost.Children.Contains(child))
            {
                _childrenHost.Children.Add(child);
            }
        }
    }

    /// <summary>清理子级控件（含注册表回收）。</summary>
    internal void ClearChildren()
    {
        foreach (var child in ChildControls)
        {
            child.Detach();
        }
        ChildControls.Clear();
        _childrenHost?.Children.Clear();
    }

    private async void AnimateHeight(double from, double to, TimeSpan duration, Easing easing, Action? completed)
    {
        if (_childrenHost == null) return;

        // 注意：外层命名空间 Av 包含 Av.Animation，简单名 "Animation" 会绑定到命名空间，
        // 故此处用全限定名引用 Avalonia.Animation.Animation。
        var animation = new Avalonia.Animation.Animation
        {
            Duration = duration,
            Easing = easing,
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0d),
                    Setters = { new Setter(Layoutable.HeightProperty, from) },
                },
                new KeyFrame
                {
                    Cue = new Cue(1d),
                    Setters = { new Setter(Layoutable.HeightProperty, to) },
                },
            }
        };

        try
        {
            await animation.RunAsync(_childrenHost);
        }
        catch
        {
            // 控件卸载 / 动画中途取消等场景：静默跳过
        }
        completed?.Invoke();
    }

    #endregion

    #region 令牌读取

    private TimeSpan GetExpandDuration() => GetDuration("Av.Duration.NavMenu.Expand", TimeSpan.FromMilliseconds(200));

    private TimeSpan GetCollapseDuration() => GetDuration("Av.Duration.NavMenu.Collapse", TimeSpan.FromMilliseconds(150));

    internal TimeSpan GetHoverDuration() => GetDuration("Av.Duration.NavMenu.Hover", TimeSpan.FromMilliseconds(100));

    /// <summary>
    /// 读取动画时长令牌。优先使用动画系统的 DurationProvider（自动应用 MotionScale，
    /// ReducedMotion 时返回 0 即跳变）；其次读资源；最后回退文档默认值。
    /// </summary>
    private TimeSpan GetDuration(string key, TimeSpan fallback)
    {
        if (AnimationBootstrap.IsInitialized)
        {
            try
            {
                // 提取 "Av.Duration.NavMenu.Expand" → "NavMenu.Expand" 交给 DurationProvider
                var durationKey = key.StartsWith("Av.Duration.", StringComparison.OrdinalIgnoreCase)
                    ? key.Substring("Av.Duration.".Length)
                    : key;
                return AnimationBootstrap.DurationProvider.Get(durationKey, TransitionKind.TranslateY);
            }
            catch
            {
                // 忽略 provider 异常，走资源回退
            }
        }

        // TryFindResource 实例成员遮蔽扩展方法，改用显式静态调用
        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is TimeSpan ts) return ts;
        if (ResourceNodeExtensions.TryFindResource(this, key, out var raw) && raw is string s && TimeSpan.TryParse(s, out var parsed)) return parsed;
        return fallback;
    }

    private Easing GetEasing(string key, Easing fallback)
    {
        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is string name)
        {
            switch (name)
            {
                case "Decelerate":
                    return new CubicEaseOut();
                case "Accelerate":
                    return new CubicEaseIn();
                case "Linear":
                    return new LinearEasing();
            }
            try
            {
                return Easing.Parse(name);
            }
            catch
            {
                // 未知缓动名 → 回退
            }
        }
        return fallback;
    }

    #endregion

    #region 指针输入

    /// <summary>
    /// 处理指针按下：左键按下且菜单项可用时进入按下态、获取焦点并通知所属菜单。
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var item = Item;
        if (item == null || item.IsDisabled) return;

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            e.Handled = true;
            PseudoClasses.Set(":pressed", true);
            // 点击项获得焦点，保证键盘连续导航
            Focus(NavigationMethod.Pointer, KeyModifiers.None);
            Owner?.HandleItemPressed(this);
        }
    }

    /// <summary>
    /// 处理指针释放：清除按下态。
    /// </summary>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        PseudoClasses.Set(":pressed", false);
    }

    /// <summary>
    /// 处理指针捕获丢失：清除按下态。
    /// </summary>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        PseudoClasses.Set(":pressed", false);
    }

    /// <summary>
    /// 处理指针进入：垂直模式或折叠态下，悬停有子级的父项时安排延迟弹出子菜单。
    /// </summary>
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        var item = Item;
        if (item == null || !item.HasChildren() || item.IsDisabled) return;

        // Vertical 模式 / 折叠态：悬停有子级的父项 → 延迟飞出（§13.2 / §13.3）
        if (Mode == NavMenuMode.Vertical || Owner?.IsCollapsed == true)
        {
            Owner?.SchedulePopupOpen(this);
        }
    }

    /// <summary>
    /// 处理指针离开：通知所属菜单安排延迟关闭子菜单。
    /// </summary>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Owner?.SchedulePopupClose(this);
    }

    #endregion
}
