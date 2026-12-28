using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Av.Tabs.Models;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabItem：标签项容器，继承自 <see cref="ContentControl"/>，命名空间 Av.Tabs.Controls。
/// <para>承载单个标签的 <see cref="Header"/>（标签头）、<see cref="Avalonia.Controls.ContentControl.Content"/>（标签内容，由 AvTabs 的
/// <c>PART_Content</c> 呈现）、可选 <see cref="Icon"/>，以及 <see cref="IsClosable"/> /
/// <see cref="IsDisabled"/> / <see cref="IsSelected"/> 状态。可被 <see cref="AvTabs"/> 自动生成，也可在 XAML 中直接声明。</para>
/// <para>未定义独立路由事件；交互事件（选中、关闭）统一由 <see cref="AvTabs"/> 抛出（Av.Tabs.md §4）。</para>
/// </summary>
public class AvTabItem : ContentControl
{
    #region Styled Properties

    /// <summary>
    /// 标签头内容（文本 / 控件 / 数据对象）。ItemsSource 自动生成时由映射规则填充。
    /// </summary>
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<AvTabItem, object?>(nameof(Header));

    /// <summary>
    /// 可选标签图标（任意对象，模板中以 ContentControl 呈现）；null 时隐藏图标槽位。
    /// </summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvTabItem, object?>(nameof(Icon));

    /// <summary>
    /// 单项是否可关闭。关闭按钮最终显示条件 = AvTabs.Closable &amp;&amp; IsClosable（&amp;&amp; !IsDisabled）。
    /// </summary>
    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<AvTabItem, bool>(nameof(IsClosable), true);

    /// <summary>
    /// 单项禁用：不可选中、不可关闭、键盘导航跳过、样式走 :disabled。
    /// </summary>
    public static readonly StyledProperty<bool> IsDisabledProperty =
        AvaloniaProperty.Register<AvTabItem, bool>(nameof(IsDisabled));

    #endregion

    #region Direct (Read-only) Properties

    private bool _isSelected;

    /// <summary>
    /// 是否选中，由 <see cref="AvTabs"/> 维护，驱动 :selected 伪类；外部不可写。
    /// </summary>
    public static readonly DirectProperty<AvTabItem, bool> IsSelectedProperty =
        AvaloniaProperty.RegisterDirect<AvTabItem, bool>(nameof(IsSelected), o => o._isSelected);

    #endregion

    #region 内部事件（由 AvTabs 订阅）

    /// <summary>点击选中请求（AvTabs 订阅后执行选中逻辑）。</summary>
    internal event EventHandler? SelectRequested;

    /// <summary>关闭按钮点击请求（AvTabs 订阅后执行关闭流程）。</summary>
    internal event EventHandler? CloseRequested;

    /// <summary>IsClosable / IsDisabled 变化（AvTabs 订阅后刷新 :closable 伪类）。</summary>
    internal event EventHandler? ClosableStateChanged;

    /// <summary>LazyLoad 内容已实现标志（由 AvTabs 维护，缓存内容视觉树）。</summary>
    internal bool IsContentRealized;

    #endregion

    #region Static Ctor

    static AvTabItem()
    {
        HeaderProperty.Changed.AddClassHandler<AvTabItem>((o, _) => o.SyncAutomationState());
        IsDisabledProperty.Changed.AddClassHandler<AvTabItem>((o, _) => o.OnDisabledStateChanged());
        IsEnabledProperty.Changed.AddClassHandler<AvTabItem>((o, _) => o.OnDisabledStateChanged());
        IsClosableProperty.Changed.AddClassHandler<AvTabItem>((o, _) => o.ClosableStateChanged?.Invoke(o, EventArgs.Empty));
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvTabItem"/> 实例，并启用其作为键盘焦点单元的焦点能力。
    /// </summary>
    public AvTabItem()
    {
        // 项为键盘焦点单元（Av.Tabs.md §9 焦点链）
        Focusable = true;
        SyncAutomationState();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private string? ResolveHeaderText()
    {
        var headerText = Header switch
        {
            string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
            TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
            not null => Header!.ToString()?.Trim(),
            _ => null
        };
        if (!string.IsNullOrWhiteSpace(headerText)) return headerText;
        if (Content is string contentText && !string.IsNullOrWhiteSpace(contentText)) return contentText.Trim();
        return null;
    }

    internal void SyncAutomationState()
    {
        var headerText = ResolveHeaderText();
        var currentName = AutomationProperties.GetName(this);
        var nextName = !string.IsNullOrWhiteSpace(headerText)
            ? headerText!
            : (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "标签页");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var nextStatus = IsSelected ? "已选中" : "未选中";
        if (IsDisabled || !IsEnabled) nextStatus += "，已禁用";
        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }

        UpdateCloseButtonAutomation(headerText);
    }

    private void UpdateCloseButtonAutomation(string? headerText)
    {
        if (_partCloseButton == null) return;
        AutomationProperties.SetName(_partCloseButton,
            string.IsNullOrWhiteSpace(headerText) ? "关闭标签页" : $"关闭 {headerText}");
        AutomationProperties.SetHelpText(_partCloseButton, "关闭当前标签页");
        _partCloseButton.Focusable = true;
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="HeaderProperty"/>
    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="IsClosableProperty"/>
    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <inheritdoc cref="IsDisabledProperty"/>
    public bool IsDisabled
    {
        get => GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    /// <inheritdoc cref="IsSelectedProperty"/>
    public bool IsSelected => _isSelected;

    #endregion

    #region 内部状态维护（由 AvTabs 调用）

    /// <summary>
    /// 设置选中状态（只读 DirectProperty 的写入口，仅 AvTabs 内部调用）。
    /// </summary>
    internal void SetIsSelected(bool value)
    {
        if (_isSelected == value) return;
        var old = _isSelected;
        _isSelected = value;
        RaisePropertyChanged(IsSelectedProperty, old, _isSelected);
        PseudoClasses.Set(":selected", value);
        SyncAutomationState();
    }

    /// <summary>
    /// 设置有效可关闭伪类（AvTabs.Closable &amp;&amp; IsClosable &amp;&amp; !IsDisabled）。
    /// </summary>
    internal void SetEffectiveClosable(bool value) => PseudoClasses.Set(":closable", value);

    /// <summary>
    /// 同步宿主 AvTabs 的变体 / 尺寸状态到本项伪类。
    /// 注：Avalonia 12 不支持"祖先伪类 + 后代 + /template/"组合选择器，
    /// 故变体/尺寸视觉改由 AvTabs 在代码中把 :variant-* / :size-* 注入各项（视觉等价于 Av.Tabs.md §6.2 的后代选择器方案）。
    /// </summary>
    internal void SyncVariantSize(Enums.TabsVariant variant, Enums.TabsSize size)
    {
        PseudoClasses.Set(":variant-line", variant == Enums.TabsVariant.Line);
        PseudoClasses.Set(":variant-card", variant == Enums.TabsVariant.Card);
        PseudoClasses.Set(":variant-segment", variant == Enums.TabsVariant.Segment);

        PseudoClasses.Set(":size-sm", size == Enums.TabsSize.SM);
        PseudoClasses.Set(":size-md", size == Enums.TabsSize.MD);
        PseudoClasses.Set(":size-lg", size == Enums.TabsSize.LG);
    }

    #endregion

    #region OnApplyTemplate

    private Button? _partCloseButton;

    /// <summary>
    /// 应用控件模板：定位关闭按钮部件并重新订阅其点击事件。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_partCloseButton is not null)
        {
            _partCloseButton.Click -= OnCloseButtonClick;
            _partCloseButton = null;
        }

        _partCloseButton = e.NameScope.Find<Button>(TabItemParts.CloseButton);
        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseButtonClick;
        }
        SyncAutomationState();
    }

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region 交互

    /// <summary>
    /// 指针按下 → 选中请求（点击关闭按钮区域不触发选中）。
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (IsDisabled) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (IsPointerOverCloseButton(e)) return;

        SelectRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 判断事件源是否落在关闭按钮内（避免点击 × 时触发选中）。
    /// </summary>
    private bool IsPointerOverCloseButton(PointerPressedEventArgs e)
    {
        if (_partCloseButton is null) return false;
        if (e.Source is not Visual source) return false;

        var current = source;
        while (current is not null)
        {
            if (ReferenceEquals(current, _partCloseButton)) return true;
            current = current.GetVisualParent();
        }
        return false;
    }

    #endregion

    #region 禁用联动

    private void OnDisabledStateChanged()
    {
        PseudoClasses.Set(":disabled", IsDisabled || !IsEnabled);
        ClosableStateChanged?.Invoke(this, EventArgs.Empty);
        SyncAutomationState();
    }

    #endregion
}
