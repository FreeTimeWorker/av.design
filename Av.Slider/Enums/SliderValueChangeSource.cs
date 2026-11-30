namespace Av.Slider.Enums;

/// <summary>
/// 标识 <c>SliderValueChangeEventArgs.Source</c> / <c>RangeValueChangeEventArgs.Source</c> 字段的触发源。
/// <para>见 <c>Av.Slider.md</c> §4.1 / <c>Av.RangeSlider.md</c> §6.2 —— 决定事件源是键盘 / 指针 / 点击 / 代码赋值。</para>
/// </summary>
public enum SliderValueChangeSource
{
    /// <summary>代码 / 绑定赋值（非用户主动）。</summary>
    Unknown = 0,

    /// <summary>鼠标 / 触摸拖拽。</summary>
    Pointer = 1,

    /// <summary>键盘输入（方向键 / PageUp/PageDown / Home/End）。</summary>
    Keyboard = 2,

    /// <summary>点击轨道空白处直接跳转。</summary>
    TrackClick = 3,

    /// <summary>IsSnapToTick 对齐后的二次修正（OldValue != NewValue）。</summary>
    Snap = 4,

    /// <summary>Min/Max 夹紧后的二次修正。</summary>
    Clamp = 5,
}
