namespace Av.Divider.Enums;

/// <summary>
/// 内容在分割线中的位置。Vertical 方向下语义映射为 Top / Center / Bottom。
/// </summary>
public enum DividerContentPosition
{
    /// <summary>靠左（Vertical 时 = 靠上，短线段在内容之前）</summary>
    Left,

    /// <summary>居中（两侧线段均衡）</summary>
    Center,

    /// <summary>靠右（Vertical 时 = 靠下，短线段在内容之后）</summary>
    Right
}
