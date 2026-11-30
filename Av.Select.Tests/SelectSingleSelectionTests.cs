using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Select;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// Select 单选模式选择联动测试：SelectedItem / SelectedValue / SelectSingleItem / SelectionChanged 事件。
/// <para>详细规格：<c>Av.Select.md</c> §2.2 / §2.9 / §4.1 / §9.6。</para>
/// </summary>
[Collection("Avalonia")]
public class SelectSingleSelectionTests
{
    [AvaloniaFact]
    public void Setting_SelectedItem_Updates_SelectedValue()
    {
        var select = new Select { ItemsSource = new[] { "a", "b", "c" } };

        select.SelectedItem = "b";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("b", select.SelectedValue);
    }

    [AvaloniaFact]
    public void Setting_SelectedValue_Resolves_Back_To_SelectedItem()
    {
        var select = new Select { ItemsSource = new[] { "a", "b", "c" } };

        select.SelectedValue = "c";
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("c", select.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedValue_Uses_ValueMember_Property()
    {
        var items = new[] { new Option { Id = 1, Name = "One" }, new Option { Id = 2, Name = "Two" } };
        var select = new Select { ItemsSource = items, DisplayMember = "Name", ValueMember = "Id" };

        select.SelectedItem = items[1];
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, select.SelectedValue);
        Assert.Equal(items[1], select.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedValue_With_ValueMember_Resolves_Back_To_Item()
    {
        var items = new[] { new Option { Id = 1, Name = "One" }, new Option { Id = 2, Name = "Two" } };
        var select = new Select { ItemsSource = items, DisplayMember = "Name", ValueMember = "Id" };

        select.SelectedValue = 2;
        Dispatcher.UIThread.RunJobs();

        Assert.Same(items[1], select.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectSingleItem_Sets_Selection_Closes_DropDown_And_Raises_Event()
    {
        var select = new Select { ItemsSource = new[] { "a", "b" } };
        SelectionChangedEventArgs? captured = null;
        select.SelectionChanged += (_, e) => captured = e;

        select.SelectSingleItem("a");

        // SelectSingleItem 同步触发事件
        Assert.NotNull(captured);
        Assert.Equal(new object[] { "a" }, captured!.AddedItems.Cast<object>().ToArray());
        Assert.Empty(captured.RemovedItems);
        Assert.False(select.IsDropDownOpen);
        Assert.Equal("a", select.SelectedItem);

        // SelectedValue 通过异步任务更新
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("a", select.SelectedValue);
    }

    [AvaloniaFact]
    public void SelectSingleItem_Replacement_Event_Has_Old_And_New()
    {
        var select = new Select { ItemsSource = new[] { "a", "b" } };
        select.SelectSingleItem("a");
        Dispatcher.UIThread.RunJobs();

        SelectionChangedEventArgs? captured = null;
        select.SelectionChanged += (_, e) => captured = e;

        select.SelectSingleItem("b");

        Assert.NotNull(captured);
        Assert.Equal(new object[] { "a" }, captured!.RemovedItems.Cast<object>().ToArray());
        Assert.Equal(new object[] { "b" }, captured.AddedItems.Cast<object>().ToArray());
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("b", select.SelectedValue);
    }

    [AvaloniaFact]
    public void SelectSingleItem_Is_NoOp_In_MultiSelect_Mode()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new[] { "a", "b" } };

        select.SelectSingleItem("a");
        Dispatcher.UIThread.RunJobs();

        Assert.Null(select.SelectedItem);
        Assert.Empty(select.SelectedItems!);
    }

    [AvaloniaFact]
    public void SelectionChanged_Event_Is_Avalonia_SelectionChangedEventArgs()
    {
        // 组件复用 Avalonia.Controls.SelectionChangedEventArgs（非自定义类型）——
        // 通过反射验证事件处理器类型，避免与其它同名事件参数混淆。
        var handlerType = typeof(Select).GetEvent("SelectionChanged")!.EventHandlerType;
        Assert.Equal(typeof(System.EventHandler<SelectionChangedEventArgs>), handlerType);

        // 事件链路可用性验证
        var select = new Select { ItemsSource = new[] { "a" } };
        select.SelectSingleItem("a");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("a", select.SelectedItem);
    }

    private sealed class Option
    {
        public int Id { get; set; }
        public string? Name { get; set; }
    }
}
