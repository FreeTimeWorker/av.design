using System;

using Av.Notification.Enums;

namespace Av.Notification.Models;

/// <summary>
/// <c>NotificationService.Show(NotificationOptions)</c> 的参数对象。
/// </summary>
/// <remarks>
/// <b>当前版本未接入 Show 链路</b>的成员：<see cref="Content"/>、<see cref="Closable"/>、
/// <see cref="OnClose"/>、<see cref="OnClick"/>——设置后不产生任何效果（<see cref="Av.Notification.Controls.AvNotification"/>
/// 也没有对应的属性或事件）。需要自定义内容或点击行为时，请直接实例化
/// <see cref="Av.Notification.Controls.AvNotification"/> 自行放置与处理。
/// </remarks>
public class NotificationOptions
{
    /// <summary>【当前未生效】自定义内容。</summary>
    public object? Content { get; set; }

    /// <summary>标题。</summary>
    public string? Title { get; set; }

    /// <summary>正文文本。</summary>
    public string? Message { get; set; }

    /// <summary>类型（语义色）。默认 <see cref="NotificationType.Info"/>。</summary>
    public NotificationType Type { get; set; } = NotificationType.Info;

    /// <summary>出现位置。默认 <see cref="NotificationPlacement.TopRight"/>。</summary>
    public NotificationPlacement Placement { get; set; } = NotificationPlacement.TopRight;

    /// <summary>自动关闭延时（毫秒）。默认 4500；<c>≤ 0</c> 表示不自动关闭，需用户点关闭按钮。</summary>
    public int Duration { get; set; } = 4500;

    /// <summary>是否显示关闭按钮。默认 <c>true</c>。</summary>
    public bool ShowClose { get; set; } = true;

    /// <summary>【当前未生效】是否可关闭。</summary>
    public bool Closable { get; set; } = true;

    /// <summary>【当前未生效】关闭回调。</summary>
    public System.Action? OnClose { get; set; }

    /// <summary>【当前未生效】点击回调。</summary>
    public System.Action? OnClick { get; set; }
}
