using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Av.Breadcrumb.Enums;
using Av.Breadcrumb.Events;

namespace Av.Breadcrumb.Controls;

/// <summary>AvBreadcrumb 模板 PART 常量（§8.3）。</summary>
public static class BreadcrumbParts
{
    /// <summary>项容器（ItemsPresenter）。</summary>
    public const string ItemsHost = "PART_ItemsHost";
}

/// <summary>
/// AvBreadcrumb：面包屑导航主控件，继承自 <see cref="ItemsControl"/>。
/// <para>接收 <c>ItemsSource</c> 数据源（<c>string</c> / <see cref="Av.Breadcrumb.Models.BreadcrumbItem"/> / 任意对象 + 路径映射），
/// 自动渲染「项 + 分隔符」序列；支持中间项折叠（省略号点击展开全部）、点击导航与命令绑定；
/// 主题画刷由 GenericComponentBrushRule 按命名约定自动推导（零 Rule 开发）。</para>
/// </summary>
public partial class AvBreadcrumb : ItemsControl
{
    #region Styled Properties

    // ItemsSource 继承自 ItemsControl，此处仅作说明、不重新声明属性：
    // 支持 string / BreadcrumbItem / 任意对象（见 §5 映射规则）。

    /// <summary>项间分隔符内容。为 <c>string</c> 时直接显示文本；为对象时需配 <see cref="SeparatorTemplate"/>。默认 <c>"/"</c>。</summary>
    public static readonly StyledProperty<object?> SeparatorProperty =
        AvaloniaProperty.Register<AvBreadcrumb, object?>(nameof(Separator), "/");

    /// <summary>分隔符内容模板。<c>null</c> 且 <see cref="Separator"/> 为 <c>string</c> 时按纯文本渲染。</summary>
    public static readonly StyledProperty<IDataTemplate?> SeparatorTemplateProperty =
        AvaloniaProperty.Register<AvBreadcrumb, IDataTemplate?>(nameof(SeparatorTemplate));

    /// <summary>最多可见项数。<c>0</c> = 不折叠；<c>&lt; 3</c> 且触发折叠时按 3 钳制（折叠至少需要「首 + 省略号 + 尾」3 个槽位）。</summary>
    public static readonly StyledProperty<int> MaxVisibleProperty =
        AvaloniaProperty.Register<AvBreadcrumb, int>(nameof(MaxVisible), 0);

    /// <summary>全局开关：<c>false</c> 时所有项不可点击（纯展示），不接收焦点。</summary>
    public static readonly StyledProperty<bool> IsClickableProperty =
        AvaloniaProperty.Register<AvBreadcrumb, bool>(nameof(IsClickable), true);

    /// <summary>最后一项是否可点击。<c>false</c>（遵循习惯）时最后一项视为当前页，即使有 <c>Command</c> 也不触发。</summary>
    public static readonly StyledProperty<bool> LastItemIsLinkProperty =
        AvaloniaProperty.Register<AvBreadcrumb, bool>(nameof(LastItemIsLink));

    /// <summary>对象数据源显示文本的反射路径（如 <c>"Name"</c>），不区分大小写。</summary>
    public static readonly StyledProperty<string?> TextPathProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(TextPath));

    /// <summary>对象数据源图标的反射路径。</summary>
    public static readonly StyledProperty<string?> IconPathProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(IconPath));

    /// <summary>对象数据源命令的反射路径（属性类型 <see cref="ICommand"/>）。已设置但读取结果非 <c>ICommand</c> 时该项不可点击。</summary>
    public static readonly StyledProperty<string?> CommandPathProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(CommandPath));

    /// <summary>对象数据源命令参数的反射路径。</summary>
    public static readonly StyledProperty<string?> CommandParameterPathProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(CommandParameterPath));

    /// <summary>对象数据源「当前页」标记的反射路径（属性类型 <c>bool</c>）。</summary>
    public static readonly StyledProperty<string?> IsCurrentPathProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(IsCurrentPath));

    /// <summary>对象数据源「禁用」标记的反射路径（属性类型 <c>bool</c>）。</summary>
    public static readonly StyledProperty<string?> IsDisabledPathProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(IsDisabledPath));

    /// <summary>折叠省略号显示文本。默认 <c>"…"</c>。</summary>
    public static readonly StyledProperty<string?> EllipsisTextProperty =
        AvaloniaProperty.Register<AvBreadcrumb, string?>(nameof(EllipsisText), "…");

    /// <summary>折叠展开方式：<see cref="BreadcrumbCollapseBehavior.ExpandAll"/>（MVP）/ <see cref="BreadcrumbCollapseBehavior.Dropdown"/>（预留，当前退化为 ExpandAll）。</summary>
    public static readonly StyledProperty<BreadcrumbCollapseBehavior> CollapseBehaviorProperty =
        AvaloniaProperty.Register<AvBreadcrumb, BreadcrumbCollapseBehavior>(
            nameof(CollapseBehavior), BreadcrumbCollapseBehavior.ExpandAll);

    #endregion

    #region Direct (Read-only) Properties

    private bool _isExpanded;

    /// <summary>折叠是否已展开。点击省略号后为 <c>true</c>（显示全部项）；<c>ItemsSource</c> / <c>MaxVisible</c> 变化时重置为 <c>false</c>。</summary>
    public static readonly DirectProperty<AvBreadcrumb, bool> IsExpandedProperty =
        AvaloniaProperty.RegisterDirect<AvBreadcrumb, bool>(nameof(IsExpanded), o => o._isExpanded);

    private bool _hasMore;

    /// <summary>数据源是否存在被折叠的项（= <c>MaxVisible &gt; 0</c> 且可见数据项数 &gt; <c>MaxVisible</c>）。与 <c>IsExpanded</c> 无关，展开后仍为 <c>true</c>。</summary>
    public static readonly DirectProperty<AvBreadcrumb, bool> HasMoreProperty =
        AvaloniaProperty.RegisterDirect<AvBreadcrumb, bool>(nameof(HasMore), o => o._hasMore);

    #endregion

    #region Routed Events（转发自 AvBreadcrumbItem，支持在 AvBreadcrumb 上直接订阅冒泡事件）

    /// <summary>可点击项被触发（Bubble）。不触发场景：最后一项（<c>LastItemIsLink=false</c> 或 <c>IsCurrent=true</c>）、<c>IsDisabled=true</c> 项、<c>IsClickable=false</c>。</summary>
    public event EventHandler<BreadcrumbItemClickedEventArgs>? ItemClicked
    {
        add => AddHandler(AvBreadcrumbItem.ItemClickedEvent, value);
        remove => RemoveHandler(AvBreadcrumbItem.ItemClickedEvent, value);
    }

    /// <summary>点击折叠省略号（Bubble）。随后按 <see cref="CollapseBehavior"/> 处理（MVP：<c>IsExpanded = true</c>）。</summary>
    public event EventHandler<RoutedEventArgs>? EllipsisClicked
    {
        add => AddHandler(AvBreadcrumbItem.EllipsisClickedEvent, value);
        remove => RemoveHandler(AvBreadcrumbItem.EllipsisClickedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动

    static AvBreadcrumb()
    {
        ItemsSourceProperty.Changed.AddClassHandler<AvBreadcrumb>((o, e) => o.OnItemsSourceChanged(e));
        MaxVisibleProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.OnCollapseInputChanged());
        CollapseBehaviorProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.UpdatePseudoClasses());
        EllipsisTextProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
        SeparatorProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RefreshRealizedContainers());
        SeparatorTemplateProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RefreshRealizedContainers());
        IsClickableProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RefreshRealizedContainers());
        LastItemIsLinkProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RefreshRealizedContainers());
        TextPathProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
        IconPathProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
        CommandPathProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
        CommandParameterPathProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
        IsCurrentPathProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
        IsDisabledPathProperty.Changed.AddClassHandler<AvBreadcrumb>((o, _) => o.RebuildRenderedItems());
    }

    #endregion

    #region Ctor

    /// <summary>创建 AvBreadcrumb 实例。</summary>
    public AvBreadcrumb()
    {
        // 无障碍根标识（§12）
        AutomationProperties.SetAutomationId(this, "Breadcrumb");
        AutomationProperties.SetName(this, "面包屑导航");

        // 监听子项冒泡的省略号点击 → 展开全部（MVP，§6.3 / §16 Dropdown 预留）
        AddHandler(AvBreadcrumbItem.EllipsisClickedEvent, OnChildEllipsisClicked);
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 项间分隔符内容；默认 <c>"/"</c>。
    /// </summary>
    public object? Separator
    {
        get => GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    /// <summary>
    /// 分隔符内容模板；为 <c>null</c> 且 <see cref="Separator"/> 为字符串时按纯文本渲染。
    /// </summary>
    public IDataTemplate? SeparatorTemplate
    {
        get => GetValue(SeparatorTemplateProperty);
        set => SetValue(SeparatorTemplateProperty, value);
    }

    /// <summary>
    /// 最多可见项数；<c>0</c> 表示不折叠，触发折叠时至少保留 3 个槽位。
    /// </summary>
    public int MaxVisible
    {
        get => GetValue(MaxVisibleProperty);
        set => SetValue(MaxVisibleProperty, value);
    }

    /// <summary>
    /// 全局点击开关；为 <c>false</c> 时所有项不可点击且不接收焦点。
    /// </summary>
    public bool IsClickable
    {
        get => GetValue(IsClickableProperty);
        set => SetValue(IsClickableProperty, value);
    }

    /// <summary>
    /// 最后一项是否可点击；为 <c>false</c> 时最后一项视为当前页，即使绑定了命令也不触发。
    /// </summary>
    public bool LastItemIsLink
    {
        get => GetValue(LastItemIsLinkProperty);
        set => SetValue(LastItemIsLinkProperty, value);
    }

    /// <summary>
    /// 对象数据源显示文本的反射路径，不区分大小写。
    /// </summary>
    public string? TextPath
    {
        get => GetValue(TextPathProperty);
        set => SetValue(TextPathProperty, value);
    }

    /// <summary>
    /// 对象数据源图标的反射路径。
    /// </summary>
    public string? IconPath
    {
        get => GetValue(IconPathProperty);
        set => SetValue(IconPathProperty, value);
    }

    /// <summary>
    /// 对象数据源命令的反射路径（属性类型应为 <see cref="ICommand"/>）。
    /// </summary>
    public string? CommandPath
    {
        get => GetValue(CommandPathProperty);
        set => SetValue(CommandPathProperty, value);
    }

    /// <summary>
    /// 对象数据源命令参数的反射路径。
    /// </summary>
    public string? CommandParameterPath
    {
        get => GetValue(CommandParameterPathProperty);
        set => SetValue(CommandParameterPathProperty, value);
    }

    /// <summary>
    /// 对象数据源“当前页”标记的反射路径（属性类型应为 <c>bool</c>）。
    /// </summary>
    public string? IsCurrentPath
    {
        get => GetValue(IsCurrentPathProperty);
        set => SetValue(IsCurrentPathProperty, value);
    }

    /// <summary>
    /// 对象数据源“禁用”标记的反射路径（属性类型应为 <c>bool</c>）。
    /// </summary>
    public string? IsDisabledPath
    {
        get => GetValue(IsDisabledPathProperty);
        set => SetValue(IsDisabledPathProperty, value);
    }

    /// <summary>
    /// 折叠省略号的显示文本，默认 <c>"…"</c>。
    /// </summary>
    public string? EllipsisText
    {
        get => GetValue(EllipsisTextProperty);
        set => SetValue(EllipsisTextProperty, value);
    }

    /// <summary>
    /// 折叠展开方式：<see cref="BreadcrumbCollapseBehavior.ExpandAll"/> 或
    /// <see cref="BreadcrumbCollapseBehavior.Dropdown"/>（预留，当前退化为展开全部）。
    /// </summary>
    public BreadcrumbCollapseBehavior CollapseBehavior
    {
        get => GetValue(CollapseBehaviorProperty);
        set => SetValue(CollapseBehaviorProperty, value);
    }

    /// <summary>折叠是否已展开（只读）。</summary>
    public bool IsExpanded => _isExpanded;

    /// <summary>数据源是否存在被折叠的项（只读）。</summary>
    public bool HasMore => _hasMore;

    #endregion

    #region OnApplyTemplate（§8.4：仅校验 PART_ItemsHost）

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // ItemsPresenter 自注册到 ItemsControl（与名称无关），此处仅按文档约定做 Debug 校验
        if (e.NameScope.Find<ItemsPresenter>(BreadcrumbParts.ItemsHost) is null)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[AvBreadcrumb] 模板缺少 {BreadcrumbParts.ItemsHost}，面包屑项可能无法渲染。");
        }
    }

    #endregion
}
