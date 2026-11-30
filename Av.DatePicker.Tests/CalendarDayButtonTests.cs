using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// CalendarDayButton 测试：属性默认值、伪类联动、CellType 字符串 → CSS 类映射。
/// </summary>
[Collection("Avalonia")]
public class CalendarDayButtonTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var btn = new CalendarDayButton();
        Assert.False(btn.IsSelected);
        Assert.False(btn.IsToday);
        Assert.True(btn.IsCurrentMonth);
        Assert.False(btn.IsDateDisabled);
        Assert.Equal("day", btn.CellType);
        Assert.False(btn.IsInRange);
        Assert.False(btn.IsRangeStart);
        Assert.False(btn.IsRangeEnd);
        Assert.Null(btn.Date);
    }

    [AvaloniaFact]
    public void IsSelected_Updates_Selected_PseudoClass()
    {
        var btn = new CalendarDayButton();
        Assert.DoesNotContain(":is-selected", btn.Classes);

        btn.IsSelected = true;
        Assert.Contains(":is-selected", btn.Classes);

        btn.IsSelected = false;
        Assert.DoesNotContain(":is-selected", btn.Classes);
    }

    [AvaloniaFact]
    public void IsToday_Updates_Today_PseudoClass()
    {
        var btn = new CalendarDayButton();
        btn.IsToday = true;
        Assert.Contains(":is-today", btn.Classes);
    }

    [AvaloniaFact]
    public void IsCurrentMonth_False_Adds_OtherMonth_PseudoClass()
    {
        var btn = new CalendarDayButton { IsCurrentMonth = false };
        Assert.Contains(":other-month", btn.Classes);
    }

    [AvaloniaFact]
    public void IsDateDisabled_Updates_Disabled_PseudoClass()
    {
        var btn = new CalendarDayButton();
        btn.IsDateDisabled = true;
        Assert.Contains(":is-disabled", btn.Classes);
    }

    [AvaloniaFact]
    public void IsInRange_And_Range_Edges_Update_PseudoClasses()
    {
        var btn = new CalendarDayButton();
        btn.IsInRange = true;
        Assert.Contains(":in-range", btn.Classes);

        btn.IsRangeStart = true;
        Assert.Contains(":range-start", btn.Classes);

        btn.IsRangeEnd = true;
        Assert.Contains(":range-end", btn.Classes);
    }

    [AvaloniaFact]
    public void CellType_Maps_To_Css_Class()
    {
        var btn = new CalendarDayButton();
        btn.CellType = "week";
        Assert.Contains("week-btn", btn.Classes);

        btn.CellType = "month-year";
        Assert.Contains("month-year-btn", btn.Classes);
        Assert.DoesNotContain("week-btn", btn.Classes);
    }

    [AvaloniaFact]
    public void Date_Property_RoundTrips()
    {
        var btn = new CalendarDayButton { Date = new DateTime(2026, 8, 5) };
        Assert.Equal(new DateTime(2026, 8, 5), btn.Date);

        btn.Date = null;
        Assert.Null(btn.Date);
    }
}
