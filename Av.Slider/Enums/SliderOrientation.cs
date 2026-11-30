namespace Av.Slider.Enums;

/// <summary>
/// Slider / RangeSlider 的轴向。
/// <para>见 <c>Av.Slider.md</c> §4.9 / <c>Av.RangeSlider.md</c> §4.7 —— 决定 Track 是水平还是垂直。</para>
/// </summary>
public enum SliderOrientation
{
    /// <summary>水平轴。Track 横向延伸，Thumb 沿水平方向移动。默认。</summary>
    Horizontal = 0,

    /// <summary>垂直轴。Track 纵向延伸，Thumb 沿垂直方向移动。</summary>
    Vertical = 1,
}
