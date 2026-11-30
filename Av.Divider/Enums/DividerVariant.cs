namespace Av.Divider.Enums;

/// <summary>
/// 分割线线型。
/// </summary>
public enum DividerVariant
{
    /// <summary>实线（默认，无虚线数组）</summary>
    Solid,

    /// <summary>虚线（StrokeDashArray = 2,2）</summary>
    Dashed,

    /// <summary>点线（StrokeDashArray = 0.1,2 + Square 线帽）</summary>
    Dotted
}
