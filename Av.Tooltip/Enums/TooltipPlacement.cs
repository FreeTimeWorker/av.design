namespace Av.Tooltip.Enums;

/// <summary>
/// Tooltip 弹出方位，12 种选择。
/// 命名规则：方向 + 对齐（Top = 垂直居中对齐，TopLeft = 左对齐，TopRight = 右对齐）。
/// </summary>
public enum TooltipPlacement
{
    /// <summary>上方居中</summary>
    Top,
    /// <summary>上方左对齐</summary>
    TopLeft,
    /// <summary>上方右对齐</summary>
    TopRight,
    /// <summary>下方居中</summary>
    Bottom,
    /// <summary>下方左对齐</summary>
    BottomLeft,
    /// <summary>下方右对齐</summary>
    BottomRight,
    /// <summary>右侧居中</summary>
    Right,
    /// <summary>右侧顶部对齐</summary>
    RightTop,
    /// <summary>右侧底部对齐</summary>
    RightBottom,
    /// <summary>左侧居中</summary>
    Left,
    /// <summary>左侧顶部对齐</summary>
    LeftTop,
    /// <summary>左侧底部对齐</summary>
    LeftBottom
}
