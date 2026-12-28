using Avalonia.Interactivity;

namespace Av.Slider.Events;

/// <summary>
/// <see cref="Controls.AvSlider.ValueChanged"/> 事件参数，携带旧/新数值、触发源与用户主动标志。
/// <para>见 <c>Av.Slider.md</c> §4.1 —— Value 变化时触发，<see cref="ChangeSource"/> 标识来源，
/// <see cref="IsUserInitiated"/> 区分用户主动（拖拽 / 键盘 / 点击轨道）与代码 / 绑定赋值。</para>
/// </summary>
public sealed class SliderValueChangeEventArgs : RoutedEventArgs
{
    /// <summary>旧数值。</summary>
    public double OldValue { get; }

    /// <summary>新数值（已 Clamp + Snap）。</summary>
    public double NewValue { get; }

    /// <summary>
    /// 是否由用户主动触发：<c>true</c> = 拖拽 / 键盘 / 点击轨道；<c>false</c> = 代码或绑定赋值。
    /// <para>等价于 <see cref="ChangeSource"/> != <see cref="Enums.SliderValueChangeSource.Unknown"/>。</para>
    /// </summary>
    public bool IsUserInitiated { get; }

    /// <summary>触发源（键盘 / 指针 / 点击 / Snap / Clamp / 代码赋值）。</summary>
    public Enums.SliderValueChangeSource ChangeSource { get; }

    /// <summary>类型化访问器：事件源（<c>AvSlider</c> 实例）。</summary>
    public Controls.AvSlider? SourceControl => base.Source as Controls.AvSlider;

    /// <summary>
    /// 初始化 <see cref="SliderValueChangeEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源（滑块控件）。</param>
    /// <param name="oldValue">旧数值。</param>
    /// <param name="newValue">新数值（已钳制并吸附）。</param>
    /// <param name="changeSource">触发源。</param>
    /// <param name="isUserInitiated">是否为用户主动触发。</param>
    public SliderValueChangeEventArgs(
        RoutedEvent routedEvent,
        Controls.AvSlider source,
        double oldValue,
        double newValue,
        Enums.SliderValueChangeSource changeSource,
        bool isUserInitiated)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
        ChangeSource = changeSource;
        IsUserInitiated = isUserInitiated;
    }
}
