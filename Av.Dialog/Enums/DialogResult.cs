namespace Av.Dialog.Enums;

/// <summary>
/// Dialog 关闭结果。
/// </summary>
[System.Flags]
public enum DialogResult
{
    /// <summary>无结果（未响应）</summary>
    None = 0,
    /// <summary>确定</summary>
    OK = 1,
    /// <summary>取消</summary>
    Cancel = 2,
    /// <summary>是</summary>
    Yes = 4,
    /// <summary>否</summary>
    No = 8,
    /// <summary>关闭（点击 X / ESC / 遮罩）</summary>
    Close = 16
}