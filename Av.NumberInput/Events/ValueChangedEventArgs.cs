using Avalonia.Interactivity;

namespace Av.NumberInput.Events;

/// <summary>
/// <see cref="Controls.AvNumberInput.ValueChanged"/> / <see cref="Controls.AvNumberInput.ValueCommitted"/>
/// 事件参数，携带旧/新数值、来源与"是否用户主动"标志。
/// <para>见 <c>Av.NumberInput.md</c> §20.5 —— ValueChanged 在值变化时触发，ValueCommitted 在失焦 / Enter 提交时触发。</para>
/// </summary>
public sealed class ValueChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧数值。</summary>
    public double OldValue { get; }

    /// <summary>新数值。</summary>
    public double NewValue { get; }

    /// <summary>触发源（键盘 / Stepper / 滚轮 / 粘贴 / 失焦 / Enter / 解析错误）。</summary>
    public Enums.ValueChangeSource ChangeSource { get; }

    /// <summary>是否为用户主动操作（键盘 / 鼠标 / 粘贴）。<c>false</c> 表示数据绑定或代码触发。</summary>
    public bool IsUserInitiated { get; }

    /// <summary>类型化访问器：事件源（<c>AvNumberInput</c> 实例）。可能为 <c>null</c>，例如手动构造时。</summary>
    public new Controls.AvNumberInput? Source => base.Source as Controls.AvNumberInput;

    /// <summary>
    /// 初始化 <see cref="ValueChangedEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源（数字输入控件）。</param>
    /// <param name="oldValue">旧数值。</param>
    /// <param name="newValue">新数值。</param>
    /// <param name="changeSource">触发源。</param>
    /// <param name="isUserInitiated">是否为用户主动操作。</param>
    public ValueChangedEventArgs(
        RoutedEvent routedEvent,
        Controls.AvNumberInput source,
        double oldValue,
        double newValue,
        Enums.ValueChangeSource changeSource,
        bool isUserInitiated)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
        ChangeSource = changeSource;
        IsUserInitiated = isUserInitiated;
    }
}
