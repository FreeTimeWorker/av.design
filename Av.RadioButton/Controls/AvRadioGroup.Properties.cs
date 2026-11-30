using Avalonia.Layout;
using Av.RadioButton.Enums;

namespace Av.RadioButton.Controls;

/// <summary>
/// AvRadioGroup 的 CLR 属性包装（partial 拆分）。
/// </summary>
public partial class AvRadioGroup
{
    /// <inheritdoc cref="SelectedValueProperty"/>
    public object? SelectedValue
    {
        get => GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <inheritdoc cref="GroupNameProperty"/>
    public string? GroupName
    {
        get => GetValue(GroupNameProperty);
        set => SetValue(GroupNameProperty, value);
    }

    /// <inheritdoc cref="OrientationProperty"/>
    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <inheritdoc cref="ColumnsProperty"/>
    public int Columns
    {
        get => GetValue(ColumnsProperty);
        set => SetValue(ColumnsProperty, value);
    }

    /// <inheritdoc cref="ItemSpacingProperty"/>
    public double ItemSpacing
    {
        get => GetValue(ItemSpacingProperty);
        set => SetValue(ItemSpacingProperty, value);
    }

    /// <inheritdoc cref="RowSpacingProperty"/>
    public double RowSpacing
    {
        get => GetValue(RowSpacingProperty);
        set => SetValue(RowSpacingProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public RadioButtonSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="VariantProperty"/>
    public RadioGroupVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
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

    /// <inheritdoc cref="LabelPathProperty"/>
    public string? LabelPath
    {
        get => GetValue(LabelPathProperty);
        set => SetValue(LabelPathProperty, value);
    }

    /// <inheritdoc cref="ValuePathProperty"/>
    public string? ValuePath
    {
        get => GetValue(ValuePathProperty);
        set => SetValue(ValuePathProperty, value);
    }

    /// <inheritdoc cref="DisabledPathProperty"/>
    public string? DisabledPath
    {
        get => GetValue(DisabledPathProperty);
        set => SetValue(DisabledPathProperty, value);
    }

    /// <inheritdoc cref="SelectedItemProperty"/>
    public object? SelectedItem => _selectedItem;

    /// <inheritdoc cref="IsAnySelectedProperty"/>
    public bool IsAnySelected => _isAnySelected;
}
