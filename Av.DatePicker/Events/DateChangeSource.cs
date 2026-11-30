using System;

namespace Av.DatePicker.Events;

/// <summary>
/// 日期变更来源（用于 <see cref="DateChangedEventArgs.ChangeSource"/>）。
/// <para>详见 <c>Av.DatePicker.md</c> §4.1。</para>
/// </summary>
public enum DateChangeSource
{
    /// <summary>代码或绑定设置。</summary>
    Unknown = 0,

    /// <summary>鼠标点击日历单元格。</summary>
    UserClick = 1,

    /// <summary>键盘方向键 + Enter。</summary>
    Keyboard = 2,

    /// <summary>快捷栏（今天/昨天/...）。</summary>
    Shortcut = 3,

    /// <summary>"今天"按钮。</summary>
    TodayButton = 4,

    /// <summary>"清空"按钮。</summary>
    ClearButton = 5,

    /// <summary>触达 MinDate 触界。</summary>
    MinReached = 6,

    /// <summary>触达 MaxDate 触界。</summary>
    MaxReached = 7,

    /// <summary>解析失败（NewDate = OldDate）。</summary>
    ParserError = 8,
}
