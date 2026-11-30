using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dialog.Controls;
using Av.Dialog.Enums;
using Av.Dialog.Events;
using Av.Dialog.Models;
using Av.Dialog.Services;
using Xunit;

namespace Av.Dialog.Tests;

/// <summary>
/// DialogService 全局配置默认值测试。
/// <para>详细规格：<c>Av.Dialog.md</c> §2.4。</para>
/// </summary>
[Collection("Avalonia")]
public class DialogServiceDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        // 静态全局配置可被其他测试修改，先恢复文档默认值再断言
        DialogService.DefaultSize = DialogSize.MD;
        DialogService.DefaultCloseOnMask = true;
        DialogService.DefaultCloseOnEscape = true;
        DialogService.DefaultShowCloseButton = true;
        DialogService.Destroy();

        Assert.Equal(DialogSize.MD, DialogService.DefaultSize);
        Assert.True(DialogService.DefaultCloseOnMask);
        Assert.True(DialogService.DefaultCloseOnEscape);
        Assert.True(DialogService.DefaultShowCloseButton);
        Assert.False(DialogService.IsInitialized);
    }
}

/// <summary>
/// DialogService 初始化契约测试：未初始化调用抛 InvalidOperationException。
/// </summary>
[Collection("Avalonia")]
public class DialogServiceUninitializedTests
{
    [AvaloniaFact]
    public async Task ShowAsync_Throws_When_Not_Initialized()
    {
        DialogService.Destroy();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DialogService.ShowAsync("content"));
    }

    [AvaloniaFact]
    public async Task ShowMessageAsync_Throws_When_Not_Initialized()
    {
        DialogService.Destroy();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DialogService.ShowMessageAsync("msg"));
    }

    [AvaloniaFact]
    public async Task AlertAsync_Throws_When_Not_Initialized()
    {
        DialogService.Destroy();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DialogService.AlertAsync("msg"));
    }

    [AvaloniaFact]
    public async Task ConfirmAsync_Throws_When_Not_Initialized()
    {
        DialogService.Destroy();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DialogService.ConfirmAsync("msg"));
    }

    [AvaloniaFact]
    public async Task WarnAsync_And_ErrorAsync_Throw_When_Not_Initialized()
    {
        DialogService.Destroy();
        await Assert.ThrowsAsync<InvalidOperationException>(() => DialogService.WarnAsync("msg"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => DialogService.ErrorAsync("msg"));
    }

    [AvaloniaFact]
    public void Clear_Does_Not_Throw_When_Not_Initialized()
    {
        DialogService.Destroy();
        DialogService.Clear(); // 未初始化时 Clear 直接返回
        Assert.False(DialogService.IsInitialized);
    }
}

/// <summary>
/// DialogService 初始化 / 销毁测试。
/// </summary>
[Collection("Avalonia")]
public class DialogServiceInitTests
{
    private static Window CreateWindow()
    {
        var window = new Window();
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    [AvaloniaFact]
    public void Initialize_Sets_IsInitialized()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);
            Assert.True(DialogService.IsInitialized);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Initialize_Same_TopLevel_Is_Idempotent()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);
            DialogService.Initialize(window); // 重复初始化同 TopLevel 应无副作用
            Assert.True(DialogService.IsInitialized);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Destroy_Resets_IsInitialized()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);
            Assert.True(DialogService.IsInitialized);

            DialogService.Destroy();
            Assert.False(DialogService.IsInitialized);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }
}

/// <summary>
/// DialogService 展示行为测试：ShowAsync / ShowMessageAsync / 便捷方法 / Clear / 遮罩 / Esc。
/// </summary>
[Collection("Avalonia")]
public class DialogServiceShowTests
{
    private static Window CreateWindow()
    {
        var window = new Window();
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static AvDialog? FindDialog(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<AvDialog>().FirstOrDefault();
    }

    private static DialogOverlay? FindOverlay(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<DialogOverlay>().FirstOrDefault();
    }

    [AvaloniaFact]
    public void ShowAsync_Creates_Dialog_With_Defaults_And_Returns_Task()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.ShowAsync("内容", "标题");
            Dispatcher.UIThread.RunJobs();

            var dialog = FindDialog(window);
            Assert.NotNull(dialog);
            Assert.True(dialog!.IsOpen);
            Assert.Equal("内容", dialog.Content);
            Assert.Equal("标题", dialog.Title);
            // 静态 _idCounter 跨测试共享且不重置，只断言 ID 前缀与格式
            Assert.NotNull(dialog.DialogId);
            Assert.StartsWith("dialog_", dialog.DialogId);
            Assert.Equal(DialogSize.MD, dialog.Size);
            Assert.True(dialog.CloseOnMask);
            Assert.True(dialog.CloseOnEscape);
            Assert.True(dialog.ShowCloseButton);
            Assert.Equal(DialogResult.Cancel, dialog.CancelButton);

            Assert.NotNull(task);
            Assert.False(task.IsCompleted); // 用户未响应前不应完成
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Options_Override_Defaults()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            DialogService.ShowAsync(new DialogOptions
            {
                Content = "内容",
                Title = "标题",
                Size = DialogSize.LG,
                CloseOnMask = false,
                CloseOnEscape = false,
                ShowCloseButton = false,
                Buttons = new List<DialogButton> { new("自定义", DialogResult.OK, true) },
                DefaultButton = DialogResult.OK,
                CancelButton = DialogResult.No,
            });
            Dispatcher.UIThread.RunJobs();

            var dialog = FindDialog(window);
            Assert.NotNull(dialog);
            Assert.Equal(DialogSize.LG, dialog!.Size);
            Assert.False(dialog.CloseOnMask);
            Assert.False(dialog.CloseOnEscape);
            Assert.False(dialog.ShowCloseButton);
            Assert.Equal(DialogResult.OK, dialog.DefaultButton);
            Assert.Equal(DialogResult.No, dialog.CancelButton);
            Assert.NotNull(dialog.Buttons);
            Assert.Equal("自定义", dialog.Buttons![0].Text);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowMessageAsync_Creates_AvMessageBox()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            DialogService.ShowMessageAsync("消息", MessageBoxType.Warning, MessageBoxButtons.OKCancel, "标题");
            Dispatcher.UIThread.RunJobs();

            var box = window.GetVisualDescendants().OfType<AvMessageBox>().FirstOrDefault();
            Assert.NotNull(box);
            Assert.Equal("消息", box!.Message);
            Assert.Equal(MessageBoxType.Warning, box.Type);
            Assert.Equal(MessageBoxButtons.OKCancel, box.MessageBoxButtons);
            Assert.Equal("标题", box.Title);
            Assert.True(box.IsOpen);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AlertAsync_Created_MessageBox_Closes_With_Ok_On_Enter()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.AlertAsync("提示文字");
            Dispatcher.UIThread.RunJobs();

            var box = window.GetVisualDescendants().OfType<AvMessageBox>().First();
            Assert.Equal(MessageBoxType.Info, box.Type);
            Assert.Equal(MessageBoxButtons.OK, box.MessageBoxButtons);

            // OK 按钮组 DefaultButton=OK，回车触发确定
            box.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Source = box,
                Key = Key.Enter,
            });
            Dispatcher.UIThread.RunJobs();

            Assert.True(task.IsCompleted);
            Assert.Equal(DialogResult.OK, task.Result);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ConfirmAsync_Returns_False_On_Escape_Cancel()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.ConfirmAsync("确定删除？", "确认");
            Dispatcher.UIThread.RunJobs();

            var box = window.GetVisualDescendants().OfType<AvMessageBox>().First();
            box.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Source = box,
                Key = Key.Escape,
            });
            Dispatcher.UIThread.RunJobs();

            Assert.True(task.IsCompleted);
            Assert.False(task.Result);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ConfirmAsync_Returns_True_On_Yes_Enter()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.ConfirmAsync("确定删除？", "确认");
            Dispatcher.UIThread.RunJobs();

            var box = window.GetVisualDescendants().OfType<AvMessageBox>().First();
            // YesNo 组 DefaultButton=Yes，回车返回 true
            box.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Source = box,
                Key = Key.Enter,
            });
            Dispatcher.UIThread.RunJobs();

            Assert.True(task.IsCompleted);
            Assert.True(task.Result);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Esc_On_Dialog_Completes_Task_With_Cancel()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var dialog = FindDialog(window)!;
            dialog.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Source = dialog,
                Key = Key.Escape,
            });
            Dispatcher.UIThread.RunJobs();

            Assert.True(task.IsCompleted);
            Assert.Equal(DialogResult.Cancel, task.Result);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clear_Closes_Dialog_With_Clear_Reason_And_Completes_Task()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var dialog = FindDialog(window)!;
            DialogClosedEventArgs? closed = null;
            dialog.Closed += (_, e) => closed = e;

            DialogService.Clear();
            Dispatcher.UIThread.RunJobs();

            Assert.False(dialog.IsOpen);
            Assert.NotNull(closed);
            Assert.Equal(DialogResult.Close, closed!.Result);
            Assert.Equal(DialogCloseReason.Clear, closed.CloseReason);
            Assert.True(task.IsCompleted);
            Assert.Equal(DialogResult.Close, task.Result);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Mask_Press_Closes_Dialog_With_Mask_Reason()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            var task = DialogService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var overlay = FindOverlay(window)!;
            var dialog = FindDialog(window)!;
            DialogClosedEventArgs? closed = null;
            dialog.Closed += (_, e) => closed = e;

            // DialogOverlay 构造时 Children[0] 为 PART_Mask（Border）
            var mask = Assert.IsType<Border>(overlay.Children[0]);
            var pointer = new Pointer(1, PointerType.Mouse, isPrimary: true);
            mask.RaiseEvent(new PointerPressedEventArgs(
                mask, pointer, window,
                new Point(5, 5), 0,
                new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonPressed),
                KeyModifiers.None, 1));
            Dispatcher.UIThread.RunJobs();

            Assert.False(dialog.IsOpen);
            Assert.NotNull(closed);
            Assert.Equal(DialogResult.Cancel, closed!.Result);
            Assert.Equal(DialogCloseReason.Mask, closed.CloseReason);
            Assert.True(task.IsCompleted);
            Assert.Equal(DialogResult.Cancel, task.Result);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ShowAsync_Honors_Global_Defaults_When_Options_Null()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);

            DialogService.DefaultSize = DialogSize.SM;
            DialogService.DefaultCloseOnMask = false;
            DialogService.ShowAsync("内容");
            Dispatcher.UIThread.RunJobs();

            var dialog = FindDialog(window)!;
            Assert.Equal(DialogSize.SM, dialog.Size);
            Assert.False(dialog.CloseOnMask);
        }
        finally
        {
            // 还原全局默认，避免污染其他测试
            DialogService.DefaultSize = DialogSize.MD;
            DialogService.DefaultCloseOnMask = true;
            DialogService.Destroy();
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Clear_After_Destroy_Is_Safe()
    {
        var window = CreateWindow();
        try
        {
            DialogService.Destroy();
            DialogService.Initialize(window);
            DialogService.Destroy();

            DialogService.Clear(); // 不应抛异常
            Assert.False(DialogService.IsInitialized);
        }
        finally
        {
            DialogService.Destroy();
            window.Close();
        }
    }
}
