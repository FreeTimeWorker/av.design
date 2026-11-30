using System;
using System.Collections;
using System.Linq;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Enums;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown 交互：模板 PART / 触发（Click / Hover）/ 开合与动画 / 定位与自动翻转 / 焦点链（见 Av.Dropdown.md §6.1 / §8 / §9 / §11 / §13）。
/// </summary>
public partial class AvDropdown
{
    #region 常量

    /// <summary>Hover 模式悬停展开延迟（实现常量，不入主题令牌，见 §11.2）。</summary>
    private const int HoverOpenDelayMs = 200;

    /// <summary>Hover 模式离开收起延迟（实现常量，不入主题令牌，见 §11.2）。</summary>
    private const int HoverCloseDelayMs = 300;

    #endregion

    #region PART 字段

    private Border? _partRoot;
    private ContentPresenter? _partContentPresenter;
    private Popup? _partPopup;
    private Border? _partMenuPanel;
    private ScrollViewer? _partScrollViewer;
    private AvMenuItemsControl? _partItemsControl;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        UnbindParts();
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Border>(DropdownParts.Root);
        _partContentPresenter = e.NameScope.Find<ContentPresenter>(DropdownParts.ContentPresenter);
        _partPopup = e.NameScope.Find<Popup>(DropdownParts.Popup);
        _partMenuPanel = e.NameScope.Find<Border>(DropdownParts.MenuPanel);
        _partScrollViewer = e.NameScope.Find<ScrollViewer>(DropdownParts.ScrollViewer);
        _partItemsControl = e.NameScope.Find<AvMenuItemsControl>(DropdownParts.ItemsControl);

        BindParts();
        SyncItemsControl();
        SyncTemplateState();

        // 模板后应用场景：外部已在模板应用前置 IsDropDownOpen=true → 同步打开 Popup
        if (_partPopup is not null && IsDropDownOpen)
        {
            _partPopup.IsOpen = true;
        }
    }

    private void BindParts()
    {
        if (_partRoot is not null)
        {
            _partRoot.AddHandler(InputElement.PointerPressedEvent, OnRootPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
            _partRoot.PointerEntered += OnRootPointerEntered;
            _partRoot.PointerExited += OnRootPointerExited;
        }
        if (_partMenuPanel is not null)
        {
            _partMenuPanel.PointerEntered += OnPanelPointerEntered;
            _partMenuPanel.PointerExited += OnPanelPointerExited;
        }
        if (_partPopup is not null)
        {
            _partPopup.Closed += OnPopupClosed;
        }
        if (_partItemsControl is not null)
        {
            _partItemsControl.LevelHost = this;
        }
    }

    private void UnbindParts()
    {
        if (_partRoot is not null)
        {
            _partRoot.RemoveHandler(InputElement.PointerPressedEvent, OnRootPointerPressed);
            _partRoot.PointerEntered -= OnRootPointerEntered;
            _partRoot.PointerExited -= OnRootPointerExited;
        }
        if (_partMenuPanel is not null)
        {
            _partMenuPanel.PointerEntered -= OnPanelPointerEntered;
            _partMenuPanel.PointerExited -= OnPanelPointerExited;
        }
        if (_partPopup is not null)
        {
            _partPopup.Closed -= OnPopupClosed;
        }
        if (_partItemsControl is not null)
        {
            _partItemsControl.LevelHost = null;
        }
    }

    private void SyncTemplateState()
    {
        if (_partItemsControl is null) return;
        if (_partPopup is not null)
        {
            // Popup 基础配置：面板定位由代码管理（含自动翻转），光栅跟随 + 点击外部关闭
            _partPopup.Placement = ToPlacementMode(_actualPlacement);
        }
    }

    /// <summary>把 <see cref="ItemsSource"/> 同步到模板内 ItemsControl（呈现预处理在 <see cref="AvMenuItemsControl"/> 内完成）。</summary>
    internal void SyncItemsControl()
    {
        if (_partItemsControl is not null)
        {
            _partItemsControl.ItemsSource = ItemsSource;
            _partItemsControl.ItemTemplate = ItemTemplate;
        }
    }

    #endregion

    #region ItemsSource → HasItems

    private void OnItemsSourceChanged()
    {
        var has = ItemsSource is IEnumerable e && e.Cast<object?>().Any();
        if (has != _hasItems)
        {
            var old = _hasItems;
            _hasItems = has;
            RaisePropertyChanged(HasItemsProperty, old, _hasItems);
        }
        UpdatePseudoClasses();
        SyncItemsControl();
    }

    #endregion

    #region 触发（Click / Hover）

    private void OnRootPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsEnabled) return;
        if (Trigger != DropdownTrigger.Click) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    private void OnRootPointerEntered(object? sender, PointerEventArgs e)
    {
        if (!IsEnabled || Trigger != DropdownTrigger.Hover) return;
        CancelHoverCloseTimer();
        StartHoverOpenTimer();
    }

    private void OnRootPointerExited(object? sender, PointerEventArgs e)
    {
        if (!IsEnabled || Trigger != DropdownTrigger.Hover) return;
        CancelHoverOpenTimer();
        StartHoverCloseTimer();
    }

    private void OnPanelPointerEntered(object? sender, PointerEventArgs e)
    {
        if (Trigger != DropdownTrigger.Hover) return;
        // 指针在触发器 ↔ 面板之间移动 → 取消/重置计时，保持展开（§11.2）
        CancelHoverCloseTimer();
        CancelHoverOpenTimer();
    }

    private void OnPanelPointerExited(object? sender, PointerEventArgs e)
    {
        if (Trigger != DropdownTrigger.Hover) return;
        StartHoverCloseTimer();
    }

    private DispatcherTimer? _hoverOpenTimer;
    private DispatcherTimer? _hoverCloseTimer;

    private void StartHoverOpenTimer()
    {
        CancelHoverOpenTimer();
        _hoverOpenTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(HoverOpenDelayMs) };
        _hoverOpenTimer.Tick += OnHoverOpenTimerTick;
        _hoverOpenTimer.Start();
    }

    private void CancelHoverOpenTimer()
    {
        if (_hoverOpenTimer is null) return;
        _hoverOpenTimer.Stop();
        _hoverOpenTimer.Tick -= OnHoverOpenTimerTick;
        _hoverOpenTimer = null;
    }

    private void OnHoverOpenTimerTick(object? sender, EventArgs e)
    {
        CancelHoverOpenTimer();
        OpenDropDown();
    }

    private void StartHoverCloseTimer()
    {
        CancelHoverCloseTimer();
        _hoverCloseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(HoverCloseDelayMs) };
        _hoverCloseTimer.Tick += OnHoverCloseTimerTick;
        _hoverCloseTimer.Start();
    }

    private void CancelHoverCloseTimer()
    {
        if (_hoverCloseTimer is null) return;
        _hoverCloseTimer.Stop();
        _hoverCloseTimer.Tick -= OnHoverCloseTimerTick;
        _hoverCloseTimer = null;
    }

    private void OnHoverCloseTimerTick(object? sender, EventArgs e)
    {
        CancelHoverCloseTimer();
        CloseDropDown();
    }

    #endregion

    #region 开合核心（§11.1 / §13.2）

    /// <summary>编程式打开下拉面板（等价于点击触发器 / Enter / ↓）。</summary>
    internal void OpenDropDown()
    {
        if (!IsEnabled || IsDropDownOpen) return;
        CancelPopupCloseTimer();
        SetCurrentValue(IsDropDownOpenProperty, true);
    }

    /// <summary>编程式关闭下拉面板（面板收起动画结束后 Popup 关闭）。</summary>
    internal void CloseDropDown()
    {
        if (!IsDropDownOpen) return;
        SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void OnIsDropDownOpenChanged(AvaloniaPropertyChangedEventArgs e)
    {
        var isOpen = e.NewValue is bool b && b;
        UpdatePseudoClasses();

        if (isOpen)
        {
            _lastOpenTime = DateTime.Now;
            AttachScrollHandler(); // 父级 ScrollViewer 滚动时强制刷新面板位置（Select 同款机制）
            CancelPopupCloseTimer();
            RecordFocusOwner();
            ApplyPlacementAndOffsets();
            ApplyPanelTransitions(opening: true);

            if (_partPopup is not null) _partPopup.IsOpen = true;

            // Popup 打开（面板已挂入视觉树）后再设目标值 → 过渡动画生效
            ApplyPanelTargets(opening: true);

            _partItemsControl?.ClearHighlight();
            RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, this));

            // 焦点移入菜单面板（§9.1）
            _partItemsControl?.Focus();

            // 布局稳定后计算实际方位（自动翻转）
            Dispatcher.UIThread.Post(ComputeActualPlacement, DispatcherPriority.Background);
        }
        else
        {
            // 关闭：收起动画 → 级联收起子菜单 + 清除高亮 + 事件 + 焦点恢复 + 延迟关 Popup（等待收起动画）
            DetachScrollHandler();
            ApplyPanelTransitions(opening: false);
            ApplyPanelTargets(opening: false);
            CloseAllSubMenus();
            _partItemsControl?.ClearHighlight();
            RaiseEvent(new RoutedEventArgs(DropDownClosedEvent, this));
            RestoreFocusToTrigger();
            StartPopupCloseTimer();
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        // 外部关闭（点击外部 IsLightDismissEnabled）或延迟关闭
        if (IsDropDownOpen)
        {
            // 点击外部关闭：同步状态（else 分支统一收尾）
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    private DispatcherTimer? _popupCloseTimer;

    /// <summary>收起动画（:closed → Opacity/Scale 过渡）结束后再关闭 Popup，保证收起动画可见（§13.2）。</summary>
    private void StartPopupCloseTimer()
    {
        CancelPopupCloseTimer();
        var delay = GetPanelCloseDelay();
        if (delay <= TimeSpan.Zero)
        {
            ClosePopupNow();
            return;
        }
        _popupCloseTimer = new DispatcherTimer { Interval = delay };
        _popupCloseTimer.Tick += OnPopupCloseTimerTick;
        _popupCloseTimer.Start();
    }

    private void CancelPopupCloseTimer()
    {
        if (_popupCloseTimer is null) return;
        _popupCloseTimer.Stop();
        _popupCloseTimer.Tick -= OnPopupCloseTimerTick;
        _popupCloseTimer = null;
    }

    private void OnPopupCloseTimerTick(object? sender, EventArgs e)
    {
        CancelPopupCloseTimer();
        ClosePopupNow();
    }

    private void ClosePopupNow()
    {
        if (_partPopup is { IsOpen: true })
        {
            _partPopup.IsOpen = false;
        }
    }

    private TimeSpan GetPanelCloseDelay()
    {
        // 收起动画时长 = Hide 令牌值（MotionScale 感知：ReducedMotion=0 → 瞬时关闭）
        return ResolveDuration("Dropdown.Panel.Hide", fallbackMs: 100);
    }

    /// <summary>
    /// 面板开合动画（§13.2）：Scale 0.95→1 + Opacity 0→1（展开 150ms CubicEaseOut）/
    /// Scale 1→0.95 + Opacity 1→0（收起 100ms CubicEaseIn）。
    /// <para>时长经 Av.Animation 运行时解析（Av.Duration.Dropdown.Panel.* + MotionScale），ReducedMotion 时 0ms 瞬时切换。</para>
    /// </summary>
    private void ApplyPanelTransitions(bool opening)
    {
        if (_partMenuPanel is null) return;

        var duration = ResolveDuration(opening ? "Dropdown.Panel.Show" : "Dropdown.Panel.Hide",
            opening ? 150 : 100);
        Easing easing = opening ? new CubicEaseOut() : new CubicEaseIn();

        _partMenuPanel.Transitions = new Transitions
        {
            new DoubleTransition
            {
                Property = Visual.OpacityProperty,
                Duration = duration,
                Easing = easing,
            },
        };

        if (_partMenuPanel.RenderTransform is ScaleTransform scale)
        {
            scale.Transitions = new Transitions
            {
                new DoubleTransition { Property = ScaleTransform.ScaleXProperty, Duration = duration, Easing = easing },
                new DoubleTransition { Property = ScaleTransform.ScaleYProperty, Duration = duration, Easing = easing },
            };
        }
    }

    /// <summary>设置面板开合目标态（展开 Opacity=1/Scale=1；收起 Opacity=0/Scale=0.95）。</summary>
    private void ApplyPanelTargets(bool opening)
    {
        if (_partMenuPanel is null) return;

        if (_partMenuPanel.RenderTransform is ScaleTransform scale)
        {
            scale.ScaleX = scale.ScaleY = opening ? 1 : 0.95;
        }
        _partMenuPanel.Opacity = opening ? 1 : 0;
    }

    /// <summary>解析 MotionScale 感知的动画时长（优先 Av.Animation 运行时，兜底主题令牌值）。</summary>
    private static TimeSpan ResolveDuration(string tokenKey, double fallbackMs)
    {
        try
        {
            // 可为 0ms（MotionScale=0 / ReducedMotion → 瞬时切换）
            return Av.Animation.AnimationBootstrap.DurationProvider.Get(tokenKey);
        }
        catch
        {
            // 动画系统未初始化：兜底令牌默认值
            return TimeSpan.FromMilliseconds(fallbackMs);
        }
    }

    private void CloseAllSubMenus()
    {
        if (_partItemsControl is null) return;
        foreach (var item in _partItemsControl.MenuItems.ToList())
        {
            item.CloseSubMenu();
        }
    }

    /// <summary>激活管线收尾（§12.3 第 4 步）：CloseOnSelect 决定是否收起。</summary>
    internal void HandleItemActivated(AvMenuItem item)
    {
        if (CloseOnSelect)
        {
            CloseDropDown();
        }
        // CloseOnSelect=false：面板保持展开，高亮留在该项（§8.3）
    }

    #endregion

    #region 定位与自动翻转（§11.3 / §11.4）

    private static PlacementMode ToPlacementMode(DropdownPlacement placement) => placement switch
    {
        DropdownPlacement.Top => PlacementMode.Top,
        DropdownPlacement.TopLeft => PlacementMode.TopEdgeAlignedLeft,
        DropdownPlacement.TopRight => PlacementMode.TopEdgeAlignedRight,
        DropdownPlacement.Bottom => PlacementMode.Bottom,
        DropdownPlacement.BottomLeft => PlacementMode.BottomEdgeAlignedLeft,
        DropdownPlacement.BottomRight => PlacementMode.BottomEdgeAlignedRight,
        DropdownPlacement.Left => PlacementMode.Left,
        DropdownPlacement.LeftTop => PlacementMode.LeftEdgeAlignedTop,
        DropdownPlacement.LeftBottom => PlacementMode.LeftEdgeAlignedBottom,
        DropdownPlacement.Right => PlacementMode.Right,
        DropdownPlacement.RightTop => PlacementMode.RightEdgeAlignedTop,
        DropdownPlacement.RightBottom => PlacementMode.RightEdgeAlignedBottom,
        _ => PlacementMode.Bottom,
    };

    /// <summary>首选方位翻转目标（§11.4：对齐保持不变）。</summary>
    private static DropdownPlacement Flip(DropdownPlacement placement) => placement switch
    {
        DropdownPlacement.Top => DropdownPlacement.Bottom,
        DropdownPlacement.TopLeft => DropdownPlacement.BottomLeft,
        DropdownPlacement.TopRight => DropdownPlacement.BottomRight,
        DropdownPlacement.Bottom => DropdownPlacement.Top,
        DropdownPlacement.BottomLeft => DropdownPlacement.TopLeft,
        DropdownPlacement.BottomRight => DropdownPlacement.TopRight,
        DropdownPlacement.Left => DropdownPlacement.Right,
        DropdownPlacement.LeftTop => DropdownPlacement.RightTop,
        DropdownPlacement.LeftBottom => DropdownPlacement.RightBottom,
        DropdownPlacement.Right => DropdownPlacement.Left,
        DropdownPlacement.RightTop => DropdownPlacement.LeftTop,
        DropdownPlacement.RightBottom => DropdownPlacement.LeftBottom,
        _ => DropdownPlacement.Bottom,
    };

    private void OnPlacementChanged()
    {
        // 首选方位变化：重置 ActualPlacement 并重算（打开状态下即时生效）
        if (_actualPlacement != Placement)
        {
            var old = _actualPlacement;
            _actualPlacement = Placement;
            RaisePropertyChanged(ActualPlacementProperty, old, _actualPlacement);
        }
        UpdatePseudoClasses();
        if (IsDropDownOpen)
        {
            ApplyPlacementAndOffsets();
        }
    }

    private void OnOffsetChanged()
    {
        if (IsDropDownOpen)
        {
            ApplyPlacementAndOffsets();
        }
    }

    /// <summary>应用 PlacementMode + 面板偏移（Panel.Offset 叠加用户 HorizontalOffset / VerticalOffset）。</summary>
    private void ApplyPlacementAndOffsets()
    {
        if (_partPopup is null) return;

        _partPopup.Placement = ToPlacementMode(_actualPlacement);

        var offset = GetDoubleToken("Av.Double.Dropdown.Panel.Offset", 4);
        var isVertical = _actualPlacement is DropdownPlacement.Top or DropdownPlacement.TopLeft or DropdownPlacement.TopRight
            or DropdownPlacement.Bottom or DropdownPlacement.BottomLeft or DropdownPlacement.BottomRight;

        if (isVertical)
        {
            var sign = _actualPlacement is DropdownPlacement.Top or DropdownPlacement.TopLeft or DropdownPlacement.TopRight ? -1 : 1;
            _partPopup.VerticalOffset = VerticalOffset + sign * offset;
            _partPopup.HorizontalOffset = HorizontalOffset;
        }
        else
        {
            var sign = _actualPlacement is DropdownPlacement.Left or DropdownPlacement.LeftTop or DropdownPlacement.LeftBottom ? -1 : 1;
            _partPopup.HorizontalOffset = HorizontalOffset + sign * offset;
            _partPopup.VerticalOffset = VerticalOffset;
        }
    }

    /// <summary>空间不足时自动翻转（§11.4），更新 <see cref="ActualPlacement"/> 并驱动方位伪类。</summary>
    private void ComputeActualPlacement()
    {
        if (!IsDropDownOpen) return;

        var top = TopLevel.GetTopLevel(this);
        if (top is null || _partMenuPanel is null) return;

        var target = _partPopup?.PlacementTarget ?? (IInputElement?)this;
        var origin = (target as Visual)?.TranslatePoint(new Point(0, 0), top);
        if (origin is null) return;

        var panelSize = _partMenuPanel.DesiredSize;
        if (panelSize.Width <= 0)
        {
            panelSize = panelSize.WithWidth(GetDoubleToken("Av.Double.Dropdown.Panel.Size.MinWidth", 160));
        }
        if (panelSize.Height <= 0)
        {
            panelSize = panelSize.WithHeight(GetDoubleToken("Av.Double.Dropdown.Panel.Size.MaxHeight", 360));
        }

        var offset = GetDoubleToken("Av.Double.Dropdown.Panel.Offset", 4);
        var win = top.Bounds.Size;
        var targetSize = (target as Visual)?.Bounds.Size ?? new Size(0, 0);

        var fits = Fits(Placement, origin.Value, targetSize, panelSize, offset, win);
        var newActual = fits ? Placement : Flip(Placement);

        if (newActual != _actualPlacement)
        {
            var old = _actualPlacement;
            _actualPlacement = newActual;
            RaisePropertyChanged(ActualPlacementProperty, old, _actualPlacement);
            UpdatePseudoClasses();
            ApplyPlacementAndOffsets();
        }
    }

    private static bool Fits(DropdownPlacement placement, Point origin, Size target, Size panel, double offset, Size win)
    {
        switch (placement)
        {
            case DropdownPlacement.Top:
            case DropdownPlacement.TopLeft:
            case DropdownPlacement.TopRight:
                return origin.Y - offset - panel.Height >= 0;
            case DropdownPlacement.Bottom:
            case DropdownPlacement.BottomLeft:
            case DropdownPlacement.BottomRight:
                return origin.Y + target.Height + offset + panel.Height <= win.Height;
            case DropdownPlacement.Left:
            case DropdownPlacement.LeftTop:
            case DropdownPlacement.LeftBottom:
                return origin.X - offset - panel.Width >= 0;
            default:
                return origin.X + target.Width + offset + panel.Width <= win.Width;
        }
    }

    private double GetDoubleToken(string key, double fallback)
    {
        if (this.TryFindResource(key, out var value))
        {
            if (value is double d) return d;
            if (value is string raw && double.TryParse(raw, out var parsed)) return parsed;
        }
        return fallback;
    }

    #endregion

    #region 焦点链（§9）

    private IInputElement? _focusOwnerBeforeOpen;

    /// <summary>记录打开前的焦点元素（打开后焦点移入菜单面板，关闭时恢复）。</summary>
    private void RecordFocusOwner()
    {
        if (_focusOwnerBeforeOpen is not null) return;
        _focusOwnerBeforeOpen = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
    }

    private void RestoreFocusToTrigger()
    {
        // 焦点恢复到打开前的触发器（AvDropdown 自身或 Content 内的原焦点元素，§9.2）
        var owner = _focusOwnerBeforeOpen;
        _focusOwnerBeforeOpen = null;

        if (owner is Control c && c.IsAttachedToVisualTree())
        {
            c.Focus();
        }
        else
        {
            Focus();
        }
    }

    #endregion
}
