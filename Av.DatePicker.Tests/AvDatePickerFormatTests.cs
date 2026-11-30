using System.Globalization;
using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Enums;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvDatePicker 格式化 / 解析测试：静态 <c>FormatDate</c>、<c>TryParseDate</c>（合法/非法/空串/文化）、
/// <c>DisplayText</c> 按 <see cref="DatePickerMode"/> 的派生规则。
/// <para>详细规格：<c>Av.DatePicker.md</c> §2.4 Format / §18.6。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDatePickerFormatTests
{
    #region static FormatDate

    [AvaloniaFact]
    public void FormatDate_Uses_Invariant_IsoFormat()
    {
        var d = new DateTime(2026, 7, 6);
        Assert.Equal("2026-07-06", AvDatePicker.FormatDate(d, "yyyy-MM-dd"));
    }

    [AvaloniaFact]
    public void FormatDate_Supports_Custom_Format()
    {
        var d = new DateTime(2026, 7, 6);
        Assert.Equal("06/07/2026", AvDatePicker.FormatDate(d, "dd/MM/yyyy"));
    }

    [AvaloniaFact]
    public void FormatDate_Falls_Back_On_Invalid_Format()
    {
        // "Q" 不是合法标准格式符 → ToString 抛 FormatException → 回退 "yyyy-MM-dd"
        var d = new DateTime(2026, 7, 6);
        Assert.Equal("2026-07-06", AvDatePicker.FormatDate(d, "Q"));
    }

    #endregion

    #region TryParseDate

    [AvaloniaFact]
    public void TryParseDate_Valid_Text_Parses()
    {
        var picker = new AvDatePicker();
        var ok = picker.TryParseDate("2026-07-06", out var value, out var error, out var ex);

        Assert.True(ok);
        Assert.Equal(new DateTime(2026, 7, 6), value);
        Assert.Null(error);
        Assert.Null(ex);
    }

    [AvaloniaFact]
    public void TryParseDate_European_Format_Parses()
    {
        var picker = new AvDatePicker { Format = "dd/MM/yyyy" };
        var ok = picker.TryParseDate("06/07/2026", out var value, out _, out _);

        Assert.True(ok);
        Assert.Equal(new DateTime(2026, 7, 6), value);
    }

    [AvaloniaFact]
    public void TryParseDate_Invalid_Text_Fails_With_Error()
    {
        var picker = new AvDatePicker();
        var ok = picker.TryParseDate("not-a-date", out var value, out var error, out var ex);

        Assert.False(ok);
        Assert.Null(value);
        Assert.NotNull(error);
        Assert.NotNull(ex);
        Assert.IsType<FormatException>(ex);
    }

    [AvaloniaFact]
    public void TryParseDate_Empty_Text_Returns_True_With_Null_Value()
    {
        var picker = new AvDatePicker();
        var ok = picker.TryParseDate("", out var value, out _, out _);

        Assert.True(ok);
        Assert.Null(value);
    }

    [AvaloniaFact]
    public void TryParseDate_Whitespace_Text_Returns_True_With_Null_Value()
    {
        var picker = new AvDatePicker();
        var ok = picker.TryParseDate("   ", out var value, out _, out _);

        Assert.True(ok);
        Assert.Null(value);
    }

    [AvaloniaFact]
    public void TryParseDate_Falls_Back_To_Generic_Parse_When_Exact_Fails()
    {
        // 主路径 ParseExact(InvariantCulture) 失败 → 回退 DateTime.TryParse(CurrentCulture)（宽松解析）。
        // 实测：DateTime.TryParse 对 "2026年7月6日" 在 zh-CN / en-US 下均可解析（字符被剥离后按 2026/7/6 处理），
        // 故文化差异在此回退路径上不可区分 —— 本测试只验证回退行为本身。
        var picker = new AvDatePicker(); // Format = "yyyy-MM-dd"

        var ok = picker.TryParseDate("2026年7月6日", out var value, out _, out _);

        Assert.True(ok);
        Assert.Equal(new DateTime(2026, 7, 6), value);
    }

    #endregion

    #region DisplayText 派生

    [AvaloniaFact]
    public void DisplayText_Empty_When_No_Selection()
    {
        var picker = new AvDatePicker();
        Assert.Equal(string.Empty, picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_DateMode_Uses_Format()
    {
        var picker = new AvDatePicker { SelectedDate = new DateTime(2026, 8, 5) };
        Assert.Equal("2026-08-05", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Follows_Format_Change()
    {
        var picker = new AvDatePicker { SelectedDate = new DateTime(2026, 8, 5) };
        picker.Format = "yyyy/MM/dd";
        Assert.Equal("2026/08/05", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_WeekMode_Uses_Year_Week_Format()
    {
        var picker = new AvDatePicker { DisplayMode = DatePickerMode.Week, SelectedDate = new DateTime(2026, 8, 12) };

        // 与 AvDatePicker.GetWeekOfYear 同一公式推导期望值（避免硬编码文化相关周数）
        var expectedWeek = WeekOfYear(new DateTime(2026, 8, 12));
        Assert.Equal($"2026年 第{expectedWeek}周", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_MonthMode_Uses_Year_Month_Format()
    {
        var picker = new AvDatePicker { DisplayMode = DatePickerMode.Month, SelectedDate = new DateTime(2026, 8, 12) };
        Assert.Equal("2026年8月", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_YearMode_Uses_Year_Format()
    {
        var picker = new AvDatePicker { DisplayMode = DatePickerMode.Year, SelectedDate = new DateTime(2026, 8, 12) };
        Assert.Equal("2026年", picker.DisplayText);
    }

    [AvaloniaFact]
    public void DisplayText_Changes_When_Mode_Switches()
    {
        // 缺陷记录：DisplayModeProperty.Changed 处理器（OnDisplayModeChanged）只派发事件 + 更新伪类，
        // 未调用 RefreshDisplayText（AvDatePicker.cs）→ 切换模式后 DisplayText 保持旧格式。
        // 构造顺序相反（先 DisplayMode 后 SelectedDate）时能正确显示，因为 SelectedDate 变更会触发刷新。
        var picker = new AvDatePicker { SelectedDate = new DateTime(2026, 8, 12) };
        Assert.Equal("2026-08-12", picker.DisplayText);

        picker.DisplayMode = DatePickerMode.Month;

        Assert.Equal("2026年8月", picker.DisplayText);
    }

    /// <summary>镜像 <c>AvDatePicker.GetWeekOfYear</c> 的公式（AvDatePicker.cs）。</summary>
    private static int WeekOfYear(DateTime date)
    {
        var dayOfYear = date.DayOfYear;
        var firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var firstDayOfYear = new DateTime(date.Year, 1, 1);
        var offset = (int)firstDayOfYear.DayOfWeek - (int)firstDayOfWeek;
        if (offset < 0) offset += 7;
        return (dayOfYear + offset - 1) / 7 + 1;
    }

    #endregion
}
