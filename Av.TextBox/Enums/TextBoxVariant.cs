namespace Av.TextBox.Enums;

/// <summary>
/// AvTextBox 视觉样式变体。
/// </summary>
public enum TextBoxVariant
{
    /// <summary>描边输入框（默认）：透明背景 + 边框线。</summary>
    Outline,
    /// <summary>填充输入框：浅色背景 + 无边框（下沉式）。</summary>
    Filled,
    /// <summary>下划线输入框：仅底部边框，视觉最轻。</summary>
    Underline
}
