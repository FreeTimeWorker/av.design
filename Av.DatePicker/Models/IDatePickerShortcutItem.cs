using Av.DatePicker.Enums;

namespace Av.DatePicker.Models;

/// <summary>
/// 快捷入口契约（用于 <see cref="DatePickerShortcut.Custom"/> 与替代默认列表）。
/// <para>详见 <c>Av.DatePicker.md</c> §12.2。</para>
/// </summary>
public interface IDatePickerShortcutItem
{
    /// <summary>显示文本（支持 i18n 资源 key；如 "Av.I18N.DatePicker.Shortcut.Today"）。</summary>
    string Label { get; }

    /// <summary>点击后要选中的日期。</summary>
    System.DateTime Date { get; }

    /// <summary>是否可点击（false 时按钮 IsEnabled=false）。</summary>
    bool IsEnabled { get; }
}
