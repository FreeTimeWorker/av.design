namespace Av.Dialog.Enums;

/// <summary>
/// Dialog 关闭原因。
/// </summary>
public enum DialogCloseReason
{
    /// <summary>用户点击按钮</summary>
    Button,
    /// <summary>用户点击关闭按钮</summary>
    CloseButton,
    /// <summary>用户点击遮罩</summary>
    Mask,
    /// <summary>用户按 ESC</summary>
    Escape,
    /// <summary>通过 DialogRef.Close() 手动关闭</summary>
    Manual,
    /// <summary>DialogService.Clear() 清空</summary>
    Clear
}