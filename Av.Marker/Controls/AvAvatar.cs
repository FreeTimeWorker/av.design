using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Path = Avalonia.Controls.Shapes.Path;
using Av.Marker.Enums;

namespace Av.Marker.Controls;

/// <summary>
/// AvAvatar：头像控件，继承自 <see cref="TemplatedControl"/>，命名空间 Av.Marker.Controls。
/// <para>图片/文字/图标三种内容模式（优先级 Source &gt; Icon &gt; Text，§2.4）：Source 图片 UniformToFill 填满裁剪；
/// Icon 几何图标；Text 取首字符 + FNV-1a 确定性哈希取内置 9 色板底色（§13，勿用 string.GetHashCode）。
/// Size(XS|SM|MD|LG) / Shape(Circle|Square) / Color（底色覆盖，文字按 §12.2 亮度判定）。</para>
/// </summary>
public partial class AvAvatar : TemplatedControl
{
    #region Styled Properties（§2.4，6 个）

    /// <summary>图片头像，内容优先级最高（Source &gt; Icon &gt; Text）。非 null 时显示 PART_Image（Stretch=UniformToFill 填满并裁剪）。</summary>
    public static readonly StyledProperty<IImage?> SourceProperty =
        AvaloniaProperty.Register<AvAvatar, IImage?>(nameof(Source));

    /// <summary>图标头像（Geometry 路径）。Source 为 null 时生效，显示 PART_Icon（Path，填充 Av.Brush.Avatar.Icon）。</summary>
    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<AvAvatar, Geometry?>(nameof(Icon));

    /// <summary>文字头像。Source / Icon 均 null 时生效，显示 Text.ToString() 的首字符（"张三" → "张"；v1 取首个 UTF-16 code unit，§20 已知限制）。</summary>
    public static readonly StyledProperty<object?> TextProperty =
        AvaloniaProperty.Register<AvAvatar, object?>(nameof(Text));

    /// <summary>尺寸档位：XS / SM / MD / LG，联动容器直径/字号/图标尺寸（§10.3，:size-* 伪类驱动）。</summary>
    public static readonly StyledProperty<AvatarSize> SizeProperty =
        AvaloniaProperty.Register<AvAvatar, AvatarSize>(nameof(Size), AvatarSize.MD);

    /// <summary>形状：Circle（CornerRadius 9999）/ Square（Av.Corner.Avatar.Corner，默认 6，:shape-* 伪类驱动）。</summary>
    public static readonly StyledProperty<AvatarShape> ShapeProperty =
        AvaloniaProperty.Register<AvAvatar, AvatarShape>(nameof(Shape), AvatarShape.Circle);

    /// <summary>底色覆盖画刷。null → 文字模式按文本确定性哈希取内置色板（§13）；图标/默认模式用 Av.Brush.Avatar.Background。
    /// 非 null → 直接作为底色（文字按 §12.2 亮度判定）。影响范围：容器底色 + 文字色。</summary>
    public static readonly StyledProperty<IBrush?> ColorProperty =
        AvaloniaProperty.Register<AvAvatar, IBrush?>(nameof(Color));

    #endregion

    #region Static Ctor

    static AvAvatar()
    {
        // §5.3：内容三属性 → 内容模式 + 伪类 + 色板哈希；Size/Shape → 伪类 + 裁剪几何；Color → 底色/文字
        SourceProperty.Changed.AddClassHandler<AvAvatar>((o, _) => o.OnContentChanged());
        IconProperty.Changed.AddClassHandler<AvAvatar>((o, _) => o.OnContentChanged());
        TextProperty.Changed.AddClassHandler<AvAvatar>((o, _) => o.OnContentChanged());
        SizeProperty.Changed.AddClassHandler<AvAvatar>((o, _) => o.OnSizeChanged());
        ShapeProperty.Changed.AddClassHandler<AvAvatar>((o, _) => o.OnShapeChanged());
        ColorProperty.Changed.AddClassHandler<AvAvatar>((o, _) => o.OnColorChanged());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvAvatar"/> 实例，禁用焦点并刷新伪类。
    /// </summary>
    public AvAvatar()
    {
        // §14.2：纯展示，无键盘行为
        Focusable = false;

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="SourceProperty"/>
    public IImage? Source
    {
        get => GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="TextProperty"/>
    public object? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public AvatarSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="ShapeProperty"/>
    public AvatarShape Shape
    {
        get => GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public IBrush? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    #endregion

    #region OnApplyTemplate

    private Border? _partRoot;
    private Image? _partImage;
    private Path? _partIcon;
    private TextBlock? _partText;

    /// <summary>
    /// 应用控件模板：定位根容器与图像/图标/文本部件，并订阅根容器尺寸变化。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_partRoot is not null)
        {
            _partRoot.SizeChanged -= OnRootSizeChanged;
        }

        _partRoot = e.NameScope.Find<Border>(AvatarParts.Root);
        _partImage = e.NameScope.Find<Image>(AvatarParts.Image);
        _partIcon = e.NameScope.Find<Path>(AvatarParts.Icon);
        _partText = e.NameScope.Find<TextBlock>(AvatarParts.Text);

        if (_partRoot is not null)
        {
            // 容器尺寸变化（Size 档位/内容撑开）→ 重算圆角裁剪几何
            _partRoot.SizeChanged += OnRootSizeChanged;
        }

        // 模板应用后统一收敛
        UpdateContentMode();
        UpdateAppearance();
        UpdatePseudoClasses();
    }

    private void OnRootSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateRootClip();
    }

    #endregion

    #region 属性联动

    private void OnContentChanged()
    {
        // §5.3：Source/Icon/Text → 内容模式伪类 + 首字符 + 色板哈希（Text 模式）
        UpdateContentMode();
        UpdateAppearance();
        UpdatePseudoClasses();
    }

    private void OnSizeChanged()
    {
        // §10.3：伪类驱动 States 尺寸；裁剪几何随容器尺寸重算
        UpdateRootClip();
        UpdatePseudoClasses();
    }

    private void OnShapeChanged()
    {
        // §10.3：伪类驱动 States 圆角；裁剪几何随形状重算
        UpdateRootClip();
        UpdatePseudoClasses();
    }

    private void OnColorChanged()
    {
        // §2.4：Color → 底色/文字合成 + :has-color
        UpdateAppearance();
        UpdatePseudoClasses();
    }

    #endregion

    #region 内容模式（§2.4 内容优先级）

    /// <summary>
    /// 按内容优先级维护模式伪类与首字符：Source != null → 图片；否则 Icon != null → 图标；
    /// 否则 Text 非空 → 文字（PART_Text.Text = 首字符）；三者皆空 → 空容器。
    /// 可见性切换由 States 选择器（:has-source / :has-icon / :has-text）驱动。
    /// </summary>
    private void UpdateContentMode()
    {
        bool hasImage = Source is not null;
        bool hasIcon = Icon is not null && Source is null;
        bool hasText = Source is null && Icon is null && !string.IsNullOrEmpty(Text?.ToString());

        if (_partText is not null)
        {
            // v1 取首个 UTF-16 code unit（§2.4 注；代理对 emoji 会截半，§20 已知限制 1）
            _partText.Text = hasText ? Text!.ToString()![..1] : string.Empty;
        }

        PseudoClasses.Set(":has-source", hasImage);
        PseudoClasses.Set(":has-icon", hasIcon);
        PseudoClasses.Set(":has-text", hasText);
    }

    /// <summary>当前是否为文字模式（决定色板哈希是否生效，§13）。</summary>
    private bool IsTextMode => Source is null && Icon is null && !string.IsNullOrEmpty(Text?.ToString());

    #endregion

    #region Pseudo Classes（§8.3，10 个）

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":size-xs", Size == AvatarSize.XS);
        PseudoClasses.Set(":size-sm", Size == AvatarSize.SM);
        PseudoClasses.Set(":size-md", Size == AvatarSize.MD);
        PseudoClasses.Set(":size-lg", Size == AvatarSize.LG);
        PseudoClasses.Set(":shape-circle", Shape == AvatarShape.Circle);
        PseudoClasses.Set(":shape-square", Shape == AvatarShape.Square);
        PseudoClasses.Set(":has-color", Color is not null);

        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Image);
        }
        var currentName = AutomationProperties.GetName(this);
        var text = string.IsNullOrWhiteSpace(Text?.ToString()) ? null : Text!.ToString()!.Trim();
        var nextName = text ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "头像");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }
    }

    private string? _autoAutomationName;

    #endregion
}
