using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Interactivity;
using Av.Animation.Behaviors; // (can be removed later if unused elsewhere)
using Av.Animation.Core.Model;
using Av.Animation;

namespace Av.Button.Controls;

/// <summary>按钮视觉变体。对应伪类 <c>:variant-*</c>。</summary>
public enum ButtonVariant
{
    /// <summary>主按钮：实心强调色，页面的主操作（一个视图内通常只放一个）。</summary>
    Primary,
    /// <summary>次按钮：次级视觉，与主按钮搭配使用。</summary>
    Secondary,
    /// <summary>文字按钮：无背景无边框，用于行内操作等低干扰位置。</summary>
    Text,
    /// <summary>危险按钮：错误色，用于删除、撤销等破坏性操作。</summary>
    Danger,
    /// <summary>描边按钮：以边框表达轮廓。</summary>
    Outline,
    /// <summary>幽灵按钮：默认透明，悬停时才出现背景。</summary>
    Ghost,
}

/// <summary>按钮尺寸。对应伪类 <c>:size-*</c>。</summary>
public enum ButtonSize
{
    /// <summary>超小。</summary>
    XS,
    /// <summary>小。</summary>
    SM,
    /// <summary>默认。</summary>
    MD,
    /// <summary>大。</summary>
    LG,
}

/// <summary>图标相对文字内容的位置。</summary>
public enum IconPlacement
{
    /// <summary>图标在文字左侧。</summary>
    Left,
    /// <summary>图标在文字右侧。</summary>
    Right,
    /// <summary>仅显示图标，隐藏文字内容（用于纯图标按钮）。</summary>
    Only,
}

/// <summary>图标通道。三个图标属性可同时赋值，用它强制指定生效的那一个。</summary>
public enum IconType
{
    /// <summary>自动：按 <see cref="AvButton.GeometryIcon"/> → <see cref="AvButton.ImageIcon"/> → <see cref="AvButton.Glyph"/> 的顺序取第一个已设置的。默认值。</summary>
    Auto,
    /// <summary>字形图标：取自 <see cref="AvButton.Glyph"/>，字体由 <see cref="AvButton.GlyphFontFamily"/> 指定。</summary>
    Glyph,
    /// <summary>矢量图标：取自 <see cref="AvButton.GeometryIcon"/>。</summary>
    Geometry,
    /// <summary>位图图标：取自 <see cref="AvButton.ImageIcon"/>。</summary>
    Bitmap,
}

/// <summary>
/// Av 按钮：6 种视觉变体（<see cref="ButtonVariant"/>）× 4 种尺寸（<see cref="ButtonSize"/>），
/// 支持图标（矢量 / 位图 / 字形三通道）、加载态与命令绑定。
/// </summary>
/// <example>
/// <code>
/// &lt;av:AvButton Content="提交" Variant="Primary" Size="Lg" Command="{Binding SubmitCommand}" /&gt;
/// &lt;av:AvButton Content="删除" Variant="Danger" GeometryIcon="{Binding DeleteIcon}" /&gt;
/// &lt;av:AvButton Content="取消" Variant="Text" Size="SM" /&gt;
/// </code>
/// </example>
/// <remarks>
/// 供自定义样式使用的伪类：<c>:variant-primary|secondary|text|danger|outline|ghost</c>、
/// <c>:size-xs|sm|md|lg</c>、<c>:loading</c>。
/// 图标与文字之间的间距由主题令牌 <c>Av.Double.ButtonIconGap.MD</c> 控制。
/// </remarks>
public partial class AvButton : ContentControl
{
    #region Dependency Properties
    public static readonly StyledProperty<ButtonVariant> VariantProperty =
        AvaloniaProperty.Register<AvButton, ButtonVariant>("Variant", ButtonVariant.Primary);
    public static readonly StyledProperty<ButtonSize> SizeProperty =
        AvaloniaProperty.Register<AvButton, ButtonSize>("Size", ButtonSize.MD);
    public static readonly StyledProperty<bool> IsLoadingProperty =
        AvaloniaProperty.Register<AvButton, bool>("IsLoading");
    public static readonly StyledProperty<string?> GlyphProperty =
        AvaloniaProperty.Register<AvButton, string?>("Glyph");
    public static readonly StyledProperty<FontFamily?> GlyphFontFamilyProperty =
        AvaloniaProperty.Register<AvButton, FontFamily?>("GlyphFontFamily");
    public static readonly StyledProperty<double> GlyphFontSizeProperty =
        AvaloniaProperty.Register<AvButton, double>("GlyphFontSize", 14d);
    public static readonly StyledProperty<Geometry?> GeometryIconProperty =
        AvaloniaProperty.Register<AvButton, Geometry?>("GeometryIcon");
    public static readonly StyledProperty<IImage?> ImageIconProperty =
        AvaloniaProperty.Register<AvButton, IImage?>("ImageIcon");
    public static readonly StyledProperty<IconPlacement> IconPlacementProperty =
        AvaloniaProperty.Register<AvButton, IconPlacement>("IconPlacement", IconPlacement.Left);
    public static readonly StyledProperty<IconType> IconTypeProperty =
        AvaloniaProperty.Register<AvButton, IconType>("IconType", IconType.Auto);
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<AvButton, ICommand?>("Command");
    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<AvButton, object?>("CommandParameter");
    #endregion

    #region Routed Events
    public static readonly RoutedEvent<RoutedEventArgs> ClickEvent =
        RoutedEvent.Register<AvButton, RoutedEventArgs>("Click", RoutingStrategies.Bubble);
    /// <summary>点击时触发（冒泡路由事件）：鼠标左键在按钮边界内释放、且不处于加载态、且已启用时才触发。
    /// 触摸/键盘触发的交互不会引发本事件——这类场景请使用 <see cref="Command"/>。</summary>
    public event EventHandler<RoutedEventArgs>? Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }
    #endregion

    #region CLR Wrappers
    /// <summary>视觉变体。默认 <see cref="ButtonVariant.Primary"/>。</summary>
    public ButtonVariant Variant { get => GetValue(VariantProperty); set => SetValue(VariantProperty, value); }
    /// <summary>尺寸。默认 <see cref="ButtonSize.MD"/>。</summary>
    public ButtonSize Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    /// <summary>加载态。为 <c>true</c> 时显示模板中的加载指示（<c>PART_LoaderOverlay</c>）并屏蔽指针交互，
    /// 不会触发 <see cref="Click"/> 也不会执行 <see cref="Command"/>。</summary>
    public bool IsLoading { get => GetValue(IsLoadingProperty); set => SetValue(IsLoadingProperty, value); }
    /// <summary>字形图标文本，配合 <see cref="GlyphFontFamily"/> 使用（如图标字体）。</summary>
    public string? Glyph { get => GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    /// <summary>字形图标所用字体。</summary>
    public FontFamily? GlyphFontFamily { get => GetValue(GlyphFontFamilyProperty); set => SetValue(GlyphFontFamilyProperty, value); }
    /// <summary>字形图标字号。默认 14。</summary>
    public double GlyphFontSize { get => GetValue(GlyphFontSizeProperty); set => SetValue(GlyphFontSizeProperty, value); }
    /// <summary>矢量图标（任意 <see cref="Geometry"/>，含共享几何图标注册表中的条目）。</summary>
    public Geometry? GeometryIcon { get => GetValue(GeometryIconProperty); set => SetValue(GeometryIconProperty, value); }
    /// <summary>位图图标。</summary>
    public IImage? ImageIcon { get => GetValue(ImageIconProperty); set => SetValue(ImageIconProperty, value); }
    /// <summary>图标相对文字的位置。默认 <see cref="IconPlacement.Left"/>；
    /// 设为 <see cref="IconPlacement.Only"/> 时隐藏文字内容。</summary>
    public IconPlacement IconPlacement { get => GetValue(IconPlacementProperty); set => SetValue(IconPlacementProperty, value); }
    /// <summary>图标通道。默认 <see cref="IconType.Auto"/>；多个图标属性同时赋值时用它强制指定生效者。</summary>
    public IconType IconType { get => GetValue(IconTypeProperty); set => SetValue(IconTypeProperty, value); }
    /// <summary>点击时执行的命令。<b>注意</b>：执行前不校验 <c>ICommand.CanExecute()</c>，
    /// 需要禁用交互时请设置 <see cref="Avalonia.Input.InputElement.IsEnabled"/> 或自行在命令内判断。</summary>
    public ICommand? Command { get => GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    /// <summary>传给 <see cref="Command"/> 的参数。</summary>
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    #endregion

    static AvButton()
    {
        VariantProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdatePseudoClasses());
        IsLoadingProperty.Changed.AddClassHandler<AvButton>((b, _) => { b.UpdatePseudoClasses(); b.UpdateLoadingState(); });
        GeometryIconProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdateIconVisuals());
        ImageIconProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdateIconVisuals());
        GlyphProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdateIconVisuals());
        IconPlacementProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdateIconVisuals());
        IconTypeProperty.Changed.AddClassHandler<AvButton>((b, _) => b.UpdateIconVisuals());
    }

    public AvButton()
    {
        UpdatePseudoClasses();
        // Animation behavior configuration migrated to XAML style setters.
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (IsLoading) { e.Handled = true; return; }
        base.OnPointerPressed(e);
        // Ripple auto-triggered by TransitionBehavior (configured in XAML).
    }
     
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (IsLoading) { e.Handled = true; return; }
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left && CanExecuteMain)
        {
            var pos = e.GetPosition(this);
            bool inside = pos.X >=0 && pos.Y >=0 && pos.X <= Bounds.Width && pos.Y <= Bounds.Height;
            if (!inside) return;
            RaiseEvent(new RoutedEventArgs(ClickEvent)); 
            Command?.Execute(CommandParameter);
        }
    }

    private void ApplyLoadingAnimation()
    {
        // Loading 动画已改由模板 Spinner + XAML Animation 处理，
        // 避免整按钮 Pulsate 造成的闪烁。保留占位以便未来扩展。
    }

    private static readonly string[] VariantClasses = { ":variant-primary",":variant-secondary",":variant-text",":variant-danger",":variant-outline",":variant-ghost" };
    private static readonly string[] SizeClasses = {":size-xs",":size-sm",":size-md",":size-lg"};

    private void UpdatePseudoClasses()
    {
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":variant-primary", Variant == ButtonVariant.Primary);
        PseudoClasses.Set(":variant-secondary", Variant == ButtonVariant.Secondary);
        PseudoClasses.Set(":variant-text", Variant == ButtonVariant.Text);
        PseudoClasses.Set(":variant-danger", Variant == ButtonVariant.Danger);
        PseudoClasses.Set(":variant-outline", Variant == ButtonVariant.Outline);
        PseudoClasses.Set(":variant-ghost", Variant == ButtonVariant.Ghost);
        PseudoClasses.Set(":size-xs", Size == ButtonSize.XS);
        PseudoClasses.Set(":size-sm", Size == ButtonSize.SM);
        PseudoClasses.Set(":size-md", Size == ButtonSize.MD);
        PseudoClasses.Set(":size-lg", Size == ButtonSize.LG);
        PseudoClasses.Set(":loading", IsLoading);
    }

    internal bool CanExecuteMain => !IsLoading && IsEnabled;

    private Avalonia.Controls.Shapes.Path? _geometryIconPart;
    private Image? _imageIconPart;
    private TextBlock? _glyphPart;
    private TextBlock? _contentPresenterPart;
    private Control? _loaderOverlayPart;

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _geometryIconPart = e.NameScope.Find<Avalonia.Controls.Shapes.Path>("PART_GeometryIcon");
        _imageIconPart = e.NameScope.Find<Image>("PART_ImageIcon");
        _glyphPart = e.NameScope.Find<TextBlock>("PART_Glyph");
        _contentPresenterPart = e.NameScope.Find<TextBlock>("PART_Content");
        _loaderOverlayPart = e.NameScope.Find<Control>("PART_LoaderOverlay");
        UpdateIconVisuals();
        UpdateLoadingState();
    }

    private void UpdateLoadingState()
    {
        if (_loaderOverlayPart != null)
            _loaderOverlayPart.IsHitTestVisible = IsLoading;

        // 文档 §9 加载脉冲动画：IsLoading 切换时经动画服务播放/取消 Pulsate
        // （descriptor 缺失时 Play 静默返回 false，不抛异常）
        if (IsLoading)
        {
            AnimationBootstrap.Service?.Play(this, "Button.LoadingPulsate");
        }
        else
        {
            AnimationBootstrap.Service?.Cancel(this, TransitionKind.Pulsate);
            AnimationBootstrap.Service?.Play(this, "Button.LoadingPulsateRestore");
        }
    }

    private void UpdateIconVisuals()
    {
        if (_contentPresenterPart == null) return;

        bool showGeometry = false;
        bool showBitmap = false;
        bool showGlyph = false;

        switch (IconType)
        {
            case IconType.Geometry:
                showGeometry = GeometryIcon != null; break;
            case IconType.Bitmap:
                showBitmap = ImageIcon != null; break;
            case IconType.Glyph:
                showGlyph = !string.IsNullOrWhiteSpace(Glyph); break;
            case IconType.Auto:
            default:
                if (GeometryIcon != null) showGeometry = true;
                else if (ImageIcon != null) showBitmap = true;
                else if (!string.IsNullOrWhiteSpace(Glyph)) showGlyph = true;
                break;
        }

        if (_geometryIconPart != null) _geometryIconPart.IsVisible = showGeometry;
        if (_imageIconPart != null) _imageIconPart.IsVisible = showBitmap;
        if (_glyphPart != null) _glyphPart.IsVisible = showGlyph;

        _contentPresenterPart.IsVisible = IconPlacement != IconPlacement.Only;

        var stack = _geometryIconPart?.Parent as StackPanel ?? _imageIconPart?.Parent as StackPanel ?? _glyphPart?.Parent as StackPanel;
        if (stack != null)
        {
            bool anyIconVisible = showGeometry || showBitmap || showGlyph;
            stack.Spacing = (!_contentPresenterPart.IsVisible || !anyIconVisible)
                ? 0
                :  (double)(Application.Current?.FindResource("Av.Double.ButtonIconGap.MD") ?? 6d);
        }
    }
}
