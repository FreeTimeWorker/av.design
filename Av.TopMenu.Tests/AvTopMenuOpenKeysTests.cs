using Avalonia;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Events;
using Av.TopMenu.Controls;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenu OpenKeys 弹出链集合测试：外部替换、无效键过滤、单一链约束、diff 事件。
/// <para>详细规格：<c>Av.TopMenu.md</c> §2.1 / §12.1 单一弹出链不变量 / §11 边界规则 ⑥。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuOpenKeysTests
{
    [AvaloniaFact]
    public void OpenKeys_Defaults_To_Null()
    {
        var menu = new AvTopMenu();
        Assert.Null(menu.OpenKeys);
    }

    [AvaloniaFact]
    public void OpenKeys_Invalid_Keys_Are_Coerced_Away()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };

        menu.OpenKeys = new[] { "products", "nope", null! };

        var open = menu.OpenKeys!.ToList();
        Assert.Single(open);
        Assert.Contains("products", open);
    }

    [AvaloniaFact]
    public void OpenKeys_Null_Value_Treated_As_Empty()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        menu.OpenKeys = new[] { "products" };
        Assert.Single(menu.OpenKeys!);

        menu.OpenKeys = null;
        Assert.NotNull(menu.OpenKeys);
        Assert.Empty(menu.OpenKeys!);
    }

    [AvaloniaFact]
    public void OpenKeysChanged_Raised_With_Diff_On_External_Replace()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        menu.OpenKeys = new[] { "products" };

        NavMenuOpenKeysChangedEventArgs? captured = null;
        menu.OpenKeysChanged += (_, e) => captured = e;

        menu.OpenKeys = new[] { "item-a" };

        Assert.NotNull(captured);
        Assert.Equal(new[] { "item-a" }, captured!.AddedKeys);
        Assert.Equal(new[] { "products" }, captured.RemovedKeys);
    }

    [AvaloniaFact]
    public void OpenKeys_Set_Before_ItemsSource_Cleaned_After()
    {
        // ItemsSource 未就绪时 Coerce 不拦截
        var menu = new AvTopMenu { OpenKeys = new[] { "products", "ghost" } };
        Assert.Equal(2, menu.OpenKeys!.Count());

        NavMenuOpenKeysChangedEventArgs? captured = null;
        menu.OpenKeysChanged += (_, e) => captured = e;

        menu.ItemsSource = TestTopMenuData.BuildThreeLevel();

        Assert.Single(menu.OpenKeys!);
        Assert.Contains("products", menu.OpenKeys!);
        Assert.NotNull(captured);
        Assert.Contains("ghost", captured!.RemovedKeys);
    }

    // ---- 单一链约束（§12.1）：需要一级项控件存在（模板夹具）才能判定根级 ----

    [AvaloniaFact]
    public void SingleChain_First_Root_Key_Wins_Others_Ignored()
    {
        var fixture = new TopMenuFixture(TestTopMenuData.BuildLeafRoots());

        fixture.Menu.OpenKeys = new[] { "root1", "root2", "root3" };

        var open = fixture.Menu.OpenKeys!.ToList();
        Assert.Single(open);
        Assert.Contains("root1", open);
        Assert.DoesNotContain("root2", open);
        Assert.DoesNotContain("root3", open);
    }

    [AvaloniaFact]
    public void SingleChain_Keys_Outside_Chain_Root_Path_Ignored()
    {
        // root1 为链根（叶子，无子孙）→ root2 及其子孙 root2 路径键全部忽略
        var items = new List<Av.NavMenu.Models.IHierarchicalMenuItem>
        {
            new Av.NavMenu.Models.NavMenuItem("root1", "根1"),
            new Av.NavMenu.Models.NavMenuItem("root2", "根2", new[]
            {
                new Av.NavMenu.Models.NavMenuItem("root2-c1", "根2子1"),
            }),
        };
        var fixture = new TopMenuFixture(items);

        fixture.Menu.OpenKeys = new[] { "root1", "root2", "root2-c1" };

        var open = fixture.Menu.OpenKeys!.ToList();
        Assert.Single(open);
        Assert.Contains("root1", open);
    }

    [AvaloniaFact]
    public void SingleChain_Descendants_Of_Chain_Root_Are_Kept()
    {
        // 链根 root1 有子级 root1-c1：链根 + 其路径子孙保留（依赖 headless Popup 可用性）
        var items = new List<Av.NavMenu.Models.IHierarchicalMenuItem>
        {
            new Av.NavMenu.Models.NavMenuItem("root1", "根1", new[]
            {
                new Av.NavMenu.Models.NavMenuItem("root1-c1", "根1子1"),
            }),
            new Av.NavMenu.Models.NavMenuItem("root2", "根2", new[]
            {
                new Av.NavMenu.Models.NavMenuItem("root2-c1", "根2子1"),
            }),
        };
        var fixture = new TopMenuFixture(items);

        fixture.Menu.OpenKeys = new[] { "root1", "root1-c1", "root2" };

        var open = fixture.Menu.OpenKeys!.ToList();
        Assert.Equal(2, open.Count);
        Assert.Contains("root1", open);
        Assert.Contains("root1-c1", open);
        Assert.DoesNotContain("root2", open);
    }

    [AvaloniaFact]
    public void OpenKeys_TwoWay_Binding_Syncs_Both_Directions()
    {
        // 回归：与 NavMenu 同源缺陷（P0-2）——CoerceOpenKeys 曾每次返回新实例导致
        // TwoWay 绑定无限回环（StackOverflow）。修复后恢复 TwoWay 验证。
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        var vm = new TopMenuVm();
        menu.Bind(AvTopMenu.OpenKeysProperty, new Binding
        {
            Path = nameof(TopMenuVm.OpenKeys),
            Mode = BindingMode.TwoWay,
            Source = vm,
        });

        // 源 → 控件
        vm.OpenKeys = new[] { "products" };
        Assert.Contains("products", menu.OpenKeys!);

        // 控件 → 源（TwoWay 写回，链内子孙）
        menu.OpenKeys = new[] { "products", "item-a" };
        Assert.Contains("item-a", vm.OpenKeys!);
    }
}
