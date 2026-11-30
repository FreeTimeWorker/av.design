namespace Av.TextBox.Enums;

/// <summary>
/// AvTextBox 输入类型枚举。
/// </summary>
public enum TextInputType
{
    /// <summary>普通文本（默认，无限制）。</summary>
    Text,
    /// <summary>数字输入，仅接受 0-9、小数点、负号。</summary>
    Number,
    /// <summary>密码输入，字符以掩码显示。</summary>
    Password,
    /// <summary>邮箱输入，失焦时进行简单正则校验。</summary>
    Email
}
