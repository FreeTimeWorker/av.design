using System.ComponentModel;
using Avalonia;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Av.NavMenu.Controls;
using Av.NavMenu.Enums;
using Av.NavMenu.Events;
using Av.NavMenu.Models;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// 测试用简单 INotifyPropertyChanged 视图模型（TwoWay 绑定验证用）。
/// </summary>
internal sealed class MenuVm : INotifyPropertyChanged
{
    private string? _selectedKey;
    private IEnumerable<string>? _openKeys;
    private bool _isCollapsed;

    public string? SelectedKey
    {
        get => _selectedKey;
        set
        {
            if (_selectedKey == value) return;
            _selectedKey = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectedKey)));
        }
    }

    public IEnumerable<string>? OpenKeys
    {
        get => _openKeys;
        set
        {
            if (ReferenceEquals(_openKeys, value)) return;
            _openKeys = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(OpenKeys)));
        }
    }

    public bool IsCollapsed
    {
        get => _isCollapsed;
        set
        {
            if (_isCollapsed == value) return;
            _isCollapsed = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCollapsed)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// AvNavMenu 选中逻辑测试：SelectedKey/SelectedItem 反查、SelectionChanged 事件、AutoExpandParent 边界。
/// <para>详细规格：<c>Av.NavMenu.md</c> §2.4 / §4 / §12.5 边界规则。</para>
/// </summary>
[Collection("Avalonia")]
public class AvNavMenuSelectionTests
{
    [AvaloniaFact]
    public void SelectedKey_Sets_SelectedItem_By_Reverse_Lookup()
    {
        var items = TestMenuData.BuildThreeLevel();
        var menu = new AvNavMenu { ItemsSource = items };

        menu.SelectedKey = "dashboard";

        Assert.NotNull(menu.SelectedItem);
        Assert.Equal("dashboard", menu.SelectedItem!.Key);
        Assert.Same(items[0], menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedItem_Null_When_No_Selection()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_Invalid_Key_Falls_Back_To_Null_With_Event()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.SelectedKey = "dashboard"; // 先建立合法选中

        NavMenuSelectionChangedEventArgs? captured = null;
        menu.SelectionChanged += (_, e) => captured = e;

        menu.SelectedKey = "nope"; // 无效键 → 回退 null

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.NotNull(captured);
        Assert.Equal("dashboard", captured!.OldKey);
        Assert.Null(captured.NewKey);
        Assert.Null(captured.SelectedItem);
        Assert.Equal(NavMenuSelectionSource.Programmatic, captured.Source);
    }

    [AvaloniaFact]
    public void SelectedKey_Change_Raises_SelectionChanged_With_Old_New()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        NavMenuSelectionChangedEventArgs? captured = null;
        menu.SelectionChanged += (_, e) => captured = e;

        menu.SelectedKey = "dashboard";
        menu.SelectedKey = "about";

        Assert.NotNull(captured);
        Assert.Equal("dashboard", captured!.OldKey);
        Assert.Equal("about", captured.NewKey);
        Assert.Equal("about", captured.SelectedItem!.Key);
        Assert.Equal(NavMenuSelectionSource.Programmatic, captured.Source);
    }

    [AvaloniaFact]
    public void SelectedKey_Clear_Raises_Event_With_Null_NewKey()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.SelectedKey = "dashboard";

        NavMenuSelectionChangedEventArgs? captured = null;
        menu.SelectionChanged += (_, e) => captured = e;

        menu.SelectedKey = null;

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.NotNull(captured);
        Assert.Equal("dashboard", captured!.OldKey);
        Assert.Null(captured.NewKey);
        Assert.Null(captured.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_No_Event_When_Value_Unchanged()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.SelectedKey = "dashboard";
        var count = 0;
        menu.SelectionChanged += (_, _) => count++;

        menu.SelectedKey = "dashboard"; // 同值不触发

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void AutoExpandParent_Expands_Ancestors_When_Selecting_Deep_Node()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        Assert.Null(menu.OpenKeys);

        menu.SelectedKey = "security-log";

        Assert.Equal("security-log", menu.SelectedKey);
        Assert.Equal("security-log", menu.SelectedItem!.Key);
        // 祖先 Key（不含自身）全部并入 OpenKeys
        var open = menu.OpenKeys!.ToList();
        Assert.Contains("settings", open);
        Assert.Contains("security", open);
    }

    [AvaloniaFact]
    public void AutoExpandParent_Selecting_Deep_Node_Raises_OpenKeysChanged_With_Ancestors()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        NavMenuOpenKeysChangedEventArgs? captured = null;
        menu.OpenKeysChanged += (_, e) => captured = e;

        menu.SelectedKey = "security-log";

        Assert.NotNull(captured);
        Assert.Contains("settings", captured!.AddedKeys);
        Assert.Contains("security", captured.AddedKeys);
        Assert.Empty(captured.RemovedKeys);
    }

    [AvaloniaFact]
    public void AutoExpandParent_False_Keeps_SelectedKey_For_Hidden_Node()
    {
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            AutoExpandParent = false,
        };
        var count = 0;
        menu.SelectionChanged += (_, _) => count++;

        menu.SelectedKey = "security-log"; // 未展开不可见

        // 边界③：保持 SelectedKey 不变，仅警告；不触发事件
        Assert.Equal("security-log", menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void AutoExpandParent_False_Root_Selection_Still_Works()
    {
        var menu = new AvNavMenu
        {
            ItemsSource = TestMenuData.BuildThreeLevel(),
            AutoExpandParent = false,
        };

        menu.SelectedKey = "dashboard";

        Assert.Equal("dashboard", menu.SelectedKey);
        Assert.Equal("dashboard", menu.SelectedItem!.Key);
    }

    [AvaloniaFact]
    public void Selecting_Hidden_Node_Falls_Back_To_Null()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("hidden", "隐藏", new[] { new NavMenuItem("hidden-child", "子") }) { IsVisible = false },
        };
        var menu = new AvNavMenu { ItemsSource = items };

        menu.SelectedKey = "hidden-child";

        // 目标隐藏 → 祖先链不可达 → 回退 null + 事件
        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_Set_Before_ItemsSource_Resolves_After()
    {
        var menu = new AvNavMenu { SelectedKey = "dashboard" };
        var count = 0;
        menu.SelectionChanged += (_, _) => count++;

        // ItemsSource 就绪前不解析、不触发事件
        Assert.Null(menu.SelectedItem);
        Assert.Equal(0, count);

        menu.ItemsSource = TestMenuData.BuildThreeLevel();

        Assert.Equal("dashboard", menu.SelectedItem!.Key);
    }

    [AvaloniaFact]
    public void ItemsSource_Cleared_Falls_Back_Selection_To_Null()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        menu.SelectedKey = "dashboard";
        Assert.Equal("dashboard", menu.SelectedItem!.Key);

        NavMenuSelectionChangedEventArgs? last = null;
        var count = 0;
        menu.SelectionChanged += (_, e) => { last = e; count++; };

        menu.ItemsSource = null;

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.True(count >= 1, "ItemsSource 清空后应触发选中回退事件");
        Assert.NotNull(last);
        Assert.Equal("dashboard", last!.OldKey);
        Assert.Null(last.NewKey);
    }

    [AvaloniaFact]
    public void SelectedKey_Refers_To_Parent_Node_Selects_It()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };

        menu.SelectedKey = "settings"; // 有子级的父项也可被选中

        Assert.Equal("settings", menu.SelectedItem!.Key);
    }

    [AvaloniaFact]
    public void SelectedKey_TwoWay_Binding_Syncs_Both_Directions()
    {
        var menu = new AvNavMenu { ItemsSource = TestMenuData.BuildThreeLevel() };
        var vm = new MenuVm();
        menu.Bind(AvNavMenu.SelectedKeyProperty, new Binding
        {
            Path = nameof(MenuVm.SelectedKey),
            Mode = BindingMode.TwoWay,
            Source = vm,
        });

        // VM → 控件
        vm.SelectedKey = "dashboard";
        Assert.Equal("dashboard", menu.SelectedKey);
        Assert.Equal("dashboard", menu.SelectedItem!.Key);

        // 控件 → VM（TwoWay 回写）
        menu.SelectedKey = "about";
        Assert.Equal("about", vm.SelectedKey);
    }

    [AvaloniaFact]
    public void IsCollapsed_TwoWay_Binding_Syncs_Both_Directions()
    {
        var menu = new AvNavMenu();
        var vm = new MenuVm();
        menu.Bind(AvNavMenu.IsCollapsedProperty, new Binding
        {
            Path = nameof(MenuVm.IsCollapsed),
            Mode = BindingMode.TwoWay,
            Source = vm,
        });

        vm.IsCollapsed = true;
        Assert.True(menu.IsCollapsed);

        menu.IsCollapsed = false;
        Assert.False(vm.IsCollapsed);
    }

    [AvaloniaFact]
    public void SelectedKey_Disabled_Item_Is_Rejected_And_Previous_Selection_Kept()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "A"),
            new NavMenuItem("b", "B") { IsDisabled = true },
        };
        var menu = new AvNavMenu { ItemsSource = items };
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
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "A"),
            new NavMenuItem("b", "B") { IsDisabled = true },
        };
        var menu = new AvNavMenu { ItemsSource = items };

        menu.SelectedKey = "b";

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
    }

    [AvaloniaFact]
    public void SelectedKey_Disabled_Item_Inside_Collapsed_Parent_Is_Rejected_Without_Expanding()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("p", "父", new[]
            {
                new NavMenuItem("p1", "子") { IsDisabled = true },
            }),
        };
        var menu = new AvNavMenu { ItemsSource = items };

        menu.SelectedKey = "p1"; // 不可见 + 禁用 → 拒绝，且不应为它展开祖先

        Assert.Null(menu.SelectedKey);
        Assert.Null(menu.SelectedItem);
        Assert.DoesNotContain("p", menu.OpenKeys ?? Array.Empty<string>());
    }
}
