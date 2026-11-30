using System.Windows.Input;
using Av.Dialog.Enums;

namespace Av.Dialog.Models;

/// <summary>
/// Dialog 按钮配置。
/// </summary>
public class DialogButton
{
    /// <summary>按钮文本。</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>点击后返回的结果。</summary>
    public DialogResult Result { get; set; }

    /// <summary>是否为主按钮（高亮显示）。</summary>
    public bool IsPrimary { get; set; }

    /// <summary>点击时执行的命令（可选）。</summary>
    public ICommand? Command { get; set; }

    /// <summary>命令参数。</summary>
    public object? CommandParameter { get; set; }

    public DialogButton() { }

    public DialogButton(string text, DialogResult result, bool isPrimary = false)
    {
        Text = text;
        Result = result;
        IsPrimary = isPrimary;
    }
}
