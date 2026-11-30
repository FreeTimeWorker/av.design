namespace Av.Dropdown.Enums;

/// <summary>
/// Dropdown 弹出方位，12 种选择。
/// 命名规则：方向 + 对齐（Bottom = 下方居中对齐，BottomLeft = 下方左对齐，BottomRight = 下方右对齐）。
/// </summary>
public enum DropdownPlacement
{
    /// <summary>上方居中</summary>
    Top,
    /// <summary>上方左对齐</summary>
    TopLeft,
    /// <summary>上方右对齐</summary>
    TopRight,
    /// <summary>下方居中（默认）</summary>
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
