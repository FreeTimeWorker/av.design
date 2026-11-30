using Av.CheckBox.Enums;

namespace Av.CheckBox.Controls;

/// <summary>
/// AvCheckBox 的 CLR 属性包装（partial 拆分，便于阅读与后续扩展）。
/// </summary>
public partial class AvCheckBox
{
    /// <inheritdoc cref="LabelProperty"/>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public CheckBoxSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="IsIndeterminateProperty"/>
    public bool IsIndeterminate
    {
        get => GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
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

    /// <inheritdoc cref="ValueProperty"/>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <inheritdoc cref="LabelPlacementProperty"/>
    public CheckBoxLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <inheritdoc cref="LabelSpacingProperty"/>
    public double LabelSpacing
    {
        get => GetValue(LabelSpacingProperty);
        set => SetValue(LabelSpacingProperty, value);
    }

    /// <inheritdoc cref="CheckStateProperty"/>
    public CheckState CheckState => _checkState;

    /// <inheritdoc cref="HasFocusProperty"/>
    public bool HasFocus => _hasFocus;
}
