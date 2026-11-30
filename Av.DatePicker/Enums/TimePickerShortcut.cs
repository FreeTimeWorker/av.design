using System;

namespace Av.DatePicker.Enums;

/// <summary>
/// 预置时间快捷选项。
/// <para>用于 <see cref="Av.DatePicker.Controls.AvTimePanel"/> 和 <see cref="Av.DatePicker.Controls.AvTimePicker"/> 底部快捷栏。</para>
/// </summary>
public enum TimePickerShortcut
{
    /// <summary>当前时间（现在）。</summary>
    Now = 0,

    /// <summary>下一个整点（如 14:30 → 15:00）。</summary>
    NextHour = 1,

    /// <summary>上一个整点（如 14:30 → 14:00）。</summary>
    PrevHour = 2,

    /// <summary>上午 9 点（09:00:00）。</summary>
    Morning9 = 3,

    /// <summary>下午 2 点（14:00:00）。</summary>
    Afternoon2 = 4,

    /// <summary>一天结束（23:59:59）。</summary>
    EndOfDay = 5,

    /// <summary>零点（00:00:00）。</summary>
    Midnight = 6,

    /// <summary>中午 12 点（12:00:00）。</summary>
    Noon = 7,
}
