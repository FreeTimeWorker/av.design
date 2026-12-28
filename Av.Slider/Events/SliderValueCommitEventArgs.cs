using Avalonia.Interactivity;

namespace Av.Slider.Events;

/// <summary>
/// <see cref="Controls.AvSlider.ValueCommitted"/> 事件参数，携带最终值与触发源。
/// <para>见 <c>Av.Slider.md</c> §6.3 —— 拖拽结束 / 失焦 / Enter / Escape 时触发。</para>
/// </summary>
public sealed class SliderValueCommitEventArgs : RoutedEventArgs
{
    /// <summary>提交后的最终值（Escape 提交时为回滚后的 CommittedValue）。</summary>
    public double Value { get; }

    /// <summary>提交源（拖拽结束 / 失焦 / Enter / Escape）。</summary>
    public Enums.SliderValueCommitSource CommitSource { get; }

    /// <summary>是否用户主动提交（<c>true</c>）；<c>Escape</c> 也算用户主动操作。</summary>
    public bool IsUserInitiated { get; }

    /// <summary>类型化访问器：事件源（<c>AvSlider</c> 实例）。</summary>
    public Controls.AvSlider? SourceControl => base.Source as Controls.AvSlider;

    /// <summary>
    /// 初始化 <see cref="SliderValueCommitEventArgs"/> 实例。
    /// </summary>
    /// <param name="routedEvent">触发的路由事件。</param>
    /// <param name="source">事件源（滑块控件）。</param>
    /// <param name="value">提交后的最终值。</param>
    /// <param name="commitSource">提交源。</param>
    /// <param name="isUserInitiated">是否为用户主动提交。</param>
    public SliderValueCommitEventArgs(
        RoutedEvent routedEvent,
        Controls.AvSlider source,
        double value,
        Enums.SliderValueCommitSource commitSource,
        bool isUserInitiated)
        : base(routedEvent, source)
    {
        Value = value;
        CommitSource = commitSource;
        IsUserInitiated = isUserInitiated;
    }
}
