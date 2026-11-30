namespace Av.Toast.Enums;

/// <summary>
/// Toast 关闭原因。
/// </summary>
public enum ToastCloseReason
{
    /// <summary>自动关闭（倒计时结束）</summary>
    Timeout,
    /// <summary>用户点击关闭按钮</summary>
    Click,
    /// <summary>通过 ToastRef.Close() 手动关闭</summary>
    Manual,
    /// <summary>超出 MaxCount 被挤出</summary>
    Overflow,
    /// <summary>ToastService.Clear() 清空</summary>
    Clear
}
