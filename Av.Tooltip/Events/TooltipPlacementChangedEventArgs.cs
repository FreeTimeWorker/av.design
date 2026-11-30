using Avalonia.Interactivity;
using Av.Tooltip.Enums;

namespace Av.Tooltip.Events;

/// <summary>
/// <see cref="Av.Tooltip.Controls.AvTooltipPopup.PlacementChanged"/> 路由事件数据，
/// 携带旧/新实际弹出方位。
/// </summary>
public class TooltipPlacementChangedEventArgs : RoutedEventArgs
{
    /// <summary>之前的实际方位。</summary>
    public TooltipPlacement OldPlacement { get; }

    /// <summary>当前的实际方位。</summary>
    public TooltipPlacement NewPlacement { get; }

    /// <summary>
    /// 初始化 <see cref="TooltipPlacementChangedEventArgs"/> 实例。
    /// </summary>
    public TooltipPlacementChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        TooltipPlacement oldPlacement,
        TooltipPlacement newPlacement)
        : base(routedEvent, source)
    {
        OldPlacement = oldPlacement;
        NewPlacement = newPlacement;
    }
}
