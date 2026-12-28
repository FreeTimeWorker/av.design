using Av.NavMenu.Models;
using Av.NavMenu.Services;
using Xunit;

namespace Av.NavMenu.Tests;

/// <summary>
/// MenuFlattener 菜单扁平化测试：覆盖展开顺序、折叠剪枝、空 Key 处理、深度/父子关系与各类查找行为。
/// <para>对照 <c>Av.NavMenu.md</c> §12 节；原注释因历史编码损坏，已按等价语义重写为 UTF-8。</para>
/// </summary>
public class MenuFlattenerTests
{
    private static readonly List<IHierarchicalMenuItem> Items = TestMenuData.BuildThreeLevel();

    private static IReadOnlySet<string> Open(params string[] keys) =>
        new HashSet<string>(keys, StringComparer.Ordinal);

    private static List<string> Keys(IReadOnlyList<FlatMenuItem> flat) => flat.Select(f => f.Key).ToList();

    [Fact]
    public void Flatten_PreOrder_When_All_Open()
    {
        var flat = MenuFlattener.Flatten(Items, Open("settings", "security"));

        Assert.Equal(new[] { "dashboard", "settings", "profile", "security", "security-log", "about" }, Keys(flat));
    }

    [Fact]
    public void Flatten_Prunes_Collapsed_Branches()
    {
        // ??? settings???? security
        var flat = MenuFlattener.Flatten(Items, Open("settings"));

        Assert.Equal(new[] { "dashboard", "settings", "profile", "security", "about" }, Keys(flat));
    }

    [Fact]
    public void Flatten_Only_Roots_When_Nothing_Open()
    {
        var flat = MenuFlattener.Flatten(Items, Open());

        Assert.Equal(new[] { "dashboard", "settings", "about" }, Keys(flat));
    }

    [Fact]
    public void Flatten_OpenKeys_Null_Treated_As_Empty()
    {
        var flat = MenuFlattener.Flatten(Items, null);

        Assert.Equal(new[] { "dashboard", "settings", "about" }, Keys(flat));
    }

    [Fact]
    public void Flatten_Sets_IsOpen_Flag_And_HasChildren()
    {
        var flat = MenuFlattener.Flatten(Items, Open("settings"));

        var settings = flat.Single(f => f.Key == "settings");
        Assert.True(settings.HasChildren);
        Assert.True(settings.IsOpen);

        var dashboard = flat.Single(f => f.Key == "dashboard");
        Assert.False(dashboard.HasChildren);
        Assert.False(dashboard.IsOpen);
    }

    [Fact]
    public void Flatten_Sets_Depth_And_Parent()
    {
        var flat = MenuFlattener.Flatten(Items, Open("settings", "security"));

        Assert.Equal(0, flat.Single(f => f.Key == "dashboard").Depth);
        Assert.Equal(1, flat.Single(f => f.Key == "profile").Depth);
        Assert.Equal(2, flat.Single(f => f.Key == "security-log").Depth);

        Assert.Null(flat.Single(f => f.Key == "dashboard").Parent);
        var profile = flat.Single(f => f.Key == "profile");
        Assert.NotNull(profile.Parent);
        Assert.Equal("settings", profile.Parent!.Key);
    }

    [Fact]
    public void Flatten_Skips_Invisible_Item_And_Whole_Subtree()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("visible", "??"),
            new NavMenuItem("hidden", "??", new[]
            {
                new NavMenuItem("hidden-child", "????"),
            }) { IsVisible = false },
        };

        var flat = MenuFlattener.Flatten(items, Open("hidden"));

        Assert.Equal(new[] { "visible" }, Keys(flat));
    }

    [Fact]
    public void Flatten_Skips_Invisible_Child_Inside_Open_Parent()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("parent", "?", new[]
            {
                new NavMenuItem("child-visible", "????"),
                new NavMenuItem("child-hidden", "????") { IsVisible = false },
            }),
        };

        var flat = MenuFlattener.Flatten(items, Open("parent"));

        Assert.Equal(new[] { "parent", "child-visible" }, Keys(flat));
    }

    [Fact]
    public void Flatten_Null_Items_Returns_Empty()
    {
        Assert.Empty(MenuFlattener.Flatten(null, Open("a")));
    }

    [Fact]
    public void Flatten_Empty_Items_Returns_Empty()
    {
        Assert.Empty(MenuFlattener.Flatten(new List<IHierarchicalMenuItem>(), Open("a")));
    }

    [Fact]
    public void Flatten_Duplicate_Key_First_Wins()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("dup", "??"),
            new NavMenuItem("dup", "??"),
        };

        var flat = MenuFlattener.Flatten(items, null);

        Assert.Single(flat);
        Assert.Equal("??", flat[0].Item.Title);
    }

    [Fact]
    public void FlattenAll_Includes_All_Visible_Ignoring_OpenKeys()
    {
        var flatAll = MenuFlattener.FlattenAll(Items);

        Assert.Equal(new[] { "dashboard", "settings", "profile", "security", "security-log", "about" }, Keys(flatAll));
    }

    [Fact]
    public void FlattenAll_Skips_Invisible_Items()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("a", "A"),
            new NavMenuItem("b", "B", new[] { new NavMenuItem("b1", "B1") }) { IsVisible = false },
        };

        var flatAll = MenuFlattener.FlattenAll(items);

        Assert.Equal(new[] { "a" }, Keys(flatAll));
    }

    [Fact]
    public void FindByKey_Returns_Entry_When_Visible()
    {
        var flat = MenuFlattener.Flatten(Items, Open("settings", "security"));
        var entry = MenuFlattener.FindByKey(flat, "security");

        Assert.NotNull(entry);
        Assert.Equal("security", entry!.Key);
        Assert.Equal(1, entry.Depth);
    }

    [Fact]
    public void FindByKey_Returns_Null_When_Collapsed_Not_Visible()
    {
        // security ??? ? security-log ???
        var flat = MenuFlattener.Flatten(Items, Open("settings"));
        Assert.Null(MenuFlattener.FindByKey(flat, "security-log"));
    }

    [Fact]
    public void FindByKey_Returns_Null_When_Not_Found_Or_Empty()
    {
        var flat = MenuFlattener.Flatten(Items, null);
        Assert.Null(MenuFlattener.FindByKey(flat, "nope"));
        Assert.Null(MenuFlattener.FindByKey(Array.Empty<FlatMenuItem>(), "nope"));
        Assert.Null(MenuFlattener.FindByKey(flat, null!));
    }

    [Fact]
    public void ResolveAncestorKeys_Deep_Node_Returns_Parent_Chain_Excluding_Self()
    {
        var ancestors = MenuFlattener.ResolveAncestorKeys(Items, "security-log");

        Assert.Equal(new[] { "security", "settings" }, ancestors.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void ResolveAncestorKeys_Root_Node_Returns_Empty()
    {
        var ancestors = MenuFlattener.ResolveAncestorKeys(Items, "dashboard");
        Assert.Empty(ancestors);
    }

    [Fact]
    public void ResolveAncestorKeys_Missing_Key_Returns_Empty()
    {
        var ancestors = MenuFlattener.ResolveAncestorKeys(Items, "nope");
        Assert.Empty(ancestors);
    }

    [Fact]
    public void ResolveAncestorKeys_Hidden_Target_Returns_Empty()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("parent", "?", new[]
            {
                new NavMenuItem("hidden-child", "????") { IsVisible = false },
            }),
        };

        var ancestors = MenuFlattener.ResolveAncestorKeys(items, "hidden-child");
        Assert.Empty(ancestors);
    }

    [Fact]
    public void ResolveAncestorKeys_Null_Items_Returns_Empty()
    {
        Assert.Empty(MenuFlattener.ResolveAncestorKeys(null, "a"));
    }

    [Fact]
    public void FindNode_Finds_Deep_Node_Including_Hidden()
    {
        var items = new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("parent", "?", new[]
            {
                new NavMenuItem("child", "?", new[] { new NavMenuItem("grand", "?") { IsVisible = false } }),
            }),
        };

        var node = MenuFlattener.FindNode(items, "grand");

        Assert.NotNull(node);
        Assert.Equal("grand", node!.Key);
    }

    [Fact]
    public void FindNode_Returns_Null_When_Missing()
    {
        Assert.Null(MenuFlattener.FindNode(Items, "nope"));
        Assert.Null(MenuFlattener.FindNode(null, "a"));
    }

    [Fact]
    public void FindNode_Duplicate_Key_Returns_First()
    {
        var first = new NavMenuItem("dup", "??");
        var items = new List<IHierarchicalMenuItem>
        {
            first,
            new NavMenuItem("dup", "??"),
        };

        var node = MenuFlattener.FindNode(items, "dup");

        Assert.Same(first, node);
    }
}
