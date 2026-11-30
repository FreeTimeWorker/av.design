namespace Av.Drawer.Services;

/// <summary>
/// DrawerRef：抽屉引用，用于手动关闭。
/// </summary>
public class DrawerRef
{
    private readonly TaskCompletionSource _tcs = new();

    /// <summary>抽屉唯一标识。</summary>
    public string DrawerId { get; }

    /// <summary>等待抽屉关闭。</summary>
    public Task Task => _tcs.Task;

    internal DrawerRef(string drawerId)
    {
        DrawerId = drawerId;
    }

    /// <summary>手动关闭抽屉。</summary>
    public void Close()
    {
        _tcs.TrySetResult();
    }

    /// <summary>标记抽屉已关闭（由 DrawerService 内部调用）。</summary>
    internal void Complete()
    {
        _tcs.TrySetResult();
    }
}
