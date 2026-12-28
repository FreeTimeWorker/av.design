using Avalonia.Interactivity;

namespace Av.NumberInput.Events;

/// <summary>
/// <see cref="Controls.AvNumberInput.StepperClick"/> 事件参数，标识 Stepper 按钮的方向、是否 long-press 与累计重复次数。
/// <para>见 <c>Av.NumberInput.md</c> §11.2 —— 单击 <c>IsLongPress=false, RepeatCount=1</c>；按住 500ms 进入 long-press 后每 60ms 触发一次，<c>RepeatCount</c> 累加。</para>
/// </summary>
public sealed class StepperClickEventArgs : RoutedEventArgs
{
    /// <summary>方向（Up 增加 / Down 减少）。</summary>
    public Enums.StepperDirection Direction { get; }

    /// <summary>是否 long-press 触发的重复事件（单击为 <c>false</c>）。</summary>
    public bool IsLongPress { get; }

    /// <summary>本次 long-press 序列内的累计重复次数（单击 = 1）。</summary>
    public int RepeatCount { get; }

    /// <summary>类型化访问器：事件源（<c>AvNumberInput</c> 实例）。</summary>
    public new Controls.AvNumberInput? Source => base.Source as Controls.AvNumberInput;

    /// <summary>
    /// 初始化 <see cref="StepperClickEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源（数字输入控件）。</param>
    /// <param name="direction">步进方向（增加或减少）。</param>
    /// <param name="isLongPress">是否由长按重复触发。</param>
    /// <param name="repeatCount">本次长按序列内的累计重复次数。</param>
    public StepperClickEventArgs(
        RoutedEvent routedEvent,
        Controls.AvNumberInput source,
        Enums.StepperDirection direction,
        bool isLongPress,
        int repeatCount)
        : base(routedEvent, source)
    {
        Direction = direction;
        IsLongPress = isLongPress;
        RepeatCount = repeatCount;
    }
}
