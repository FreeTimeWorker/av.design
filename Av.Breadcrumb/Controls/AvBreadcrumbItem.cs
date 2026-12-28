using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Av.Breadcrumb.Events;

namespace Av.Breadcrumb.Controls;

/// <summary>AvBreadcrumbItem 模板 PART 常量（§8.3）。</summary>
public static class BreadcrumbItemParts
{
    /// <summary>点击热区容器。</summary>
    public const string Root = "PART_Root";

    /// <summary>图标区。</summary>
    public const string Icon = "PART_Icon";

    /// <summary>几何图标区（Icon 为 Geometry 时承载渲染的 Path）。</summary>
    public const string IconPath = "PART_IconPath";

    /// <summary>文本内容承载。</summary>
    public const string ContentPresenter = "PART_ContentPresenter";

    /// <summary>分隔符。</summary>
    public const string Separator = "PART_Separator";
}

/// <summary>
/// AvBreadcrumbItem：面包屑单项容器控件，继承自 <see cref="ContentControl"/>。
/// <para>由 <see cref="AvBreadcrumb"/> 自动生成，承载文本/图标/命令/当前页/禁用等状态；
/// 每个可点击项可独立获得焦点，鼠标点击 / Enter / Space 触发 <see cref="ItemClicked"/>（省略号项触发 <see cref="EllipsisClicked"/>）。</para>
/// </summary>
public partial class AvBreadcrumbItem : ContentControl
{
    #region Styled Properties

    /// <summary>便捷文本属性。显示优先级：<c>Content</c>（继承，显式设置时优先）→ <c>Text</c>。</summary>
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, string?>(nameof(Text));

    /// <summary>图标内容（Geometry / 图标资源键 / 任意对象 + 模板）。为 <c>null</c> 时隐藏图标区。</summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, object?>(nameof(Icon));

    /// <summary>点击时执行的命令。绑定失败静默（不抛异常）。</summary>
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, ICommand?>(nameof(Command));

    /// <summary>命令参数。</summary>
    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, object?>(nameof(CommandParameter));

    /// <summary>当前页标记，渲染为 Active 色且不可点击（即使 <c>LastItemIsLink = true</c> 也优先遵循）。</summary>
    public static readonly StyledProperty<bool> IsCurrentProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, bool>(nameof(IsCurrent));

    /// <summary>禁用该项：不可点击、不可聚焦、<c>:disabled</c> 样式。</summary>
    public static readonly StyledProperty<bool> IsDisabledProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, bool>(nameof(IsDisabled));

    /// <summary>是否为最后一项（内部维护，由 <c>AvBreadcrumb</c> 在容器准备阶段注入）。为 <c>true</c> 时隐藏分隔符、按当前页规则处理点击。</summary>
    public static readonly StyledProperty<bool> IsLastProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, bool>(nameof(IsLast));

    /// <summary>是否为折叠省略号项（内部维护，<c>AvBreadcrumb</c> 生成省略号容器时置 <c>true</c>）。省略号项不渲染分隔符、可聚焦、点击触发 <see cref="EllipsisClicked"/>。</summary>
    public static readonly StyledProperty<bool> IsEllipsisProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, bool>(nameof(IsEllipsis));

    /// <summary>项间分隔符内容（内部维护，由 <c>AvBreadcrumb</c> 在容器准备阶段注入）。</summary>
    public static readonly StyledProperty<object?> SeparatorProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, object?>(nameof(Separator));

    /// <summary>分隔符内容模板（内部维护，由 <c>AvBreadcrumb</c> 在容器准备阶段注入）。</summary>
    public static readonly StyledProperty<IDataTemplate?> SeparatorTemplateProperty =
        AvaloniaProperty.Register<AvBreadcrumbItem, IDataTemplate?>(nameof(SeparatorTemplate));

    #endregion

    #region Routed Events

    /// <summary>可点击项被触发（鼠标点击 / Enter / Space），Bubble 策略。</summary>
    public static readonly RoutedEvent<BreadcrumbItemClickedEventArgs> ItemClickedEvent =
        RoutedEvent.Register<AvBreadcrumbItem, BreadcrumbItemClickedEventArgs>(
            nameof(ItemClicked), RoutingStrategies.Bubble);

    /// <summary>点击折叠省略号，Bubble 策略。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> EllipsisClickedEvent =
        RoutedEvent.Register<AvBreadcrumbItem, RoutedEventArgs>(
            nameof(EllipsisClicked), RoutingStrategies.Bubble);

    /// <summary>可点击项被触发事件。</summary>
    public event EventHandler<BreadcrumbItemClickedEventArgs>? ItemClicked
    {
        add => AddHandler(ItemClickedEvent, value);
        remove => RemoveHandler(ItemClickedEvent, value);
    }

    /// <summary>省略号点击事件。</summary>
    public event EventHandler<RoutedEventArgs>? EllipsisClicked
    {
        add => AddHandler(EllipsisClickedEvent, value);
        remove => RemoveHandler(EllipsisClickedEvent, value);
    }

    #endregion

    #region 内部注入上下文（由 AvBreadcrumb 在容器准备阶段写入）

    /// <summary>被点击的原始数据源对象（省略号项为 <c>null</c>）。</summary>
    internal object? SourceItem { get; set; }

    /// <summary>在数据源中的全量索引（省略号项为 -1）。</summary>
    internal int SourceIndex { get; set; } = -1;

    /// <summary>全局 <c>AvBreadcrumb.IsClickable</c> 的镜像。</summary>
    internal bool ParentIsClickable { get; set; } = true;

    /// <summary>全局 <c>AvBreadcrumb.LastItemIsLink</c> 的镜像。</summary>
    internal bool ParentLastItemIsLink { get; set; }

    /// <summary>CommandPath 已设置但读取结果非 <c>ICommand</c>（配置错误 → 该项不可点击，§5.3）。</summary>
    internal bool SourceCommandBroken { get; set; }

    #endregion

    #region Static Ctor — 属性联动

    static AvBreadcrumbItem()
    {
        TextProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.UpdateItemState());
        ContentProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.UpdateItemState());
        IconProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.ApplyTemplateValues());
        SeparatorProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.ApplyTemplateValues());
        SeparatorTemplateProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.ApplyTemplateValues());
        IsLastProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) =>
        {
            o.ApplyTemplateValues();
            o.UpdateItemState();
        });
        IsEllipsisProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) =>
        {
            o.ApplyTemplateValues();
            o.UpdateItemState();
        });
        IsCurrentProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.UpdateItemState());
        IsDisabledProperty.Changed.AddClassHandler<AvBreadcrumbItem>((o, _) => o.UpdateItemState());
    }

    #endregion

    #region Ctor

    /// <summary>创建 AvBreadcrumbItem 实例。</summary>
    public AvBreadcrumbItem()
    {
        UpdateItemState();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 便捷文本属性；显示优先级为 <c>Content</c>（显式设置时）优先于 <see cref="Text"/>。
    /// </summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// 图标内容（Geometry、图标资源键或任意对象加模板）；为 <c>null</c> 时隐藏图标区。
    /// </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// 点击时执行的命令；绑定失败时静默忽略。
    /// </summary>
    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>
    /// 命令参数。
    /// </summary>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>
    /// 当前页标记；为 <c>true</c> 时渲染为 Active 色且不可点击。
    /// </summary>
    public bool IsCurrent
    {
        get => GetValue(IsCurrentProperty);
        set => SetValue(IsCurrentProperty, value);
    }

    /// <summary>
    /// 禁用该项：不可点击、不可聚焦，并应用 <c>:disabled</c> 样式。
    /// </summary>
    public bool IsDisabled
    {
        get => GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    /// <summary>
    /// 是否为最后一项（由 <see cref="AvBreadcrumb"/> 注入）；为 <c>true</c> 时隐藏分隔符并按当前页规则处理点击。
    /// </summary>
    public bool IsLast
    {
        get => GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }

    /// <summary>
    /// 是否为折叠省略号项；省略号项不渲染分隔符，点击触发 <see cref="EllipsisClicked"/>。
    /// </summary>
    public bool IsEllipsis
    {
        get => GetValue(IsEllipsisProperty);
        set => SetValue(IsEllipsisProperty, value);
    }

    /// <summary>
    /// 项间分隔符内容（由 <see cref="AvBreadcrumb"/> 注入）。
    /// </summary>
    public object? Separator
    {
        get => GetValue(SeparatorProperty);
        set => SetValue(SeparatorProperty, value);
    }

    /// <summary>
    /// 分隔符内容模板（由 <see cref="AvBreadcrumb"/> 注入）。
    /// </summary>
    public IDataTemplate? SeparatorTemplate
    {
        get => GetValue(SeparatorTemplateProperty);
        set => SetValue(SeparatorTemplateProperty, value);
    }

    #endregion
}
