using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Select;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// Select 筛选属性测试（FilterText / IsFilterEnabled）。
/// <para>详细规格：<c>Av.Select.md</c> §2.5 / §5。实际过滤执行依赖模板内 PART_ItemsControl
/// （OnFilterTextChanged → ApplyFilter），headless 下不引入组件主题，因此仅验证属性层行为；
/// 过滤链路本身属于模板依赖，见测试环境限制说明。</para>
/// </summary>
[Collection("Avalonia")]
public class SelectFilterTests
{
    [AvaloniaFact]
    public void FilterText_RoundTrip_Persists()
    {
        var select = new Select();
        Assert.Null(select.FilterText);

        select.FilterText = "abc";
        Assert.Equal("abc", select.FilterText);

        select.FilterText = null;
        Assert.Null(select.FilterText);
    }

    [AvaloniaFact]
    public void IsFilterEnabled_Toggles_Persist()
    {
        var select = new Select();
        Assert.True(select.IsFilterEnabled);

        select.IsFilterEnabled = false;
        Assert.False(select.IsFilterEnabled);

        select.IsFilterEnabled = true;
        Assert.True(select.IsFilterEnabled);
    }
}

/// <summary>
/// Select IsDropDownOpen 属性行为测试。
/// <para>详细规格：<c>Av.Select.md</c> §2.3 / §6。外点关闭依赖全局 PointerPressed（Tunnel），
/// headless 难以模拟真实指针，此处仅验证属性开关与事件侧的无异常路径。</para>
/// </summary>
[Collection("Avalonia")]
public class SelectDropDownOpenTests
{
    [AvaloniaFact]
    public void IsDropDownOpen_Defaults_To_False_And_Toggles()
    {
        var select = new Select();
        Assert.False(select.IsDropDownOpen);

        select.IsDropDownOpen = true;
        Assert.True(select.IsDropDownOpen);

        select.IsDropDownOpen = false;
        Assert.False(select.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void IsDropDownOpen_Changes_Do_Not_Throw_Without_Template()
    {
        // 无模板环境下开关下拉不应抛异常（内部部件均为 null 且有守卫 / catch）
        var select = new Select();
        select.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        select.IsDropDownOpen = false;
        Dispatcher.UIThread.RunJobs();

        Assert.False(select.IsDropDownOpen);
    }
}

/// <summary>
/// Select 清除按钮行为测试（单/多选清空 SelectedItem / SelectedItems / SelectedValue / SelectedValues）。
/// <para>详细规格：<c>Av.Select.md</c> §2.6 / §4 —— 清除按钮一键清空所有已选项。
/// 组件模板不在测试 App 内，这里在测试内构造仅含 PART_ClearButton / PART_ToggleButton 的最小模板
/// 触发 OnApplyTemplate，从而驱动 <c>OnClearButtonClick</c> 逻辑。</para>
/// </summary>
[Collection("Avalonia")]
public class SelectClearButtonTests
{
    private static IControlTemplate BuildMinimalTemplate()
    {
        return new FuncControlTemplate((control, scope) =>
        {
            var clear = new Button { Name = "PART_ClearButton", Content = "×" };
            var toggle = new Button { Name = "PART_ToggleButton", Content = "v" };
            scope.Register("PART_ClearButton", clear);
            scope.Register("PART_ToggleButton", toggle);
            var grid = new Grid { Children = { clear, toggle } };
            return grid;
        });
    }

    private static (Select select, Button clearButton, Window window) MountClearable()
    {
        var select = new Select { Template = BuildMinimalTemplate() };
        var window = new Window { Width = 300, Height = 120, Content = select };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var clearButton = select.GetVisualDescendants()
            .OfType<Button>()
            .First(b => b.Name == "PART_ClearButton");
        return (select, clearButton, window);
    }

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void ClearButton_Clears_Single_Selection()
    {
        var (select, clearButton, window) = MountClearable();
        select.ItemsSource = new[] { "a", "b" };
        select.SelectSingleItem("a");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("a", select.SelectedItem);
        Assert.Equal("a", select.SelectedValue);

        Click(clearButton);

        Assert.Null(select.SelectedItem);
        Assert.Null(select.SelectedValue);

        window.Close();
    }

    [AvaloniaFact]
    public void ClearButton_Clears_Multi_Selection()
    {
        var (select, clearButton, window) = MountClearable();
        select.IsMultiSelect = true;
        select.ItemsSource = new[] { "a", "b" };
        select.ToggleItemSelection("a");
        select.ToggleItemSelection("b");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, select.SelectedItems!.Count);

        Click(clearButton);

        Assert.Empty(select.SelectedItems!);
        Assert.Empty(select.SelectedValues!);

        window.Close();
    }
}
