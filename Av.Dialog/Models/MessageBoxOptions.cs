using Av.Dialog.Enums;

namespace Av.Dialog.Models;

/// <summary>
/// 消息对话框配置。
/// </summary>
public class MessageBoxOptions
{
    /// <summary>消息文字。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>消息类型。默认 <see cref="MessageBoxType.Info"/>。</summary>
    public MessageBoxType Type { get; set; } = MessageBoxType.Info;

    /// <summary>按钮组配置。默认 <see cref="MessageBoxButtons.OK"/>。</summary>
    public MessageBoxButtons Buttons { get; set; } = MessageBoxButtons.OK;

    /// <summary>对话框标题；null 使用类型默认标题。</summary>
    public string? Title { get; set; }

    /// <summary>自定义图标，覆盖默认类型图标。</summary>
    public object? Icon { get; set; }

    /// <summary>是否显示图标；null 使用全局默认。</summary>
    public bool? ShowIcon { get; set; }

    /// <summary>尺寸变体；null 使用全局默认。</summary>
    public DialogSize? Size { get; set; }

    /// <summary>点击遮罩是否关闭；null 使用全局默认。</summary>
    public bool? CloseOnMask { get; set; }

    /// <summary>按 ESC 是否关闭；null 使用全局默认。</summary>
    public bool? CloseOnEscape { get; set; }
}
