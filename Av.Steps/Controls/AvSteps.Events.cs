using System;
using Avalonia.Interactivity;
using Av.Steps.Events;

namespace Av.Steps.Controls;

/// <summary>
/// AvSteps 路由事件（§5）：StepClicked / CurrentChanged。
/// </summary>
public partial class AvSteps
{
    #region Routed Events

    /// <summary>
    /// 用户点击某一步（仅 IsClickable = true 且该步未禁用时触发）。
    /// 触发后按序执行：更新 Current → 调用 StepCommand。
    /// </summary>
    public static readonly RoutedEvent<StepClickedEventArgs> StepClickedEvent =
        RoutedEvent.Register<AvSteps, StepClickedEventArgs>(nameof(StepClicked), RoutingStrategies.Bubble);

    /// <summary>Current 变化后触发（来源：用户点击跳转或代码赋值）。</summary>
    public static readonly RoutedEvent<CurrentChangedEventArgs> CurrentChangedEvent =
        RoutedEvent.Register<AvSteps, CurrentChangedEventArgs>(nameof(CurrentChanged), RoutingStrategies.Bubble);

    /// <summary>
    /// 用户点击某一步（仅 <see cref="IsClickable"/> 为 <c>true</c> 且该步未禁用时触发）的冒泡路由事件。
    /// </summary>
    public event EventHandler<StepClickedEventArgs>? StepClicked
    {
        add => AddHandler(StepClickedEvent, value);
        remove => RemoveHandler(StepClickedEvent, value);
    }

    /// <summary>
    /// <see cref="Current"/> 变化后触发的冒泡路由事件（来源：用户点击跳转或代码赋值）。
    /// </summary>
    public event EventHandler<CurrentChangedEventArgs>? CurrentChanged
    {
        add => AddHandler(CurrentChangedEvent, value);
        remove => RemoveHandler(CurrentChangedEvent, value);
    }

    #endregion

    #region 条目点击（AvStepItem.ItemClickedEvent 冒泡至此，§5 / §8.3）

    /// <summary>
    /// 处理条目点击：按文档 §5 事件流顺序执行
    /// ① 触发 StepClicked（Index/Item/Data）→ ② 更新 Current → ③ 调用 StepCommand（参数 = 该步 StepItem）。
    /// </summary>
    private void OnStepItemClicked(object? sender, StepClickedEventArgs e)
    {
        var index = e.Index;
        if (index < 0 || index >= _effectiveSteps.Count) return;

        var step = _effectiveSteps[index];
        // 防御：禁用步不触发（条目侧已拦截，此处兜底）
        if (step.IsDisabled) return;

        // ① StepClicked（Bubble）
        RaiseEvent(new StepClickedEventArgs(StepClickedEvent, this, index, step, step.Data));

        // ② 更新 Current（由 Current 属性联动完成状态重算 + CurrentChanged）
        Current = index;

        // ③ StepCommand（参数为被点击步的 StepItem；null 时不调用）
        StepCommand?.Execute(step);
    }

    #endregion
}
