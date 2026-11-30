using Avalonia.Input;
using Avalonia.Headless.XUnit;
using Av.Dropdown.Controls;
using Av.Dropdown.Enums;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvDropdown 打开阶段键盘协议测试（Av.Dropdown.md §8.1：Enter/Space/↓/↑/Alt+↓/Alt+↑/Esc）。
/// <para>headless 下合成 KeyDown 路由事件，验证开合状态切换。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDropdownKeyboardTests
{
    [AvaloniaFact]
    public void Enter_Opens_When_Closed_And_Trigger_Is_Click()
    {
        var dd = new AvDropdown();
        TestSupport.PressKey(dd, Key.Enter);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Space_Opens_When_Closed_And_Trigger_Is_Click()
    {
        var dd = new AvDropdown();
        TestSupport.PressKey(dd, Key.Space);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Enter_Does_Not_Open_When_Trigger_Is_Hover()
    {
        var dd = new AvDropdown { Trigger = DropdownTrigger.Hover };
        TestSupport.PressKey(dd, Key.Enter);
        Assert.False(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Enter_When_Already_Open_Does_Not_Toggle()
    {
        var dd = new AvDropdown { IsDropDownOpen = true };
        TestSupport.PressKey(dd, Key.Enter);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Down_Opens_When_Closed()
    {
        var dd = new AvDropdown();
        TestSupport.PressKey(dd, Key.Down);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void AltDown_Opens_When_Closed()
    {
        var dd = new AvDropdown();
        TestSupport.PressKey(dd, Key.Down, KeyModifiers.Alt);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Escape_Closes_When_Open_And_CloseOnEscape()
    {
        var dd = new AvDropdown { IsDropDownOpen = true };
        TestSupport.PressKey(dd, Key.Escape);
        Assert.False(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Escape_Keeps_Open_When_CloseOnEscape_Is_False()
    {
        var dd = new AvDropdown { IsDropDownOpen = true, CloseOnEscape = false };
        TestSupport.PressKey(dd, Key.Escape);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Escape_When_Closed_Does_Nothing()
    {
        var dd = new AvDropdown();
        TestSupport.PressKey(dd, Key.Escape);
        Assert.False(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Enter_Does_Not_Open_When_Disabled()
    {
        var dd = new AvDropdown { IsEnabled = false };
        TestSupport.PressKey(dd, Key.Enter);
        Assert.False(dd.IsDropDownOpen);
    }
}
