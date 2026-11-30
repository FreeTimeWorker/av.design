using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Enums;
using Av.Dropdown.Events;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown 附加属性模式（见 Av.Dropdown.md §2.3）。
/// <para>将下拉菜单"贴"到任意控件上（<c>AvDropdown.Menu</c> 等），宿主无需被包裹，由内部动态创建弹出层（与 AvTooltip 附加属性服务同构）。</para>
/// <para>宿主控件必须已挂入视觉树。附加模式未单独暴露的配置（CloseOnSelect / CloseOnEscape / IsLightDismissEnabled / 偏移）沿用实例默认值。</para>
/// </summary>
public partial class AvDropdown
{
    #region 附加属性

    /// <summary>附加模式的菜单数据源（等价实例 <see cref="ItemsSource"/>）。</summary>
    public static readonly AttachedProperty<IEnumerable<IMenuItem>?> MenuProperty =
        AvaloniaProperty.RegisterAttached<Control, IEnumerable<IMenuItem>?>("Menu", typeof(AvDropdown));

    /// <summary>附加模式的展开状态（等价实例 <see cref="IsDropDownOpen"/>），默认 TwoWay 可绑定。</summary>
    public static readonly AttachedProperty<bool> IsOpenProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsOpen", typeof(AvDropdown),
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>附加模式的触发方式（等价实例 <see cref="Trigger"/>）。默认 <see cref="DropdownTrigger.Click"/>。</summary>
    public static readonly AttachedProperty<DropdownTrigger> MenuTriggerProperty =
        AvaloniaProperty.RegisterAttached<Control, DropdownTrigger>("MenuTrigger", typeof(AvDropdown), DropdownTrigger.Click);

    /// <summary>附加模式的弹出方位（等价实例 <see cref="Placement"/>）。默认 <see cref="DropdownPlacement.Bottom"/>。</summary>
    public static readonly AttachedProperty<DropdownPlacement> MenuPlacementProperty =
        AvaloniaProperty.RegisterAttached<Control, DropdownPlacement>("MenuPlacement", typeof(AvDropdown), DropdownPlacement.Bottom);

    /// <summary>获取 <see cref="MenuProperty"/>。</summary>
    public static IEnumerable<IMenuItem>? GetMenu(Control obj) => obj.GetValue(MenuProperty);

    /// <summary>设置 <see cref="MenuProperty"/>。</summary>
    public static void SetMenu(Control obj, IEnumerable<IMenuItem>? value) => obj.SetValue(MenuProperty, value);

    /// <summary>获取 <see cref="IsOpenProperty"/>。</summary>
    public static bool GetIsOpen(Control obj) => obj.GetValue(IsOpenProperty);

    /// <summary>设置 <see cref="IsOpenProperty"/>。</summary>
    public static void SetIsOpen(Control obj, bool value) => obj.SetValue(IsOpenProperty, value);

    /// <summary>获取 <see cref="MenuTriggerProperty"/>。</summary>
    public static DropdownTrigger GetMenuTrigger(Control obj) => obj.GetValue(MenuTriggerProperty);

    /// <summary>设置 <see cref="MenuTriggerProperty"/>。</summary>
    public static void SetMenuTrigger(Control obj, DropdownTrigger value) => obj.SetValue(MenuTriggerProperty, value);

    /// <summary>获取 <see cref="MenuPlacementProperty"/>。</summary>
    public static DropdownPlacement GetMenuPlacement(Control obj) => obj.GetValue(MenuPlacementProperty);

    /// <summary>设置 <see cref="MenuPlacementProperty"/>。</summary>
    public static void SetMenuPlacement(Control obj, DropdownPlacement value) => obj.SetValue(MenuPlacementProperty, value);

    #endregion

    #region 静态构造 — 附加属性联动

    private static partial void StaticAttachedCtor()
    {
        MenuProperty.Changed.AddClassHandler<Control>(OnMenuChanged);
        IsOpenProperty.Changed.AddClassHandler<Control>(OnAttachedIsOpenChanged);
        MenuTriggerProperty.Changed.AddClassHandler<Control>(OnMenuTriggerChanged);
        MenuPlacementProperty.Changed.AddClassHandler<Control>(OnMenuPlacementChanged);
    }

    private static void OnMenuChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = AttachedMenuManager.Get(host);
        if (e.NewValue is IEnumerable<IMenuItem> menu)
        {
            manager.Attach(host);
            manager.UpdateMenu(menu);
        }
        else
        {
            manager.Close();
            manager.Detach();
        }
    }

    private static void OnAttachedIsOpenChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = AttachedMenuManager.Get(host);
        if (e.NewValue is bool open)
        {
            if (open) manager.Open();
            else manager.Close();
        }
    }

    private static void OnMenuTriggerChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = AttachedMenuManager.Get(host);
        manager.UpdateTrigger((DropdownTrigger)(e.NewValue ?? DropdownTrigger.Click));
    }

    private static void OnMenuPlacementChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = AttachedMenuManager.Get(host);
        manager.UpdatePlacement((DropdownPlacement)(e.NewValue ?? DropdownPlacement.Bottom));
    }

    #endregion

    #region 附加模式实例管理器（每宿主一个）

    /// <summary>
    /// 附加模式实例管理器：创建 Popup + 面板 + 菜单列表，管理触发（Click/Hover）、开合、定位与清理。
    /// </summary>
    private sealed class AttachedMenuManager : IMenuLevelHost, IDisposable
    {
        private const int OpenDelayMs = 200;
        private const int CloseDelayMs = 300;

        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, AttachedMenuManager> _registry =
            new();

        private Control? _host;
        private Popup? _popup;
        private Border? _panel;
        private AvMenuItemsControl? _itemsControl;
        private DispatcherTimer? _openTimer;
        private DispatcherTimer? _closeTimer;
        private IInputElement? _focusOwnerBeforeOpen;
        private bool _isOpen;
        private bool _disposed;

        public static AttachedMenuManager Get(Control host) => _registry.GetOrCreateValue(host);

        public void Attach(Control host)
        {
            if (_host == host && _popup is not null) return;

            Detach();
            _host = host;
            EnsurePopupCreated();
            ApplyTrigger(GetMenuTrigger(host));
        }

        public void Detach()
        {
            if (_host is not null)
            {
                _host.RemoveHandler(InputElement.PointerPressedEvent, OnHostPointerPressed);
                _host.PointerEntered -= OnHostPointerEntered;
                _host.PointerExited -= OnHostPointerExited;
                _host.DetachedFromVisualTree -= OnHostDetached;
            }
            CancelTimers();
            Close();
            _host = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Detach();
            if (_popup is not null)
            {
                _popup.IsOpen = false;
                _popup.Child = null;
                ((ISetLogicalParent)_popup).SetParent(null);
                _popup = null;
            }
            _panel = null;
            _itemsControl = null;
        }

        #region 菜单数据

        public void UpdateMenu(IEnumerable<IMenuItem> menu)
        {
            EnsurePopupCreated();
            if (_itemsControl is not null)
            {
                _itemsControl.ItemsSource = menu;
            }
        }

        #endregion

        #region 触发模式

        public void UpdateTrigger(DropdownTrigger trigger)
        {
            if (_host is null) return;
            ApplyTrigger(trigger);
        }

        private void ApplyTrigger(DropdownTrigger trigger)
        {
            if (_host is null) return;
            _host.RemoveHandler(InputElement.PointerPressedEvent, OnHostPointerPressed);
            _host.PointerEntered -= OnHostPointerEntered;
            _host.PointerExited -= OnHostPointerExited;

            if (trigger == DropdownTrigger.Click)
            {
                _host.AddHandler(InputElement.PointerPressedEvent, OnHostPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
            }
            else
            {
                _host.PointerEntered += OnHostPointerEntered;
                _host.PointerExited += OnHostPointerExited;
            }
        }

        private void OnHostPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_host is null || !_host.IsEnabled) return;
            if (!e.GetCurrentPoint(_host).Properties.IsLeftButtonPressed) return;
            if (_isOpen) Close(); else Open();
        }

        private void OnHostPointerEntered(object? sender, PointerEventArgs e)
        {
            if (_host is null || !_host.IsEnabled) return;
            CancelCloseTimer();
            StartOpenTimer();
        }

        private void OnHostPointerExited(object? sender, PointerEventArgs e)
        {
            CancelOpenTimer();
            StartCloseTimer();
        }

        private void OnPanelPointerEntered(object? sender, PointerEventArgs e)
        {
            CancelCloseTimer();
            CancelOpenTimer();
        }

        private void OnPanelPointerExited(object? sender, PointerEventArgs e)
        {
            StartCloseTimer();
        }

        #endregion

        #region 定位

        public void UpdatePlacement(DropdownPlacement placement)
        {
            if (_popup is not null)
            {
                _popup.Placement = ToPlacementMode(placement);
                ApplyOffsets();
            }
        }

        private void ApplyOffsets()
        {
            if (_popup is null || _host is null) return;
            var placement = GetMenuPlacement(_host);
            var offset = GetDouble("Av.Double.Dropdown.Panel.Offset", 4);
            var isVertical = placement is DropdownPlacement.Top or DropdownPlacement.TopLeft or DropdownPlacement.TopRight
                or DropdownPlacement.Bottom or DropdownPlacement.BottomLeft or DropdownPlacement.BottomRight;
            if (isVertical)
            {
                var sign = placement is DropdownPlacement.Top or DropdownPlacement.TopLeft or DropdownPlacement.TopRight ? -1 : 1;
                _popup.VerticalOffset = sign * offset;
            }
            else
            {
                var sign = placement is DropdownPlacement.Left or DropdownPlacement.LeftTop or DropdownPlacement.LeftBottom ? -1 : 1;
                _popup.HorizontalOffset = sign * offset;
            }
        }

        #endregion

        #region 开合

        public void Open()
        {
            if (_host is null || _popup is null || _itemsControl is null) return;
            if (_isOpen) return;

            CancelCloseTimer();
            _focusOwnerBeforeOpen = TopLevel.GetTopLevel(_host)?.FocusManager?.GetFocusedElement();

            _popup.PlacementTarget = _host;
            _popup.Placement = ToPlacementMode(GetMenuPlacement(_host));
            ApplyOffsets();

            _popup.IsOpen = true;
            _isOpen = true;
            _host.SetCurrentValue(IsOpenProperty, true);
            _itemsControl.Focus();
        }

        public void Close()
        {
            if (!_isOpen && _popup is { IsOpen: false }) return;

            CancelTimers();
            _isOpen = false;
            if (_popup is not null) _popup.IsOpen = false;
            if (_host is not null)
            {
                _host.SetCurrentValue(IsOpenProperty, false);
                RestoreFocus();
            }
        }

        private void RestoreFocus()
        {
            var owner = _focusOwnerBeforeOpen;
            _focusOwnerBeforeOpen = null;
            if (owner is Control c && c.IsAttachedToVisualTree())
            {
                c.Focus();
            }
            else if (_host is not null)
            {
                _host.Focus();
            }
        }

        #endregion

        #region 键盘宿主（IMenuLevelHost，附加模式根层）

        bool IMenuLevelHost.HandleLeftKey(AvMenuItemsControl level) => false;

        bool IMenuLevelHost.HandleEscapeKey(AvMenuItemsControl level)
        {
            Close();
            return true;
        }

        bool IMenuLevelHost.HandleTabKey(AvMenuItemsControl level, bool shift)
        {
            Close();
            return true;
        }

        void IMenuLevelHost.NotifyContainerActivated(AvMenuItemsControl level, object? data)
        {
            if (_host is null) return;
            _host.RaiseEvent(new ItemClickedEventArgs(ItemClickedEvent, _host, data as IMenuItem));
            Close();
        }

        #endregion

        #region 计时器

        private void StartOpenTimer()
        {
            CancelOpenTimer();
            _openTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(OpenDelayMs) };
            _openTimer.Tick += (_, _) => { CancelOpenTimer(); Open(); };
            _openTimer.Start();
        }

        private void CancelOpenTimer()
        {
            if (_openTimer is null) return;
            _openTimer.Stop();
            _openTimer = null;
        }

        private void StartCloseTimer()
        {
            CancelCloseTimer();
            _closeTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(CloseDelayMs) };
            _closeTimer.Tick += (_, _) => { CancelCloseTimer(); Close(); };
            _closeTimer.Start();
        }

        private void CancelCloseTimer()
        {
            if (_closeTimer is null) return;
            _closeTimer.Stop();
            _closeTimer = null;
        }

        private void CancelTimers()
        {
            CancelOpenTimer();
            CancelCloseTimer();
        }

        #endregion

        #region Popup 创建

        private void EnsurePopupCreated()
        {
            if (_popup is not null) return;
            if (_host is null) return;

            _itemsControl = new AvMenuItemsControl
            {
                LevelHost = this,
                Focusable = true,
                IsTabStop = true,
            };

            // 面板外观由组件样式类驱动（DynamicResource，主题热切换跟随）
            _panel = new Border
            {
                Classes = { "dropdown-attached-panel" },
                Child = new ScrollViewer { Content = _itemsControl },
            };

            // 点击外部关闭 + 面板项激活
            _panel.AddHandler(AvMenuItem.ClickEvent, OnMenuItemClick, RoutingStrategies.Bubble);
            _panel.PointerEntered += OnPanelPointerEntered;
            _panel.PointerExited += OnPanelPointerExited;

            _popup = new Popup
            {
                Child = _panel,
                PlacementTarget = _host,
                Placement = ToPlacementMode(GetMenuPlacement(_host)),
                IsLightDismissEnabled = true,
                WindowManagerAddShadowHint = false,
                PlacementConstraintAdjustment = Avalonia.Controls.Primitives.PopupPositioning.PopupPositionerConstraintAdjustment.FlipX
                    | Avalonia.Controls.Primitives.PopupPositioning.PopupPositionerConstraintAdjustment.FlipY,
            };

            // 逻辑父级挂到宿主：主题变体（inherits）能从宿主继承到 Popup → PopupRoot → 面板
            ((ISetLogicalParent)_popup).SetParent(_host);

            // 点击外部关闭（light dismiss）后同步展开状态与 IsOpen 附加属性
            _popup.Closed += OnPopupClosedSync;

            _host.DetachedFromVisualTree += OnHostDetached;
        }

        private void OnPopupClosedSync(object? sender, EventArgs e)
        {
            if (_isOpen)
            {
                _isOpen = false;
                _host?.SetCurrentValue(IsOpenProperty, false);
            }
        }

        private void OnMenuItemClick(object? sender, RoutedEventArgs e)
        {
            if (sender is not AvMenuItem mi) return;
            if (_host is null) return;

            var data = (mi.DataContext as IMenuItem) ?? mi;
            _host.RaiseEvent(new ItemClickedEventArgs(ItemClickedEvent, _host, data));

            // 附加模式 CloseOnSelect 沿用实例默认值（true）→ 选择后关闭
            Close();
        }

        private void OnHostDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            // 宿主移出视觉树：收起并解绑（§2.3 宿主必须已挂入视觉树）
            Close();
            Detach();
        }

        #endregion

        #region 令牌读取

        private double GetDouble(string key, double fallback)
        {
            if (_host is null) return fallback;
            if (_host.TryFindResource(key, out var value))
            {
                if (value is double d) return d;
                if (value is string raw && double.TryParse(raw, out var parsed)) return parsed;
            }
            return fallback;
        }

        #endregion
    }

    #endregion
}
