using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Av.Marker.Enums;

namespace Av.Marker.Controls;

/// <summary>
/// AvTag：标签控件，继承自 <see cref="TemplatedControl"/>，命名空间 Av.Marker.Controls。
/// <para>轻量内容标记（状态/分类/筛选项）：Content / Color / IsClosable / Variant(Solid|Outline|Soft) / Size(XS|SM|MD|LG)。
/// <see cref="Color"/> 非空时由代码按 §12 运行时合成彩色外观；<see cref="IsClosable"/> 提供可聚焦关闭按钮 + <see cref="Closed"/> 路由事件。
/// 参考 Ant Design Tag（默认/彩色/可关闭）与 Element Plus Tag（effect）。</para>
/// </summary>
public partial class AvTag : TemplatedControl
{
    #region Styled Properties（§2.1，5 个）

    /// <summary>
    /// 标签内容（文本或任意内容），由 PART_Content（ContentPresenter）呈现。
    /// string 直接显示文本；复杂对象按默认模板呈现。为 null 时标签为空胶囊（仍占位）。
    /// </summary>
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AvTag, object?>(nameof(Content));

    /// <summary>
    /// 颜色覆盖画刷。null → 使用主题令牌默认外观（Solid=主色实底、Outline/Soft=中性，§6.1）；
    /// 非 null → 按变体合成彩色外观（§12）：Solid 实底填 Color、Outline 描边与文字用 Color、Soft 以 Color 低透明度叠加。
    /// 主题色引用方式：Color="{DynamicResource Av.Brush.Primary.500}" 或任意 IBrush。影响范围：背景/边框/文字色整体。
    /// </summary>
    public static readonly StyledProperty<IBrush?> ColorProperty =
        AvaloniaProperty.Register<AvTag, IBrush?>(nameof(Color));

    /// <summary>
    /// 是否显示关闭按钮（PART_CloseButton）。true → 显示 ✕ 按钮，Tab 可聚焦，Enter/Space/点击触发 <see cref="Closed"/> 路由事件（§4）。
    /// 影响范围：模板元素可见性 + :closable 伪类 + 键盘可达性。
    /// </summary>
    public static readonly StyledProperty<bool> IsClosableProperty =
        AvaloniaProperty.Register<AvTag, bool>(nameof(IsClosable), false);

    /// <summary>
    /// 视觉变体：Solid（实底）/ Outline（描边）/ Soft（淡底+细边）。
    /// 影响范围：背景/边框/文字的组合方式（§12 彩色合成 + §8.1 伪类）。
    /// </summary>
    public static readonly StyledProperty<TagVariant> VariantProperty =
        AvaloniaProperty.Register<AvTag, TagVariant>(nameof(Variant), TagVariant.Solid);

    /// <summary>
    /// 尺寸档位：XS / SM / MD / LG，联动高度/字号/关闭图标尺寸/水平内边距（§10.1）。
    /// 影响范围：PART_Root 高度与内边距、PART_Content 字号、PART_CloseButton 图标尺寸（:size-* 伪类驱动）。
    /// </summary>
    public static readonly StyledProperty<TagSize> SizeProperty =
        AvaloniaProperty.Register<AvTag, TagSize>(nameof(Size), TagSize.MD);

    #endregion

    #region Static Ctor

    static AvTag()
    {
        // §12.4 重算触发：Color / Variant → 彩色外观 + 伪类；Size / IsClosable → 仅伪类 + 尺寸度量
        ColorProperty.Changed.AddClassHandler<AvTag>((o, _) => o.OnColorChanged());
        ContentProperty.Changed.AddClassHandler<AvTag>((o, _) => o.SyncAutomationLabels());
        VariantProperty.Changed.AddClassHandler<AvTag>((o, _) => o.OnVariantChanged());
        SizeProperty.Changed.AddClassHandler<AvTag>((o, _) => o.OnSizeChanged());
        IsClosableProperty.Changed.AddClassHandler<AvTag>((o, _) => o.OnIsClosableChanged());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvTag"/> 实例，禁用标签主体的焦点并刷新伪类。
    /// </summary>
    public AvTag()
    {
        // §14.1：标签主体纯展示，不参与焦点链（关闭按钮才可聚焦）
        Focusable = false;

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="ContentProperty"/>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <inheritdoc cref="ColorProperty"/>
    public IBrush? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <inheritdoc cref="IsClosableProperty"/>
    public bool IsClosable
    {
        get => GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    /// <inheritdoc cref="VariantProperty"/>
    public TagVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public TagSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    #endregion

    #region 属性联动

    private void OnColorChanged()
    {
        // §12.4：彩色模式重算 + :has-color 伪类
        UpdateColoredAppearance();
        UpdatePseudoClasses();
    }

    private void OnVariantChanged()
    {
        // §12.4：同色不同变体合成方式不同，必须重算
        UpdateColoredAppearance();
        UpdatePseudoClasses();
    }

    private void OnSizeChanged()
    {
        // §12.4：Size 仅刷新伪类（不改画刷）；内边距令牌随档位重读（§10.1）
        UpdateRootMetrics();
        UpdatePseudoClasses();
    }

    private void OnIsClosableChanged()
    {
        // §2.1 属性联动：IsClosable → 刷新 :closable 伪类（States 驱动 PART_CloseButton 可见性）
        UpdatePseudoClasses();
    }

    #endregion

    #region OnApplyTemplate

    private Border? _partRoot;
    private ContentPresenter? _partContent;
    private Button? _partCloseButton;

    /// <summary>
    /// 应用控件模板：定位根容器、内容与关闭按钮部件，并重新订阅关闭按钮点击。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (_partCloseButton is not null)
        {
            _partCloseButton.Click -= OnCloseButtonClick;
        }

        _partRoot = e.NameScope.Find<Border>(TagParts.Root);
        _partContent = e.NameScope.Find<ContentPresenter>(TagParts.Content);
        _partCloseButton = e.NameScope.Find<Button>(TagParts.CloseButton);

        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseButtonClick;
            _partCloseButton.Focusable = true;
            _partCloseButton.IsTabStop = true;
        }

        // 模板应用后统一重算（构造期可能已变化的值在此收敛）
        UpdateRootMetrics();
        UpdateColoredAppearance();
        UpdatePseudoClasses();
        SyncAutomationLabels();
    }

    private string? _autoAutomationName;

    private string? ResolveContentText() => Content switch
    {
        string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
        TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
        _ => null
    };

    private void SyncAutomationLabels()
    {
        var contentText = ResolveContentText();
        var currentName = AutomationProperties.GetName(this);
        var nextName = contentText ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "标签");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        if (_partCloseButton is not null)
        {
            AutomationProperties.SetName(_partCloseButton,
                string.IsNullOrEmpty(contentText) ? "关闭标签" : $"移除标签 {contentText}");
            AutomationProperties.SetHelpText(_partCloseButton, "移除当前标签");
        }
    }

    #endregion

    #region Pseudo Classes（§8.1，9 个）

    /// <summary>按当前属性刷新全部伪类（构造 + 相关属性变化时调用）。</summary>
    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":size-xs", Size == TagSize.XS);
        PseudoClasses.Set(":size-sm", Size == TagSize.SM);
        PseudoClasses.Set(":size-md", Size == TagSize.MD);
        PseudoClasses.Set(":size-lg", Size == TagSize.LG);
        PseudoClasses.Set(":variant-solid", Variant == TagVariant.Solid);
        PseudoClasses.Set(":variant-outline", Variant == TagVariant.Outline);
        PseudoClasses.Set(":variant-soft", Variant == TagVariant.Soft);
        PseudoClasses.Set(":closable", IsClosable);
        PseudoClasses.Set(":has-color", Color is not null);
    }

    #endregion
}
