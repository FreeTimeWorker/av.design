namespace Av.Slider.Enums;

/// <summary>
/// 标识 <c>SliderValueCommitEventArgs.Source</c> / <c>RangeValueCommitEventArgs.Source</c> 字段的触发源。
/// <para>见 <c>Av.Slider.md</c> §6.3 / <c>Av.RangeSlider.md</c> §6.3 —— 决定事件源是拖拽结束 / 失焦 / Enter / Escape。</para>
/// </summary>
public enum SliderValueCommitSource
{
    /// <summary>未知来源（兜底值）。</summary>
    Unknown = 0,

    /// <summary>拖拽 Thumb 释放（PointerRelease）。</summary>
    DragCompleted = 1,

    /// <summary>控件失焦。</summary>
    LostFocus = 2,

    /// <summary>按 Enter 键（与失焦共同触发时以 DragCompleted 优先）。</summary>
    Enter = 3,

    /// <summary>按 Escape 键（值回滚到 CommittedValue）。</summary>
    Escape = 4,
}
