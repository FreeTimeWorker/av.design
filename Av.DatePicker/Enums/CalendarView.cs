namespace Av.DatePicker.Enums;

/// <summary>
/// 日历视图层级（Flags 位运算枚举）。
/// <para>详见 <c>Av.DatePicker.md</c> §3.3。在 v1.0 仅作为类型标识（<see cref="Av.DatePicker.Controls.AvCalendarPanel"/> 内部子控件判断），不作为 <see cref="Av.DatePicker.Controls.AvDatePicker"/> 可设置属性。</para>
/// </summary>
[System.Flags]
public enum CalendarView
{
    /// <summary>无视图。</summary>
    None = 0,

    /// <summary>日视图（DisplayMode=Date/Week）。</summary>
    Days = 1,

    /// <summary>月视图（DisplayMode=Month）。</summary>
    Months = 2,

    /// <summary>年视图（DisplayMode=Year）。</summary>
    Years = 4,

    /// <summary>年代视图（10 年一档，v1.1 计划）。</summary>
    Decade = 8,
}
