namespace Av.Steps.Enums;

/// <summary>
/// 步骤条视觉变体。
/// </summary>
public enum StepsVariant
{
    /// <summary>默认：圆圈 + 序号/图标 + 直线连线</summary>
    Default,

    /// <summary>导航：箭头形分段（参考 Ant Design Steps Navigation），整段可点击</summary>
    Navigation,

    /// <summary>圆点：小圆点代替圆圈，不显示序号/图标</summary>
    Dot
}
