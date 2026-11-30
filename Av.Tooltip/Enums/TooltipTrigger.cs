namespace Av.Tooltip.Enums;

/// <summary>
/// Tooltip 触发模式。
/// </summary>
public enum TooltipTrigger
{
    /// <summary>鼠标悬停触发（默认）</summary>
    Hover,
    /// <summary>键盘聚焦触发（Tab / 点击聚焦后显示）</summary>
    Focus,
    /// <summary>手动控制（通过 IsOpen 附加属性代码触发）</summary>
    Manual
}
