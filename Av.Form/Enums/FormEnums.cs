namespace Av.Form.Enums;

/// <summary>
/// 响应式断点枚举
/// 基于常见的Web响应式设计断点标准
/// </summary>
public enum ResponsiveBreakpoint
{
    /// <summary>
    /// 超小屏幕 (0px+) - 手机竖屏
    /// </summary>
    XS,

    /// <summary>
    /// 小屏幕 (576px+) - 手机横屏/小平板
    /// </summary>
    SM,

    /// <summary>
    /// 中等屏幕 (768px+) - 平板
    /// </summary>
    MD,

    /// <summary>
    /// 大屏幕 (992px+) - 小屏桌面
    /// </summary>
    LG,

    /// <summary>
    /// 超大屏幕 (1200px+) - 大屏桌面
    /// </summary>
    XL
}
/// <summary>
/// 表单验证结果状态
/// </summary>
public enum FormValidationStatus
{
    /// <summary>
    /// 尚未验证
    /// </summary>
    NotValidated,

    /// <summary>
    /// 验证中
    /// </summary>
    Validating,

    /// <summary>
    /// 验证通过
    /// </summary>
    Valid,

    /// <summary>
    /// 验证失败
    /// </summary>
    Invalid
}

/// <summary>
/// 布局方向枚举
/// </summary>
public enum FormLayoutDirection
{
    /// <summary>
    /// 水平方向
    /// </summary>
    Horizontal,

    /// <summary>
    /// 垂直方向
    /// </summary>
    Vertical
}