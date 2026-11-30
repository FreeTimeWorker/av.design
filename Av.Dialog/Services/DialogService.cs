using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Av.Dialog.Controls;
using Av.Dialog.Enums;
using Av.Dialog.Events;
using Av.Dialog.Models;

namespace Av.Dialog.Services;

/// <summary>
/// DialogService：静态服务类，提供 <c>ShowAsync</c> / <c>ShowMessageAsync</c> / <c>ConfirmAsync</c> / <c>AlertAsync</c> 等异步方法。
/// <para>使用前必须调用 <see cref="Initialize(TopLevel)"/> 初始化。</para>
/// </summary>
public static class DialogService
{
    #region 全局配置

    /// <summary>全局默认尺寸。默认 <see cref="DialogSize.MD"/>。</summary>
    public static DialogSize DefaultSize { get; set; } = DialogSize.MD;

    /// <summary>全局默认点击遮罩关闭。默认 <c>true</c>。</summary>
    public static bool DefaultCloseOnMask { get; set; } = true;

    /// <summary>全局默认 ESC 关闭。默认 <c>true</c>。</summary>
    public static bool DefaultCloseOnEscape { get; set; } = true;

    /// <summary>全局默认显示关闭按钮。默认 <c>true</c>。</summary>
    public static bool DefaultShowCloseButton { get; set; } = true;

    /// <summary>服务是否已初始化。</summary>
    public static bool IsInitialized => _topLevel is not null;

    #endregion

    #region 内部状态

    private static TopLevel? _topLevel;
    private static DialogOverlay? _overlay;
    private static int _idCounter;
    private static readonly List<DialogRef> _activeRefs = new();
    private static bool _overlayAttached;

    #endregion

    #region 初始化

    /// <summary>
    /// 初始化 DialogService，为指定 <see cref="TopLevel"/> 创建遮罩层。
    /// <para>在 App.axaml.cs 或 MainWindow 构造时调用一次。</para>
    /// </summary>
    /// <param name="topLevel">顶层窗口或控件。</param>
    public static void Initialize(TopLevel topLevel)
    {
        if (_topLevel == topLevel) return;

        Destroy();
        _topLevel = topLevel;
        _overlayAttached = false;
        _sizeChangedRegistered = false;

        // 创建 DialogOverlay
        _overlay = new DialogOverlay
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };

        _topLevel.Opened += OnTopLevelOpened;
        _topLevel.LayoutUpdated += OnTopLevelLayoutUpdated;

        if (_topLevel is Window { IsVisible: true })
        {
            AttachOverlayToLayer();
        }
    }

    private static void OnTopLevelOpened(object? sender, EventArgs e)
    {
        AttachOverlayToLayer();
    }

    private static void OnTopLevelLayoutUpdated(object? sender, EventArgs e)
    {
        if (_topLevel is not null)
        {
            EnsureOverlayAttached();
        }
    }

    private static bool _sizeChangedRegistered;

    private static void AttachOverlayToLayer()
    {
        if (_topLevel is null || _overlay is null) return;

        var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
        if (overlayLayer is null)
        {
            // OverlayLayer 还不存在，延迟附加
            Dispatcher.UIThread.Post(() => AttachOverlayToLayer(), DispatcherPriority.Loaded);
            return;
        }

        if (!overlayLayer.Children.Contains(_overlay))
        {
            overlayLayer.Children.Add(_overlay);
            _overlayAttached = true;
        }

        SetupOverlaySizeTracking(overlayLayer);
    }

    private static void EnsureOverlayAttached()
    {
        if (_overlayAttached || _topLevel is null || _overlay is null) return;

        var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
        if (overlayLayer is null) return;

        if (!overlayLayer.Children.Contains(_overlay))
        {
            overlayLayer.Children.Add(_overlay);
            _overlayAttached = true;
        }

        SetupOverlaySizeTracking(overlayLayer);
    }

    private static void SetupOverlaySizeTracking(OverlayLayer overlayLayer)
    {
        if (_overlay is null) return;

        // 立即同步当前尺寸
        var bounds = overlayLayer.Bounds;
        _overlay.Width = bounds.Width;
        _overlay.Height = bounds.Height;

        if (_sizeChangedRegistered) return;
        _sizeChangedRegistered = true;

        // 注册 SizeChanged 事件监听器
        overlayLayer.SizeChanged += (_, _) =>
        {
            if (_overlay is null) return;
            var b = overlayLayer.Bounds;
            _overlay.Width = b.Width;
            _overlay.Height = b.Height;
        };
    }

    #endregion

    #region Show 方法族

    /// <summary>显示自定义内容对话框。</summary>
    /// <param name="content">对话框内容。</param>
    /// <param name="title">对话框标题。</param>
    /// <param name="size">尺寸变体；null 使用全局默认。</param>
    /// <param name="closeOnMask">点击遮罩是否关闭；null 使用全局默认。</param>
    /// <param name="closeOnEscape">按 ESC 是否关闭；null 使用全局默认。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> ShowAsync(object content, string? title = null,
        DialogSize? size = null, bool? closeOnMask = null, bool? closeOnEscape = null)
    {
        return ShowAsync(new DialogOptions
        {
            Content = content,
            Title = title,
            Size = size,
            CloseOnMask = closeOnMask,
            CloseOnEscape = closeOnEscape,
        });
    }

    /// <summary>使用完整配置显示自定义内容对话框。</summary>
    /// <param name="options">对话框配置。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> ShowAsync(DialogOptions options)
    {
        if (!IsInitialized)
        {
            throw new InvalidOperationException(
                "DialogService 未初始化。请先调用 DialogService.Initialize(topLevel)。");
        }

        var dialogRef = new DialogRef(GenerateId());

        Dispatcher.UIThread.Post(() =>
        {
            var dialog = new AvDialog
            {
                DialogId = dialogRef.DialogId,
                Content = options.Content,
                Title = options.Title,
                Size = options.Size ?? DefaultSize,
                CloseOnMask = options.CloseOnMask ?? DefaultCloseOnMask,
                CloseOnEscape = options.CloseOnEscape ?? DefaultCloseOnEscape,
                ShowCloseButton = options.ShowCloseButton ?? DefaultShowCloseButton,
                Buttons = options.Buttons,
                DefaultButton = options.DefaultButton,
                CancelButton = options.CancelButton ?? DialogResult.Cancel,
                IsOpen = true,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };

            ShowDialogInternal(dialog, dialogRef);
        });

        return dialogRef.Task;
    }

    /// <summary>显示消息对话框。</summary>
    /// <param name="message">消息文字。</param>
    /// <param name="type">消息类型。</param>
    /// <param name="buttons">按钮组配置。</param>
    /// <param name="title">对话框标题。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> ShowMessageAsync(string message,
        MessageBoxType type = MessageBoxType.Info,
        MessageBoxButtons buttons = MessageBoxButtons.OK,
        string? title = null)
    {
        return ShowMessageAsync(new MessageBoxOptions
        {
            Message = message,
            Type = type,
            Buttons = buttons,
            Title = title,
        });
    }

    /// <summary>使用完整配置显示消息对话框。</summary>
    /// <param name="options">消息对话框配置。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> ShowMessageAsync(MessageBoxOptions options)
    {
        if (!IsInitialized)
        {
            throw new InvalidOperationException(
                "DialogService 未初始化。请先调用 DialogService.Initialize(topLevel)。");
        }

        var dialogRef = new DialogRef(GenerateId());

        Dispatcher.UIThread.Post(() =>
        {
            var messageBox = new AvMessageBox
            {
                DialogId = dialogRef.DialogId,
                Message = options.Message,
                Type = options.Type,
                MessageBoxButtons = options.Buttons,
                Title = options.Title,
                Icon = options.Icon,
                ShowIcon = options.ShowIcon ?? true,
                Size = options.Size ?? DefaultSize,
                CloseOnMask = options.CloseOnMask ?? DefaultCloseOnMask,
                CloseOnEscape = options.CloseOnEscape ?? DefaultCloseOnEscape,
                IsOpen = true,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };

            ShowDialogInternal(messageBox, dialogRef);
        });

        return dialogRef.Task;
    }

    /// <summary>显示提示对话框（仅确定按钮）。</summary>
    /// <param name="message">消息文字。</param>
    /// <param name="title">对话框标题。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> AlertAsync(string message, string? title = null)
    {
        return ShowMessageAsync(message, MessageBoxType.Info, MessageBoxButtons.OK, title);
    }

    /// <summary>显示确认对话框（是/否按钮），返回是否确认。</summary>
    /// <param name="message">消息文字。</param>
    /// <param name="title">对话框标题。</param>
    /// <returns>用户是否点击了「是」。</returns>
    public static Task<bool> ConfirmAsync(string message, string? title = null)
    {
        return ShowMessageAsync(message, MessageBoxType.Question, MessageBoxButtons.YesNo, title)
            .ContinueWith(t => t.Result == DialogResult.Yes, TaskContinuationOptions.ExecuteSynchronously);
    }

    /// <summary>显示警告对话框。</summary>
    /// <param name="message">消息文字。</param>
    /// <param name="title">对话框标题。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> WarnAsync(string message, string? title = null)
    {
        return ShowMessageAsync(message, MessageBoxType.Warning, MessageBoxButtons.OK, title);
    }

    /// <summary>显示错误对话框。</summary>
    /// <param name="message">消息文字。</param>
    /// <param name="title">对话框标题。</param>
    /// <returns>用户响应结果。</returns>
    public static Task<DialogResult> ErrorAsync(string message, string? title = null)
    {
        return ShowMessageAsync(message, MessageBoxType.Error, MessageBoxButtons.OK, title);
    }

    #endregion

    #region 内部实现

    private static void ShowDialogInternal(AvDialog dialog, DialogRef dialogRef)
    {
        if (_topLevel is null || _overlay is null) return;

        // 确保遮罩层已附加到 OverlayLayer
        EnsureOverlayAttached();

        // 订阅关闭事件
        dialog.Closed += (_, e) =>
        {
            OnDialogClosed(dialog, e, dialogRef);
        };

        // 设置遮罩层当前对话框
        _overlay.AddDialog(dialog);

        _activeRefs.Add(dialogRef);
    }

    private static void OnDialogClosed(AvDialog dialog, DialogClosedEventArgs e, DialogRef dialogRef)
    {
        dialogRef.Complete(e.Result);

        if (_overlay is not null)
        {
            _overlay.RemoveDialog(dialog);
        }

        _activeRefs.Remove(dialogRef);
    }

    #endregion

    #region 全局操作

    /// <summary>关闭所有对话框。</summary>
    public static void Clear()
    {
        if (!IsInitialized) return;

        Dispatcher.UIThread.Post(() =>
        {
            foreach (var dialogRef in _activeRefs.ToArray())
            {
                if (_overlay?.CurrentDialog is not null)
                {
                    _overlay.CurrentDialog.Close(DialogResult.Close, DialogCloseReason.Clear);
                }
            }
        });
    }

    /// <summary>销毁服务（释放遮罩层）。</summary>
    public static void Destroy()
    {
        if (_topLevel is not null)
        {
            _topLevel.Opened -= OnTopLevelOpened;
            _topLevel.LayoutUpdated -= OnTopLevelLayoutUpdated;

            if (_overlay is not null)
            {
                var overlayLayer = OverlayLayer.GetOverlayLayer(_topLevel);
                if (overlayLayer is not null)
                {
                    overlayLayer.Children.Remove(_overlay);
                }
            }

            _activeRefs.Clear();
            _overlayAttached = false;
            _sizeChangedRegistered = false;
            _overlay = null;
            _topLevel = null;
        }
    }

    #endregion

    #region 辅助

    private static string GenerateId()
    {
        return $"dialog_{Interlocked.Increment(ref _idCounter):D6}";
    }

    #endregion
}
