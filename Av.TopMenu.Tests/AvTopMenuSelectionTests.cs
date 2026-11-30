using Avalonia;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.TopMenu.Controls;
using Xunit;

namespace Av.TopMenu.Tests;

/// <summary>
/// AvTopMenu 选中逻辑测试：SelectedKey/SelectedItem 反查、SelectionChanged 事件、AutoExpandParent 边界。
/// <para>详细规格：<c>Av.TopMenu.md</c> §2.4 / §4 / §11 边界规则（复用 NavMenu §12.5 语义）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTopMenuSelectionTests
{
    [AvaloniaFact]
    public void SelectedKey_Sets_SelectedItem_By_Reverse_Lookup()
    {
        var items = TestTopMenuData.BuildThreeLevel();
        var menu = new AvTopMenu { ItemsSource = items };

        menu.SelectedKey = "home";

        Assert.Equal("home", menu.SelectedKey);
        Assert.Equal("home", menu.SelectedItem!.Key);
        Assert.Same(items[0], menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedItem_Null_When_No_Selection()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_Change_Raises_SelectionChanged_With_Old_New_Programmatic()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        NavMenuSelectionChangedEventArgs? captured = null;
        menu.SelectionChanged += (_, e) => captured = e;

        menu.SelectedKey = "home";
        menu.SelectedKey = "about";

        Assert.NotNull(captured);
        Assert.Equal("home", captured!.OldKey);
        Assert.Equal("about", captured.NewKey);
        Assert.Equal("about", captured.SelectedItem!.Key);
        Assert.Equal(NavMenuSelectionSource.Programmatic, captured.Source);
    }

    [AvaloniaFact]
    public void SelectedKey_Clear_Raises_Event_With_Null_NewKey()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        menu.SelectedKey = "home";

        NavMenuSelectionChangedEventArgs? captured = null;
        menu.SelectionChanged += (_, e) => captured = e;

        menu.SelectedKey = null;

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.NotNull(captured);
        Assert.Equal("home", captured!.OldKey);
        Assert.Null(captured.NewKey);
    }

    [AvaloniaFact]
    public void SelectedKey_Invalid_Key_Falls_Back_To_Null_With_Event()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        menu.SelectedKey = "home"; // 先建立合法选中

        NavMenuSelectionChangedEventArgs? captured = null;
        menu.SelectionChanged += (_, e) => captured = e;

        menu.SelectedKey = "nope"; // 无效键 → 回退 null

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem); // 规格 §2.4：无效键时 SelectedItem 为 null
        Assert.NotNull(captured);
        Assert.Equal("home", captured!.OldKey);
        Assert.Null(captured.NewKey);
        Assert.Equal(NavMenuSelectionSource.Programmatic, captured.Source);
    }

    [AvaloniaFact]
    public void AutoExpandParent_Opens_Ancestor_Keys_When_Selecting_Deep_Node()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };

        menu.SelectedKey = "item-b1";

        Assert.Equal("item-b1", menu.SelectedKey);
        Assert.Equal("item-b1", menu.SelectedItem!.Key);
        var open = menu.OpenKeys!.ToList();
        Assert.Contains("products", open);
        Assert.Contains("item-b", open);
    }

    [AvaloniaFact]
    public void AutoExpandParent_Selecting_Deep_Node_Raises_OpenKeysChanged_With_Ancestors()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        NavMenuOpenKeysChangedEventArgs? captured = null;
        menu.OpenKeysChanged += (_, e) => captured = e;

        menu.SelectedKey = "item-b1";

        Assert.NotNull(captured);
        Assert.Contains("products", captured!.AddedKeys);
        Assert.Contains("item-b", captured.AddedKeys);
        Assert.Empty(captured.RemovedKeys);
    }

    [AvaloniaFact]
    public void AutoExpandParent_False_Keeps_SelectedKey_For_Hidden_Node()
    {
        var menu = new AvTopMenu
        {
            ItemsSource = TestTopMenuData.BuildThreeLevel(),
            AutoExpandParent = false,
        };
        var count = 0;
        menu.SelectionChanged += (_, _) => count++;

        menu.SelectedKey = "item-b1"; // 弹出链未开 → 不可见

        // 边界③：保持 SelectedKey 不变，仅警告
        Assert.Equal("item-b1", menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void AutoExpandParent_False_Root_Selection_Still_Works()
    {
        var menu = new AvTopMenu
        {
            ItemsSource = TestTopMenuData.BuildThreeLevel(),
            AutoExpandParent = false,
        };

        menu.SelectedKey = "home";

        Assert.Equal("home", menu.SelectedItem!.Key);
    }

    [AvaloniaFact]
    public void Selecting_Hidden_Node_Falls_Back_To_Null()
    {
        var items = new List<Av.NavMenu.Models.IHierarchicalMenuItem>
        {
            new Av.NavMenu.Models.NavMenuItem("hidden", "隐藏", new[]
            {
                new Av.NavMenu.Models.NavMenuItem("hidden-child", "子"),
            }) { IsVisible = false },
        };
        var menu = new AvTopMenu { ItemsSource = items };

        menu.SelectedKey = "hidden-child";

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_Set_Before_ItemsSource_Resolves_After()
    {
        var menu = new AvTopMenu { SelectedKey = "home" };
        var count = 0;
        menu.SelectionChanged += (_, _) => count++;

        Assert.Null(menu.SelectedItem);
        Assert.Equal(0, count);

        menu.ItemsSource = TestTopMenuData.BuildThreeLevel();

        Assert.Equal("home", menu.SelectedItem!.Key);
    }

    [AvaloniaFact]
    public void ItemsSource_Cleared_Falls_Back_Selection_To_Null()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        menu.SelectedKey = "home";

        NavMenuSelectionChangedEventArgs? last = null;
        var count = 0;
        menu.SelectionChanged += (_, e) => { last = e; count++; };

        menu.ItemsSource = null;

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.True(count >= 1, "ItemsSource 清空后应触发选中回退事件");
        Assert.NotNull(last);
        Assert.Equal("home", last!.OldKey);
        Assert.Null(last.NewKey);
    }

    [AvaloniaFact]
    public void SelectedKey_TwoWay_Binding_Syncs_Both_Directions()
    {
        var menu = new AvTopMenu { ItemsSource = TestTopMenuData.BuildThreeLevel() };
        var vm = new TopMenuVm();
        menu.Bind(AvTopMenu.SelectedKeyProperty, new Binding
        {
            Path = nameof(TopMenuVm.SelectedKey),
            Mode = BindingMode.TwoWay,
            Source = vm,
        });

        vm.SelectedKey = "home";
        Assert.Equal("home", menu.SelectedKey);
        Assert.Equal("home", menu.SelectedItem!.Key);

        menu.SelectedKey = "about";
        Assert.Equal("about", vm.SelectedKey);
    }

    [AvaloniaFact]
    public void SelectedKey_Disabled_Item_Is_Rejected_And_Previous_Selection_Kept()
    {
        var items = new List<Av.NavMenu.Models.IHierarchicalMenuItem>
        {
            new Av.NavMenu.Models.NavMenuItem("a", "A"),
            new Av.NavMenu.Models.NavMenuItem("b", "B") { IsDisabled = true },
        };
        var menu = new AvTopMenu { ItemsSource = items };
        menu.SelectedKey = "a";

        var count = 0;
        menu.SelectionChanged += (_, _) => count++;

        menu.SelectedKey = "b"; // 禁用项 → 拒绝

        Assert.Equal("a", menu.SelectedKey);
        Assert.Equal("a", menu.SelectedItem!.Key);
        Assert.Equal(0, count); // 净选中值没变 → 不上抛事件
    }

    [AvaloniaFact]
    public void SelectedKey_Disabled_Item_With_No_Selection_Stays_Null()
    {
        var items = new List<Av.NavMenu.Models.IHierarchicalMenuItem>
        {
            new Av.NavMenu.Models.NavMenuItem("a", "A"),
            new Av.NavMenu.Models.NavMenuItem("b", "B") { IsDisabled = true },
        };
        var menu = new AvTopMenu { ItemsSource = items };

        menu.SelectedKey = "b";

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_Disabled_Item_Inside_Closed_Popup_Is_Rejected_Without_Expanding()
    {
        var items = new List<Av.NavMenu.Models.IHierarchicalMenuItem>
        {
            new Av.NavMenu.Models.NavMenuItem("p", "父", new[]
            {
                new Av.NavMenu.Models.NavMenuItem("p1", "子") { IsDisabled = true },
            }),
        };
        var menu = new AvTopMenu { ItemsSource = items };

        menu.SelectedKey = "p1"; // 弹出链未开 + 禁用 → 拒绝，且不应为它展开祖先

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.DoesNotContain("p", menu.OpenKeys ?? Array.Empty<string>());
    }
}
