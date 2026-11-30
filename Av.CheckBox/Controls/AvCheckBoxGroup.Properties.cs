using System.Collections;
using Avalonia.Layout;
using Av.CheckBox.Enums;

namespace Av.CheckBox.Controls;

/// <summary>
/// AvCheckBoxGroup 的 CLR 属性包装（partial 拆分）。
/// </summary>
public partial class AvCheckBoxGroup
{
    /// <inheritdoc cref="SelectedValuesProperty"/>
    public IList? SelectedValues
    {
        get => GetValue(SelectedValuesProperty);
        set => SetValue(SelectedValuesProperty, value);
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
    public CheckBoxSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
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

    /// <inheritdoc cref="SelectAllProperty"/>
    public bool? SelectAll
    {
        get => GetValue(SelectAllProperty);
        set => SetValue(SelectAllProperty, value);
    }

    /// <inheritdoc cref="CheckedCountProperty"/>
    public int CheckedCount => _checkedCount;

    /// <inheritdoc cref="TotalCountProperty"/>
    public int TotalCount => _totalCount;
}
