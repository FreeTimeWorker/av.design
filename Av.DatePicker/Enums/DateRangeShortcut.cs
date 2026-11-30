namespace Av.DatePicker.Enums;

/// <summary>
/// 日期范围快捷选项类型。
/// </summary>
public enum DateRangeShortcut
{
    /// <summary>今天</summary>
    Today,

    /// <summary>昨天</summary>
    Yesterday,

    /// <summary>本周（周一~今天）</summary>
    ThisWeek,

    /// <summary>上周（上周一~上周日）</summary>
    LastWeek,

    /// <summary>本月（本月1日~今天）</summary>
    ThisMonth,

    /// <summary>上月（上月1日~上月最后一天）</summary>
    LastMonth,

    /// <summary>近7天（今天往前7天）</summary>
    Last7Days,

    /// <summary>近30天（今天往前30天）</summary>
    Last30Days,

    /// <summary>自定义</summary>
    Custom
}