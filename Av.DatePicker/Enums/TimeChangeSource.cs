using System;

namespace Av.DatePicker.Enums;

/// <summary>
/// 时间变更来源。
/// <para>用于 <see cref="Av.DatePicker.Events.TimeChangedEventArgs.ChangeSource"/> 标识变更触发源。</para>
/// </summary>
public enum TimeChangeSource
{
    /// <summary>未知来源（代码设置、绑定更新）。</summary>
    Unknown = 0,

    /// <summary>鼠标点击时间项。</summary>
    UserClick = 1,

    /// <summary>滚轮滚动选择。</summary>
    Scroll = 2,

    /// <summary>键盘上下键 + Enter。</summary>
    Keyboard = 3,

    /// <summary>快捷栏（现在/整点/...）。</summary>
    Shortcut = 4,

    /// <summary>"清空"按钮。</summary>
    ClearButton = 5,

    /// <summary>触达 MinTime 触界。</summary>
    MinReached = 6,

    /// <summary>触达 MaxTime 触界。</summary>
    MaxReached = 7,

    /// <summary>解析失败（保持原值）。</summary>
    ParseError = 8,
}
