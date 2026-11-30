namespace Av.Slider.Enums;

/// <summary>
/// Slider / RangeSlider 的视觉变体。
/// <para>见 <c>Av.Slider.md</c> §3.4 / <c>Av.RangeSlider.md</c> §4.9 —— 决定 Track 与 Thumb 的配色与边框风格。</para>
/// </summary>
public enum SliderVariant
{
    /// <summary>实心填充：已选区段填充实色（默认）。</summary>
    Solid = 0,

    /// <summary>描边：整个轨道为描边样式，已选区段填充半透明。</summary>
    Outline = 1,

    /// <summary>柔色：已选区段填充 10% 透明度的 Primary 色。</summary>
    Soft = 2,
}
