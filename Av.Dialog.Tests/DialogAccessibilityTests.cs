using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Dialog.Controls;
using Av.Dialog.Enums;
using Xunit;

namespace Av.Dialog.Tests;

/// <summary>AvDialog/AvMessageBox 无障碍名称、角色、关闭按钮与焦点/ESC 测试（M16）。</summary>
[Collection("Avalonia")]
public class DialogAccessibilityTests
{
    [AvaloniaFact]
    public void Dialog_And_MessageBox_Expose_Name_Role_And_Preserve_Explicit_Name()
    {
        var dialog = new AvDialog { Title = "编辑用户" };
        Assert.Equal("编辑用户", AutomationProperties.GetName(dialog));
        Assert.Equal(AutomationControlType.Window, AutomationProperties.GetControlTypeOverride(dialog));
        dialog.Title = "新建用户";
        Assert.Equal("新建用户", AutomationProperties.GetName(dialog));

        var untitled = new AvDialog();
        Assert.Equal("对话框", AutomationProperties.GetName(untitled));

        AutomationProperties.SetName(dialog, "自定义对话框");
        dialog.Title = "再次修改";
        Assert.Equal("自定义对话框", AutomationProperties.GetName(dialog));

        var box = new AvMessageBox { Type = MessageBoxType.Warning };
        Assert.Equal("警告", AutomationProperties.GetName(box));
    }

    [AvaloniaFact]
    public void Close_Button_Named_Open_Focuses_Dialog_And_Escape_Closes()
    {
        var dialog = new AvDialog { Title = "确认", CloseOnEscape = true };
        Avalonia.Controls.Button? closeButton = null;
        dialog.Template = new FuncControlTemplate<AvDialog>((_, scope) =>
        {
            closeButton = new Avalonia.Controls.Button { Name = "PART_CloseButton" };
            scope.Register("PART_CloseButton", closeButton);
            return new Border { Child = closeButton };
        });

        var window = new Window { Width = 360, Height = 240, Content = dialog };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("关闭对话框", AutomationProperties.GetName(closeButton!));

            dialog.IsOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(dialog, window.FocusManager?.GetFocusedElement());

            dialog.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Escape,
                Source = dialog,
            });
            Dispatcher.UIThread.RunJobs();
            Assert.False(dialog.IsOpen);
        }
        finally { window.Close(); }
    }
}
