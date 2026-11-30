using Avalonia.Layout;
using Avalonia.Media;
using Av.TextBox.Enums;

namespace Av.TextBox.Controls;

/// <summary>
/// AvTextBox 的 CLR 属性包装（partial 拆分，便于阅读与后续扩展）。
/// <para>注意：Text、IsReadOnly、MaxLength、AcceptsReturn、TextWrapping、SelectionStart、SelectionEnd、CaretIndex
/// 等属性继承自 TextBox 基类，无需重新声明。</para>
/// </summary>
public partial class AvTextBox
{
    /// <inheritdoc cref="PlaceholderProperty"/>
    public string? Placeholder
    {
        get => GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    /// <inheritdoc cref="IsClearableProperty"/>
    public bool IsClearable
    {
        get => GetValue(IsClearableProperty);
        set => SetValue(IsClearableProperty, value);
    }

    /// <inheritdoc cref="InputTypeProperty"/>
    public TextInputType InputType
    {
        get => GetValue(InputTypeProperty);
        set => SetValue(InputTypeProperty, value);
    }

    /// <inheritdoc cref="ShowCountProperty"/>
    public bool ShowCount
    {
        get => GetValue(ShowCountProperty);
        set => SetValue(ShowCountProperty, value);
    }

    /// <inheritdoc cref="PrefixProperty"/>
    public object? Prefix
    {
        get => GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <inheritdoc cref="SuffixProperty"/>
    public object? Suffix
    {
        get => GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    /// <inheritdoc cref="PrefixIconProperty"/>
    public Geometry? PrefixIcon
    {
        get => GetValue(PrefixIconProperty);
        set => SetValue(PrefixIconProperty, value);
    }

    /// <inheritdoc cref="SuffixIconProperty"/>
    public Geometry? SuffixIcon
    {
        get => GetValue(SuffixIconProperty);
        set => SetValue(SuffixIconProperty, value);
    }

    /// <inheritdoc cref="HasErrorProperty"/>
    public bool HasError
    {
        get => GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    /// <inheritdoc cref="ErrorMessageProperty"/>
    public string? ErrorMessage
    {
        get => GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public TextBoxSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="VariantProperty"/>
    public TextBoxVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <inheritdoc cref="DebounceDelayProperty"/>
    public int DebounceDelay
    {
        get => GetValue(DebounceDelayProperty);
        set => SetValue(DebounceDelayProperty, value);
    }

    /// <inheritdoc cref="CharCountProperty"/>
    public int CharCount
    {
        get => GetValue(CharCountProperty);
        // set 外部可写（用于模板绑定同步），内部通过 RecalculateDerived 更新
        set => SetValue(CharCountProperty, value);
    }

    /// <inheritdoc cref="MultilineTextAlignmentProperty"/>
    public VerticalAlignment MultilineTextAlignment
    {
        get => GetValue(MultilineTextAlignmentProperty);
        set => SetValue(MultilineTextAlignmentProperty, value);
    }

    /// <inheritdoc cref="IsEmptyProperty"/>
    public bool IsEmpty => _isEmpty;

    /// <inheritdoc cref="HasFocusProperty"/>
    public bool HasFocus => _hasFocus;

    /// <inheritdoc cref="IsOverLimitProperty"/>
    public bool IsOverLimit => _isOverLimit;

    /// <inheritdoc cref="DisplayCountTextProperty"/>
    public string DisplayCountText => _displayCountText;
}