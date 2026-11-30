namespace Av.Notification.Enums;

/// <summary>通知在宿主窗口中的出现位置（六方位）。</summary>
public enum NotificationPlacement
{
    /// <summary>右上角（默认）。</summary>
    TopRight,

    /// <summary>左上角。</summary>
    TopLeft,

    /// <summary>右下角。</summary>
    BottomRight,

    /// <summary>左下角。</summary>
    BottomLeft,

    /// <summary>顶部居中。</summary>
    Top,

    /// <summary>底部居中。</summary>
    Bottom,
}

/// <summary>通知类型，决定语义色。对应伪类 <c>:type-*</c>。</summary>
public enum NotificationType
{
    /// <summary>信息（默认）。</summary>
    Info,

    /// <summary>成功。</summary>
    Success,

    /// <summary>警告。</summary>
    Warning,

    /// <summary>错误。</summary>
    Error,
}
