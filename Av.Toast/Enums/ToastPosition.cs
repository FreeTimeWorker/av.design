namespace Av.Toast.Enums;

/// <summary>
/// Toast 弹出位置，6 种选择。
/// 命名规则：垂直位置 + 水平对齐（Top = 顶部居中，TopLeft = 顶部左对齐，TopRight = 顶部右对齐）。
/// </summary>
public enum ToastPosition
{
    /// <summary>顶部居中</summary>
    Top,
    /// <summary>顶部左对齐</summary>
    TopLeft,
    /// <summary>顶部右对齐</summary>
    TopRight,
    /// <summary>底部居中</summary>
    Bottom,
    /// <summary>底部左对齐</summary>
    BottomLeft,
    /// <summary>底部右对齐</summary>
    BottomRight
}
