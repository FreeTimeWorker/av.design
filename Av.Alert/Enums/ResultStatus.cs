namespace Av.Alert.Enums;

/// <summary>
/// 结果页状态，决定默认大图标几何与配色。
/// </summary>
public enum ResultStatus
{
    /// <summary>成功（绿色系 Success）</summary>
    Success,

    /// <summary>信息（蓝色系 Primary）</summary>
    Info,

    /// <summary>警告（橙色系 Warning）</summary>
    Warning,

    /// <summary>错误（红色系 Error）</summary>
    Error,

    /// <summary>404 页面不存在（蓝色系 Primary + 放大镜图标）</summary>
    NotFound404,

    /// <summary>500 服务器错误（红色系 Error + 惊叹号圆圈图标）</summary>
    ServerError500
}
