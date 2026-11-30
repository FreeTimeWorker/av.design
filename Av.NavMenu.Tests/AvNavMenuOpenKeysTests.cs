using Avalonia;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Controls;
using Av.NavMenu.Events;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// AvNavMenu OpenKeys 展开集合测试：外部替换、Coerce 无效键过滤、diff 事件、TwoWay。
/// <para>详细规格：<c>Av.NavMenu.md</c> §12.4 / §12.5 ⑥。</para>
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuOpenKeysTests
{
    [AvaloniaFact]
    public void OpenKeys_Defaults_To_Null()
    {
        var menu = new AvNavMenu();
        Assert.Null(menu.OpenKeys);
    }

    [AvaloniaFact]
    public void OpenKeys_External_Replace_Is_Reflected()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };

        menu.OpenKeys = new[] { "settings" };

        Assert.NotNull(menu.OpenKeys);
        Assert.Single(menu.OpenKeys!);
        Assert.Contains("settings", menu.OpenKeys!);
    }

    [AvaloniaFact]
    public void OpenKeys_Invalid_Keys_Are_Coerced_Away()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };

        menu.OpenKeys = new[] { "settings", "nope", "security", null! };

        var open = menu.OpenKeys!.ToList();
        Assert.Equal(2, open.Count);
        Assert.Contains("settings", open);
        Assert.Contains("security", open);
        Assert.DoesNotContain("nope", open);
    }

    [AvaloniaFact]
    public void OpenKeys_Null_Value_Treated_As_Empty()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.OpenKeys = new[] { "settings" };
        Assert.Single(menu.OpenKeys!);

        menu.OpenKeys = null;
        Assert.NotNull(menu.OpenKeys);
        Assert.Empty(menu.OpenKeys!);
    }

    [AvaloniaFact]
    public void OpenKeys_Set_Before_ItemsSource_Cleaned_After()
    {
        // ItemsSource 未就绪时 Coerce 不拦截（XAML 中 OpenKeys 通常先于 ItemsSource）
        var menu = new AvNavMenu { OpenKeys = new[] { "settings", "ghost" } };
        Assert.Equal(2, menu.OpenKeys!.Count());
        NavMenuOpenKeysChangedEventArgs? captured = null;
        menu.OpenKeysChanged += (_, e) => captured = e;

        menu.ItemsSource = TestMenuData.BuildThreeLevel();

        // 数据源就绪后失效键被清理并写回
        Assert.Single(menu.OpenKeys!);
        Assert.Contains("settings", menu.OpenKeys!);
        Assert.NotNull(captured);
        Assert.Contains("ghost", captured!.RemovedKeys);
    }

    [AvaloniaFact]
    public void OpenKeysChanged_Raised_With_Diff_On_External_Replace()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.OpenKeys = new[] { "settings" };

        NavMenuOpenKeysChangedEventArgs? captured = null;
        menu.OpenKeysChanged += (_, e) => captured = e;

        menu.OpenKeys = new[] { "security" };

        Assert.NotNull(captured);
        Assert.Equal(new[] { "security" }, captured!.AddedKeys);
        Assert.Equal(new[] { "settings" }, captured.RemovedKeys);
    }

    [AvaloniaFact]
    public void OpenKeysChanged_Not_Raised_When_No_Actual_Change()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.OpenKeys = new[] { "settings" };
        var count = 0;
        menu.OpenKeysChanged += (_, _) => count++;

        menu.OpenKeys = new[] { "settings" }; // 集合内容一致

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void OpenKeys_Duplicate_Keys_Coerced_To_Set()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };

        menu.OpenKeys = new[] { "settings", "settings", "settings" };

        Assert.Single(menu.OpenKeys!);
    }

    [AvaloniaFact]
    public void OpenKeys_TwoWay_Binding_Syncs_Both_Directions()
    {
        // 回归：曾因 CoerceOpenKeys 每次返回新 HashSet 实例破坏 Avalonia 绑定"同引用不重推"
        // 收敛机制导致 目标↔源 无限回环（StackOverflow，P0-2）。修复后恢复 TwoWay 验证。
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        var vm = new MenuVm();
        menu.Bind(AvNavMenu.OpenKeysProperty, new Binding
        {
            Path = nameof(MenuVm.OpenKeys),
            Mode = BindingMode.TwoWay,
            Source = vm,
        });

        // 源 → 控件
        vm.OpenKeys = new[] { "settings" };
        Assert.Contains("settings", menu.OpenKeys!);

        // 控件 → 源（TwoWay 写回）
        menu.OpenKeys = new[] { "settings", "security" };
        Assert.Contains("security", vm.OpenKeys!);
    }

    [AvaloniaFact]
    public void OpenKeys_Change_Refreshes_Flat_Visibility()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.SelectedKey = "security-log"; // AutoExpandParent 自动展开
        Assert.Contains("settings", menu.OpenKeys!);

        // 折叠 settings → 子孙 security / security-log 一并清理（§12.4 要点 2）
        menu.OpenKeys = new[] { "settings" };
        var open = menu.OpenKeys!.ToList();
        Assert.Contains("settings", open);
        Assert.DoesNotContain("security", open);

        // 全部折叠
        menu.OpenKeys = Array.Empty<string>();
        Assert.Empty(menu.OpenKeys!);

        // 折叠后选中另一深层节点（值变化才触发）→ AutoExpandParent 重新展开祖先链
        menu.SelectedKey = "profile";
        Assert.Contains("settings", menu.OpenKeys!);
        Assert.Equal("profile", menu.SelectedItem!.Key);
    }
}
