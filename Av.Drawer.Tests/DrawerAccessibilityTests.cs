using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Drawer.Controls;
using Xunit;

namespace Av.Drawer.Tests;

/// <summary>AvDrawer 无障碍名称、角色、关闭按钮与焦点/ESC 测试（M16）。</summary>
[Collection("Avalonia")]
public class DrawerAccessibilityTests
{
    [AvaloniaFact]
    public void Drawer_Exposes_Name_And_Role_And_Preserves_Explicit_Name()
    {
        var drawer = new AvDrawer { Title = "筛选条件" };
        Assert.Equal("筛选条件", AutomationProperties.GetName(drawer));
        Assert.Equal(AutomationControlType.Pane, AutomationProperties.GetControlTypeOverride(drawer));

        drawer.Title = "高级筛选";
        Assert.Equal("高级筛选", AutomationProperties.GetName(drawer));

        var untitled = new AvDrawer();
        Assert.Equal("抽屉", AutomationProperties.GetName(untitled));

        AutomationProperties.SetName(drawer, "自定义抽屉");
        drawer.Title = "变更标题";
        Assert.Equal("自定义抽屉", AutomationProperties.GetName(drawer));
    }

    [AvaloniaFact]
    public void Close_Button_Named_Open_Focuses_Drawer_And_Escape_Closes()
    {
        var drawer = new AvDrawer { Title = "详情", CloseOnEscape = true };
        Button? closeButton = null;
        drawer.Template = new FuncControlTemplate<AvDrawer>((_, scope) =>
        {
            closeButton = new Button { Name = "PART_CloseButton" };
            scope.Register("PART_CloseButton", closeButton);
            return new Border { Child = closeButton };
        });

        var window = new Window { Width = 420, Height = 320, Content = drawer };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            Assert.NotNull(closeButton);
            Assert.Equal("关闭抽屉", AutomationProperties.GetName(closeButton!));

            drawer.IsOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(drawer, window.FocusManager?.GetFocusedElement());

            drawer.RaiseEvent(new KeyEventArgs
            {
                RoutedEvent = InputElement.KeyDownEvent,
                Key = Key.Escape,
                Source = drawer,
            });
            Dispatcher.UIThread.RunJobs();
            Assert.False(drawer.IsOpen);
        }
        finally { window.Close(); }
    }
}
