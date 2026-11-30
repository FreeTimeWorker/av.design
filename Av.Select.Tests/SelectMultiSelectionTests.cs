using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Select;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// Select 多选模式测试：模式切换转换 / ToggleItemSelection / SelectedItems 聚合 / SelectedValues 同步 /
/// Flag 枚举合并 / SelectionChanged 事件参数。
/// <para>详细规格：<c>Av.Select.md</c> §2.2 / §2.9 / §4.2 / §4.3。</para>
/// </summary>
[Collection("Avalonia")]
public class SelectMultiSelectionTests
{
    [AvaloniaFact]
    public void ToggleItemSelection_Adds_And_Removes_Items()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new[] { "a", "b", "c" } };

        select.ToggleItemSelection("a");
        select.ToggleItemSelection("b");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new object[] { "a", "b" }, select.SelectedItems!.ToArray());

        select.ToggleItemSelection("a");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new object[] { "b" }, select.SelectedItems!.ToArray());
    }

    [AvaloniaFact]
    public void ToggleItemSelection_Is_NoOp_In_SingleSelect_Mode()
    {
        var select = new Select { ItemsSource = new[] { "a", "b" } };

        select.ToggleItemSelection("a");
        Dispatcher.UIThread.RunJobs();

        Assert.Null(select.SelectedItem);
        Assert.Empty(select.SelectedItems!);
    }

    [AvaloniaFact]
    public void SelectedValues_Are_Synced_From_SelectedItems()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new[] { "a", "b" } };

        select.ToggleItemSelection("a");
        select.ToggleItemSelection("b");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new object[] { "a", "b" }, select.SelectedValues!.ToArray());
        Assert.Equal(new object[] { "a", "b" }, select.SelectedItems!.ToArray());
    }

    [AvaloniaFact]
    public void SelectionChanged_Raised_With_Added_And_Removed_Items()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new[] { "a", "b" } };
        var events = new List<SelectionChangedEventArgs>();
        select.SelectionChanged += (_, e) => events.Add(e);

        select.ToggleItemSelection("a");
        Dispatcher.UIThread.RunJobs();
        select.ToggleItemSelection("a");
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, events.Count);
        Assert.Equal(new object[] { "a" }, events[0].AddedItems.Cast<object>().ToArray());
        Assert.Empty(events[0].RemovedItems);
        Assert.Empty(events[1].AddedItems);
        Assert.Equal(new object[] { "a" }, events[1].RemovedItems.Cast<object>().ToArray());
    }

    [AvaloniaFact]
    public void Switching_To_Multi_Converts_Single_Selection()
    {
        var select = new Select { ItemsSource = new[] { "a", "b" } };
        select.SelectedItem = "a";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("a", select.SelectedValue);

        select.IsMultiSelect = true; // 单选 → 多选：迁移 SelectedItem → SelectedItems

        Assert.Equal(new object[] { "a" }, select.SelectedItems!.ToArray());
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new object[] { "a" }, select.SelectedValues!.ToArray());
    }

    [AvaloniaFact]
    public void Switching_To_Single_Keeps_First_Selected_Item()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new[] { "a", "b" } };
        select.ToggleItemSelection("a");
        select.ToggleItemSelection("b");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, select.SelectedItems!.Count);

        select.IsMultiSelect = false; // 多选 → 单选：保留第一个选中项

        Assert.Equal("a", select.SelectedItem);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("a", select.SelectedValue);
        Assert.Empty(select.SelectedItems!);
        Assert.Empty(select.SelectedValues!);
    }

    [AvaloniaFact]
    public void SelectedValues_All_Same_Flags_Enum_Merge_Into_SelectedValue_Or()
    {
        var select = new Select
        {
            IsMultiSelect = true,
            ItemsSource = new[] { Perm.Read, Perm.Write, Perm.Execute }
        };

        select.ToggleItemSelection(Perm.Read);
        select.ToggleItemSelection(Perm.Write);
        // 多次 RunJobs 以让异步级联（SelectedValue → HandleFlagEnumValue 重解析）完全收敛
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, select.SelectedItems!.Count);
        Assert.Contains(Perm.Read, select.SelectedValues!);
        Assert.Contains(Perm.Write, select.SelectedValues!);
        Assert.Equal(Perm.Read | Perm.Write, select.SelectedValue);
    }

    [AvaloniaFact]
    public void SelectedValues_Not_All_Enum_Leave_SelectedValue_Unchanged()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new object[] { "a", 5 } };

        select.ToggleItemSelection("a");
        select.ToggleItemSelection(5);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(select.SelectedValue); // 非纯枚举集合 → 不做合并
        Assert.Equal(2, select.SelectedValues!.Count);
    }

    [AvaloniaFact]
    public void ClearSelection_By_Toggling_All_Items_Resets_State()
    {
        var select = new Select { IsMultiSelect = true, ItemsSource = new[] { "a", "b" } };
        select.ToggleItemSelection("a");
        select.ToggleItemSelection("b");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, select.SelectedItems!.Count);

        select.ToggleItemSelection("a");
        select.ToggleItemSelection("b");
        Dispatcher.UIThread.RunJobs();

        Assert.Empty(select.SelectedItems!);
        Assert.Empty(select.SelectedValues!);
    }

    [System.Flags]
    private enum Perm
    {
        Read = 1,
        Write = 2,
        Execute = 4,
    }
}
