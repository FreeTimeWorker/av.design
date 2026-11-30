namespace Av.Slider.Enums;

/// <summary>
/// RangeSlider 中触发变化的 Thumb 标识。
/// <para>见 <c>Av.RangeSlider.md</c> §6 —— 用于 <c>RangeValueChangeEventArgs.Thumb</c> 区分是 Lower 还是 Upper 拖动触发的变化。</para>
/// </summary>
public enum RangeThumb
{
    /// <summary>下界 Thumb（控制 LowerValue）。</summary>
    Lower = 0,

    /// <summary>上界 Thumb（控制 UpperValue）。</summary>
    Upper = 1,
}
