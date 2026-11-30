using System;

namespace Av.DatePicker.Models;

/// <summary>
/// 时间快捷项接口，用于自定义快捷选项。
/// </summary>
public interface ITimePickerShortcutItem
{
    /// <summary>显示文本。</summary>
    string Label { get; }

    /// <summary>计算目标时间。</summary>
    /// <param name="currentTime">当前时间（可选）。</param>
    /// <returns>目标时间值。</returns>
    TimeSpan ComputeTime(TimeSpan? currentTime = null);
}

/// <summary>
/// 内置时间快捷项实现。
/// </summary>
public sealed class BuiltInTimeShortcut : ITimePickerShortcutItem
{
    /// <summary>快捷类型。</summary>
    public Enums.TimePickerShortcut Kind { get; }

    /// <inheritdoc/>
    public string Label { get; }

    /// <summary>
    /// 创建 BuiltInTimeShortcut 实例。
    /// </summary>
    public BuiltInTimeShortcut(Enums.TimePickerShortcut kind, string label)
    {
        Kind = kind;
        Label = label;
    }

    /// <inheritdoc/>
    public TimeSpan ComputeTime(TimeSpan? currentTime = null)
    {
        var now = DateTime.Now.TimeOfDay;
        return Kind switch
        {
            Enums.TimePickerShortcut.Now => now,
            Enums.TimePickerShortcut.NextHour => new TimeSpan((now.Hours + 1) % 24, 0, 0),
            Enums.TimePickerShortcut.PrevHour => new TimeSpan(now.Hours, 0, 0),
            Enums.TimePickerShortcut.Morning9 => new TimeSpan(9, 0, 0),
            Enums.TimePickerShortcut.Afternoon2 => new TimeSpan(14, 0, 0),
            Enums.TimePickerShortcut.EndOfDay => new TimeSpan(23, 59, 59),
            Enums.TimePickerShortcut.Midnight => TimeSpan.Zero,
            Enums.TimePickerShortcut.Noon => new TimeSpan(12, 0, 0),
            _ => now,
        };
    }
}
