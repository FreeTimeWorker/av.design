namespace Av.Dialog.Enums;

/// <summary>
/// MessageBox 消息类型，决定图标与颜色方案。
/// </summary>
public enum MessageBoxType
{
    /// <summary>信息提示（蓝色图标）</summary>
    Info,
    /// <summary>警告提示（橙色图标）</summary>
    Warning,
    /// <summary>错误提示（红色图标）</summary>
    Error,
    /// <summary>询问确认（蓝色问号图标）</summary>
    Question
}