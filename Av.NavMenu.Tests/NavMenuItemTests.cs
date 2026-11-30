using System.Collections.ObjectModel;
using System.ComponentModel;
using Av.NavMenu.Models;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// NavMenuItem 数据模型契约测试（纯逻辑，无需 Avalonia 运行时）。
/// <para>详细规格：<c>Av.NavMenu.md</c> §11.2 —— 构造 (key) / (key,title) / (key,title,children)，
/// Children 为可写 ObservableCollection，手写 INotifyPropertyChanged。</para>
/// </summary>
public class NavMenuItemTests
{
    [Fact]
    public void Ctor_KeyOnly_Preserves_Key_And_Defaults_Others_Null()
    {
        var item = new NavMenuItem("dashboard");

        Assert.Equal("dashboard", item.Key);
        Assert.Null(item.Title);
        Assert.Null(item.Icon);
        Assert.Null(item.Children);
        Assert.False(item.IsDisabled);
        Assert.True(item.IsVisible);
        Assert.Null(item.Command);
        Assert.Null(item.CommandParameter);
        Assert.Null(item.Tag);
    }

    [Fact]
    public void Ctor_KeyTitle_Sets_Title()
    {
        var item = new NavMenuItem("dashboard", "仪表盘");

        Assert.Equal("dashboard", item.Key);
        Assert.Equal("仪表盘", item.Title);
    }

    [Fact]
    public void Ctor_KeyTitleChildren_Sets_Children()
    {
        var child1 = new NavMenuItem("c1", "子项1");
        var child2 = new NavMenuItem("c2", "子项2");
        var item = new NavMenuItem("parent", "父项", new[] { child1, child2 });

        Assert.Equal("parent", item.Key);
        Assert.NotNull(item.Children);
        Assert.Equal(2, item.Children!.Count);
        Assert.Same(child1, item.Children[0]);
        Assert.Same(child2, item.Children[1]);
    }

    [Fact]
    public void Children_Is_Writable_ObservableCollection()
    {
        var item = new NavMenuItem("a");
        Assert.Null(item.Children);

        var newChildren = new ObservableCollection<IHierarchicalMenuItem>
        {
            new NavMenuItem("b", "B"),
        };
        item.Children = newChildren;

        // 公开 API 为 ObservableCollection，接口侧桥接 IReadOnlyList
        Assert.Same(newChildren, item.Children);
        var asInterface = (IHierarchicalMenuItem)item;
        Assert.Same(newChildren, asInterface.Children);
    }

    [Fact]
    public void Children_Empty_Collection_Is_Not_Null()
    {
        var item = new NavMenuItem("a", "A", Array.Empty<IHierarchicalMenuItem>());
        Assert.NotNull(item.Children);
        Assert.Empty(item.Children!);
    }

    [Fact]
    public void Key_Setter_Raises_PropertyChanged()
    {
        var item = new NavMenuItem("old");
        var names = new List<string?>();
        item.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        item.Key = "new";

        Assert.Equal("new", item.Key);
        Assert.Contains(nameof(NavMenuItem.Key), names);
    }

    [Fact]
    public void Title_Setter_Raises_PropertyChanged()
    {
        var item = new NavMenuItem("a");
        var names = new List<string?>();
        item.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        item.Title = "新标题";

        Assert.Contains(nameof(NavMenuItem.Title), names);
    }

    [Fact]
    public void PropertyChanged_Not_Raised_When_Value_Unchanged()
    {
        var item = new NavMenuItem("a") { Title = "T" };
        var count = 0;
        item.PropertyChanged += (_, _) => count++;

        item.Title = "T"; // 同值不应触发
        item.IsVisible = true;
        item.IsDisabled = false;

        Assert.Equal(0, count);
    }

    [Fact]
    public void PropertyChanged_Raised_For_Children_Replacement()
    {
        var item = new NavMenuItem("a");
        var names = new List<string?>();
        item.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        item.Children = new ObservableCollection<IHierarchicalMenuItem>();

        Assert.Contains(nameof(NavMenuItem.Children), names);
    }

    [Fact]
    public void PropertyChanged_Raised_For_State_Properties()
    {
        var item = new NavMenuItem("a");
        var names = new List<string?>();
        item.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        item.IsDisabled = true;
        item.IsVisible = false;
        item.Icon = "icon";
        item.Tag = new object();

        Assert.Contains(nameof(NavMenuItem.IsDisabled), names);
        Assert.Contains(nameof(NavMenuItem.IsVisible), names);
        Assert.Contains(nameof(NavMenuItem.Icon), names);
        Assert.Contains(nameof(NavMenuItem.Tag), names);
    }

    [Fact]
    public void Implements_INotifyPropertyChanged()
    {
        var item = new NavMenuItem("a");
        Assert.IsAssignableFrom<INotifyPropertyChanged>(item);
        Assert.IsAssignableFrom<IHierarchicalMenuItem>(item);
    }
}

/// <summary>
/// IHierarchicalMenuItemExtensions 扩展方法测试（HasChildren / IsLeaf）。
/// <para>详细规格：<c>Av.NavMenu.md</c> §11.3。</para>
/// </summary>
public class IHierarchicalMenuItemExtensionsTests
{
    [Fact]
    public void HasChildren_False_When_Children_Null()
    {
        var item = new NavMenuItem("a");
        Assert.False(item.HasChildren());
    }

    [Fact]
    public void HasChildren_False_When_Children_Empty()
    {
        var item = new NavMenuItem("a", "A", Array.Empty<IHierarchicalMenuItem>());
        Assert.False(item.HasChildren());
    }

    [Fact]
    public void HasChildren_True_When_Children_NonEmpty()
    {
        var item = new NavMenuItem("a", "A", new[] { new NavMenuItem("b") });
        Assert.True(item.HasChildren());
    }

    [Fact]
    public void IsLeaf_True_When_No_Children()
    {
        var item = new NavMenuItem("a");
        Assert.True(item.IsLeaf());
    }

    [Fact]
    public void IsLeaf_False_When_Has_Children()
    {
        var item = new NavMenuItem("a", "A", new[] { new NavMenuItem("b") });
        Assert.False(item.IsLeaf());
    }
}
