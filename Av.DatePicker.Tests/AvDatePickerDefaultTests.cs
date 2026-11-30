using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Av.TextBox.Enums;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvDatePicker 属性默认值测试。
/// <para>详细规格：<c>Av.DatePicker.md</c> §2（14 个日期语义属性 + 7 个派生属性 + 复用 AvTextBox 属性）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDatePickerDefaultTests
{
    [AvaloniaFact]
    public void SelectedDate_Defaults_To_Null()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.SelectedDate);
    }

    [AvaloniaFact]
    public void DisplayMonth_Defaults_To_Today()
    {
        var picker = new AvDatePicker();
        var today = DateTime.Today;
        Assert.Equal(today.Year, picker.DisplayMonth.Year);
        Assert.Equal(today.Month, picker.DisplayMonth.Month);
    }

    [AvaloniaFact]
    public void DisplayMode_Defaults_To_Date()
    {
        var picker = new AvDatePicker();
        Assert.Equal(DatePickerMode.Date, picker.DisplayMode);
    }

    [AvaloniaFact]
    public void Format_Defaults_To_IsoDate()
    {
        var picker = new AvDatePicker();
        Assert.Equal("yyyy-MM-dd", picker.Format);
    }

    [AvaloniaFact]
    public void MinDate_And_MaxDate_Default_To_Null()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.MinDate);
        Assert.Null(picker.MaxDate);
    }

    [AvaloniaFact]
    public void DisabledDates_Defaults_To_Null()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.DisabledDates);
    }

    [AvaloniaFact]
    public void Shortcuts_Defaults_To_Null()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.Shortcuts);
    }

    [AvaloniaFact]
    public void FirstDayOfWeek_Defaults_To_Auto()
    {
        var picker = new AvDatePicker();
        Assert.Equal(FirstDayOfWeek.Auto, picker.FirstDayOfWeek);
    }

    [AvaloniaFact]
    public void ShowToday_Defaults_To_True()
    {
        var picker = new AvDatePicker();
        Assert.True(picker.ShowToday);
    }

    [AvaloniaFact]
    public void Placeholder_Defaults_To_Null()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.Placeholder);
    }

    [AvaloniaFact]
    public void IsClearable_Defaults_To_False()
    {
        var picker = new AvDatePicker();
        Assert.False(picker.IsClearable);
    }

    [AvaloniaFact]
    public void IsDropDownOpen_Defaults_To_False()
    {
        var picker = new AvDatePicker();
        Assert.False(picker.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Size_Defaults_To_MD()
    {
        var picker = new AvDatePicker();
        Assert.Equal(TextBoxSize.MD, picker.Size);
    }

    [AvaloniaFact]
    public void Variant_Defaults_To_Outline()
    {
        var picker = new AvDatePicker();
        Assert.Equal(TextBoxVariant.Outline, picker.Variant);
    }

    [AvaloniaFact]
    public void HasError_And_ErrorMessage_Default_To_False_Null()
    {
        var picker = new AvDatePicker();
        Assert.False(picker.HasError);
        Assert.Null(picker.ErrorMessage);
    }

    [AvaloniaFact]
    public void TodayHighlightBrush_Defaults_To_Null()
    {
        var picker = new AvDatePicker();
        Assert.Null(picker.TodayHighlightBrush);
    }

    [AvaloniaFact]
    public void Derived_Properties_Default_State()
    {
        var picker = new AvDatePicker();
        Assert.False(picker.IsToday);
        Assert.False(picker.IsAtMinDate);
        Assert.False(picker.IsAtMaxDate);
        Assert.True(picker.IsValid);
        Assert.Equal(string.Empty, picker.DisplayText);
        Assert.Null(picker.CommittedDate);
        Assert.True(picker.EffectiveIsEnabled);
    }

    [AvaloniaFact]
    public void Default_Pseudo_Classes_Are_Consistent()
    {
        var picker = new AvDatePicker();
        Assert.Contains(":readonly", picker.Classes);   // DatePicker 恒只读
        Assert.Contains(":size-md", picker.Classes);
        Assert.Contains(":variant-outline", picker.Classes);
        Assert.Contains(":mode-date", picker.Classes);
        Assert.Contains(":empty", picker.Classes);
        Assert.Contains(":show-today", picker.Classes);
        Assert.DoesNotContain(":error", picker.Classes);
        Assert.DoesNotContain(":disabled", picker.Classes);
        Assert.DoesNotContain(":is-open", picker.Classes);
        Assert.DoesNotContain(":has-value", picker.Classes);
    }
}
