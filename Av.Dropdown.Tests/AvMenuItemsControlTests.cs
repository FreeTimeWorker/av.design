using System.Collections;
using Avalonia.Headless.XUnit;
using Av.Dropdown.Controls;
using Av.Dropdown.Models;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvMenuItemsControl 呈现预处理测试（Av.Dropdown.md §12.2）：
/// 按 GroupName 相邻分组自动插入分组头与组间分隔线，分隔线数据转换为 AvMenuSeparator。
/// <para>验证对象为 Items 集合在应用 ItemsSource 后的顺序（数据级，无需模板）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvMenuItemsControlPresentationTests
{
    private static List<object?> Present(params object?[] source)
    {
        var mic = new AvMenuItemsControl();
        mic.ItemsSource = source;
        return mic.Items.Cast<object?>().ToList();
    }

    private static TestMenuItem Item(string header, string? group = null) =>
        new() { Header = header, GroupName = group };

    [AvaloniaFact]
    public void Single_Group_Inserts_GroupHeader_Before_Items()
    {
        var a1 = Item("a1", "A");
        var a2 = Item("a2", "A");
        var items = Present(a1, a2);

        Assert.Equal(3, items.Count);
        var header = Assert.IsType<GroupHeaderItem>(items[0]);
        Assert.Equal("A", header.Header);
        Assert.Same(a1, items[1]);
        Assert.Same(a2, items[2]);
    }

    [AvaloniaFact]
    public void Adjacent_Groups_Get_GroupHeader_And_InterGroup_Separator()
    {
        var a1 = Item("a1", "A");
        var b1 = Item("b1", "B");
        var items = Present(a1, b1);

        Assert.Equal(5, items.Count);
        Assert.IsType<GroupHeaderItem>(items[0]);
        Assert.Same(a1, items[1]);
        Assert.IsType<AvMenuSeparator>(items[2]); // 组间自动分隔线
        Assert.IsType<GroupHeaderItem>(items[3]);
        Assert.Same(b1, items[4]);
    }

    [AvaloniaFact]
    public void Ungrouped_Item_Passes_Through_Without_GroupHeader()
    {
        var x = Item("x", null);
        var a1 = Item("a1", "A");
        var items = Present(x, a1);

        Assert.Equal(3, items.Count);
        Assert.Same(x, items[0]);
        Assert.IsType<GroupHeaderItem>(items[1]);
        Assert.Same(a1, items[2]);
    }

    [AvaloniaFact]
    public void IsSeparator_Data_Becomes_AvMenuSeparator_Instance()
    {
        var sep = Item("sep");
        sep.IsSeparator = true;
        var a1 = Item("a1", "A");
        var items = Present(a1, sep, a1);

        // [GH(A), a1, AvMenuSeparator(新实例), GH(A), a1]
        Assert.Equal(5, items.Count);
        var inserted = Assert.IsType<AvMenuSeparator>(items[2]);
        Assert.NotSame(sep, inserted); // 数据转换为新分隔线实例
    }

    [AvaloniaFact]
    public void AvMenuSeparator_Instance_Passes_Through_As_Is()
    {
        var sep = new AvMenuSeparator();
        var items = Present(sep);
        Assert.Same(sep, items[0]);
    }

    [AvaloniaFact]
    public void Non_IMenuItem_Objects_Pass_Through_As_Is()
    {
        var plain = "纯文本项";
        var a1 = Item("a1", "A");
        var items = Present(plain, a1);

        Assert.Equal(3, items.Count);
        Assert.Same(plain, items[0]);
        Assert.IsType<GroupHeaderItem>(items[1]);
        Assert.Same(a1, items[2]);
    }

    [AvaloniaFact]
    public void Separator_Resets_Group_Context()
    {
        var a1 = Item("a1", "A");
        var sep = Item("sep");
        sep.IsSeparator = true;
        var b1 = Item("b1", "B");
        var items = Present(a1, sep, b1);

        // [GH(A), a1, AvMenuSeparator, GH(B), b1] —— 分隔线后不重复插入组间分隔线
        Assert.Equal(5, items.Count);
        Assert.IsType<AvMenuSeparator>(items[2]);
        Assert.Equal("B", Assert.IsType<GroupHeaderItem>(items[3]).Header);
        Assert.Same(b1, items[4]);
    }

    [AvaloniaFact]
    public void Same_Group_Spanning_Separator_Restarts_GroupHeader()
    {
        var a1 = Item("a1", "A");
        var sep = Item("sep");
        sep.IsSeparator = true;
        var a2 = Item("a2", "A");
        var items = Present(a1, sep, a2);

        // [GH(A), a1, Sep, GH(A), a2] —— 分隔线切断相邻分组，A 组重新插入分组头
        Assert.Equal(5, items.Count);
        Assert.IsType<GroupHeaderItem>(items[3]);
        Assert.Same(a2, items[4]);
    }
}

/// <summary>
/// AvMenuItemsControl 键盘导航（Av.Dropdown.md §8.2）在集成测试（AvDropdownMenuKeyboardTests）中覆盖：
/// 高亮移动需要已实现容器 + LevelHost，纯数据级无法驱动。此处仅验证数据项映射（Items 呈现列表）。
/// </summary>
[Collection("Avalonia")]
public class AvMenuItemsControlKeyboardNavigationTests
{
    [AvaloniaFact]
    public void Data_Items_Are_Reflected_In_Items_Collection()
    {
        var disabled = new TestMenuItem { Header = "禁用" };
        disabled.IsEnabled = false;
        var mic = new AvMenuItemsControl
        {
            ItemsSource = new object[]
            {
                new TestMenuItem { Header = "A" },
                disabled,
                new TestMenuItem { Header = "C" },
            },
        };

        Assert.Equal(3, mic.Items.Cast<object?>().Count());
    }
}
