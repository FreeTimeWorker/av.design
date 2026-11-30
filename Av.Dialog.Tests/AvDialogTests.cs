using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Dialog.Controls;
using Av.Dialog.Enums;
using Av.Dialog.Events;
using Av.Dialog.Models;
using Xunit;

namespace Av.Dialog.Tests;

/// <summary>
/// AvDialog 属性默认值测试。
/// <para>详细规格：<c>Av.Dialog.md</c> §2.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDialogDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var dialog = new AvDialog();

        Assert.Null(dialog.Title);
        Assert.True(dialog.ShowCloseButton);
        Assert.True(dialog.CloseOnMask);
        Assert.True(dialog.CloseOnEscape);
        Assert.Equal(DialogSize.MD, dialog.Size);
        Assert.Null(dialog.Buttons);
        Assert.Null(dialog.DefaultButton);
        Assert.Equal(DialogResult.Cancel, dialog.CancelButton);
        Assert.False(dialog.IsOpen);
        Assert.Null(dialog.DialogId);
        Assert.False(dialog.HasTitle);
        Assert.False(dialog.HasButtons);
    }

    [AvaloniaFact]
    public void Constructor_Sets_Focusable_And_Not_TabStop()
    {
        var dialog = new AvDialog();
        Assert.True(dialog.Focusable);
        Assert.False(dialog.IsTabStop);
    }
}

/// <summary>
/// AvDialog Direct 派生属性（HasTitle / HasButtons）测试。
/// <para>详细规格：<c>Av.Dialog.md</c> §2.1 —— HasTitle = Title 不为空；HasButtons = Buttons 有元素。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDialogDerivedPropertyTests
{
    [AvaloniaFact]
    public void HasTitle_True_When_Title_Set()
    {
        var dialog = new AvDialog { Title = "标题" };
        Assert.True(dialog.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_False_When_Title_Null()
    {
        var dialog = new AvDialog();
        Assert.False(dialog.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_False_When_Title_EmptyString()
    {
        // 代码按 IsNullOrEmpty 判定（AvDialog.cs UpdatePseudoClasses）
        var dialog = new AvDialog { Title = string.Empty };
        Assert.False(dialog.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_True_When_Title_Whitespace()
    {
        // 空格串 IsNullOrEmpty 为 false，视为有标题
        var dialog = new AvDialog { Title = "  " };
        Assert.True(dialog.HasTitle);
    }

    [AvaloniaFact]
    public void HasTitle_Update_Follows_Title_Change()
    {
        var dialog = new AvDialog();
        dialog.Title = "x";
        Assert.True(dialog.HasTitle);
        dialog.Title = null;
        Assert.False(dialog.HasTitle);
    }

    [AvaloniaFact]
    public void HasButtons_True_When_Buttons_NonEmpty()
    {
        var dialog = new AvDialog { Buttons = new List<DialogButton> { new("确定", DialogResult.OK) } };
        Assert.True(dialog.HasButtons);
    }

    [AvaloniaFact]
    public void HasButtons_False_When_Buttons_Null()
    {
        var dialog = new AvDialog();
        Assert.False(dialog.HasButtons);
    }

    [AvaloniaFact]
    public void HasButtons_False_When_Buttons_Empty()
    {
        var dialog = new AvDialog { Buttons = new List<DialogButton>() };
        Assert.False(dialog.HasButtons);
    }

    [AvaloniaFact]
    public void HasButtons_False_When_Buttons_Reset_To_Null()
    {
        var dialog = new AvDialog { Buttons = new List<DialogButton> { new("确定", DialogResult.OK) } };
        Assert.True(dialog.HasButtons);
        dialog.Buttons = null;
        Assert.False(dialog.HasButtons);
    }
}

/// <summary>
/// AvDialog 路由事件测试（Opened / Closed / Closing）。
/// <para>详细规格：<c>Av.Dialog.md</c> §4。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDialogEventTests
{
    [AvaloniaFact]
    public void IsOpen_True_Raises_Opened()
    {
        var dialog = new AvDialog();
        RoutedEventArgs? opened = null;
        dialog.Opened += (_, e) => opened = e;

        dialog.IsOpen = true;

        Assert.NotNull(opened);
        Assert.Same(dialog, opened!.Source);
    }

    [AvaloniaFact]
    public void IsOpen_True_Does_Not_Raise_Opened_Again_On_Noop_Assign()
    {
        var dialog = new AvDialog();
        var count = 0;
        dialog.Opened += (_, _) => count++;

        dialog.IsOpen = true;
        dialog.IsOpen = true; // 同值赋值不应重复触发

        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public void IsOpen_False_Raises_Closed_With_Args()
    {
        // 规格：Closed 在对话框关闭后触发，携带 DialogId / Result / CloseReason。
        // 注意：当前实现仅在内部 Close() 路径触发 Closed；直接 IsOpen=false 不会触发（见根因记录）。
        var dialog = new AvDialog { DialogId = "d1", IsOpen = true };
        DialogClosedEventArgs? closed = null;
        dialog.Closed += (_, e) => closed = e;

        dialog.IsOpen = false;

        Assert.NotNull(closed);
        Assert.Equal("d1", closed!.DialogId);
    }

    [AvaloniaFact]
    public void Closed_Raised_With_Correct_Args_Via_Escape()
    {
        var dialog = new AvDialog { DialogId = "d1", IsOpen = true };
        DialogClosedEventArgs? closed = null;
        dialog.Closed += (_, e) => closed = e;

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Escape,
        });

        Assert.NotNull(closed);
        Assert.Equal("d1", closed!.DialogId);
        Assert.Equal(DialogResult.Cancel, closed.Result);
        Assert.Equal(DialogCloseReason.Escape, closed.CloseReason);
        Assert.Same(dialog, closed.Source);
    }

    [AvaloniaFact]
    public void Closed_Raised_With_Ok_Result_Via_Enter()
    {
        var dialog = new AvDialog { IsOpen = true, DefaultButton = DialogResult.OK };
        DialogClosedEventArgs? closed = null;
        dialog.Closed += (_, e) => closed = e;

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Enter,
        });

        Assert.NotNull(closed);
        Assert.Equal(DialogResult.OK, closed!.Result);
        Assert.Equal(DialogCloseReason.Button, closed.CloseReason);
    }

    [AvaloniaFact]
    public void Closing_Raised_Before_Close_With_Proposed_Result()
    {
        var dialog = new AvDialog { IsOpen = true };
        DialogClosingEventArgs? closing = null;
        dialog.Closing += (_, e) => closing = e;

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Escape,
        });

        Assert.NotNull(closing);
        Assert.Equal(DialogResult.Cancel, closing!.Result);
        Assert.False(closing.Cancel);
    }

    [AvaloniaFact]
    public void Closing_Cancel_Prevents_Close()
    {
        var dialog = new AvDialog { IsOpen = true };
        var closed = false;
        dialog.Closing += (_, e) => e.Cancel = true;
        dialog.Closed += (_, _) => closed = true;

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Escape,
        });

        Assert.True(dialog.IsOpen);
        Assert.False(closed);
    }
}

/// <summary>
/// AvDialog 键盘交互测试（Esc / Enter）。
/// <para>详细规格：<c>Av.Dialog.md</c> §8。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDialogKeyboardTests
{
    [AvaloniaFact]
    public void Escape_Closes_When_CloseOnEscape()
    {
        var dialog = new AvDialog { IsOpen = true };

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Escape,
        });

        Assert.False(dialog.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_Does_Not_Close_When_CloseOnEscape_False()
    {
        var dialog = new AvDialog { IsOpen = true, CloseOnEscape = false };

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Escape,
        });

        Assert.True(dialog.IsOpen);
    }

    [AvaloniaFact]
    public void Enter_Closes_With_DefaultButton_Result()
    {
        var dialog = new AvDialog { IsOpen = true, DefaultButton = DialogResult.OK };
        DialogClosedEventArgs? closed = null;
        dialog.Closed += (_, e) => closed = e;

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Enter,
        });

        Assert.False(dialog.IsOpen);
        Assert.NotNull(closed);
        Assert.Equal(DialogResult.OK, closed!.Result);
    }

    [AvaloniaFact]
    public void Enter_Does_Not_Close_When_DefaultButton_Null()
    {
        var dialog = new AvDialog { IsOpen = true, DefaultButton = null };

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Enter,
        });

        Assert.True(dialog.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_Uses_Custom_CancelButton_Result()
    {
        var dialog = new AvDialog { IsOpen = true, CancelButton = DialogResult.Close };
        DialogClosedEventArgs? closed = null;
        dialog.Closed += (_, e) => closed = e;

        dialog.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Source = dialog,
            Key = Key.Escape,
        });

        Assert.NotNull(closed);
        Assert.Equal(DialogResult.Close, closed!.Result);
    }
}

/// <summary>
/// AvDialog 伪类测试（不涉及模板视觉）。
/// <para>详细规格：<c>Av.Dialog.md</c> §7.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDialogPseudoClassTests
{
    [AvaloniaFact]
    public void Size_Changes_Update_PseudoClasses()
    {
        var dialog = new AvDialog();
        Assert.Contains(":size-md", dialog.Classes);

        dialog.Size = DialogSize.SM;
        Assert.Contains(":size-sm", dialog.Classes);
        Assert.DoesNotContain(":size-md", dialog.Classes);

        dialog.Size = DialogSize.LG;
        Assert.Contains(":size-lg", dialog.Classes);
        Assert.DoesNotContain(":size-sm", dialog.Classes);

        dialog.Size = DialogSize.FullWidth;
        Assert.Contains(":size-fullwidth", dialog.Classes);
        Assert.DoesNotContain(":size-lg", dialog.Classes);
    }

    [AvaloniaFact]
    public void Title_Updates_HasTitle_PseudoClasses()
    {
        var dialog = new AvDialog();
        Assert.Contains(":no-title", dialog.Classes);
        Assert.DoesNotContain(":has-title", dialog.Classes);

        dialog.Title = "标题";
        Assert.Contains(":has-title", dialog.Classes);
        Assert.DoesNotContain(":no-title", dialog.Classes);
    }

    [AvaloniaFact]
    public void Buttons_Update_HasButtons_PseudoClasses()
    {
        var dialog = new AvDialog();
        Assert.Contains(":no-buttons", dialog.Classes);

        dialog.Buttons = new List<DialogButton> { new("确定", DialogResult.OK) };
        Assert.Contains(":has-buttons", dialog.Classes);
        Assert.DoesNotContain(":no-buttons", dialog.Classes);
    }

    [AvaloniaFact]
    public void ShowCloseButton_Updates_Closable_PseudoClasses()
    {
        var dialog = new AvDialog();
        Assert.Contains(":closable", dialog.Classes);
        Assert.DoesNotContain(":not-closable", dialog.Classes);

        dialog.ShowCloseButton = false;
        Assert.Contains(":not-closable", dialog.Classes);
        Assert.DoesNotContain(":closable", dialog.Classes);
    }
}
