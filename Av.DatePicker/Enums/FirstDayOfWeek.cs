using System.Globalization;

namespace Av.DatePicker.Enums;

/// <summary>
/// AvCalendarPanel 的周首日设置。
/// <para>详见 <c>Av.DatePicker.md</c> §3.2。</para>
/// </summary>
public enum FirstDayOfWeek
{
    /// <summary>根据 <see cref="CultureInfo.CurrentCulture"/>.<see cref="DateTimeFormatInfo.FirstDayOfWeek"/> 自动推断（默认，推荐）。</summary>
    Auto = 0,

    /// <summary>周日（美式日历）。</summary>
    Sunday = 1,

    /// <summary>周一（欧式/中式日历）。</summary>
    Monday = 2,

    /// <summary>周六（中东部分国家）。</summary>
    Saturday = 3,
}
