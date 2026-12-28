using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace Av.Select;

/// <summary>
/// Select 下拉项控件 - 纯展示组件
/// </summary>
public class SelectItem : TemplatedControl
{
    #region Styled Properties

    /// <summary>
    /// 是否被选中
    /// </summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<SelectItem, bool>(nameof(IsSelected));

    /// <summary>获取或设置是否处于选中状态。</summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// 显示文本
    /// </summary>
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SelectItem, string?>(nameof(Text));

    /// <summary>获取或设置下拉项显示的文本。</summary>
    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// 是否显示复选框（多选模式）。
    /// 兼容保留：多选/单选下拉项视觉已统一为"选中=主题色文字+右端勾"（SelectItemContainer 容器
    /// 负责 :selected/:highlighted 状态伪类），默认模板不再渲染复选框，外部自定义模板可继续读取该属性。
    /// </summary>
    public static readonly StyledProperty<bool> ShowCheckBoxProperty =
        AvaloniaProperty.Register<SelectItem, bool>(nameof(ShowCheckBox));

    /// <summary>获取或设置是否显示复选框（多选模式的兼容保留属性）。</summary>
    public bool ShowCheckBox
    {
        get => GetValue(ShowCheckBoxProperty);
        set => SetValue(ShowCheckBoxProperty, value);
    }

    /// <summary>
    /// 悬停背景色
    /// </summary>
    public static readonly StyledProperty<IBrush?> HoverBackgroundProperty =
        AvaloniaProperty.Register<SelectItem, IBrush?>(nameof(HoverBackground));

    /// <summary>获取或设置鼠标悬停时的背景画刷。</summary>
    public IBrush? HoverBackground
    {
        get => GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>
    /// 按下背景色
    /// </summary>
    public static readonly StyledProperty<IBrush?> PressedBackgroundProperty =
        AvaloniaProperty.Register<SelectItem, IBrush?>(nameof(PressedBackground));

    /// <summary>获取或设置按下时的背景画刷。</summary>
    public IBrush? PressedBackground
    {
        get => GetValue(PressedBackgroundProperty);
        set => SetValue(PressedBackgroundProperty, value);
    }

    /// <summary>
    /// 内容对齐方式
    /// </summary>
    public static readonly StyledProperty<Avalonia.Layout.HorizontalAlignment> ContentAlignmentProperty =
        AvaloniaProperty.Register<SelectItem, Avalonia.Layout.HorizontalAlignment>(nameof(ContentAlignment), Avalonia.Layout.HorizontalAlignment.Left);

    /// <summary>获取或设置内容的水平对齐方式。</summary>
    public Avalonia.Layout.HorizontalAlignment ContentAlignment
    {
        get => GetValue(ContentAlignmentProperty);
        set => SetValue(ContentAlignmentProperty, value);
    }

    /// <summary>
    /// 圆角
    /// </summary>
    public static new readonly StyledProperty<CornerRadius> CornerRadiusProperty =
        AvaloniaProperty.Register<SelectItem, CornerRadius>(nameof(CornerRadius), new CornerRadius(4));

    /// <summary>获取或设置下拉项的圆角。</summary>
    public new CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    #endregion

    #region Constructor

    /// <summary>初始化 <see cref="SelectItem"/> 的新实例并设置手型光标。</summary>
    public SelectItem()
    {
        // 设置默认光标
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    #endregion

    /// <summary>应用控件模板；下拉项视觉由样式驱动，无需代码维护模板元素。</summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        // 下拉项选中/悬停视觉由 XAML 样式（IsSelected 选中态绑定）与容器 SelectItemContainer 伪类驱动，
        // SelectItem 无需代码维护模板内元素。
    }
}