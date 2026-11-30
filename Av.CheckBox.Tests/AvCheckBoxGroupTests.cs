using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Av.CheckBox.Controls;
using Av.CheckBox.Enums;
using Av.CheckBox.Events;
using Av.CheckBox.Models;
using Xunit;

namespace Av.CheckBox.Tests;

/// <summary>
/// AvCheckBoxGroup 属性默认值与 SelectedValues Coerce 测试。
/// <para>详细规格：<c>Av.CheckBox.md</c> §3。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxGroupDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var group = new AvCheckBoxGroup();
        Assert.NotNull(group.SelectedValues);
        Assert.Empty(group.SelectedValues!);
        Assert.Equal(Orientation.Horizontal, group.Orientation);
        Assert.Equal(0, group.Columns);
        Assert.Equal(12d, group.ItemSpacing);
        Assert.Equal(8d, group.RowSpacing);
        Assert.Equal(CheckBoxSize.MD, group.Size);
        Assert.False(group.HasError);
        Assert.Null(group.ErrorMessage);
        Assert.Null(group.LabelPath);
        Assert.Null(group.ValuePath);
        Assert.Null(group.DisabledPath);
        // 文档表格写 SelectAll 默认 null，但构造时 SelectedValues 初始化会触发一次三态重算
        // （0 个子项 → false，符合 "0→false" 规则），因此实际为 false。
        Assert.Equal(false, group.SelectAll);
        Assert.Equal(0, group.CheckedCount);
        Assert.Equal(0, group.TotalCount);
    }

    [AvaloniaFact]
    public void SelectedValues_Null_Is_Coerced_To_NonNull_List()
    {
        var group = new AvCheckBoxGroup();
        group.SelectedValues = null;

        Assert.NotNull(group.SelectedValues);
        Assert.Empty(group.SelectedValues!);
    }

    [AvaloniaFact]
    public void SelectedValues_External_List_Is_Accepted()
    {
        var list = new System.Collections.ObjectModel.Collection<object> { "a" };
        var group = new AvCheckBoxGroup { SelectedValues = list };

        Assert.Same(list, group.SelectedValues);
    }
}

/// <summary>
/// AvCheckBoxGroup 容器生成测试：ItemsSource 应用后生成 AvCheckBox 子项，并完成数据映射。
/// <para>详细规格：<c>Av.CheckBox.md</c> §9 —— 字符串 / CheckBoxOption / 对象+路径 数据源。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxGroupContainerTests
{
    private static List<AvCheckBox> Realized(AvCheckBoxGroup group)
    {
        return group.GetRealizedContainers().OfType<AvCheckBox>().ToList();
    }

    [AvaloniaFact]
    public void ItemsSource_Strings_Generate_CheckBoxes_With_Label_And_Value()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b", "c" } };
        var window = CheckBoxGroupMount.Mount(group);

        var children = Realized(group);
        Assert.Equal(3, children.Count);
        Assert.All(children, cb => Assert.True(cb is AvCheckBox));

        Assert.Equal("a", children[0].Label);
        Assert.Equal("a", children[0].Value);
        Assert.Equal("c", children[2].Label);
        Assert.Equal("c", children[2].Value);

        window.Close();
    }

    [AvaloniaFact]
    public void ItemsSource_CheckBoxOption_Maps_Label_Value_Disabled()
    {
        var group = new AvCheckBoxGroup
        {
            ItemsSource = new[]
            {
                new CheckBoxOption { Value = 1, Label = "One", IsDisabled = false },
                new CheckBoxOption { Value = 2, Label = "Two", IsDisabled = true },
            }
        };
        var window = CheckBoxGroupMount.Mount(group);

        var children = Realized(group);
        Assert.Equal(2, children.Count);
        Assert.Equal("One", children[0].Label);
        Assert.Equal(1, children[0].Value);
        Assert.True(children[0].IsEnabled);

        Assert.Equal("Two", children[1].Label);
        Assert.Equal(2, children[1].Value);
        Assert.False(children[1].IsEnabled);

        window.Close();
    }

    [AvaloniaFact]
    public void ItemsSource_Objects_With_Paths_Maps_IgnoreCase()
    {
        var group = new AvCheckBoxGroup
        {
            ItemsSource = new[]
            {
                new City { name = "北京", id = 11, isBanned = false },
                new City { name = "上海", id = 21, isBanned = true },
            },
            LabelPath = "name",   // 小写路径 → IgnoreCase 反射
            ValuePath = "id",
            DisabledPath = "isbanned",
        };
        var window = CheckBoxGroupMount.Mount(group);

        var children = Realized(group);
        Assert.Equal(2, children.Count);
        Assert.Equal("北京", children[0].Label);
        Assert.Equal(11, children[0].Value);
        Assert.True(children[0].IsEnabled);

        Assert.Equal("上海", children[1].Label);
        Assert.Equal(21, children[1].Value);
        Assert.False(children[1].IsEnabled);

        window.Close();
    }

    [AvaloniaFact]
    public void Group_Size_Is_Inherited_By_Children_Not_Explicitly_Set()
    {
        var explicitSmall = new AvCheckBox { Size = CheckBoxSize.SM, Label = "Small" };
        var group = new AvCheckBoxGroup
        {
            Size = CheckBoxSize.LG,
            ItemsSource = new object[] { "a", explicitSmall, "b" }
        };
        var window = CheckBoxGroupMount.Mount(group);

        var children = Realized(group);
        Assert.Equal(3, children.Count);

        // 字符串项未显式设置 → 继承组级 LG
        Assert.Equal(CheckBoxSize.LG, children[0].Size);
        Assert.Equal(CheckBoxSize.LG, children[2].Size);

        // 显式设置 SM 的子项保持不变
        Assert.Equal(CheckBoxSize.SM, children[1].Size);

        window.Close();
    }

    [AvaloniaFact]
    public void PreSeeded_SelectedValues_Checks_Matching_Child_On_Mount()
    {
        var group = new AvCheckBoxGroup
        {
            SelectedValues = new System.Collections.ObjectModel.Collection<object> { "b" },
            ItemsSource = new[] { "a", "b", "c" }
        };
        var window = CheckBoxGroupMount.Mount(group);

        var children = Realized(group);
        Assert.Equal(false, children[0].IsChecked);
        Assert.Equal(true, children[1].IsChecked);
        Assert.Equal(false, children[2].IsChecked);

        window.Close();
    }

    /// <summary>
    /// 规格断言：挂载 3 个子项后 <c>TotalCount</c> 应为 3（文档 §3 "子项总数量"）。
    /// </summary>
    [AvaloniaFact]
    public void TotalCount_Equals_Realized_Child_Count_After_Mount()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b", "c" } };
        var window = CheckBoxGroupMount.Mount(group);

        Assert.Equal(3, group.TotalCount);

        window.Close();
    }

    private sealed class City
    {
        public string? name { get; set; }
        public int id { get; set; }
        public bool isBanned { get; set; }
    }
}

/// <summary>
/// AvCheckBoxGroup 子项选中态聚合测试：SelectedValues 汇总 / CheckedCount / TotalCount / 事件。
/// <para>详细规格：<c>Av.CheckBox.md</c> §3 / §5 / §9。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxGroupAggregationTests
{
    private static List<AvCheckBox> Realized(AvCheckBoxGroup group)
    {
        return group.GetRealizedContainers().OfType<AvCheckBox>().ToList();
    }

    [AvaloniaFact]
    public void Checking_Child_Adds_Value_To_SelectedValues_And_Raises_Event()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b" } };
        var window = CheckBoxGroupMount.Mount(group);

        CheckBoxGroupSelectionChangedEventArgs? captured = null;
        group.SelectionChanged += (_, e) => captured = e;

        var children = Realized(group);
        children[0].IsChecked = true;

        Assert.Equal(new object?[] { "a" }, group.SelectedValues!.Cast<object?>().ToArray());
        Assert.NotNull(captured);
        Assert.Equal(new object?[] { "a" }, captured!.AddedItems.ToArray());
        Assert.Empty(captured.RemovedItems);
        Assert.Equal(new object?[] { "a" }, captured.CurrentValues.ToArray());
        Assert.Same(group, captured.Source);

        window.Close();
    }

    [AvaloniaFact]
    public void Unchecking_Child_Removes_Value_And_Raises_Event()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b" } };
        var window = CheckBoxGroupMount.Mount(group);
        var children = Realized(group);
        children[0].IsChecked = true;
        children[1].IsChecked = true;
        Assert.Equal(2, group.SelectedValues!.Count);

        CheckBoxGroupSelectionChangedEventArgs? captured = null;
        group.SelectionChanged += (_, e) => captured = e;

        children[0].IsChecked = false;

        Assert.Equal(new object?[] { "b" }, group.SelectedValues!.Cast<object?>().ToArray());
        Assert.NotNull(captured);
        Assert.Equal(new object?[] { "a" }, captured!.RemovedItems.ToArray());
        Assert.Empty(captured.AddedItems);

        window.Close();
    }

    [AvaloniaFact]
    public void Counts_And_SelectAll_Update_With_Child_Changes()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b", "c" } };
        var window = CheckBoxGroupMount.Mount(group);
        var children = Realized(group);

        children[0].IsChecked = true;
        Assert.Equal(3, group.TotalCount);
        Assert.Equal(1, group.CheckedCount);
        Assert.Null(group.SelectAll); // 部分选中

        children[1].IsChecked = true;
        Assert.Null(group.SelectAll);

        children[2].IsChecked = true;
        Assert.Equal(true, group.SelectAll); // 全选

        children[0].IsChecked = false;
        Assert.Null(group.SelectAll); // 部分

        children[1].IsChecked = false;
        children[2].IsChecked = false;
        Assert.Equal(false, group.SelectAll); // 全不选
        Assert.Equal(0, group.CheckedCount);

        window.Close();
    }

    [AvaloniaFact]
    public void SelectAllChanged_Raised_On_ThreeState_Transitions()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b" } };
        var window = CheckBoxGroupMount.Mount(group);
        var selectAllEvents = 0;
        group.SelectAllChanged += (_, _) => selectAllEvents++;

        var children = Realized(group);
        children[0].IsChecked = true;
        Assert.Equal(1, selectAllEvents); // 部分选中：false→null

        children[1].IsChecked = true;
        Assert.Equal(2, selectAllEvents); // 全选 null→true

        children[0].IsChecked = false;
        Assert.Equal(3, selectAllEvents); // true→null

        children[1].IsChecked = false;
        Assert.Equal(4, selectAllEvents); // null→false

        window.Close();
    }

    [AvaloniaFact]
    public void SelectAll_External_True_Checks_All_Enabled_Children()
    {
        var group = new AvCheckBoxGroup
        {
            ItemsSource = new[]
            {
                new CheckBoxOption { Value = "a", Label = "A" },
                new CheckBoxOption { Value = "b", Label = "B" },
                new CheckBoxOption { Value = "c", Label = "C", IsDisabled = true },
            }
        };
        var window = CheckBoxGroupMount.Mount(group);

        CheckBoxGroupSelectionChangedEventArgs? captured = null;
        group.SelectionChanged += (_, e) => captured = e;

        group.SelectAll = true;

        var children = Realized(group);
        Assert.Equal(true, children[0].IsChecked);
        Assert.Equal(true, children[1].IsChecked);
        Assert.Equal(false, children[2].IsChecked); // 禁用项跳过
        Assert.Equal(new object?[] { "a", "b" }, group.SelectedValues!.Cast<object?>().ToArray());
        Assert.NotNull(captured);
        Assert.Equal(new object?[] { "a", "b" }, captured!.AddedItems.ToArray());

        window.Close();
    }

    [AvaloniaFact]
    public void SelectAll_External_False_Unchecks_All_Enabled_Children()
    {
        var group = new AvCheckBoxGroup
        {
            ItemsSource = new[] { "a", "b", "c" },
            SelectedValues = new System.Collections.ObjectModel.Collection<object> { "a", "b", "c" }
        };
        var window = CheckBoxGroupMount.Mount(group);
        Assert.Equal(3, Realized(group).Count(cb => cb.IsChecked == true));

        group.SelectAll = false;

        var children = Realized(group);
        Assert.All(children, cb => Assert.Equal(false, cb.IsChecked));
        Assert.Empty(group.SelectedValues!);

        window.Close();
    }

    [AvaloniaFact]
    public void Changing_SelectedValues_Collection_Resyncs_Children()
    {
        var group = new AvCheckBoxGroup { ItemsSource = new[] { "a", "b" } };
        var window = CheckBoxGroupMount.Mount(group);

        var children = Realized(group);
        group.SelectedValues!.Add("a"); // 外部向集合追加 → 子项同步勾选

        Assert.Equal(true, children[0].IsChecked);
        Assert.Equal(false, children[1].IsChecked);

        window.Close();
    }
}

/// <summary>
/// AvCheckBoxGroup 组级禁用传导测试。
/// <para>详细规格：<c>Av.CheckBox.md</c> §3 —— <c>IsEnabled=false</c> 时所有子 AvCheckBox.IsEnabled 强制为 false。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxGroupEnabledPropagationTests
{
    [AvaloniaFact]
    public void Group_Disabled_Forces_Children_Disabled()
    {
        var group = new AvCheckBoxGroup
        {
            IsEnabled = false,
            ItemsSource = new[] { "a", "b" }
        };
        var window = CheckBoxGroupMount.Mount(group);

        var children = group.GetRealizedContainers().OfType<AvCheckBox>().ToList();
        Assert.Equal(2, children.Count);
        Assert.All(children, cb => Assert.False(cb.IsEnabled));

        window.Close();
    }
}

/// <summary>
/// AvCheckBoxGroup 伪类测试。
/// <para>详细规格：<c>Av.CheckBox.md</c> §13 —— <c>:orientation-*</c> / <c>:grid</c> / <c>:error</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxGroupPseudoClassTests
{
    [AvaloniaFact]
    public void Orientation_Changes_Update_PseudoClasses()
    {
        var group = new AvCheckBoxGroup();
        Assert.Contains(":orientation-horizontal", group.Classes);

        group.Orientation = Orientation.Vertical;
        Assert.Contains(":orientation-vertical", group.Classes);
        Assert.DoesNotContain(":orientation-horizontal", group.Classes);
    }

    [AvaloniaFact]
    public void Columns_GreaterThanZero_Adds_Grid_PseudoClass()
    {
        var group = new AvCheckBoxGroup();
        Assert.DoesNotContain(":grid", group.Classes);

        group.Columns = 3;
        Assert.Contains(":grid", group.Classes);

        group.Columns = 0;
        Assert.DoesNotContain(":grid", group.Classes);
    }

    [AvaloniaFact]
    public void HasError_Updates_Error_PseudoClass()
    {
        var group = new AvCheckBoxGroup();
        Assert.DoesNotContain(":error", group.Classes);

        group.HasError = true;
        Assert.Contains(":error", group.Classes);

        group.HasError = false;
        Assert.DoesNotContain(":error", group.Classes);
    }
}
