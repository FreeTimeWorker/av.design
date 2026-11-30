namespace Av.DatePicker.Enums;

/// <summary>
/// AvDatePicker / AvCalendarPanel 视图模式。
/// <para>详见 <c>Av.DatePicker.md</c> §3.1。</para>
/// </summary>
public enum DatePickerMode
{
    /// <summary>日网格（7 列 × 6 行 = 42 单元格，默认）。</summary>
    Date = 0,

    /// <summary>周网格（7 列 × 6 行，行高放大；点击行选中整周）。</summary>
    Week = 1,

    /// <summary>月份网格（3 列 × 4 行 = 12 月份）。</summary>
    Month = 2,

    /// <summary>年份网格（3 列 × 4 行 = 12 年）。</summary>
    Year = 3,
}
