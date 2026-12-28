using Avalonia.Input;
using Avalonia.Interactivity;

namespace Av.Card.Controls;

/// <summary>
/// AvCard 路由事件（文档 §4）与折叠交互入口（§8.1 / §8.2 / §9）。
/// </summary>
public partial class AvCard
{
    #region Routed Events（§4，2 个）

    /// <summary>卡片进入折叠态后触发（IsCollapsed 由 false → true，且 IsCollapsible = true）。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> CollapsedEvent =
        RoutedEvent.Register<AvCard, RoutedEventArgs>(nameof(Collapsed), RoutingStrategies.Bubble);

    /// <summary>卡片进入展开态后触发（IsCollapsed 由 true → false）。Bubble。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ExpandedEvent =
        RoutedEvent.Register<AvCard, RoutedEventArgs>(nameof(Expanded), RoutingStrategies.Bubble);

    /// <summary>
    /// 卡片进入折叠态后触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? Collapsed
    {
        add => AddHandler(CollapsedEvent, value);
        remove => RemoveHandler(CollapsedEvent, value);
    }

    /// <summary>
    /// 卡片进入展开态后触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? Expanded
    {
        add => AddHandler(ExpandedEvent, value);
        remove => RemoveHandler(ExpandedEvent, value);
    }

    #endregion

    #region 折叠交互（§8.1 / §8.2 / §9）

    /// <summary>
    /// 折叠/展开切换统一入口（§8.2）：用户点击头部、键盘 Enter/Space 均走此；
    /// 非可折叠时点击无任何效果（IsCollapsed 不变、事件不触发）。
    /// 实际状态翻转与事件/动画由 IsCollapsed 属性变更回调完成（§8.4 时序）。
    /// </summary>
    private void ToggleCollapse()
    {
        if (!IsCollapsible)
        {
            return; // §8.2：IsCollapsible = false 时点击头部无任何效果
        }

        IsCollapsed = !IsCollapsed;
    }

    /// <summary>
    /// 折叠点击区（PART_HeaderClickArea，覆盖头部行 Col 0 + Col 1）PointerReleased。
    /// PART_Extra（Col 2）不在点击区内，点击 Extra 内按钮不会误触折叠（§8.1 / §16 Q3）。
    /// </summary>
    private void OnClickAreaPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!IsCollapsible)
        {
            return;
        }

        if (e.InitialPressMouseButton == MouseButton.Left)
        {
            ToggleCollapse();
        }
    }

    /// <summary>
    /// 头部键盘交互（§9）：头部聚焦时 Enter / Space 切换折叠，焦点停留在头部不转移。
    /// </summary>
    private void OnHeaderKeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsCollapsible)
        {
            return;
        }

        if (e.Key == Key.Enter || e.Key == Key.Space)
        {
            e.Handled = true;
            ToggleCollapse();
        }
    }

    #endregion
}
