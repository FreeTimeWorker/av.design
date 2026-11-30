using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Av.Dropdown.Controls;
using Av.Dropdown.Enums;
using Av.Dropdown.Models;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvDropdown 属性默认值契约测试（Av.Dropdown.md §2.1 / §2.2）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var dd = new AvDropdown();
        Assert.Null(dd.Content);
        Assert.Null(dd.ItemsSource);
        Assert.Null(dd.ItemTemplate);
        Assert.False(dd.IsDropDownOpen);
        Assert.Equal(DropdownTrigger.Click, dd.Trigger);
        Assert.Equal(DropdownPlacement.Bottom, dd.Placement);
        Assert.True(dd.CloseOnSelect);
        Assert.True(dd.CloseOnEscape);
        Assert.True(dd.IsLightDismissEnabled);
        Assert.Equal(0d, dd.HorizontalOffset);
        Assert.Equal(0d, dd.VerticalOffset);
    }

    [AvaloniaFact]
    public void Direct_ReadOnly_Defaults_Are_As_Documented()
    {
        var dd = new AvDropdown();
        Assert.Equal(DropdownPlacement.Bottom, dd.ActualPlacement);
        Assert.False(dd.HasItems);
    }
}

/// <summary>
/// AvDropdown.HasItems 派生属性测试（Av.Dropdown.md §2.2）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownHasItemsTests
{
    [AvaloniaFact]
    public void HasItems_False_When_ItemsSource_Null()
    {
        var dd = new AvDropdown();
        Assert.False(dd.HasItems);
        Assert.Contains(":no-items", dd.Classes);
        Assert.DoesNotContain(":has-items", dd.Classes);
    }

    [AvaloniaFact]
    public void HasItems_False_When_ItemsSource_Empty()
    {
        var dd = new AvDropdown { ItemsSource = Array.Empty<object>() };
        Assert.False(dd.HasItems);
    }

    [AvaloniaFact]
    public void HasItems_True_When_ItemsSource_NonEmpty()
    {
        var dd = new AvDropdown { ItemsSource = new object[] { new TestMenuItem() } };
        Assert.True(dd.HasItems);
        Assert.Contains(":has-items", dd.Classes);
        Assert.DoesNotContain(":no-items", dd.Classes);
    }

    [AvaloniaFact]
    public void HasItems_Updates_When_ItemsSource_Changes()
    {
        var dd = new AvDropdown();
        dd.ItemsSource = new object[] { new TestMenuItem() };
        Assert.True(dd.HasItems);
        dd.ItemsSource = Array.Empty<object>();
        Assert.False(dd.HasItems);
        dd.ItemsSource = null;
        Assert.False(dd.HasItems);
    }
}

/// <summary>
/// AvDropdown 开合路由事件测试（Av.Dropdown.md §4.1）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownOpenCloseEventTests
{
    [AvaloniaFact]
    public void DropDownOpened_Raised_When_IsDropDownOpen_Becomes_True()
    {
        var dd = new AvDropdown();
        RoutedEventArgs? opened = null;
        dd.DropDownOpened += (_, e) => opened = e;

        dd.IsDropDownOpen = true;

        Assert.NotNull(opened);
        Assert.Same(dd, opened!.Source);
    }

    [AvaloniaFact]
    public void DropDownClosed_Raised_When_IsDropDownOpen_Becomes_False()
    {
        var dd = new AvDropdown { IsDropDownOpen = true };
        RoutedEventArgs? closed = null;
        dd.DropDownClosed += (_, e) => closed = e;

        dd.IsDropDownOpen = false;

        Assert.NotNull(closed);
        Assert.Same(dd, closed!.Source);
    }

    [AvaloniaFact]
    public void Setting_Same_Value_Does_Not_Raise_Events()
    {
        var dd = new AvDropdown { IsDropDownOpen = true };
        int opened = 0, closed = 0;
        dd.DropDownOpened += (_, _) => opened++;
        dd.DropDownClosed += (_, _) => closed++;

        dd.IsDropDownOpen = true; // 同值：属性不变化，事件不触发

        Assert.Equal(0, opened);
        Assert.Equal(0, closed);
    }

    [AvaloniaFact]
    public void Open_Then_Close_Raises_Opened_Then_Closed()
    {
        var dd = new AvDropdown();
        var order = new List<string>();
        dd.DropDownOpened += (_, _) => order.Add("opened");
        dd.DropDownClosed += (_, _) => order.Add("closed");

        dd.IsDropDownOpen = true;
        dd.IsDropDownOpen = false;

        Assert.Equal(new[] { "opened", "closed" }, order);
    }

    [AvaloniaFact]
    public void IsDropDownOpen_Is_TwoWay_Bindable()
    {
        var vm = new IsOpenViewModel();
        var dd = new AvDropdown();
        dd.Bind(AvDropdown.IsDropDownOpenProperty,
            new Binding { Path = nameof(IsOpenViewModel.IsOpen), Mode = BindingMode.TwoWay, Source = vm });

        dd.IsDropDownOpen = true; // 控件 → 源
        Assert.True(vm.IsOpen);

        vm.IsOpen = false; // 源 → 控件
        Assert.False(dd.IsDropDownOpen);
    }

    private sealed class IsOpenViewModel : System.ComponentModel.INotifyPropertyChanged
    {
        private bool _isOpen;

        public bool IsOpen
        {
            get => _isOpen;
            set
            {
                if (_isOpen == value) return;
                _isOpen = value;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(IsOpen)));
            }
        }

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    }
}

/// <summary>
/// AvDropdown 伪类测试（Av.Dropdown.md §7.1）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownPseudoClassTests
{
    [AvaloniaFact]
    public void Open_Closed_PseudoClasses_Track_IsDropDownOpen()
    {
        var dd = new AvDropdown();
        Assert.Contains(":closed", dd.Classes);
        Assert.DoesNotContain(":open", dd.Classes);

        dd.IsDropDownOpen = true;
        Assert.Contains(":open", dd.Classes);
        Assert.DoesNotContain(":closed", dd.Classes);

        dd.IsDropDownOpen = false;
        Assert.Contains(":closed", dd.Classes);
        Assert.DoesNotContain(":open", dd.Classes);
    }

    [AvaloniaFact]
    public void Trigger_PseudoClasses_Track_Trigger()
    {
        var dd = new AvDropdown();
        Assert.Contains(":trigger-click", dd.Classes);
        Assert.DoesNotContain(":trigger-hover", dd.Classes);

        dd.Trigger = DropdownTrigger.Hover;
        Assert.Contains(":trigger-hover", dd.Classes);
        Assert.DoesNotContain(":trigger-click", dd.Classes);
    }

    [AvaloniaFact]
    public void Placement_PseudoClasses_Track_Placement()
    {
        var dd = new AvDropdown();
        Assert.Contains(":placement-bottom", dd.Classes);

        dd.Placement = DropdownPlacement.TopRight;
        Assert.Contains(":placement-top", dd.Classes);
        Assert.DoesNotContain(":placement-bottom", dd.Classes);

        dd.Placement = DropdownPlacement.LeftTop;
        Assert.Contains(":placement-left", dd.Classes);

        dd.Placement = DropdownPlacement.Right;
        Assert.Contains(":placement-right", dd.Classes);
    }

    [AvaloniaFact]
    public void Disabled_PseudoClass_Tracks_IsEnabled()
    {
        var dd = new AvDropdown();
        Assert.DoesNotContain(":disabled", dd.Classes);

        dd.IsEnabled = false;
        Assert.Contains(":disabled", dd.Classes);

        dd.IsEnabled = true;
        Assert.DoesNotContain(":disabled", dd.Classes);
    }
}

/// <summary>
/// AvDropdown 附加属性测试（Av.Dropdown.md §2.3）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownAttachedPropertyTests
{
    [AvaloniaFact]
    public void Attached_Menu_RoundTrips()
    {
        var host = new Button();
        var menu = new IMenuItem[] { new TestMenuItem() };

        AvDropdown.SetMenu(host, menu);
        Assert.Same(menu, AvDropdown.GetMenu(host));

        AvDropdown.SetMenu(host, null);
        Assert.Null(AvDropdown.GetMenu(host));
    }

    [AvaloniaFact]
    public void Attached_IsOpen_RoundTrips()
    {
        var host = new Button();
        AvDropdown.SetIsOpen(host, true);
        Assert.True(AvDropdown.GetIsOpen(host));
        AvDropdown.SetIsOpen(host, false);
        Assert.False(AvDropdown.GetIsOpen(host));
    }

    [AvaloniaFact]
    public void Attached_MenuTrigger_RoundTrips()
    {
        var host = new Button();
        Assert.Equal(DropdownTrigger.Click, AvDropdown.GetMenuTrigger(host));
        AvDropdown.SetMenuTrigger(host, DropdownTrigger.Hover);
        Assert.Equal(DropdownTrigger.Hover, AvDropdown.GetMenuTrigger(host));
    }

    [AvaloniaFact]
    public void Attached_MenuPlacement_RoundTrips()
    {
        var host = new Button();
        Assert.Equal(DropdownPlacement.Bottom, AvDropdown.GetMenuPlacement(host));
        AvDropdown.SetMenuPlacement(host, DropdownPlacement.TopLeft);
        Assert.Equal(DropdownPlacement.TopLeft, AvDropdown.GetMenuPlacement(host));
    }
}
