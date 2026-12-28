using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Media;
using Av.Card.Enums;
// Avalonia 12：Path 位于 Avalonia.Controls.Shapes；ImplicitUsings 引入 System.IO.Path 冲突，需别名
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Card.Controls;

/// <summary>
/// AvCard：卡片容器控件，继承自 <see cref="ContentControl"/>，命名空间 Av.Card.Controls。
/// <para>将卡片划分为 头部（<see cref="Header"/>）/ 主体（Content，继承自基类）/ 底部（<see cref="Footer"/>）
/// 三个纵向区域，另提供右上角操作区（<see cref="Extra"/>）；支持头部可折叠（<see cref="IsCollapsible"/>）、
/// 边框显隐（<see cref="IsBordered"/>）、悬停阴影抬升（<see cref="Hoverable"/>）与四档尺寸（<see cref="Size"/>）。</para>
/// <para>主题：全部画刷/尺寸/动画经 DynamicResource 引用 Av.Brush.Card.* / Av.Double.Card.* / Av.Thickness.Card.* /
/// Av.Corner.Card.* / Av.Duration.Card.* / Av.Easing.Card.* / Av.BoxShadows.Card.* 令牌（文档 §5），
/// 由 GenericComponentBrushRule 按命名约定自动推导，本组件不写 SemanticRule。</para>
/// </summary>
public partial class AvCard : ContentControl
{
    #region 模板部件引用

    private Border? _partHeader;
    private Border? _partHeaderClickArea;
    private Border? _partContent;
    private ContentPresenter? _partContentPresenter;
    private Path? _partCollapseIcon;

    #endregion

    #region Styled Properties（文档 §2.1，11 个自有属性）

    /// <summary>卡片头部内容。可为任意对象（字符串/控件/数据对象），非空时由 PART_HeaderPresenter 呈现。默认 null。影响 :has-header / :has-chrome 伪类。</summary>
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<AvCard, object?>(nameof(Header));

    /// <summary>头部数据模板。Header 为数据对象时用于呈现；null 时按默认规则呈现 Header。默认 null。</summary>
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<AvCard, IDataTemplate?>(nameof(HeaderTemplate));

    /// <summary>卡片底部内容，位于上分隔线之下，可放操作按钮/说明文字。默认 null。影响 :has-footer 伪类。</summary>
    public static readonly StyledProperty<object?> FooterProperty =
        AvaloniaProperty.Register<AvCard, object?>(nameof(Footer));

    /// <summary>底部数据模板。默认 null。</summary>
    public static readonly StyledProperty<IDataTemplate?> FooterTemplateProperty =
        AvaloniaProperty.Register<AvCard, IDataTemplate?>(nameof(FooterTemplate));

    /// <summary>右上角操作区内容（如「编辑/更多」按钮组）。位于头部行最右侧，不属于折叠点击区（§8.1）。默认 null。影响 :has-extra / :has-chrome 伪类。</summary>
    public static readonly StyledProperty<object?> ExtraProperty =
        AvaloniaProperty.Register<AvCard, object?>(nameof(Extra));

    /// <summary>操作区数据模板。默认 null。</summary>
    public static readonly StyledProperty<IDataTemplate?> ExtraTemplateProperty =
        AvaloniaProperty.Register<AvCard, IDataTemplate?>(nameof(ExtraTemplate));

    /// <summary>头部是否可折叠。true 时显示折叠箭头、头部可点击/可聚焦（键盘 Enter/Space 切换）；false 时头部不聚焦、点击无效。默认 false。影响 :collapsible / :has-chrome 伪类与头部焦点链（§9）。</summary>
    public static readonly StyledProperty<bool> IsCollapsibleProperty =
        AvaloniaProperty.Register<AvCard, bool>(nameof(IsCollapsible), false);

    /// <summary>受控折叠状态（TwoWay 可绑定）。仅在 IsCollapsible = true 时生效（§8.2 边界）；值变化（任何来源）同步触发 Collapsed / Expanded 事件与 :collapsed 伪类。默认 false。</summary>
    public static readonly StyledProperty<bool> IsCollapsedProperty =
        AvaloniaProperty.Register<AvCard, bool>(nameof(IsCollapsed), false, defaultBindingMode: BindingMode.TwoWay);

    /// <summary>是否显示 1px 描边（Av.Brush.Card.Border + Av.Thickness.Card.Border）。仅影响描边，不影响背景与阴影。默认 true。影响 :bordered / :borderless 伪类。</summary>
    public static readonly StyledProperty<bool> IsBorderedProperty =
        AvaloniaProperty.Register<AvCard, bool>(nameof(IsBordered), true);

    /// <summary>是否开启悬停阴影抬升。true 时 :pointerover 状态下切换 Av.BoxShadows.Card.Hover（更高层级阴影）。默认 false。影响 :hoverable 伪类。</summary>
    public static readonly StyledProperty<bool> HoverableProperty =
        AvaloniaProperty.Register<AvCard, bool>(nameof(Hoverable), false);

    /// <summary>尺寸档位：XS / SM / MD / LG，联动内边距、头部字号与圆角（文档 §11 规格表）。默认 <see cref="CardSize.MD"/>。影响 :size-* 四档伪类。</summary>
    public static readonly StyledProperty<CardSize> SizeProperty =
        AvaloniaProperty.Register<AvCard, CardSize>(nameof(Size), CardSize.MD);

    #endregion

    #region Static Ctor

    static AvCard()
    {
        // §7.2 伪类刷新时机：Size / IsBordered / Hoverable / IsCollapsible / IsCollapsed / Header / Extra / Footer
        SizeProperty.Changed.AddClassHandler<AvCard>((o, _) => o.OnVisualPropertyChanged());
        IsBorderedProperty.Changed.AddClassHandler<AvCard>((o, _) => o.OnVisualPropertyChanged());
        HoverableProperty.Changed.AddClassHandler<AvCard>((o, _) => o.OnVisualPropertyChanged());
        ExtraProperty.Changed.AddClassHandler<AvCard>((o, _) => o.OnVisualPropertyChanged());
        FooterProperty.Changed.AddClassHandler<AvCard>((o, _) => o.OnVisualPropertyChanged());
        HeaderProperty.Changed.AddClassHandler<AvCard>((o, _) => o.OnHeaderChanged());

        IsCollapsibleProperty.Changed.AddClassHandler<AvCard>(OnIsCollapsibleChanged);
        IsCollapsedProperty.Changed.AddClassHandler<AvCard>(OnIsCollapsedChanged);
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvCard"/> 实例，设置无障碍语义并刷新伪类。
    /// </summary>
    public AvCard()
    {
        // §12 无障碍：卡片语义角色（group）
        AutomationProperties.SetAutomationId(this, "Card");
        AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Group);

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 卡片头部内容，可为任意对象；为 <c>null</c> 时不渲染头部。
    /// </summary>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>
    /// 头部数据模板；为 <c>null</c> 时按默认规则呈现 <see cref="Header"/>。
    /// </summary>
    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    /// <summary>
    /// 卡片底部内容，位于上分隔线之下；为 <c>null</c> 时不渲染底部区域。
    /// </summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>
    /// 底部数据模板。
    /// </summary>
    public IDataTemplate? FooterTemplate
    {
        get => GetValue(FooterTemplateProperty);
        set => SetValue(FooterTemplateProperty, value);
    }

    /// <summary>
    /// 右上角操作区内容（如按钮组），不属于头部折叠点击区。
    /// </summary>
    public object? Extra
    {
        get => GetValue(ExtraProperty);
        set => SetValue(ExtraProperty, value);
    }

    /// <summary>
    /// 操作区数据模板。
    /// </summary>
    public IDataTemplate? ExtraTemplate
    {
        get => GetValue(ExtraTemplateProperty);
        set => SetValue(ExtraTemplateProperty, value);
    }

    /// <summary>
    /// 头部是否可折叠；为 <c>true</c> 时显示折叠箭头且头部可点击/可聚焦。
    /// </summary>
    public bool IsCollapsible
    {
        get => GetValue(IsCollapsibleProperty);
        set => SetValue(IsCollapsibleProperty, value);
    }

    /// <summary>
    /// 受控折叠状态（支持双向绑定），仅在 <see cref="IsCollapsible"/> 为 <c>true</c> 时生效。
    /// </summary>
    public bool IsCollapsed
    {
        get => GetValue(IsCollapsedProperty);
        set => SetValue(IsCollapsedProperty, value);
    }

    /// <summary>
    /// 是否显示 1px 描边，默认 <c>true</c>。
    /// </summary>
    public bool IsBordered
    {
        get => GetValue(IsBorderedProperty);
        set => SetValue(IsBorderedProperty, value);
    }

    /// <summary>
    /// 是否开启悬停阴影抬升，默认 <c>false</c>。
    /// </summary>
    public bool Hoverable
    {
        get => GetValue(HoverableProperty);
        set => SetValue(HoverableProperty, value);
    }

    /// <summary>
    /// 尺寸档位：XS/SM/MD/LG，联动内边距、头部字号与圆角。
    /// </summary>
    public CardSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    #endregion

    #region OnApplyTemplate

    /// <summary>
    /// 应用控件模板：解绑旧模板处理器与折叠动画，重新定位各模板部件并挂接交互事件。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 模板可重应用（主题热切换）：先解绑旧模板上的处理器，避免重复订阅（§6.4）
        DetachTemplateHandlers();

        // 旧模板部件随模板替换废弃：取消其上进行中的折叠动画，避免完成后回调作用于新部件
        CancelCollapseAnimation();

        _partHeader = e.NameScope.Find<Border>(CardParts.Header);
        _partHeaderClickArea = e.NameScope.Find<Border>(CardParts.HeaderClickArea);
        _partContent = e.NameScope.Find<Border>(CardParts.Content);
        _partContentPresenter = e.NameScope.Find<ContentPresenter>(CardParts.ContentPresenter);
        _partCollapseIcon = e.NameScope.Find<Path>(CardParts.CollapseIcon);

        AttachTemplateHandlers();

        // §9：头部焦点链由代码按 IsCollapsible 维护
        UpdateHeaderFocusable();
        // §12：头部自动化名称 / 折叠状态播报
        UpdateHeaderAutomation();
        // 折叠箭头旋转角度（:collapsed → 180°）
        UpdateCollapseIcon();

        // §8.3：模板重应用时恢复折叠态读屏可见性（高度/内边距由 :collapsed 样式驱动，无需代码处理）
        if (_partContentPresenter is not null)
        {
            _partContentPresenter.IsVisible = !(IsCollapsible && IsCollapsed);
        }
    }

    /// <summary>挂载模板事件处理器（§8.1 点击区 / §9 键盘）。</summary>
    private void AttachTemplateHandlers()
    {
        if (_partHeader is not null)
        {
            _partHeader.KeyDown += OnHeaderKeyDown;
        }

        if (_partHeaderClickArea is not null)
        {
            _partHeaderClickArea.PointerReleased += OnClickAreaPointerReleased;
        }
    }

    /// <summary>解绑模板事件处理器（模板重应用前调用）。</summary>
    private void DetachTemplateHandlers()
    {
        if (_partHeader is not null)
        {
            _partHeader.KeyDown -= OnHeaderKeyDown;
        }

        if (_partHeaderClickArea is not null)
        {
            _partHeaderClickArea.PointerReleased -= OnClickAreaPointerReleased;
        }
    }

    #endregion

    #region Pseudo Classes（文档 §7，13 个）

    /// <summary>
    /// 刷新全部伪类（§7.1）。调用时机：构造函数 + 相关属性变化时（§7.2）。
    /// </summary>
    private void UpdatePseudoClasses()
    {
        var hasHeader = Header is not null;
        var hasExtra = Extra is not null;
        var hasFooter = Footer is not null;

        PseudoClasses.Set(":size-xs", Size == CardSize.XS);
        PseudoClasses.Set(":size-sm", Size == CardSize.SM);
        PseudoClasses.Set(":size-md", Size == CardSize.MD);
        PseudoClasses.Set(":size-lg", Size == CardSize.LG);
        PseudoClasses.Set(":bordered", IsBordered);
        PseudoClasses.Set(":borderless", !IsBordered);
        PseudoClasses.Set(":hoverable", Hoverable);
        PseudoClasses.Set(":collapsible", IsCollapsible);
        // §7.1：:collapsed 要求 IsCollapsible && IsCollapsed 同时成立（§8.2 边界）
        PseudoClasses.Set(":collapsed", IsCollapsible && IsCollapsed);
        PseudoClasses.Set(":has-header", hasHeader);
        PseudoClasses.Set(":has-extra", hasExtra);
        PseudoClasses.Set(":has-footer", hasFooter);
        // §7.1：:has-chrome = Header != null || Extra != null || IsCollapsible（头部行整体显隐）
        PseudoClasses.Set(":has-chrome", hasHeader || hasExtra || IsCollapsible);

        UpdateCollapseIcon();
    }

    /// <summary>
    /// 折叠箭头状态切换（NavMenu 同款折叠方案，§6.1）：展开态 Data = Av.Geometry.Icon.ChevronDown（▾，指向下），
    /// 折叠态 = Av.Geometry.Icon.ChevronUp（▴，指向上），由代码切换 Path.Data。
    /// 几何来自统一注册表（组件 Card.Icons.axaml 同键兜底，主题/页面可覆盖）；
    /// 两态几何纵横比一致，Path Stretch=Uniform 各自居中缩放 → 渲染带一致，状态切换零偏移；
    /// 不使用控件 RenderTransform 旋转（轴心与几何中心的偏差是两状态视觉错位的根因）。
    /// 模板内 Data 由 DynamicResource 提供（初始展开态 = ChevronDown），此处按资源键查找以便主题/页面覆盖。
    /// </summary>
    private void UpdateCollapseIcon()
    {
        if (_partCollapseIcon is null) return;

        var key = IsCollapsible && IsCollapsed
            ? "Av.Geometry.Icon.ChevronUp"
            : "Av.Geometry.Icon.ChevronDown";
        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is Geometry geometry)
        {
            _partCollapseIcon.Data = geometry;
        }
    }

    #endregion

    #region 属性联动

    /// <summary>仅影响伪类的属性变化（Size / IsBordered / Hoverable / Extra / Footer，§7.2）。</summary>
    private void OnVisualPropertyChanged()
    {
        UpdatePseudoClasses();
    }

    /// <summary>Header 变化：刷新伪类 + 头部自动化名称（§12）。</summary>
    private void OnHeaderChanged()
    {
        UpdatePseudoClasses();
        UpdateHeaderAutomation();
    }

    /// <summary>IsCollapsible 变化：伪类 + 头部焦点链（§9）+ 自动化（§12）；关闭时若已折叠则立即恢复内容可见（§8.2 边界）。</summary>
    private static void OnIsCollapsibleChanged(AvCard card, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.GetOldValue<bool>() == e.GetNewValue<bool>())
        {
            return;
        }

        card.UpdatePseudoClasses();
        card.UpdateHeaderFocusable();
        card.UpdateHeaderAutomation();

        // §8.2：IsCollapsible true→false（已折叠状态下）→ Content 立即恢复可见
        // （:collapsed 已随伪类取消，此处取消动画并清除本地值交还样式，恢复 presenter 读屏可见性）
        if (!card.IsCollapsible && card.IsCollapsed)
        {
            card.CancelCollapseAnimation();
            card.ResetContentToStyleState();
        }
    }

    /// <summary>
    /// IsCollapsed 变化（§4 / §8.2 / §8.4）：同步更新伪类 → 同步触发 Collapsed / Expanded → 启动视觉动画（异步）。
    /// </summary>
    private static void OnIsCollapsedChanged(AvCard card, AvaloniaPropertyChangedEventArgs e)
    {
        var oldValue = e.GetOldValue<bool>();
        var newValue = e.GetNewValue<bool>();
        if (oldValue == newValue)
        {
            return; // §4：值未变化不触发
        }

        // §8.3：折叠动画起点（折叠前的高度/内边距）须在伪类更新（:collapsed 样式即时生效）前采样
        card.CaptureCollapseOrigin();

        card.UpdatePseudoClasses();
        card.UpdateHeaderAutomation();

        // §8.2 边界：IsCollapsible = false 时设置 IsCollapsed 不触发事件、视觉不生效（值保留）
        if (!card.IsCollapsible)
        {
            return;
        }

        // §4：同步触发事件（与动画是否完成无关，动画只是视觉呈现层）
        if (newValue)
        {
            card.RaiseEvent(new RoutedEventArgs(CollapsedEvent));
        }
        else
        {
            card.RaiseEvent(new RoutedEventArgs(ExpandedEvent));
        }

        // §8.3：启动视觉动画（异步；MotionScale == 0 时瞬时切换）
        card.AnimateCollapse(newValue);
    }

    #endregion

    #region 头部焦点链（§9）与无障碍（§12）

    /// <summary>PART_Header.Focusable = IsTabStop = IsCollapsible（§9 焦点链规则 1）。</summary>
    private void UpdateHeaderFocusable()
    {
        if (_partHeader is null)
        {
            return;
        }

        _partHeader.Focusable = IsCollapsible;
        _partHeader.IsTabStop = IsCollapsible;
    }

    /// <summary>
    /// 头部自动化：名称 = Header 文本（可解析时）；折叠状态播报（§12.2）。
    /// Avalonia 未提供 ExpandCollapsePattern 直通 API，按文档退化为 HelpText + ItemStatus 播报。
    /// </summary>
    private void UpdateHeaderAutomation()
    {
        if (_partHeader is null)
        {
            return;
        }

        if (Header is string headerText)
        {
            AutomationProperties.SetName(_partHeader, headerText);
        }

        if (IsCollapsible)
        {
            AutomationProperties.SetHelpText(_partHeader, IsCollapsed ? "已折叠，按 Enter 展开" : "已展开，按 Enter 折叠");
            AutomationProperties.SetItemStatus(_partHeader, IsCollapsed ? "collapsed" : "expanded");
        }
        else
        {
            AutomationProperties.SetHelpText(_partHeader, null);
            AutomationProperties.SetItemStatus(_partHeader, null);
        }
    }

    #endregion
}
