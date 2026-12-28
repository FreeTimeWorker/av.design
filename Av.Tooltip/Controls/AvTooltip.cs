using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Av.Tooltip.Enums;
using Av.Tooltip.Events;

namespace Av.Tooltip.Controls;

/// <summary>
/// AvTooltip 附加属性服务：为任意 <see cref="Control"/> 添加悬浮提示。
/// <para>通过 <c>avt:AvTooltip.Content="提示文字"</c> 即可生效，无需修改宿主控件模板。</para>
/// <para>内部自动创建 <see cref="AvTooltipPopup"/> 并管理其生命周期、定位、显示/隐藏时序。</para>
/// </summary>
public static class AvTooltip
{
    #region 附加属性

    /// <summary>提示内容：<c>string</c> 直接显示文字；<c>object</c> 渲染为 ContentPresenter 内容。为 <c>null</c> 时不显示 Tooltip。</summary>
    public static readonly AttachedProperty<object?> ContentProperty =
        AvaloniaProperty.RegisterAttached<Control, object?>("Content", typeof(AvTooltip));

    /// <summary>弹出方位，12 种选择。默认 <see cref="TooltipPlacement.Top"/>。</summary>
    public static readonly AttachedProperty<TooltipPlacement> PlacementProperty =
        AvaloniaProperty.RegisterAttached<Control, TooltipPlacement>("Placement", typeof(AvTooltip), TooltipPlacement.Top);

    /// <summary>鼠标进入后延迟显示的毫秒数；<c>0</c> 表示立即显示。默认 300。</summary>
    public static readonly AttachedProperty<int> ShowDelayProperty =
        AvaloniaProperty.RegisterAttached<Control, int>("ShowDelay", typeof(AvTooltip), 300);

    /// <summary>鼠标离开后延迟隐藏的毫秒数；<c>0</c> 表示立即隐藏。默认 100。</summary>
    public static readonly AttachedProperty<int> HideDelayProperty =
        AvaloniaProperty.RegisterAttached<Control, int>("HideDelay", typeof(AvTooltip), 100);

    /// <summary>触发模式：<c>Hover</c> / <c>Focus</c> / <c>Manual</c>。默认 <see cref="TooltipTrigger.Hover"/>。</summary>
    public static readonly AttachedProperty<TooltipTrigger> TriggerProperty =
        AvaloniaProperty.RegisterAttached<Control, TooltipTrigger>("Trigger", typeof(AvTooltip), TooltipTrigger.Hover);

    /// <summary>当前是否显示；<c>Manual</c> 模式下由外部控制，<c>Hover</c>/<c>Focus</c> 模式下为只读反映。默认 <c>false</c>。</summary>
    public static readonly AttachedProperty<bool> IsOpenProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("IsOpen", typeof(AvTooltip));

    /// <summary>是否显示箭头指示器。默认 <c>true</c>。</summary>
    public static readonly AttachedProperty<bool> ShowArrowProperty =
        AvaloniaProperty.RegisterAttached<Control, bool>("ShowArrow", typeof(AvTooltip), true);

    /// <summary>水平偏移量（像素），正值向右偏移。默认 0。</summary>
    public static readonly AttachedProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.RegisterAttached<Control, double>("HorizontalOffset", typeof(AvTooltip));

    /// <summary>垂直偏移量（像素），正值向下偏移。默认 0。</summary>
    public static readonly AttachedProperty<double> VerticalOffsetProperty =
        AvaloniaProperty.RegisterAttached<Control, double>("VerticalOffset", typeof(AvTooltip));

    /// <summary>尺寸变体：<c>SM</c> / <c>MD</c> / <c>LG</c>。默认 <see cref="TooltipSize.MD"/>。</summary>
    public static readonly AttachedProperty<TooltipSize> SizeProperty =
        AvaloniaProperty.RegisterAttached<Control, TooltipSize>("Size", typeof(AvTooltip), TooltipSize.MD);

    /// <summary>提示框最大宽度；超出时文字换行。默认 300。</summary>
    public static readonly AttachedProperty<double> MaxWidthProperty =
        AvaloniaProperty.RegisterAttached<Control, double>("MaxWidth", typeof(AvTooltip), 300);

    /// <summary><see cref="ContentProperty"/> 的别名，与 Avalonia 内置 <c>ToolTip.Tip</c> 语义一致，方便迁移。</summary>
    public static readonly AttachedProperty<object?> TipProperty =
        AvaloniaProperty.RegisterAttached<Control, object?>("Tip", typeof(AvTooltip));

    #endregion

    #region 访问器

    /// <summary>读取目标控件上的提示内容附加属性值（<see cref="ContentProperty"/>）。默认 <c>null</c>；提示实际显示的
    /// 内容为"内容 ?? <see cref="TipProperty"/>"，即 <see cref="ContentProperty"/> 为 <c>null</c> 时回退到 Tip。</summary>
    public static object? GetContent(Control obj) => obj.GetValue(ContentProperty);

    /// <summary>写入目标控件的提示内容（<see cref="ContentProperty"/>）。<c>null</c> = 隐藏并解绑该控件的提示
    /// （停止监听宿主事件、取消延迟计时器）；非 <c>null</c> = 附加并刷新内容，正在显示时文字即时更新。
    /// <c>string</c> 按文本渲染，其他对象由内容呈现器（ContentPresenter）渲染。</summary>
    public static void SetContent(Control obj, object? value) => obj.SetValue(ContentProperty, value);

    /// <summary>读取目标控件上的弹出方位附加属性值（<see cref="PlacementProperty"/>）。未显式设置时为注册默认值
    /// <see cref="TooltipPlacement.Top"/>；可选 12 种（方向 + 对齐）。</summary>
    public static TooltipPlacement GetPlacement(Control obj) => obj.GetValue(PlacementProperty);

    /// <summary>写入目标控件的弹出方位（<see cref="TooltipPlacement"/>）：<c>Top</c>/<c>Bottom</c>/<c>Left</c>/<c>Right</c>
    /// 为居中，其余取值为对应边的左/右或顶/底对齐。提示正在显示时立即按新方位重新定位；未显示时仅记录，下次显示生效。</summary>
    public static void SetPlacement(Control obj, TooltipPlacement value) => obj.SetValue(PlacementProperty, value);

    /// <summary>读取目标控件上的显示延迟附加属性值（毫秒，<see cref="ShowDelayProperty"/>）。默认 300；
    /// <c>0</c> 表示悬停进入即显示，不等待。</summary>
    public static int GetShowDelay(Control obj) => obj.GetValue(ShowDelayProperty);

    /// <summary>写入目标控件的显示延迟（毫秒）。<c>0</c> 或负值一律按"立即显示"处理（内部以 &lt;= 0 判定，不做夹取）；
    /// 延迟等待期间鼠标离开会取消待发显示。若此刻正有一个"待发显示"计时器在等，改值会<b>立即按新延迟重排</b>
    /// （改为 <c>0</c>/负值则立即显示）。仅作用于 <see cref="TooltipTrigger.Hover"/> 悬停路径——<c>Focus</c> 模式
    /// 获得焦点是立即显示的。</summary>
    public static void SetShowDelay(Control obj, int value) => obj.SetValue(ShowDelayProperty, value);

    /// <summary>读取目标控件上的隐藏延迟附加属性值（毫秒，<see cref="HideDelayProperty"/>）。默认 100；
    /// <c>0</c> 表示鼠标离开即隐藏，不等待。</summary>
    public static int GetHideDelay(Control obj) => obj.GetValue(HideDelayProperty);

    /// <summary>写入目标控件的隐藏延迟（毫秒）。<c>0</c> 或负值一律按"立即隐藏"处理；延迟等待期间鼠标重新进入会
    /// 取消待发隐藏（已显示的提示保持显示）。若此刻正有一个"待发隐藏"计时器在等，改值会<b>立即按新延迟重排</b>
    /// （改为 <c>0</c>/负值则立即隐藏）。仅作用于 <see cref="TooltipTrigger.Hover"/> 悬停路径——<c>Focus</c> 模式
    /// 失去焦点是立即隐藏的。</summary>
    public static void SetHideDelay(Control obj, int value) => obj.SetValue(HideDelayProperty, value);

    /// <summary>读取目标控件上的触发模式附加属性值（<see cref="TriggerProperty"/>）。未显式设置时为注册默认值
    /// <see cref="TooltipTrigger.Hover"/>。</summary>
    public static TooltipTrigger GetTrigger(Control obj) => obj.GetValue(TriggerProperty);

    /// <summary>写入目标控件的触发模式（<see cref="TooltipTrigger"/>）：<c>Hover</c> = 鼠标进入/离开（受显示/隐藏延迟
    /// 约束）；<c>Focus</c> = 键盘/点击聚焦获得与失去焦点（立即显示/隐藏）；<c>Manual</c> = 不监听宿主事件，仅由
    /// <see cref="IsOpenProperty"/> 驱动。切换时立即重订阅宿主事件，但不会主动隐藏当时已显示的提示。</summary>
    public static void SetTrigger(Control obj, TooltipTrigger value) => obj.SetValue(TriggerProperty, value);

    /// <summary>读取目标控件上的提示打开状态附加属性值（<see cref="IsOpenProperty"/>）。默认 <c>false</c>；显示/隐藏时
    /// 由内部管理器同步写入，因此在 <c>Hover</c>/<c>Focus</c> 模式下可当作只读状态读取。</summary>
    public static bool GetIsOpen(Control obj) => obj.GetValue(IsOpenProperty);

    /// <summary>写入目标控件的提示打开状态。<c>true</c> 仅在 <see cref="TooltipTrigger.Manual"/> 模式下触发显示
    /// （<c>Hover</c>/<c>Focus</c> 模式下被忽略，显示与否由宿主事件决定）；<c>false</c> 在任何模式下都立即隐藏并取消
    /// 待发计时器。内容为空（<see cref="ContentProperty"/> 与 <see cref="TipProperty"/> 均为 <c>null</c>）时置
    /// <c>true</c> 也不会显示。</summary>
    public static void SetIsOpen(Control obj, bool value) => obj.SetValue(IsOpenProperty, value);

    /// <summary>读取目标控件上的箭头显示附加属性值（<see cref="ShowArrowProperty"/>）。默认 <c>true</c>。</summary>
    public static bool GetShowArrow(Control obj) => obj.GetValue(ShowArrowProperty);

    /// <summary>写入目标控件是否显示气泡箭头。置 <c>false</c> 时气泡不绘制箭头，且显示时不再为箭头额外留出 2px 间距
    /// （气泡更贴近目标）；提示正在显示时即时切换。</summary>
    public static void SetShowArrow(Control obj, bool value) => obj.SetValue(ShowArrowProperty, value);

    /// <summary>读取目标控件上的水平偏移附加属性值（像素，<see cref="HorizontalOffsetProperty"/>）。默认 0，正值向右。</summary>
    public static double GetHorizontalOffset(Control obj) => obj.GetValue(HorizontalOffsetProperty);

    /// <summary>写入目标控件的水平偏移（像素，正值向右）。同时作用于弹出层定位与气泡内箭头的水平位置；
    /// 显示中修改会覆盖"显示瞬间为箭头叠加的 2px 间距"（下次显示恢复），<see cref="ShowArrowProperty"/> 为
    /// <c>false</c> 时本就不叠加该间距。</summary>
    public static void SetHorizontalOffset(Control obj, double value) => obj.SetValue(HorizontalOffsetProperty, value);

    /// <summary>读取目标控件上的垂直偏移附加属性值（像素，<see cref="VerticalOffsetProperty"/>）。默认 0，正值向下。</summary>
    public static double GetVerticalOffset(Control obj) => obj.GetValue(VerticalOffsetProperty);

    /// <summary>写入目标控件的垂直偏移（像素，正值向下）。同时作用于弹出层定位与气泡内箭头的垂直位置；
    /// 显示中修改会覆盖"显示瞬间为箭头叠加的 2px 间距"（下次显示恢复），<see cref="ShowArrowProperty"/> 为
    /// <c>false</c> 时本就不叠加该间距。</summary>
    public static void SetVerticalOffset(Control obj, double value) => obj.SetValue(VerticalOffsetProperty, value);

    /// <summary>读取目标控件上的尺寸变体附加属性值（<see cref="SizeProperty"/>）。未显式设置时为注册默认值
    /// <see cref="TooltipSize.MD"/>（内边距 6px / 字号 13；<c>SM</c> = 4px / 12、<c>LG</c> = 8px / 14，由主题按
    /// <c>:size-sm</c>/<c>:size-md</c>/<c>:size-lg</c> 伪类套用）。</summary>
    public static TooltipSize GetSize(Control obj) => obj.GetValue(SizeProperty);

    /// <summary>写入目标控件的尺寸变体（<see cref="TooltipSize"/>）。提示正在显示时即时切换内边距与字号。</summary>
    public static void SetSize(Control obj, TooltipSize value) => obj.SetValue(SizeProperty, value);

    /// <summary>读取目标控件上的最大宽度附加属性值（像素，<see cref="MaxWidthProperty"/>）。默认 300（与主题令牌
    /// <c>Av.Double.Tooltip.MaxWidth</c> 同值）；<c>NaN</c> = 不限制宽度（值原样透传给弹出层，不做兜底换算）。</summary>
    public static double GetMaxWidth(Control obj) => obj.GetValue(MaxWidthProperty);

    /// <summary>写入目标控件的最大宽度（像素），超出后提示文本换行。提示正在显示时即时生效；
    /// <c>NaN</c> = 不限制宽度。</summary>
    public static void SetMaxWidth(Control obj, double value) => obj.SetValue(MaxWidthProperty, value);

    /// <summary>读取目标控件上的 Tip 附加属性值（<see cref="TipProperty"/>，与 Avalonia 内置 <c>ToolTip.Tip</c> 语义一致的
    /// 迁移别名）。默认 <c>null</c>。</summary>
    public static object? GetTip(Control obj) => obj.GetValue(TipProperty);

    /// <summary>写入目标控件的 Tip 内容。<b>仅在 <see cref="ContentProperty"/> 为 <c>null</c> 时作为提示内容回退生效</b>
    /// （Content 非 <c>null</c> 时本属性被忽略）；置 <c>null</c> 且 Content 亦为 <c>null</c> 时隐藏并解绑提示。</summary>
    public static void SetTip(Control obj, object? value) => obj.SetValue(TipProperty, value);

    #endregion

    #region 静态构造 — 属性联动

    static AvTooltip()
    {
        ContentProperty.Changed.AddClassHandler<Control>(OnContentChanged);
        TipProperty.Changed.AddClassHandler<Control>(OnTipChanged);
        IsOpenProperty.Changed.AddClassHandler<Control>(OnIsOpenChanged);
        PlacementProperty.Changed.AddClassHandler<Control>(OnPlacementChanged);
        ShowDelayProperty.Changed.AddClassHandler<Control>(OnShowDelayChanged);
        HideDelayProperty.Changed.AddClassHandler<Control>(OnHideDelayChanged);
        TriggerProperty.Changed.AddClassHandler<Control>(OnTriggerChanged);
        ShowArrowProperty.Changed.AddClassHandler<Control>(OnShowArrowChanged);
        HorizontalOffsetProperty.Changed.AddClassHandler<Control>(OnHorizontalOffsetChanged);
        VerticalOffsetProperty.Changed.AddClassHandler<Control>(OnVerticalOffsetChanged);
        SizeProperty.Changed.AddClassHandler<Control>(OnSizeChanged);
        MaxWidthProperty.Changed.AddClassHandler<Control>(OnMaxWidthChanged);
    }

    #endregion

    #region 属性联动实现

    private sealed class AutoHelpState
    {
        public string? Text;
    }

    private static readonly ConditionalWeakTable<Control, AutoHelpState> AutoHelpStates = new();

    private static void UpdateHostAutomation(Control host)
    {
        var content = host.GetValue(ContentProperty) ?? host.GetValue(TipProperty);
        var text = content switch
        {
            string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
            TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
            _ => null
        };
        var state = AutoHelpStates.GetOrCreateValue(host);
        var current = AutomationProperties.GetHelpText(host);
        if (!string.IsNullOrEmpty(current) && current != state.Text) return;

        if (string.IsNullOrWhiteSpace(text))
        {
            if (current == state.Text && !string.IsNullOrEmpty(current))
            {
                AutomationProperties.SetHelpText(host, string.Empty);
            }
            state.Text = null;
        }
        else if (current != text)
        {
            AutomationProperties.SetHelpText(host, text!);
            state.Text = text;
        }
    }

    private static void OnContentChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        if (manager is null) return;

        var content = e.NewValue;
        if (content is null)
        {
            manager.Hide();
            manager.Detach();
            UpdateHostAutomation(host);
            return;
        }

        manager.Attach(host);
        manager.UpdateContent(content);
        UpdateHostAutomation(host);
    }

    private static void OnTipChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var content = host.GetValue(ContentProperty);
        if (content is null)
        {
            var tip = e.NewValue;
            if (tip is not null)
            {
                var manager = TooltipManager.GetInstance(host);
                manager?.Attach(host);
                manager?.UpdateContent(tip);
            }
            else
            {
                var manager = TooltipManager.GetInstance(host);
                manager?.Hide();
                manager?.Detach();
            }
            UpdateHostAutomation(host);
        }
    }

    private static void OnIsOpenChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        if (manager is null) return;

        var isOpen = e.NewValue is bool b && b;
        if (isOpen)
        {
            var trigger = host.GetValue(TriggerProperty);
            if (trigger == TooltipTrigger.Manual)
            {
                manager.Show();
            }
        }
        else
        {
            manager.Hide();
        }
    }

    private static void OnPlacementChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdatePlacement((TooltipPlacement)e.NewValue!);
    }

    private static void OnShowDelayChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        // 负值与 0 同义（"立即显示"），内部按 <= 0 判定，故不做夹取
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateShowDelay(e.NewValue is int d ? d : 300);
    }

    private static void OnHideDelayChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateHideDelay(e.NewValue is int d ? d : 100);
    }

    private static void OnTriggerChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateTrigger((TooltipTrigger)e.NewValue!);
    }

    private static void OnShowArrowChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateShowArrow(e.NewValue is bool b && b);
    }

    private static void OnHorizontalOffsetChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateHorizontalOffset(e.NewValue is double d ? d : 0);
    }

    private static void OnVerticalOffsetChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateVerticalOffset(e.NewValue is double d ? d : 0);
    }

    private static void OnSizeChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateSize((TooltipSize)e.NewValue!);
    }

    private static void OnMaxWidthChanged(Control host, AvaloniaPropertyChangedEventArgs e)
    {
        var manager = TooltipManager.GetInstance(host);
        manager?.UpdateMaxWidth(e.NewValue is double d ? d : 300);
    }

    #endregion

    #region TooltipPlacement → PlacementMode 映射

    private static PlacementMode ToPlacementMode(TooltipPlacement placement) => placement switch
    {
        TooltipPlacement.Top => PlacementMode.Top,
        TooltipPlacement.TopLeft => PlacementMode.TopEdgeAlignedLeft,
        TooltipPlacement.TopRight => PlacementMode.TopEdgeAlignedRight,
        TooltipPlacement.Bottom => PlacementMode.Bottom,
        TooltipPlacement.BottomLeft => PlacementMode.BottomEdgeAlignedLeft,
        TooltipPlacement.BottomRight => PlacementMode.BottomEdgeAlignedRight,
        TooltipPlacement.Left => PlacementMode.Left,
        TooltipPlacement.LeftTop => PlacementMode.LeftEdgeAlignedTop,
        TooltipPlacement.LeftBottom => PlacementMode.LeftEdgeAlignedBottom,
        TooltipPlacement.Right => PlacementMode.Right,
        TooltipPlacement.RightTop => PlacementMode.RightEdgeAlignedTop,
        TooltipPlacement.RightBottom => PlacementMode.RightEdgeAlignedBottom,
        _ => PlacementMode.Top
    };

    #endregion

    #region TooltipManager — 每宿主实例管理器

    /// <summary>
    /// 每个宿主控件对应一个 <see cref="TooltipManager"/>，
    /// 负责创建/管理 <see cref="AvTooltipPopup"/>、订阅宿主事件、控制显示/隐藏时序。
    /// </summary>
    private sealed class TooltipManager : IDisposable
    {
        private static readonly ConditionalWeakTable<Control, TooltipManager> _managers = new();

        private Control? _host;
        private Popup? _popup;
        private AvTooltipPopup? _tooltipPopup;
        private DispatcherTimer? _showTimer;
        private DispatcherTimer? _hideTimer;
        private bool _isAttached;
        private bool _isDisposed;
        private List<ScrollViewer> _subscribedScrollViews = new();

        /// <summary>获取或创建宿主控件对应的 <see cref="TooltipManager"/>。</summary>
        public static TooltipManager GetInstance(Control host)
        {
            return _managers.GetOrCreateValue(host);
        }

        /// <summary>附加到宿主控件，订阅事件。</summary>
        public void Attach(Control host)
        {
            if (_isAttached && _host == host) return;

            Detach();
            _host = host;
            _isAttached = true;

            var trigger = host.GetValue(TriggerProperty);
            if (trigger == TooltipTrigger.Hover)
            {
                host.PointerEntered += OnPointerEntered;
                host.PointerExited += OnPointerExited;
            }
            else if (trigger == TooltipTrigger.Focus)
            {
                host.GotFocus += OnGotFocus;
                host.LostFocus += OnLostFocus;
            }

            host.DetachedFromVisualTree += OnDetachedFromVisualTree;
        }

        /// <summary>从宿主控件解绑事件。</summary>
        public void Detach()
        {
            if (_host is not null)
            {
                _host.PointerEntered -= OnPointerEntered;
                _host.PointerExited -= OnPointerExited;
                _host.GotFocus -= OnGotFocus;
                _host.LostFocus -= OnLostFocus;
                _host.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            }
            UnsubscribeScrollEvents();
            Hide();
            _isAttached = false;
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;
            Detach();
            DestroyPopup();
        }

        #region 滚动事件监听

        private void SubscribeScrollEvents()
        {
            if (_host is null) return;

            UnsubscribeScrollEvents();

            // 查找所有父级 ScrollViewer
            var parent = _host.Parent;
            while (parent is not null)
            {
                if (parent is ScrollViewer sv)
                {
                    sv.ScrollChanged += OnScrollChanged;
                    _subscribedScrollViews.Add(sv);
                }
                parent = parent.Parent;
            }
        }

        private void UnsubscribeScrollEvents()
        {
            foreach (var sv in _subscribedScrollViews)
            {
                sv.ScrollChanged -= OnScrollChanged;
            }
            _subscribedScrollViews.Clear();
        }

        private void OnScrollChanged(object? sender, EventArgs e)
        {
            // 滚动时关闭 Tooltip，避免位置错位
            if (_popup is { IsOpen: true })
            {
                Hide();
            }
        }

        #endregion

        #region 显示/隐藏

        public void Show()
        {
            if (_host is null) return;

            var content = GetEffectiveContent(_host);
            if (content is null) return;

            EnsurePopupCreated();
            if (_tooltipPopup is null || _popup is null) return;

            _tooltipPopup.Content = content;
            _tooltipPopup.Placement = _host.GetValue(PlacementProperty);
            _tooltipPopup.ShowArrow = _host.GetValue(ShowArrowProperty);
            _tooltipPopup.HorizontalOffset = _host.GetValue(HorizontalOffsetProperty);
            _tooltipPopup.VerticalOffset = _host.GetValue(VerticalOffsetProperty);
            _tooltipPopup.Size = _host.GetValue(SizeProperty);
            _tooltipPopup.MaxWidth = _host.GetValue(MaxWidthProperty);
            _tooltipPopup.Target = _host;

            ApplyPopupPlacement(_host.GetValue(PlacementProperty));

            _popup.IsOpen = true;
            _tooltipPopup.IsOpen = true;

            _host.SetValue(IsOpenProperty, true);

            // 弹层布局稳定后按真实可用空间校正实际方位（空间不足则自动翻转，§13.3）
            var popup = _tooltipPopup;
            Dispatcher.UIThread.Post(() => popup.CheckAutoFlip(), DispatcherPriority.Background);

            // 订阅滚动事件，滚动时更新位置
            SubscribeScrollEvents();
        }

        /// <summary>把弹层定位到指定方位：设置 <c>PlacementMode</c> 与宿主上的偏移，再按方位叠加箭头间距（<c>ShowArrow</c> 为真时）。
        /// 自动翻转后按实际方位重算——间距方向随之改变。</summary>
        private void ApplyPopupPlacement(TooltipPlacement placement)
        {
            if (_popup is null || _host is null) return;

            _popup.Placement = ToPlacementMode(placement);
            _popup.HorizontalOffset = _host.GetValue(HorizontalOffsetProperty);
            _popup.VerticalOffset = _host.GetValue(VerticalOffsetProperty);

            if (!_host.GetValue(ShowArrowProperty)) return;

            // 箭头偏移：调整气泡与目标的间距
            const double gap = 2;

            switch (placement)
            {
                case TooltipPlacement.Top:
                case TooltipPlacement.TopLeft:
                case TooltipPlacement.TopRight:
                    // Popup 在目标上方，向上移动（负值）远离目标
                    _popup.VerticalOffset -= gap;
                    break;
                case TooltipPlacement.Bottom:
                case TooltipPlacement.BottomLeft:
                case TooltipPlacement.BottomRight:
                    // Popup 在目标下方，向下移动（正值）远离目标
                    _popup.VerticalOffset += gap;
                    break;
                case TooltipPlacement.Left:
                case TooltipPlacement.LeftTop:
                case TooltipPlacement.LeftBottom:
                    // Popup 在目标左侧，向左移动（负值）远离目标
                    _popup.HorizontalOffset -= gap;
                    break;
                case TooltipPlacement.Right:
                case TooltipPlacement.RightTop:
                case TooltipPlacement.RightBottom:
                    // Popup 在目标右侧，向右移动（正值）远离目标
                    _popup.HorizontalOffset += gap;
                    break;
            }
        }

        /// <summary>实际方位变化（自动翻转）后按新方位重定位弹层。</summary>
        private void OnTooltipPlacementChanged(object? sender, TooltipPlacementChangedEventArgs e)
            => ApplyPopupPlacement(e.NewPlacement);

        public void Hide()
        {
            CancelTimers();
            UnsubscribeScrollEvents();

            if (_tooltipPopup is not null)
            {
                _tooltipPopup.IsOpen = false;
            }
            if (_popup is not null)
            {
                _popup.IsOpen = false;
            }
            if (_host is not null)
            {
                _host.SetValue(IsOpenProperty, false);
            }
        }

        #endregion

        #region 属性更新

        public void UpdateContent(object? content)
        {
            if (_tooltipPopup is not null)
            {
                _tooltipPopup.Content = content;
            }
        }

        public void UpdatePlacement(TooltipPlacement placement)
        {
            if (_tooltipPopup is null) return;

            // 写首选方位 → ActualPlacement 跟随并上抛 PlacementChanged → 弹层按新方位重定位
            _tooltipPopup.Placement = placement;
            if (_popup is { IsOpen: true })
            {
                var popup = _tooltipPopup;
                Dispatcher.UIThread.Post(() => popup.CheckAutoFlip(), DispatcherPriority.Background);
            }
        }

        /// <summary>显示延迟变化：只影响"已排队等待显示"的那个计时器——立即按新延迟重排；
        /// 新值 &lt;= 0 时直接显示（与指针进入时的判定一致）。提示已显示或未在等待时本方法无副作用。</summary>
        public void UpdateShowDelay(int delay)
        {
            if (_showTimer is null) return;
            if (delay <= 0) { CancelShowTimer(); Show(); }
            else StartShowTimer(delay);
        }

        /// <summary>隐藏延迟变化：只影响"已排队等待隐藏"的那个计时器——立即按新延迟重排；
        /// 新值 &lt;= 0 时直接隐藏（与指针离开时的判定一致）。提示未在等待隐藏时本方法无副作用。</summary>
        public void UpdateHideDelay(int delay)
        {
            if (_hideTimer is null) return;
            if (delay <= 0) { CancelHideTimer(); Hide(); }
            else StartHideTimer(delay);
        }

        public void UpdateTrigger(TooltipTrigger trigger)
        {
            if (_host is null) return;

            _host.PointerEntered -= OnPointerEntered;
            _host.PointerExited -= OnPointerExited;
            _host.GotFocus -= OnGotFocus;
            _host.LostFocus -= OnLostFocus;

            if (trigger == TooltipTrigger.Hover)
            {
                _host.PointerEntered += OnPointerEntered;
                _host.PointerExited += OnPointerExited;
            }
            else if (trigger == TooltipTrigger.Focus)
            {
                _host.GotFocus += OnGotFocus;
                _host.LostFocus += OnLostFocus;
            }
        }

        public void UpdateShowArrow(bool showArrow)
        {
            if (_tooltipPopup is not null) _tooltipPopup.ShowArrow = showArrow;
        }

        public void UpdateHorizontalOffset(double offset)
        {
            if (_tooltipPopup is not null) _tooltipPopup.HorizontalOffset = offset;
            if (_popup is not null) _popup.HorizontalOffset = offset;
        }

        public void UpdateVerticalOffset(double offset)
        {
            if (_tooltipPopup is not null) _tooltipPopup.VerticalOffset = offset;
            if (_popup is not null) _popup.VerticalOffset = offset;
        }

        public void UpdateSize(TooltipSize size)
        {
            if (_tooltipPopup is not null) _tooltipPopup.Size = size;
        }

        public void UpdateMaxWidth(double maxWidth)
        {
            if (_tooltipPopup is not null) _tooltipPopup.MaxWidth = maxWidth;
        }

        #endregion

        #region 宿主事件处理

        private void OnPointerEntered(object? sender, PointerEventArgs e)
        {
            CancelHideTimer();
            var delay = _host?.GetValue(ShowDelayProperty) ?? 300;
            if (delay <= 0)
            {
                Show();
            }
            else
            {
                StartShowTimer(delay);
            }
        }

        private void OnPointerExited(object? sender, PointerEventArgs e)
        {
            CancelShowTimer();
            var delay = _host?.GetValue(HideDelayProperty) ?? 100;
            if (delay <= 0)
            {
                Hide();
            }
            else
            {
                StartHideTimer(delay);
            }
        }

        private void OnGotFocus(object? sender, FocusChangedEventArgs e)
        {
            Show();
        }

        private void OnLostFocus(object? sender, RoutedEventArgs e)
        {
            Hide();
        }

        private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            Hide();
        }

        #endregion

        #region 计时器

        private void StartShowTimer(int delayMs)
        {
            CancelShowTimer();
            _showTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) };
            _showTimer.Tick += OnShowTimerTick;
            _showTimer.Start();
        }

        private void CancelShowTimer()
        {
            if (_showTimer is null) return;
            _showTimer.Stop();
            _showTimer.Tick -= OnShowTimerTick;
            _showTimer = null;
        }

        private void OnShowTimerTick(object? sender, EventArgs e)
        {
            CancelShowTimer();
            Show();
        }

        private void StartHideTimer(int delayMs)
        {
            CancelHideTimer();
            _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMs) };
            _hideTimer.Tick += OnHideTimerTick;
            _hideTimer.Start();
        }

        private void CancelHideTimer()
        {
            if (_hideTimer is null) return;
            _hideTimer.Stop();
            _hideTimer.Tick -= OnHideTimerTick;
            _hideTimer = null;
        }

        private void OnHideTimerTick(object? sender, EventArgs e)
        {
            CancelHideTimer();
            Hide();
        }

        private void CancelTimers()
        {
            CancelShowTimer();
            CancelHideTimer();
        }

        #endregion

        #region Popup 创建/销毁

        private void EnsurePopupCreated()
        {
            if (_popup is not null && _tooltipPopup is not null) return;

            _tooltipPopup = new AvTooltipPopup
            {
                IsHitTestVisible = false
            };
            // 自动翻转（§13.3）由 CheckAutoFlip 显式校正，这里只负责按校正结果重定位弹层
            _tooltipPopup.PlacementChanged += OnTooltipPlacementChanged;

            _popup = new Popup
            {
                Child = _tooltipPopup,
                IsLightDismissEnabled = false,
                PlacementTarget = _host,
                WindowManagerAddShadowHint = false,
                Placement = PlacementMode.Top,
                // 兜底：窗口边缘空间不足时由弹层自身翻转（与 AvDropdown 同款配置）
                PlacementConstraintAdjustment = Avalonia.Controls.Primitives.PopupPositioning.PopupPositionerConstraintAdjustment.FlipX
                                               | Avalonia.Controls.Primitives.PopupPositioning.PopupPositionerConstraintAdjustment.FlipY,
            };

            // 关键：将 Popup 的逻辑父级设置为宿主控件，
            // 使 ActualThemeVariant（inherits: true）能从宿主继承到 Popup → PopupRoot → AvTooltipPopup。
            // 这与 Avalonia 内置 ToolTip.Open 的做法一致（通过 SetPopupParent internal 方法）。
            if (_host is not null)
            {
                ((ISetLogicalParent)_popup).SetParent(_host);
            }
        }

        private void DestroyPopup()
        {
            if (_popup is not null)
            {
                _popup.IsOpen = false;
                _popup.Child = null;
                ((ISetLogicalParent)_popup).SetParent(null);
                _popup = null;
            }
            if (_tooltipPopup is not null)
            {
                _tooltipPopup.PlacementChanged -= OnTooltipPlacementChanged;
            }
            _tooltipPopup = null;
        }

        #endregion

        #region 辅助

        private static object? GetEffectiveContent(Control host)
        {
            var content = host.GetValue(ContentProperty);
            if (content is not null) return content;
            return host.GetValue(TipProperty);
        }

        #endregion
    }

    #endregion
}
