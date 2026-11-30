using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Av.RadioButton.Controls;
using Av.RadioButton.Enums;
using Av.RadioButton.Events;
using Av.RadioButton.Models;
using Xunit;

namespace Av.RadioButton.Tests;

/// <summary>
/// AvRadioGroup 属性默认值测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §3。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupDefaultsTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var group = new AvRadioGroup();
        Assert.Null(group.SelectedValue);
        Assert.Null(group.GroupName);
        Assert.Equal(Orientation.Vertical, group.Orientation);
        Assert.Equal(0, group.Columns);
        Assert.Equal(8d, group.ItemSpacing);
        Assert.Equal(8d, group.RowSpacing);
        Assert.Equal(RadioButtonSize.MD, group.Size);
        Assert.Equal(RadioGroupVariant.Line, group.Variant);
        Assert.False(group.HasError);
        Assert.Null(group.ErrorMessage);
        Assert.Null(group.LabelPath);
        Assert.Null(group.ValuePath);
        Assert.Null(group.DisabledPath);
        Assert.Null(group.SelectedItem);
        Assert.False(group.IsAnySelected);
    }
}

/// <summary>
/// AvRadioGroup 选中联动测试：子项选中 → 同组其他子项置 false → SelectedValue → SelectionChanged。
/// <para>详细规格：<c>Av.RadioButton.md</c> §5 / §8 / §9。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupSelectionTests
{
    [AvaloniaFact]
    public void Checking_Child_Sets_SelectedValue_And_Unchecks_Siblings()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b", "c" } };
        var window = RadioGroupMount.Mount(group);

        RadioGroupSelectionChangedEventArgs? captured = null;
        group.SelectionChanged += (_, e) => captured = e;

        var children = RadioGroupMount.Realized(group);
        children[1].IsChecked = true; // 用户点击 → 选中 b

        Assert.Equal("b", group.SelectedValue);
        Assert.Equal(false, children[0].IsChecked);
        Assert.Equal(true, children[1].IsChecked);
        Assert.Equal(false, children[2].IsChecked);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldValue);
        Assert.Equal("b", captured.NewValue);
        Assert.Null(captured.OldItem);
        Assert.Equal("b", captured.NewItem);
        Assert.Same(group, captured.Source);

        window.Close();
    }

    [AvaloniaFact]
    public void Selecting_Another_Child_Switches_Selection_With_Old_And_New()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        var children = RadioGroupMount.Realized(group);
        children[0].IsChecked = true;
        Assert.Equal("a", group.SelectedValue);

        RadioGroupSelectionChangedEventArgs? captured = null;
        group.SelectionChanged += (_, e) => captured = e;

        children[1].IsChecked = true;

        Assert.Equal("b", group.SelectedValue);
        Assert.Equal(false, children[0].IsChecked);
        Assert.NotNull(captured);
        Assert.Equal("a", captured!.OldValue);
        Assert.Equal("b", captured.NewValue);
        Assert.Equal("a", captured.OldItem);
        Assert.Equal("b", captured.NewItem);

        window.Close();
    }

    [AvaloniaFact]
    public void Clicking_Already_Selected_Child_Keeps_Selection()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        var children = RadioGroupMount.Realized(group);
        children[0].IsChecked = true;

        var changeEvents = 0;
        group.SelectionChanged += (_, _) => changeEvents++;

        children[0].IsChecked = true; // 点击已选中项保持选中，不产生变更通知

        Assert.Equal("a", group.SelectedValue);
        Assert.Equal(0, changeEvents);

        window.Close();
    }

    [AvaloniaFact]
    public void Programmatic_SelectedValue_Checks_Matching_Child_Without_SelectionChanging()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);

        var changingCount = 0;
        // 显式 Tunnel 路由订阅（绕过组件 CLR 包装的缺陷，见 SelectionChangingWrapper 测试）
        group.AddHandler(AvRadioGroup.SelectionChangingEvent, (_, _) => changingCount++, RoutingStrategies.Tunnel);

        group.SelectedValue = "b"; // 编程式赋值（绑定场景）

        var children = RadioGroupMount.Realized(group);
        Assert.Equal(true, children[1].IsChecked);
        Assert.Equal(false, children[0].IsChecked);
        Assert.Equal(0, changingCount); // 仅用户交互触发 SelectionChanging
        Assert.Equal("b", group.SelectedItem);
        Assert.True(group.IsAnySelected);

        window.Close();
    }

    [AvaloniaFact]
    public void Programmatic_SelectedValue_Null_Unchecks_All()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        group.SelectedValue = "a";
        Assert.True(group.IsAnySelected);

        group.SelectedValue = null;

        Assert.All(RadioGroupMount.Realized(group), rb => Assert.False(rb.IsChecked));
        Assert.False(group.IsAnySelected);
        Assert.Null(group.SelectedItem);

        window.Close();
    }
}

/// <summary>
/// AvRadioGroup 派生属性（SelectedItem / IsAnySelected）与子项选中路径联动测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §3 —— <c>SelectedItem</c> 为当前选中项原始对象；
/// <c>IsAnySelected</c> 反映组内是否有任一子项被选中。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupDerivedStateTests
{
    [AvaloniaFact]
    public void SelectedItem_And_IsAnySelected_Reflect_Child_Selection()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);

        RadioGroupMount.Realized(group)[1].IsChecked = true; // 子项点击路径

        Assert.Equal("b", group.SelectedItem);
        Assert.True(group.IsAnySelected);

        window.Close();
    }

    [AvaloniaFact]
    public void SelectedItem_And_IsAnySelected_Reset_When_Selection_Cleared_Via_Child()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        group.SelectedValue = "a";
        Assert.True(group.IsAnySelected);
        Assert.Equal("a", group.SelectedItem);

        // 子项路径切换 → 派生属性应跟随
        RadioGroupMount.Realized(group)[1].IsChecked = true;

        Assert.Equal("b", group.SelectedItem);
        Assert.True(group.IsAnySelected);

        window.Close();
    }
}

/// <summary>
/// AvRadioGroup SelectionChanging 拦截测试（Tunnel 路由，可取消）。
/// <para>详细规格：<c>Av.RadioButton.md</c> §5 / §8 —— 可取消，用于"未保存提示"等拦截场景；
/// Cancel=true 应回滚子项状态且 SelectedValue 不变。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupSelectionChangingTests
{
    [AvaloniaFact]
    public void SelectionChanging_Raised_With_Old_And_New_Value_On_User_Interaction()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        var children = RadioGroupMount.Realized(group);
        children[0].IsChecked = true;

        RadioGroupSelectionChangingEventArgs? captured = null;
        // 显式 Tunnel 路由订阅（绕过组件 CLR 事件包装缺陷，见下方 Wrapper 测试）
        group.AddHandler(AvRadioGroup.SelectionChangingEvent,
            (_, e) => captured = e, RoutingStrategies.Tunnel);

        children[1].IsChecked = true;

        Assert.NotNull(captured);
        Assert.Equal("a", captured!.OldValue);
        Assert.Equal("b", captured.NewValue);

        window.Close();
    }

    [AvaloniaFact]
    public void SelectionChanging_Wrapper_Subscription_Is_Never_Invoked()
    {
        // 文档示例（XAML 事件 / C# +=）依赖 CLR 事件包装，而包装内部 AddHandler 使用默认
        // 路由策略（Direct | Bubble），不含 Tunnel —— Tunnel 事件永远到不了该处理器。
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        var children = RadioGroupMount.Realized(group);
        children[0].IsChecked = true;

        var count = 0;
        group.SelectionChanging += (_, _) => count++;

        children[1].IsChecked = true;

        Assert.Equal(1, count); // 规格：处理器应被调用

        window.Close();
    }

    [AvaloniaFact]
    public void SelectionChanging_Cancel_Keeps_SelectedValue_And_Rolls_Back_Child()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        var children = RadioGroupMount.Realized(group);
        children[0].IsChecked = true;
        Assert.Equal("a", group.SelectedValue);

        group.AddHandler(AvRadioGroup.SelectionChangingEvent,
            (_, e) => e.Cancel = true, RoutingStrategies.Tunnel);

        children[1].IsChecked = true; // 用户点击 b，被拦截

        // 规格：取消后 SelectedValue 不变，且子项状态回滚（b 不应保持选中，a 保持选中）
        Assert.Equal("a", group.SelectedValue);
        Assert.False(children[1].IsChecked);
        Assert.True(children[0].IsChecked);

        window.Close();
    }

    [AvaloniaFact]
    public void SelectionChanging_Not_Raised_For_Programmatic_SelectedValue()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);
        var count = 0;
        group.AddHandler(AvRadioGroup.SelectionChangingEvent, (_, _) => count++, RoutingStrategies.Tunnel);

        group.SelectedValue = "a";
        group.SelectedValue = "b";
        group.SelectedValue = null;

        Assert.Equal(0, count);

        window.Close();
    }
}

/// <summary>
/// AvRadioGroup GroupName 透传 / 容器外互斥隔离测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §3 / §9。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupGroupNameTests
{
    [AvaloniaFact]
    public void GroupName_Is_Passed_To_Children()
    {
        var group = new AvRadioGroup { GroupName = "gender", ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);

        var children = RadioGroupMount.Realized(group);
        Assert.Equal("gender", children[0].GroupName);
        Assert.Equal("gender", children[1].GroupName);

        window.Close();
    }

    [AvaloniaFact]
    public void Default_GroupName_Uses_Internal_Guid_When_Not_Set()
    {
        var group = new AvRadioGroup { ItemsSource = new[] { "a" } };
        var window = RadioGroupMount.Mount(group);

        var child = RadioGroupMount.Realized(group).Single();
        Assert.NotNull(child.GroupName);
        Assert.StartsWith("AvRadioGroup_", child.GroupName);

        window.Close();
    }

    [AvaloniaFact]
    public void GroupName_Change_Propagates_To_Children()
    {
        var group = new AvRadioGroup { GroupName = "g1", ItemsSource = new[] { "a" } };
        var window = RadioGroupMount.Mount(group);

        group.GroupName = "g2";

        Assert.Equal("g2", RadioGroupMount.Realized(group).Single().GroupName);

        window.Close();
    }

    [AvaloniaFact]
    public void Child_With_Explicit_GroupName_Is_Not_Overridden()
    {
        var explicitChild = new AvRadioButton { GroupName = "custom", Label = "X" };
        var group = new AvRadioGroup { GroupName = "g1", ItemsSource = new object[] { "a", explicitChild } };
        var window = RadioGroupMount.Mount(group);

        var children = RadioGroupMount.Realized(group);
        Assert.Equal("g1", children[0].GroupName);
        Assert.Equal("custom", children[1].GroupName);

        window.Close();
    }
}

/// <summary>
/// AvRadioGroup 数据源映射与反查测试（SelectedItem / FindItemByValue 各种形态）。
/// <para>详细规格：<c>Av.RadioButton.md</c> §3 / §9 —— RadioOption / string / AvRadioButton / 反射路径。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupItemResolutionTests
{
    [AvaloniaFact]
    public void RadioOption_Items_Resolve_SelectedItem_To_Option()
    {
        var opt1 = new RadioOption { Value = "x", Label = "X" };
        var opt2 = new RadioOption { Value = "y", Label = "Y" };
        var group = new AvRadioGroup { ItemsSource = new[] { opt1, opt2 } };
        var window = RadioGroupMount.Mount(group);

        group.SelectedValue = "y"; // 编程式 → 走 OnSelectedValueChanged → RecalculateSelectedItem

        Assert.Same(opt2, group.SelectedItem);
        Assert.Equal("Y", RadioGroupMount.Realized(group)[1].Label);
        Assert.Equal("y", RadioGroupMount.Realized(group)[1].Value);

        window.Close();
    }

    [AvaloniaFact]
    public void AvRadioButton_Items_Resolve_SelectedItem_To_Button()
    {
        var rb1 = new AvRadioButton { Value = "v1", Label = "One" };
        var rb2 = new AvRadioButton { Value = "v2", Label = "Two" };
        var group = new AvRadioGroup { ItemsSource = new object[] { rb1, rb2 } };
        var window = RadioGroupMount.Mount(group);

        group.SelectedValue = "v1";

        Assert.Same(rb1, group.SelectedItem);
        Assert.Equal("v1", group.SelectedValue);

        window.Close();
    }

    [AvaloniaFact]
    public void Object_Items_With_ValuePath_Resolve_SelectedItem()
    {
        var item1 = new Country { Name = "中国", Code = "CN" };
        var item2 = new Country { Name = "美国", Code = "US" };
        var group = new AvRadioGroup
        {
            ItemsSource = new[] { item1, item2 },
            LabelPath = "Name",
            ValuePath = "Code",
        };
        var window = RadioGroupMount.Mount(group);

        group.SelectedValue = "US";

        Assert.Same(item2, group.SelectedItem);
        Assert.Equal("US", group.SelectedValue);
        Assert.Equal("美国", RadioGroupMount.Realized(group)[1].Label);

        window.Close();
    }

    [AvaloniaFact]
    public void DisabledPath_Maps_To_Child_IsEnabled()
    {
        var group = new AvRadioGroup
        {
            ItemsSource = new[]
            {
                new Country { Name = "A", Code = "a", IsUnavailable = false },
                new Country { Name = "B", Code = "b", IsUnavailable = true },
            },
            LabelPath = "Name",
            ValuePath = "Code",
            DisabledPath = "IsUnavailable",
        };
        var window = RadioGroupMount.Mount(group);

        var children = RadioGroupMount.Realized(group);
        Assert.True(children[0].IsEnabled);
        Assert.False(children[1].IsEnabled);

        window.Close();
    }

    [AvaloniaFact]
    public void Group_IsEnabled_Forces_Children_Disabled()
    {
        var group = new AvRadioGroup { IsEnabled = false, ItemsSource = new[] { "a", "b" } };
        var window = RadioGroupMount.Mount(group);

        Assert.All(RadioGroupMount.Realized(group), rb => Assert.False(rb.IsEnabled));

        window.Close();
    }

    private sealed class Country
    {
        public string? Name { get; set; }
        public string? Code { get; set; }
        public bool IsUnavailable { get; set; }
    }
}

/// <summary>
/// AvRadioGroup 伪类测试。
/// <para>详细规格：<c>Av.RadioButton.md</c> §13 —— <c>:variant-*</c> / <c>:orientation-*</c> / <c>:grid</c> / <c>:error</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvRadioGroupPseudoClassTests
{
    [AvaloniaFact]
    public void Variant_Changes_Update_PseudoClasses()
    {
        var group = new AvRadioGroup();
        Assert.Contains(":variant-line", group.Classes);

        group.Variant = RadioGroupVariant.Button;
        Assert.Contains(":variant-button", group.Classes);
        Assert.DoesNotContain(":variant-line", group.Classes);
    }

    [AvaloniaFact]
    public void Orientation_Changes_Update_PseudoClasses()
    {
        var group = new AvRadioGroup();
        Assert.Contains(":orientation-vertical", group.Classes);

        group.Orientation = Orientation.Horizontal;
        Assert.Contains(":orientation-horizontal", group.Classes);
        Assert.DoesNotContain(":orientation-vertical", group.Classes);
    }

    [AvaloniaFact]
    public void Columns_GreaterThanZero_Adds_Grid_PseudoClass()
    {
        var group = new AvRadioGroup();
        Assert.DoesNotContain(":grid", group.Classes);

        group.Columns = 2;
        Assert.Contains(":grid", group.Classes);

        group.Columns = 0;
        Assert.DoesNotContain(":grid", group.Classes);
    }

    [AvaloniaFact]
    public void HasError_Updates_Error_PseudoClass()
    {
        var group = new AvRadioGroup();
        Assert.DoesNotContain(":error", group.Classes);

        group.HasError = true;
        Assert.Contains(":error", group.Classes);

        group.HasError = false;
        Assert.DoesNotContain(":error", group.Classes);
    }
}
