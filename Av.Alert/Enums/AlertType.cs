namespace Av.Alert.Enums;

/// <summary>
/// 提示条类型，决定成套配色（背景/边框/图标/左强调条）与默认图标几何。
/// </summary>
public enum AlertType
{
    /// <summary>信息（蓝色系，主色 Primary）</summary>
    Info,

    /// <summary>成功（绿色系 Success）</summary>
    Success,

    /// <summary>警告（橙色系 Warning）</summary>
    Warning,

    /// <summary>错误（红色系 Error）</summary>
    Error
}
