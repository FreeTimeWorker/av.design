using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Av.Alert.Enums;

namespace Av.Alert.Controls;

/// <summary>
/// AvResult：操作结果页（Result Page），命名空间 Av.Alert.Controls。
/// <para>用于整页/整块区域的操作结果呈现（支付成功页、404 页面、500 错误页、数据提交完成页）。
/// 居中排版大图标 + 标题 + 描述 + 操作区（<see cref="Extra"/>）。纯展示控件，无路由事件（文档 §4）。
/// 参考 Ant Design Result / Element Plus Result。</para>
/// </summary>
public partial class AvResult : TemplatedControl
{
    #region Styled Properties（§2.2，5 个）

    /// <summary>
    /// 结果状态：Success / Info / Warning / Error / 404 / 500。
    /// 决定默认大图标几何（<see cref="EffectiveIcon"/>）与配色（<c>:status-*</c> 互斥伪类，6 个）。
    /// <see cref="Icon"/> == null 时按状态取默认几何。默认 <see cref="ResultStatus.Success"/>（与 Ant Design Result 一致）。
    /// </summary>
    public static readonly StyledProperty<ResultStatus> StatusProperty =
        AvaloniaProperty.Register<AvResult, ResultStatus>(nameof(Status), ResultStatus.Success);

    /// <summary>
    /// 结果标题（object?，如「支付成功」「页面不存在」），SemiBold 24px 居中。
    /// <c>null</c> 时不渲染标题行（联动 <c>:has-title</c> 伪类）。
    /// </summary>
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<AvResult, object?>(nameof(Title));

    /// <summary>
    /// 结果描述（object?，可选），标题下方 14px 次级色，自动换行（最大宽度 <c>Av.Double.Result.MaxWidth</c>）。
    /// <c>null</c> 时不渲染描述行（联动 <c>:has-description</c> 伪类）。
    /// </summary>
    public static readonly StyledProperty<object?> DescriptionProperty =
        AvaloniaProperty.Register<AvResult, object?>(nameof(Description));

    /// <summary>
    /// 自定义大图标几何（Geometry?）。非空时覆盖 Status 默认图标
    /// （<c>EffectiveIcon = Icon ?? StatusDefaultGeometry(Status)</c>），颜色仍取当前 Status 的图标色。
    /// 联动 <c>:has-custom-icon</c> 伪类。
    /// </summary>
    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<AvResult, Geometry?>(nameof(Icon));

    /// <summary>
    /// 操作区内容（object?，按钮组等），位于描述下方居中。
    /// <c>null</c> 时不渲染（联动 <c>:has-extra</c> 伪类）。
    /// </summary>
    public static readonly StyledProperty<object?> ExtraProperty =
        AvaloniaProperty.Register<AvResult, object?>(nameof(Extra));

    #endregion

    #region Static Ctor

    static AvResult()
    {
        // Status / Icon → 互斥伪类 + EffectiveIcon 几何（§7.3）
        StatusProperty.Changed.AddClassHandler<AvResult>((o, _) => o.OnStatusOrIconChanged());
        IconProperty.Changed.AddClassHandler<AvResult>((o, _) => o.OnStatusOrIconChanged());

        // 其余内容属性 → 仅刷新伪类
        TitleProperty.Changed.AddClassHandler<AvResult>((o, _) => o.UpdatePseudoClasses());
        DescriptionProperty.Changed.AddClassHandler<AvResult>((o, _) => o.UpdatePseudoClasses());
        ExtraProperty.Changed.AddClassHandler<AvResult>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    public AvResult()
    {
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    public ResultStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public object? Extra
    {
        get => GetValue(ExtraProperty);
        set => SetValue(ExtraProperty, value);
    }

    #endregion
}
