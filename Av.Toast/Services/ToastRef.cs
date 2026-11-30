using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;

namespace Av.Toast.Services;

/// <summary>
/// ToastRef：Toast 实例引用，用于后续控制。
/// </summary>
public class ToastRef
{
    private readonly TaskCompletionSource<ToastCloseReason> _tcs = new();
    private readonly AvToastItem _item;

    /// <summary>唯一标识。</summary>
    public string Id { get; }

    /// <summary>消息类型。</summary>
    public ToastType Type { get; }

    /// <summary>是否已关闭。</summary>
    public bool IsClosed { get; private set; }

    internal ToastRef(AvToastItem item)
    {
        _item = item;
        Id = item.ToastId ?? Guid.NewGuid().ToString("N")[..8];
        Type = item.Type;

        item.Closed += OnItemClosed;
    }

    /// <summary>手动关闭。</summary>
    public void Close(ToastCloseReason reason = ToastCloseReason.Manual)
    {
        if (IsClosed) return;

        Dispatcher.UIThread.Post(() =>
        {
            _item.Close(reason);
        });
    }

    /// <summary>等待 Toast 关闭（自动/手动均可）。</summary>
    public Task<ToastCloseReason> OnClose => _tcs.Task;

    private void OnItemClosed(object? sender, Events.ToastClosedEventArgs e)
    {
        IsClosed = true;
        _item.Closed -= OnItemClosed;
        _tcs.TrySetResult(e.ClosedBy);
    }
}
