using System;
using Av.DatePicker.Enums;

namespace Av.DatePicker.Models;

/// <summary>
/// 日期范围快捷选项接口。
/// </summary>
public interface IDateRangeShortcutItem
{
    /// <summary>显示文本。</summary>
    string Label { get; }

    /// <summary>快捷类型。</summary>
    DateRangeShortcut Shortcut { get; }

    /// <summary>获取范围值。返回 null 表示需要用户自定义选择。</summary>
    (DateTime Start, DateTime End)? GetRange();
}