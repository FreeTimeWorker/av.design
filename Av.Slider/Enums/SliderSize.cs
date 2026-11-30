namespace Av.Slider.Enums;

/// <summary>
/// Slider / RangeSlider 的尺寸变体（3 级）。
/// <para>见 <c>Av.Slider.md</c> §3.3 / <c>Av.RangeSlider.md</c> §4.8 —— 决定 Track 高度、Thumb 尺寸、字体大小、Tick 间距。</para>
/// </summary>
public enum SliderSize
{
    /// <summary>小（Thumb 直径 14px；轨道高度 3px；Tick 长度 6px）。</summary>
    SM = 0,

    /// <summary>中（Thumb 直径 18px；轨道高度 4px；Tick 长度 8px）。默认。</summary>
    MD = 1,

    /// <summary>大（Thumb 直径 22px；轨道高度 6px；Tick 长度 10px）。</summary>
    LG = 2,
}
