using Avalonia.Interactivity;
using Av.Steps.Models;

namespace Av.Steps.Events;

/// <summary>
/// 步骤点击事件数据（<c>AvSteps.StepClicked</c>，Bubble 路由）。
/// </summary>
public class StepClickedEventArgs : RoutedEventArgs
{
    /// <summary>被点击步的索引（0 基）。</summary>
    public int Index { get; }

    /// <summary>被点击步的推导后数据（EffectiveSteps 中的 StepItem）。</summary>
    public StepItem? Item { get; }

    /// <summary>ItemsSource 模式下对应的原始业务对象（等价 <c>Item.Data</c>）。</summary>
    public object? Data { get; }

    /// <summary>
    /// 构造点击事件数据。
    /// </summary>
    /// <param name="routedEvent">路由事件。</param>
    /// <param name="sender">事件源。</param>
    /// <param name="index">被点击步索引（0 基）。</param>
    /// <param name="item">被点击步的推导后数据；由 AvStepItem 冒泡内部点击时可为 null（父级 AvSteps 补全）。</param>
    /// <param name="data">ItemsSource 模式下的原始业务对象。</param>
    public StepClickedEventArgs(RoutedEvent routedEvent, object? sender, int index, StepItem? item = null, object? data = null)
        : base(routedEvent, sender)
    {
        Index = index;
        Item = item;
        Data = data;
    }
}
