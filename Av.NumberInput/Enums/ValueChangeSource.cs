namespace Av.NumberInput.Enums;

/// <summary>
/// 标识 <see cref="Events.ValueChangedEventArgs.Source"/> 字段的触发源。
/// <para>见 <c>Av.NumberInput.md</c> §20.5 —— 决定事件源是键盘 / 步进按钮 / 滚轮 / 粘贴 / 失焦提交 / Enter 提交 / 解析错误。</para>
/// </summary>
public enum ValueChangeSource
{
    /// <summary>未知来源（兜底值，用于代码赋值等非交互场景）。</summary>
    Unknown = 0,

    /// <summary>键盘输入（数字键 / 方向键 / PageUp/PageDown / Home/End）。</summary>
    Keyboard = 1,

    /// <summary>Stepper Up/Down 按钮点击或 long-press 重复。</summary>
    StepperButton = 2,

    /// <summary>鼠标滚轮在控件上滚动。</summary>
    MouseWheel = 3,

    /// <summary>粘贴板内容被粘贴到 <c>AvTextBox</c>。</summary>
    Paste = 4,

    /// <summary>失焦触发的 <c>TryCommitValue</c> 提交。</summary>
    LostFocusCommit = 5,

    /// <summary>按 Enter 键触发的提交。</summary>
    EnterCommit = 6,

    /// <summary>解析失败（用户输入无法转为有效 double）。</summary>
    ParserError = 7,
}
