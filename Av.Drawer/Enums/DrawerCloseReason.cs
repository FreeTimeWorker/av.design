namespace Av.Drawer.Enums;

/// <summary>
/// Drawer 关闭原因。
/// </summary>
public enum DrawerCloseReason
{
    /// <summary>用户点击关闭按钮</summary>
    CloseButton,
    /// <summary>用户点击遮罩</summary>
    Mask,
    /// <summary>用户按 ESC</summary>
    Escape,
    /// <summary>通过 DrawerRef.Close() 手动关闭</summary>
    Manual,
    /// <summary>DrawerService.Clear() 清空</summary>
    Clear
}
