using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Av.Marker.Controls;

/// <summary>
/// AvBadge：徽标控件，继承自 <see cref="ContentControl"/>，命名空间 Av.Marker.Controls。
/// <para>挂载在宿主右上角的小标记（计数/圆点/文本）：Value / Max（数字上限截断 "99+"）/ Dot（纯圆点）/
/// Color（底色覆盖）/ Offset（位置偏移）；既可包裹内容独立使用（Content），也可通过附加属性
/// <see cref="OnHostProperty"/> 挂到任意 Control 上（AdornerLayer 方案，§11）。
/// 派生只读属性：<see cref="DisplayTextProperty"/> / <see cref="IsEmptyProperty"/>（§5）。</para>
/// </summary>
public partial class AvBadge : ContentControl
{
    #region Styled Properties（§2.2，5 个）

    /// <summary>
    /// 徽标内容（数字/文本/任意对象）。数值型且 &gt; <see cref="Max"/> → 显示 "{Max}+"；非数值 → 原样 ToString() 显示；
    /// null 或空字符串 → 徽标隐藏（<see cref="IsEmpty"/> = true）。数字 0 正常显示为 "0"（不隐藏）。
    /// 影响范围：DisplayText 派生值 + :has-value 伪类 + PART_Badge 可见性。
    /// </summary>
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<AvBadge, object?>(nameof(Value));

    /// <summary>
    /// 数字上限（overflowCount 语义，默认 99）。仅对可解析为数值的 <see cref="Value"/> 生效；
    /// Value &gt; Max 时显示 "{Max}+"（如 "99+"）。Max &lt; 1 按 1 处理（任何正数显示 "1+"）。
    /// 影响范围：DisplayText 截断逻辑。
    /// </summary>
    public static readonly StyledProperty<int> MaxProperty =
        AvaloniaProperty.Register<AvBadge, int>(nameof(Max), 99);

    /// <summary>
    /// 纯圆点模式。true → 隐藏 Value（忽略 Max），显示小圆点（Av.Brush.Badge.Dot.Fill，直径 Av.Double.Badge.Dot.Size）。
    /// 影响范围：PART_Text 可见性 + :dot 伪类。
    /// </summary>
    public static readonly StyledProperty<bool> DotProperty =
        AvaloniaProperty.Register<AvBadge, bool>(nameof(Dot), false);

    /// <summary>
    /// 颜色覆盖画刷。null → Av.Brush.Badge.Fill（主色底）+ Av.Brush.Badge.Check（白字）。
    /// 非 null → 直接作为徽标底色；文字保持白字，若 Color 为浅色导致对比度不足则自动切换为深色（§12.2 亮度判定）。
    /// 影响范围：徽标底色 + 文字色。
    /// </summary>
    public static readonly StyledProperty<IBrush?> ColorProperty =
        AvaloniaProperty.Register<AvBadge, IBrush?>(nameof(Color));

    /// <summary>
    /// 徽标相对宿主右上角锚点的位置偏移（正 X 右移、正 Y 下移，§11.4）。
    /// 默认 (0, 0)：徽标中心与宿主右上角重合（半身外溢）。独立模式与 OnHost 模式语义一致。
    /// 影响范围：徽标定位。
    /// </summary>
    public static readonly StyledProperty<Point> OffsetProperty =
        AvaloniaProperty.Register<AvBadge, Point>(nameof(Offset));

    #endregion

    #region Static Ctor

    static AvBadge()
    {
        // §11.4 半身外溢：ContentControl 默认 ClipToBounds=true（Avalonia 12.0.5 实测：Control=false，
        // ContentControl 覆写为 true）会把超出控件边界的徽标溢出部分在渲染期裁掉——按类覆写默认值关闭。
        // 独立模式与 OnHost 模式同源；渲染期裁剪 headless 布局测试不可见（2026-09-03 用户反馈驱动）。
        ClipToBoundsProperty.OverrideDefaultValue(typeof(AvBadge), false);

        // §5.3 联动：Value / Max → DisplayText / IsEmpty / :has-value
        ValueProperty.Changed.AddClassHandler<AvBadge>((o, _) => o.OnValueChanged());
        MaxProperty.Changed.AddClassHandler<AvBadge>((o, _) => o.OnMaxChanged());
        // Dot → 伪类 + 内边距（圆点无 Padding）+ 定位重算
        DotProperty.Changed.AddClassHandler<AvBadge>((o, _) => o.OnDotChanged());
        // Color → 底色/文字色合成 + :has-color
        ColorProperty.Changed.AddClassHandler<AvBadge>((o, _) => o.OnColorChanged());
        // Offset → 仅定位重算
        OffsetProperty.Changed.AddClassHandler<AvBadge>((o, _) => o.OnOffsetChanged());

        // 附加属性联动（OnHost / Host*，§2.3，见 AvBadge.Attached.cs）
        StaticAttachedCtor();
    }

    /// <summary>附加属性静态构造钩子（partial，由 AvBadge.Attached.cs 实现）。</summary>
    private static partial void StaticAttachedCtor();

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvBadge"/> 实例，禁用焦点并刷新伪类。
    /// </summary>
    public AvBadge()
    {
        // §14.2：纯展示，无键盘行为；OnHost 模式实例额外设 IsHitTestVisible = false（§11.3）
        Focusable = false;

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="ValueProperty"/>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <inheritdoc cref="MaxProperty"/>
    public int Max
    {
        get => GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <inheritdoc cref="DotProperty"/>
    public bool Dot
    {
        get => GetValue(DotProperty);
        set => SetValue(DotProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public IBrush? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="OffsetProperty"/>
    public Point Offset
    {
        get => GetValue(OffsetProperty);
        set => SetValue(OffsetProperty, value);
    }

    #endregion

    #region OnApplyTemplate

    private Border? _partBadge;
    private TextBlock? _partText;

    /// <summary>
    /// 应用控件模板：定位徽标与文本部件，并订阅徽标尺寸变化以重算定位。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_partBadge is not null)
        {
            _partBadge.SizeChanged -= OnBadgeSizeChanged;
        }

        _partBadge = e.NameScope.Find<Border>(BadgeParts.Badge);
        _partText = e.NameScope.Find<TextBlock>(BadgeParts.Text);

        if (_partBadge is not null)
        {
            // 尺寸变化（内容增减/圆点切换）→ 重算定位 margin（§11.4）
            _partBadge.SizeChanged += OnBadgeSizeChanged;
        }

        // 模板应用后统一收敛（构造期已变化的值在此重放）
        UpdateBadgePadding();
        UpdateBadgeColor();
        ApplyDisplayToTemplate();
        UpdateBadgePosition();
        UpdatePseudoClasses();
    }

    private void OnBadgeSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateBadgePosition();
    }

    #endregion

    #region 属性联动

    private void OnValueChanged()
    {
        // §5.3：Value → DisplayText / IsEmpty 重算 + :has-value 刷新
        RecomputeDisplay();
        UpdatePseudoClasses();
    }

    private void OnMaxChanged()
    {
        // §5.3：Max → DisplayText 截断逻辑重算（IsEmpty 不受影响，无需伪类刷新）
        RecomputeDisplay();
    }

    private void OnDotChanged()
    {
        // §2.2 属性联动：Dot → 伪类 + 文本可见性（States :dot）+ 圆点 Padding 归零 + 定位重算
        UpdateBadgePadding();
        UpdateBadgePosition();
        UpdatePseudoClasses();
        ApplyDisplayToTemplate();
    }

    private void OnColorChanged()
    {
        // §2.2：Color → 底色/文字色合成 + :has-color
        UpdateBadgeColor();
        UpdatePseudoClasses();
    }

    private void OnOffsetChanged()
    {
        // §11.4：Offset → 仅重算定位
        UpdateBadgePosition();
    }

    private string? _autoAutomationName;

    #endregion

    #region 显示联动（§5）

    /// <summary>将派生 DisplayText 应用到模板并刷新无障碍名称（§15.2）。</summary>
    private void ApplyDisplayToTemplate()
    {
        if (_partText is not null)
        {
            _partText.Text = DisplayText;
        }

        // §15.2 数值播报：AutomationProperties.Name 默认取 DisplayText；Dot 模式取「通知」
        var currentName = AutomationProperties.GetName(this);
        var nextName = Dot ? "通知" : DisplayText;
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        // 内容增减影响徽标宽度 → 重算定位
        UpdateBadgePosition();
    }

    #endregion

    #region Pseudo Classes（§8.2，3 个）

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":dot", Dot);
        PseudoClasses.Set(":has-value", !IsEmpty);
        PseudoClasses.Set(":has-color", Color is not null);
    }

    #endregion
}
