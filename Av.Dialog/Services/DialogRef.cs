using Av.Dialog.Enums;

namespace Av.Dialog.Services;

/// <summary>
/// DialogRef：对话框引用，用于手动关闭或等待结果。
/// </summary>
public class DialogRef
{
    private readonly TaskCompletionSource<DialogResult> _tcs = new();

    /// <summary>对话框唯一标识。</summary>
    public string DialogId { get; }

    /// <summary>等待用户响应，返回 <see cref="DialogResult"/>。</summary>
    public Task<DialogResult> Task => _tcs.Task;

    internal DialogRef(string dialogId)
    {
        DialogId = dialogId;
    }

    /// <summary>手动关闭对话框并返回指定结果。</summary>
    /// <param name="result">关闭结果。</param>
    public void Close(DialogResult result = DialogResult.Close)
    {
        _tcs.TrySetResult(result);
    }

    /// <summary>标记对话框已关闭（由 DialogService 内部调用）。</summary>
    internal void Complete(DialogResult result)
    {
        _tcs.TrySetResult(result);
    }
}
