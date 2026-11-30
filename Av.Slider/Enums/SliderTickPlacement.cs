namespace Av.Slider.Enums;

/// <summary>
/// Tick（刻度）相对于 Track 的显示位置。
/// <para>见 <c>Av.Slider.md</c> §3.1 / <c>Av.RangeSlider.md</c> §4.5 —— 仅影响 Tick 视觉位置，不影响 Thumb / Value 行为。</para>
/// </summary>
public enum SliderTickPlacement
{
    /// <summary>不显示 Tick。</summary>
    None = 0,

    /// <summary>水平：刻度在线上方；垂直：刻度在线左方。</summary>
    TopLeft = 1,

    /// <summary>水平：刻度在线下方（默认）；垂直：刻度在线右方。</summary>
    BottomRight = 2,

    /// <summary>水平：刻度在线两侧（上下都画）；垂直：刻度在线两侧（左右都画）。</summary>
    Outside = 3,

    /// <summary>刻度从轨道向内延伸（拇指滑过时盖住刻度）。</summary>
    Inside = 4,
}
