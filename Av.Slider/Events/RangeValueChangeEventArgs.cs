using Avalonia.Interactivity;

namespace Av.Slider.Events;

/// <summary>
/// <see cref="Controls.AvRangeSlider.RangeChanged"/> / <see cref="Controls.AvRangeSlider.RangeCommitted"/>
/// 事件参数，携带旧/新范围、变化的 Thumb 标识与触发源。
/// <para>见 <c>Av.RangeSlider.md</c> §6.2 / §6.3 —— RangeChanged 在 LowerValue / UpperValue 任一变化时触发，
/// <see cref="ChangedThumb"/> 标识是哪一侧 Thumb 触发的。</para>
/// </summary>
public sealed class RangeValueChangeEventArgs : RoutedEventArgs
{
    /// <summary>旧 LowerValue。</summary>
    public double OldLowerValue { get; }

    /// <summary>新 LowerValue。</summary>
    public double NewLowerValue { get; }

    /// <summary>旧 UpperValue。</summary>
    public double OldUpperValue { get; }

    /// <summary>新 UpperValue。</summary>
    public double NewUpperValue { get; }

    /// <summary>触发本次变化的 Thumb（Lower / Upper）。</summary>
    public Enums.RangeThumb ChangedThumb { get; }

    /// <summary>触发源（键盘 / 拖拽 / 点击 / 滚轮 / 代码赋值 / 提交）。</summary>
    public Enums.SliderValueChangeSource ChangeSource { get; }

    /// <summary>类型化访问器：事件源（<c>AvRangeSlider</c> 实例）。</summary>
    public Controls.AvRangeSlider? SourceControl => base.Source as Controls.AvRangeSlider;

    /// <summary>
    /// 初始化 <see cref="RangeValueChangeEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源（范围滑块控件）。</param>
    /// <param name="oldLower">旧的下限值。</param>
    /// <param name="newLower">新的下限值。</param>
    /// <param name="oldUpper">旧的上限值。</param>
    /// <param name="newUpper">新的上限值。</param>
    /// <param name="changedThumb">触发变化的滑块（下限或上限）。</param>
    /// <param name="changeSource">触发源。</param>
    public RangeValueChangeEventArgs(
        RoutedEvent routedEvent,
        Controls.AvRangeSlider source,
        double oldLower,
        double newLower,
        double oldUpper,
        double newUpper,
        Enums.RangeThumb changedThumb,
        Enums.SliderValueChangeSource changeSource)
        : base(routedEvent, source)
    {
        OldLowerValue = oldLower;
        NewLowerValue = newLower;
        OldUpperValue = oldUpper;
        NewUpperValue = newUpper;
        ChangedThumb = changedThumb;
        ChangeSource = changeSource;
    }
}
