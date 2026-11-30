using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace Av.Marker.Controls;

/// <summary>
/// AvTag 路由事件（§4.1）：Closed。
/// </summary>
public partial class AvTag
{
    #region Routed Event

    /// <summary>
    /// 关闭路由事件（Bubble，不携带额外数据，<see cref="RoutedEventArgs"/>）。
    /// 触发时机：IsClosable = true 时点击关闭按钮，或键盘聚焦关闭按钮后按 Enter / Space（原生 Button 保证）。
    /// 触发后行为（§4.1）：① 触发事件；② 若业务方设 e.Handled = true → 不做自动移除；
    /// ③ 否则尝试从逻辑父级自动移除；④ 移除失败 → 兜底 IsVisible = false。
    /// </summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClosedEvent =
        RoutedEvent.Register<RoutedEventArgs>("Closed", RoutingStrategies.Bubble, typeof(AvTag));

    /// <summary>关闭事件（Bubble）。</summary>
    public event EventHandler<RoutedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    #endregion

    #region 关闭按钮交互（§4.1 / §14.1）

    /// <summary>
    /// 关闭按钮 Click 处理（鼠标/触摸点击、键盘 Enter/Space 均由原生 Button 汇聚到此）：
    /// 触发 Closed 事件后按 §4.1 顺序处理自动移除。
    /// </summary>
    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        // ① 触发 Closed（Bubble）
        var args = new RoutedEventArgs(ClosedEvent, this);
        RaiseEvent(args);

        // ② Handled → 业务自行管理生命周期
        if (args.Handled) return;

        // ③ 尝试从逻辑父级自动移除（Avalonia 12 已移除 Control.DetachFromLogicalParent，按父级类型分派）
        var logicalParent = ((Avalonia.LogicalTree.ILogical)this).LogicalParent;
        if (logicalParent is Panel panel)
        {
            // StackPanel / Grid / ItemsPresenter（ItemsControl 容器）等
            panel.Children.Remove(this);
            return;
        }
        if (logicalParent is ContentControl contentControl && ReferenceEquals(contentControl.Content, this))
        {
            contentControl.Content = null;
            return;
        }
        if (logicalParent is ContentPresenter contentPresenter && ReferenceEquals(contentPresenter.Content, this))
        {
            contentPresenter.Content = null;
            return;
        }

        // ④ 移除失败（窗口/页面直接子级等无逻辑父场景）→ 兜底隐藏
        IsVisible = false;
    }

    #endregion
}
