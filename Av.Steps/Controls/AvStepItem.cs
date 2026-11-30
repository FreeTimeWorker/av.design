using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Steps.Enums;
using Av.Steps.Events;

namespace Av.Steps.Controls;

/// <summary>
/// AvStepItem：单步控件，继承自 <see cref="TemplatedControl"/>，命名空间 Av.Steps.Controls。
/// <para>由 <see cref="AvSteps"/> 内部生成（模板 PART 承载），渲染圆圈 + 序号/图标 + 标题/描述 + 连接线；
/// 业务代码一般<strong>不直接声明</strong>，以下属性由 <see cref="AvSteps"/> 在条目生成时注入（§2.3）。</para>
/// </summary>
public class AvStepItem : TemplatedControl
{
    #region 内部路由事件（AvSteps 监听冒泡点击）

    /// <summary>条目被点击（仅携带 Index；由父级 AvSteps 解析完整数据并派发 <c>StepClicked</c>）。</summary>
    public static readonly RoutedEvent<StepClickedEventArgs> ItemClickedEvent =
        RoutedEvent.Register<AvStepItem, StepClickedEventArgs>(nameof(ItemClickedEvent), RoutingStrategies.Bubble);

    #endregion

    #region Styled Properties

    /// <summary>步骤序号（0 基），显示为 Index + 1。默认 0。</summary>
    public static readonly StyledProperty<int> IndexProperty =
        AvaloniaProperty.Register<AvStepItem, int>(nameof(Index), 0);

    /// <summary>步骤标题。</summary>
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AvStepItem, string?>(nameof(Title));

    /// <summary>步骤描述。</summary>
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<AvStepItem, string?>(nameof(Description));

    /// <summary>自定义图标内容（任意对象）；非空时替代默认序号/对勾/错误图标。</summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvStepItem, object?>(nameof(Icon));

    /// <summary>最终生效状态（推导结果，非原始覆盖值），驱动 :status-* 伪类。默认 <see cref="StepsStatus.Wait"/>。</summary>
    public static readonly StyledProperty<StepsStatus> StatusProperty =
        AvaloniaProperty.Register<AvStepItem, StepsStatus>(nameof(Status), StepsStatus.Wait);

    /// <summary>禁用（不可点击、不聚焦、文字/圈弱化）。默认 false。</summary>
    public static readonly StyledProperty<bool> IsDisabledProperty =
        AvaloniaProperty.Register<AvStepItem, bool>(nameof(IsDisabled));

    /// <summary>是否为最后一步（隐藏尾部连线）。默认 false。</summary>
    public static readonly StyledProperty<bool> IsLastProperty =
        AvaloniaProperty.Register<AvStepItem, bool>(nameof(IsLast));

    /// <summary>是否可点击（由 AvSteps.IsClickable 注入）。默认 false。</summary>
    public static readonly StyledProperty<bool> IsClickableProperty =
        AvaloniaProperty.Register<AvStepItem, bool>(nameof(IsClickable));

    /// <summary>布局方向（由父级注入，决定连线走向）。默认 <see cref="StepsDirection.Horizontal"/>。</summary>
    public static readonly StyledProperty<StepsDirection> DirectionProperty =
        AvaloniaProperty.Register<AvStepItem, StepsDirection>(nameof(Direction), StepsDirection.Horizontal);

    /// <summary>标签位置（由父级注入）。默认 <see cref="StepsLabelPlacement.Horizontal"/>。</summary>
    public static readonly StyledProperty<StepsLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvStepItem, StepsLabelPlacement>(nameof(LabelPlacement), StepsLabelPlacement.Horizontal);

    /// <summary>变体（由父级注入）。默认 <see cref="StepsVariant.Default"/>。</summary>
    public static readonly StyledProperty<StepsVariant> VariantProperty =
        AvaloniaProperty.Register<AvStepItem, StepsVariant>(nameof(Variant), StepsVariant.Default);

    /// <summary>尺寸档位（由父级注入，驱动 :size-* 伪类）。默认 <see cref="StepsSize.MD"/>。</summary>
    public static readonly StyledProperty<StepsSize> SizeProperty =
        AvaloniaProperty.Register<AvStepItem, StepsSize>(nameof(Size), StepsSize.MD);

    #endregion

    #region Static Ctor

    static AvStepItem()
    {
        IndexProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdateNumberText());
        TitleProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        StatusProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        IconProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        IsDisabledProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdateClickability());
        IsClickableProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdateClickability());
        IsLastProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        DirectionProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        LabelPlacementProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        VariantProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvStepItem>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    public AvStepItem()
    {
        UpdatePseudoClasses();
        UpdateClickability();
    }

    #endregion

    #region 属性访问器

    public int Index
    {
        get => GetValue(IndexProperty);
        set => SetValue(IndexProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public StepsStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public bool IsDisabled
    {
        get => GetValue(IsDisabledProperty);
        set => SetValue(IsDisabledProperty, value);
    }

    public bool IsLast
    {
        get => GetValue(IsLastProperty);
        set => SetValue(IsLastProperty, value);
    }

    public bool IsClickable
    {
        get => GetValue(IsClickableProperty);
        set => SetValue(IsClickableProperty, value);
    }

    public StepsDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    public StepsLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    public StepsVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public StepsSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    #endregion

    #region OnApplyTemplate

    private TextBlock? _partNumber;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partNumber = e.NameScope.Find<TextBlock>(StepItemParts.Number);

        UpdateNumberText();
    }

    /// <summary>序号显示为 Index + 1。</summary>
    private void UpdateNumberText()
    {
        if (_partNumber is not null)
        {
            _partNumber.Text = (Index + 1).ToString();
        }
    }

    #endregion

    #region 输入：点击 / 键盘（§11）

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        // 仅 IsClickable 且未禁用时可点击（§8.3 点击规则）
        if (!IsClickable || IsDisabled) return;

        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsLeftButtonPressed)
        {
            e.Handled = true;
            RaiseItemClicked();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // 键盘 Enter / Space 等价鼠标点击（§11 键盘交互）
        if (!IsClickable || IsDisabled) return;

        if (e.Key is Key.Enter or Key.Space)
        {
            e.Handled = true;
            RaiseItemClicked();
        }
    }

    /// <summary>冒泡触发内部点击事件，由父级 AvSteps 解析并派发 StepClicked。</summary>
    private void RaiseItemClicked()
    {
        RaiseEvent(new StepClickedEventArgs(ItemClickedEvent, this, Index));
    }

    #endregion

    #region 可点击性 / 焦点链（§11）

    /// <summary>
    /// 焦点链规则 1：AvStepItem.Focusable = IsClickable &amp;&amp; !IsDisabled（代码在生成/属性变化时设置）。
    /// </summary>
    private void UpdateClickability()
    {
        Focusable = IsClickable && !IsDisabled;
        IsTabStop = Focusable;
        UpdatePseudoClasses();
    }

    #endregion

    #region Pseudo Classes（§9.2，冒号前缀）

    /// <summary>维护全部伪类；Direction / LabelPlacement / Variant / Size 由父级注入后在此独立刷新。</summary>
    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":status-wait", Status == StepsStatus.Wait);
        PseudoClasses.Set(":status-process", Status == StepsStatus.Process);
        PseudoClasses.Set(":status-finish", Status == StepsStatus.Finish);
        PseudoClasses.Set(":status-error", Status == StepsStatus.Error);
        PseudoClasses.Set(":clickable", IsClickable);
        PseudoClasses.Set(":disabled", IsDisabled);
        PseudoClasses.Set(":last", IsLast);
        PseudoClasses.Set(":has-custom-icon", Icon is not null);
        PseudoClasses.Set(":direction-horizontal", Direction == StepsDirection.Horizontal);
        PseudoClasses.Set(":direction-vertical", Direction == StepsDirection.Vertical);
        PseudoClasses.Set(":label-horizontal", LabelPlacement == StepsLabelPlacement.Horizontal);
        PseudoClasses.Set(":label-vertical", LabelPlacement == StepsLabelPlacement.Vertical);
        PseudoClasses.Set(":variant-dot", Variant == StepsVariant.Dot);
        // Navigation 变体需要条目级样式切换（分段/箭头），文档 §9.2 未单列，E6.2 按 §8.2 补充
        PseudoClasses.Set(":variant-navigation", Variant == StepsVariant.Navigation);

        // §9.2 尺寸伪类（圈直径/字号联动）
        PseudoClasses.Set(":size-sm", Size == StepsSize.SM);
        PseudoClasses.Set(":size-md", Size == StepsSize.MD);
        PseudoClasses.Set(":size-lg", Size == StepsSize.LG);

        // §12 无障碍：状态同时以文本承载（非仅颜色）；当前步声明「当前步骤」
        AutomationProperties.SetName(this, Title ?? string.Empty);
        AutomationProperties.SetHelpText(this, Status == StepsStatus.Process ? "当前步骤" : string.Empty);
    }

    #endregion
}
