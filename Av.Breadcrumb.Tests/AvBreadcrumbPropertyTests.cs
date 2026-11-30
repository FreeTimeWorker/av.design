using Avalonia.Headless.XUnit;
using Av.Breadcrumb.Controls;
using Av.Breadcrumb.Enums;
using Xunit;

namespace Av.Breadcrumb.Tests;

/// <summary>
/// AvBreadcrumb 属性默认值契约测试（Av.Breadcrumb.md §2.1 / §2.2）。
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var bc = new AvBreadcrumb();
        Assert.Equal("/", bc.Separator);
        Assert.Null(bc.SeparatorTemplate);
        Assert.Equal(0, bc.MaxVisible);
        Assert.True(bc.IsClickable);
        Assert.False(bc.LastItemIsLink);
        Assert.Null(bc.TextPath);
        Assert.Null(bc.IconPath);
        Assert.Null(bc.CommandPath);
        Assert.Null(bc.CommandParameterPath);
        Assert.Null(bc.IsCurrentPath);
        Assert.Null(bc.IsDisabledPath);
        Assert.Equal("…", bc.EllipsisText);
        Assert.Equal(BreadcrumbCollapseBehavior.ExpandAll, bc.CollapseBehavior);
    }

    [AvaloniaFact]
    public void Direct_ReadOnly_Defaults_Are_As_Documented()
    {
        var bc = new AvBreadcrumb();
        Assert.False(bc.IsExpanded);
        Assert.False(bc.HasMore);
    }

    [AvaloniaFact]
    public void ItemsSource_And_Items_Are_Inherited_From_ItemsControl()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b" } };
        Assert.Equal(2, bc.Items.Count);
        Assert.Equal("a", bc.Items[0]);
        Assert.Equal("b", bc.Items[1]);
    }
}

/// <summary>
/// AvBreadcrumb 折叠渲染序列测试（Av.Breadcrumb.md §6：MaxVisible 折叠 / 3 槽位钳制 / HasMore 派生）。
/// <para>Items 集合为呈现序列（省略号标记 BreadcrumbCollapsedItem 为 internal，按类型与文本断言）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbRenderTests
{
    [AvaloniaFact]
    public void MaxVisible_Zero_Does_Not_Collapse()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" } };
        Assert.Equal(5, bc.Items.Count);
        Assert.False(bc.HasMore);
        Assert.False(bc.IsExpanded);
    }

    [AvaloniaFact]
    public void MaxVisible_3_With_5_Items_Collapses_To_First_Ellipsis_Last()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };

        Assert.Equal(3, bc.Items.Count);
        Assert.Equal("a", bc.Items[0]);
        Assert.NotEqual("b", bc.Items[1]);
        Assert.Equal("…", bc.Items[1]?.ToString()); // 内部省略号标记
        Assert.Equal("e", bc.Items[2]);
        Assert.True(bc.HasMore);
        Assert.False(bc.IsExpanded);
    }

    [AvaloniaFact]
    public void MaxVisible_4_With_5_Items_Collapses_To_First_Ellipsis_Last_Two()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 4 };

        Assert.Equal(4, bc.Items.Count);
        Assert.Equal("a", bc.Items[0]);
        Assert.Equal("…", bc.Items[1]?.ToString());
        Assert.Equal("d", bc.Items[2]);
        Assert.Equal("e", bc.Items[3]);
    }

    [AvaloniaFact]
    public void MaxVisible_Less_Than_3_Is_Clamped_To_3()
    {
        // §6.1：MaxVisible<3 且触发折叠 → 按 3 钳制（首 + 省略号 + 尾）
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d" }, MaxVisible = 2 };

        Assert.Equal(3, bc.Items.Count);
        Assert.Equal("a", bc.Items[0]);
        Assert.Equal("…", bc.Items[1]?.ToString());
        Assert.Equal("d", bc.Items[2]);
    }

    [AvaloniaFact]
    public void No_Collapse_When_Count_Equals_MaxVisible()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c" }, MaxVisible = 3 };
        Assert.Equal(3, bc.Items.Count);
        Assert.Equal("b", bc.Items[1]); // 全量渲染，无省略号
        Assert.False(bc.HasMore);
    }

    [AvaloniaFact]
    public void Disabled_Items_Still_Count_Towards_Collapse()
    {
        // §6.1：禁用项计入折叠判定，避免位置跳动
        var items = new object[]
        {
            "a",
            new Models.BreadcrumbItem { Text = "b", IsDisabled = true },
            "c", "d", "e",
        };
        var bc = new AvBreadcrumb { ItemsSource = items, MaxVisible = 3 };

        Assert.Equal(3, bc.Items.Count);
        Assert.Equal("a", bc.Items[0]);
        Assert.Equal("e", bc.Items[2]);
    }

    [AvaloniaFact]
    public void Observable_Source_Changes_Rebuild_Rendered_Items()
    {
        var source = new System.Collections.ObjectModel.ObservableCollection<string> { "a", "b" };
        var bc = new AvBreadcrumb { ItemsSource = source };
        Assert.Equal(2, bc.Items.Count);

        source.Add("c");
        Assert.Equal(3, bc.Items.Count);
        Assert.Equal("c", bc.Items[2]);
    }
}

/// <summary>
/// AvBreadcrumb 省略号展开与伪类测试（Av.Breadcrumb.md §6.3 / §9.1）。
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbCollapseTests
{
    /// <summary>在 AvBreadcrumb 自身上冒泡省略号点击事件（等价子项点击省略号后冒泡到父级）。</summary>
    private static void RaiseEllipsisClick(AvBreadcrumb bc)
    {
        bc.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(
            AvBreadcrumbItem.EllipsisClickedEvent, bc));
    }

    [AvaloniaFact]
    public void Ellipsis_Click_Sets_IsExpanded_And_Rebuilds_Full_Sequence()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        var ellipsisClicked = false;
        bc.EllipsisClicked += (_, _) => ellipsisClicked = true;

        RaiseEllipsisClick(bc);

        Assert.True(ellipsisClicked);
        Assert.True(bc.IsExpanded);
        Assert.Equal(5, bc.Items.Count); // 展开显示全量项
        Assert.Equal("b", bc.Items[1]);
    }

    [AvaloniaFact]
    public void PseudoClasses_Track_Collapse_State()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        Assert.Contains(":has-more", bc.Classes);
        Assert.Contains(":collapsed", bc.Classes);
        Assert.DoesNotContain(":expanded", bc.Classes);
        Assert.Contains(":behavior-expandall", bc.Classes);

        RaiseEllipsisClick(bc);

        // §6.3：展开后 :collapsed 移除、:expanded 出现，:has-more 保留
        Assert.Contains(":expanded", bc.Classes);
        Assert.DoesNotContain(":collapsed", bc.Classes);
        Assert.Contains(":has-more", bc.Classes);
    }

    [AvaloniaFact]
    public void ItemsSource_Change_Resets_IsExpanded()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        RaiseEllipsisClick(bc);
        Assert.True(bc.IsExpanded);

        bc.ItemsSource = new[] { "x", "y" }; // §6.3：ItemsSource 变化重置展开

        Assert.False(bc.IsExpanded);
        Assert.Equal(2, bc.Items.Count);
        Assert.Equal("x", bc.Items[0]);
        Assert.False(bc.HasMore);
    }

    [AvaloniaFact]
    public void MaxVisible_Change_Resets_IsExpanded()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        RaiseEllipsisClick(bc);
        Assert.True(bc.IsExpanded);

        bc.MaxVisible = 0; // 取消折叠输入 → 重置展开

        Assert.False(bc.IsExpanded);
        Assert.Equal(5, bc.Items.Count);
        Assert.False(bc.HasMore);
    }

    [AvaloniaFact]
    public void CollapseBehavior_Dropdown_Degrades_To_ExpandAll()
    {
        // §3：Dropdown 当前退化为 ExpandAll（不报错、不警告）
        var bc = new AvBreadcrumb
        {
            ItemsSource = new[] { "a", "b", "c", "d", "e" },
            MaxVisible = 3,
            CollapseBehavior = BreadcrumbCollapseBehavior.Dropdown,
        };
        Assert.Contains(":behavior-dropdown", bc.Classes);

        RaiseEllipsisClick(bc);

        Assert.True(bc.IsExpanded);
        Assert.Equal(5, bc.Items.Count);
    }

    [AvaloniaFact]
    public void ItemsSource_Reset_Does_Not_Loop()
    {
        // §6.4 回环守卫：重设 ItemsSource 不应导致无限递归（守卫 _isSettingRenderedItems）
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        RaiseEllipsisClick(bc);
        Assert.True(bc.IsExpanded);

        bc.MaxVisible = 0; // 先取消折叠，避免新数据源被折叠
        bc.ItemsSource = new[] { "p", "q", "r", "s" };
        Assert.Equal(4, bc.Items.Count);
        Assert.False(bc.HasMore);

        bc.ItemsSource = null;
        Assert.Equal(0, bc.Items.Count);
        Assert.False(bc.HasMore);
    }
}
