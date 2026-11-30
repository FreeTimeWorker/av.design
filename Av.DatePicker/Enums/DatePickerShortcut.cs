namespace Av.DatePicker.Enums;

/// <summary>
/// 预置快捷入口（与 <c>Av.DatePicker.md</c> §3.4 对齐）。
/// <para>v1.0 决策：<see cref="Last7Days"/>/<see cref="Last30Days"/> 是单日选择（=今日），不等同于"7 天范围"。真正的"7 天范围"由 AvDateRangePicker（Task C4）支持。</para>
/// </summary>
public enum DatePickerShortcut
{
    /// <summary><see cref="System.DateTime.Today"/>。</summary>
    Today = 0,

    /// <summary>今日 -1 天。</summary>
    Yesterday = 1,

    /// <summary>本周一（按 <see cref="FirstDayOfWeek"/> 推断）。</summary>
    ThisWeek = 2,

    /// <summary>上周一。</summary>
    LastWeek = 3,

    /// <summary>本月 1 号。</summary>
    ThisMonth = 4,

    /// <summary>上月 1 号。</summary>
    LastMonth = 5,

    /// <summary>v1.0 简化为今日。</summary>
    Last7Days = 6,

    /// <summary>v1.0 简化为今日。</summary>
    Last30Days = 7,

    /// <summary>通过 <see cref="Av.DatePicker.Models.IDatePickerShortcutItem"/> 自定义。</summary>
    Custom = 8,
}
