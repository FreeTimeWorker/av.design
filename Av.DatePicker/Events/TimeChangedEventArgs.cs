using System;
using Avalonia.Interactivity;
using Av.DatePicker.Enums;

namespace Av.DatePicker.Events;

/// <summary>
/// 时间变更事件参数。
/// </summary>
public class TimeChangedEventArgs : RoutedEventArgs
{
    /// <summary>变更前的时间。</summary>
    public TimeSpan? OldTime { get; }

    /// <summary>变更后的时间。</summary>
    public TimeSpan? NewTime { get; }

    /// <summary>是否由用户触发（true: 用户操作; false: 代码或绑定）。</summary>
    public bool IsUserInitiated { get; }

    /// <summary>变更来源。</summary>
    public TimeChangeSource ChangeSource { get; }

    /// <summary>
    /// 创建 TimeChangedEventArgs 实例。
    /// </summary>
    public TimeChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        TimeSpan? oldTime,
        TimeSpan? newTime,
        TimeChangeSource changeSource,
        bool isUserInitiated = false)
        : base(routedEvent, source)
    {
        OldTime = oldTime;
        NewTime = newTime;
        ChangeSource = changeSource;
        IsUserInitiated = isUserInitiated;
    }
}
