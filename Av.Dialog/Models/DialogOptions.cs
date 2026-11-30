using Av.Dialog.Enums;

namespace Av.Dialog.Models;

/// <summary>
/// 自定义内容对话框配置。
/// </summary>
public class DialogOptions
{
    /// <summary>对话框内容（自定义控件/文字等）。</summary>
    public object? Content { get; set; }

    /// <summary>对话框标题。</summary>
    public string? Title { get; set; }

    /// <summary>尺寸变体；null 使用全局默认。</summary>
    public DialogSize? Size { get; set; }

    /// <summary>点击遮罩是否关闭；null 使用全局默认。</summary>
    public bool? CloseOnMask { get; set; }

    /// <summary>按 ESC 是否关闭；null 使用全局默认。</summary>
    public bool? CloseOnEscape { get; set; }

    /// <summary>按钮集合。</summary>
    public IList<DialogButton>? Buttons { get; set; }

    /// <summary>默认聚焦按钮（回车触发）。</summary>
    public DialogResult? DefaultButton { get; set; }

    /// <summary>ESC 触发的按钮。</summary>
    public DialogResult? CancelButton { get; set; }

    /// <summary>是否显示关闭按钮；null 使用全局默认。</summary>
    public bool? ShowCloseButton { get; set; }
}
