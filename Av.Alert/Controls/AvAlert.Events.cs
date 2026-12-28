using System;
using Avalonia.Interactivity;

namespace Av.Alert.Controls;

/// <summary>
/// AvAlert 路由事件（§4）：Closed。
/// </summary>
public partial class AvAlert
{
    /// <summary>
    /// 关闭后触发（点击关闭按钮 / 调用 <c>Close()</c> 均触发，Bubble 路由）。
    /// 父级可订阅以感知关闭（如隐藏宿主区块、恢复可再次提示的状态）。
    /// <para>注意：外部直接设置 <c>IsVisible = false</c> 不触发本事件（显隐由宿主控制，事件只表达「用户关闭意图」）。</para>
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClosedEvent =
        RoutedEvent.Register<AvAlert, RoutedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <summary>
    /// 关闭后触发的冒泡路由事件（点击关闭按钮或调用 <c>Close()</c>）；外部直接设置 <c>IsVisible = false</c> 不触发。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }
}
