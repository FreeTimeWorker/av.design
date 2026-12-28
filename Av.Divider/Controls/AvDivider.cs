using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Av.Divider.Enums;

namespace Av.Divider.Controls;

/// <summary>
/// AvDivider：分割线组件，继承自 <see cref="TemplatedControl"/>，命名空间 Av.Divider.Controls。
/// <para>管理 <see cref="Orientation"/>（水平/垂直）、<see cref="Content"/>（object?，中间内容）、
/// <see cref="ContentPosition"/>（Left/Center/Right，Vertical 时映射 Top/Center/Bottom）、
/// <see cref="Variant"/>（Solid/Dashed/Dotted）。模板采用 Grid + 两条 <c>Shapes.Line</c>，
/// 行列分布与线段坐标由代码维护（文档 §6.2 / §6.3）。参考 Ant Design Divider 与 Element Plus Divider。</para>
/// </summary>
public partial class AvDivider : TemplatedControl
{
    /// <summary>模板引用的线厚令牌（thickness 类型，默认 1）。</summary>
    internal const string LineThicknessKey = "Av.Thickness.Divider.Line";

    /// <summary>模板引用的短侧线段长度令牌（double，默认 24）。</summary>
    internal const string ShortLengthKey = "Av.Double.Divider.Content.ShortLength";

    #region Styled Properties（文档 §2.1，4 个）

    /// <summary>分割线方向：Horizontal（横向，默认）/ Vertical（纵向）。影响模板行列定义、线段走向与 ContentPosition 的语义映射（Vertical 时 Left↔Top、Right↔Bottom）。</summary>
    public static readonly StyledProperty<DividerOrientation> OrientationProperty =
        AvaloniaProperty.Register<AvDivider, DividerOrientation>(nameof(Orientation), DividerOrientation.Horizontal);

    /// <summary>中间内容（文字或任意自定义内容）。null → 无内容模式，渲染单条贯穿线；非 null（含空串 ""）→ 有内容模式。</summary>
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AvDivider, object?>(nameof(Content));

    /// <summary>内容在分割线中的位置：Left / Center / Right。Horizontal 时决定短线段在左/两侧均衡/在右；Vertical 时 Left 映射为 Top、Right 映射为 Bottom。</summary>
    public static readonly StyledProperty<DividerContentPosition> ContentPositionProperty =
        AvaloniaProperty.Register<AvDivider, DividerContentPosition>(nameof(ContentPosition), DividerContentPosition.Center);

    /// <summary>线型：Solid（实线）/ Dashed（虚线）/ Dotted（点线）。仅影响线段的 StrokeDashArray 呈现，不影响布局。</summary>
    public static readonly StyledProperty<DividerVariant> VariantProperty =
        AvaloniaProperty.Register<AvDivider, DividerVariant>(nameof(Variant), DividerVariant.Solid);

    #endregion

    #region Static Ctor

    static AvDivider()
    {
        OrientationProperty.Changed.AddClassHandler<AvDivider>((o, _) => o.OnOrientationChanged());
        ContentProperty.Changed.AddClassHandler<AvDivider>((o, _) => o.OnContentChanged());
        ContentPositionProperty.Changed.AddClassHandler<AvDivider>((o, _) => o.OnContentPositionChanged());
        VariantProperty.Changed.AddClassHandler<AvDivider>((o, _) => o.OnVariantChanged());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvDivider"/> 实例并刷新伪类。
    /// </summary>
    public AvDivider()
    {
        // 非交互控件（文档 §9）：不进入 Tab 导航链；模板中已设置 Focusable=False，此处兜底。
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 分割线方向：水平或垂直。
    /// </summary>
    public DividerOrientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>
    /// 中间内容（文字或任意自定义内容）；为 <c>null</c> 时渲染单条贯穿线。
    /// </summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>
    /// 内容在分割线中的位置：左、居中或右（垂直方向映射为顶、居中或底）。
    /// </summary>
    public DividerContentPosition ContentPosition
    {
        get => GetValue(ContentPositionProperty);
        set => SetValue(ContentPositionProperty, value);
    }

    /// <summary>
    /// 线型：实线、虚线或点线。
    /// </summary>
    public DividerVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    #endregion

    #region 属性联动（文档 §2.2）

    /// <summary>Orientation 变化：刷新方向伪类 + 重建行列定义 + 重算线段坐标（X/Y 交换）。</summary>
    private void OnOrientationChanged()
    {
        UpdatePseudoClasses();
        UpdateLayoutStructure();
        UpdateLineCoordinates();
    }

    /// <summary>Content 变化：刷新 :has-content 伪类 + 重建行列定义（null 时短侧/内容列置 0，实现单线效果）+ 无障碍名称回退。</summary>
    private void OnContentChanged()
    {
        UpdatePseudoClasses();
        UpdateLayoutStructure();

        // 文档 §11.2：Content 为字符串时回退为 AutomationProperties.Name。
        if (Content is string s)
        {
            AutomationProperties.SetName(this, s);
        }
    }

    /// <summary>ContentPosition 变化：刷新位置伪类 + 重建行列定义（短侧列/行位置调整）。</summary>
    private void OnContentPositionChanged()
    {
        UpdatePseudoClasses();
        UpdateLayoutStructure();
    }

    /// <summary>Variant 变化：仅刷新线型伪类（StrokeDashArray 由 States.axaml 按伪类设置）。</summary>
    private void OnVariantChanged()
    {
        UpdatePseudoClasses();
    }

    #endregion

    #region Pseudo Classes（文档 §7.1，9 个）

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":orientation-horizontal", Orientation == DividerOrientation.Horizontal);
        PseudoClasses.Set(":orientation-vertical", Orientation == DividerOrientation.Vertical);
        PseudoClasses.Set(":position-left", ContentPosition == DividerContentPosition.Left);
        PseudoClasses.Set(":position-center", ContentPosition == DividerContentPosition.Center);
        PseudoClasses.Set(":position-right", ContentPosition == DividerContentPosition.Right);
        PseudoClasses.Set(":variant-solid", Variant == DividerVariant.Solid);
        PseudoClasses.Set(":variant-dashed", Variant == DividerVariant.Dashed);
        PseudoClasses.Set(":variant-dotted", Variant == DividerVariant.Dotted);
        PseudoClasses.Set(":has-content", Content != null);
    }

    #endregion
}
