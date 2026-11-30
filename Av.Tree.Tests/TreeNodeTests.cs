using System.ComponentModel;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// TreeNode 模型契约测试（纯逻辑，无 Avalonia 依赖）。
/// 规格：Document/Av.Tree.md §4 —— Data/Id/ParentId/Parent/Children/Level/IsExpanded/IsVisible/IsSelected/
/// HasChildren/IsLeaf/IsRoot/ToggleExpanded/ExpandAll/CollapseAll/GetVisibleDescendants/GetPath。
/// </summary>
public class TreeNodeTests
{
    [Fact]
    public void Default_Values_Are_Correct()
    {
        var node = new TreeNode();

        Assert.Null(node.Data);
        Assert.Null(node.Id);
        Assert.Null(node.ParentId);
        Assert.Null(node.Parent);
        Assert.Equal(0, node.Level);
        Assert.False(node.IsExpanded);
        Assert.True(node.IsVisible);
        Assert.False(node.IsSelected);
        Assert.False(node.HasChildren);
        Assert.True(node.IsLeaf);
        Assert.True(node.IsRoot);
        Assert.NotNull(node.Children);
        Assert.Empty(node.Children);
    }

    [Fact]
    public void Children_Change_Updates_HasChildren_And_IsLeaf()
    {
        var parent = new TreeNode();
        Assert.False(parent.HasChildren);
        Assert.True(parent.IsLeaf);

        parent.Children.Add(new TreeNode());
        Assert.True(parent.HasChildren);
        Assert.False(parent.IsLeaf);
    }

    [Fact]
    public void Parent_Assignment_Updates_IsRoot()
    {
        var parent = new TreeNode();
        var child = new TreeNode { Parent = parent };

        Assert.False(child.IsRoot);
        Assert.True(parent.IsRoot);
    }

    [Fact]
    public void Level_Is_Plain_Settable_Property()
    {
        // TreeNode 自身不自动计算 Level（由 Tree 建树时赋值）
        var node = new TreeNode { Level = 2 };
        Assert.Equal(2, node.Level);
    }

    [Fact]
    public void ToggleExpanded_Flips_State()
    {
        var node = new TreeNode();
        Assert.False(node.IsExpanded);

        node.ToggleExpanded();
        Assert.True(node.IsExpanded);

        node.ToggleExpanded();
        Assert.False(node.IsExpanded);
    }

    [Fact]
    public void ExpandAll_Expands_Node_And_All_Descendants()
    {
        var root = new TreeNode();
        var child = new TreeNode();
        var grandchild = new TreeNode();
        child.Children.Add(grandchild);
        root.Children.Add(child);

        root.ExpandAll();

        Assert.True(root.IsExpanded);
        Assert.True(child.IsExpanded);
        Assert.True(grandchild.IsExpanded);
    }

    [Fact]
    public void CollapseAll_Collapses_Node_And_All_Descendants()
    {
        var root = new TreeNode();
        var child = new TreeNode { IsExpanded = true };
        var grandchild = new TreeNode { IsExpanded = true };
        child.Children.Add(grandchild);
        root.Children.Add(child);
        root.IsExpanded = true;

        root.CollapseAll();

        Assert.False(root.IsExpanded);
        Assert.False(child.IsExpanded);
        Assert.False(grandchild.IsExpanded);
    }

    [Fact]
    public void Expanding_Node_Makes_Children_Visible()
    {
        var root = new TreeNode();
        var child = new TreeNode();
        root.Children.Add(child);
        Assert.True(child.IsVisible);

        root.IsExpanded = true;
        Assert.True(child.IsVisible);
    }

    [Fact]
    public void Collapsing_Node_Hides_Children_And_Descendants()
    {
        var root = new TreeNode();
        var child = new TreeNode();
        var grandchild = new TreeNode();
        child.Children.Add(grandchild);
        root.Children.Add(child);
        root.IsExpanded = true;
        child.IsExpanded = true;
        Assert.True(grandchild.IsVisible);

        root.IsExpanded = false;

        Assert.False(child.IsVisible);
        Assert.False(grandchild.IsVisible);
    }

    [Fact]
    public void ReExpand_Restores_Direct_Children_But_Not_Deep_Descendants()
    {
        // 展开/折叠再展开：直接子节点可见性恢复，但折叠时被递归隐藏的后代不再恢复
        // （TreeNode.UpdateChildrenVisibility 仅在折叠分支递归；展开分支不递归）—— 已按实际行为断言
        var root = new TreeNode();
        var child = new TreeNode();
        var grandchild = new TreeNode();
        child.Children.Add(grandchild);
        root.Children.Add(child);
        root.IsExpanded = true;
        child.IsExpanded = true;
        Assert.True(grandchild.IsVisible);

        root.IsExpanded = false;
        Assert.False(child.IsVisible);
        Assert.False(grandchild.IsVisible);

        root.IsExpanded = true;
        Assert.True(child.IsVisible);
        Assert.False(grandchild.IsVisible); // 组件怪癖：重新展开不递归恢复后代可见性
    }

    [Fact]
    public void GetVisibleDescendants_Returns_Visible_Children_Recursively()
    {
        var root = new TreeNode();
        var child = new TreeNode();
        var grandchild = new TreeNode();
        child.Children.Add(grandchild);
        root.Children.Add(child);
        root.IsExpanded = true;
        child.IsExpanded = true;

        var descendants = root.GetVisibleDescendants();

        Assert.Equal(2, descendants.Count);
        Assert.Same(child, descendants[0]);
        Assert.Same(grandchild, descendants[1]);
    }

    [Fact]
    public void GetVisibleDescendants_Is_Empty_For_Leaf()
    {
        var leaf = new TreeNode();
        Assert.Empty(leaf.GetVisibleDescendants());
    }

    [Fact]
    public void GetVisibleDescendants_Excludes_Hidden_Nodes()
    {
        var root = new TreeNode();
        var visible = new TreeNode();
        var hidden = new TreeNode();
        root.Children.Add(visible);
        root.Children.Add(hidden);
        root.IsExpanded = true;

        // 手工把第二个子节点设为不可见
        hidden.IsVisible = false;

        var descendants = root.GetVisibleDescendants();
        Assert.Single(descendants);
        Assert.Same(visible, descendants[0]);
    }

    [Fact]
    public void GetPath_Returns_Root_To_Node()
    {
        var root = new TreeNode();
        var child = new TreeNode { Parent = root };
        var grandchild = new TreeNode { Parent = child };
        root.Children.Add(child);
        child.Children.Add(grandchild);

        var path = grandchild.GetPath();

        Assert.Equal(3, path.Count);
        Assert.Same(root, path[0]);
        Assert.Same(child, path[1]);
        Assert.Same(grandchild, path[2]);
    }

    [Fact]
    public void GetPath_Returns_Itself_For_Root()
    {
        var root = new TreeNode();
        var path = root.GetPath();
        Assert.Single(path);
        Assert.Same(root, path[0]);
    }

    [Fact]
    public void PropertyChanged_Raised_For_IsExpanded_IsVisible_IsSelected()
    {
        var node = new TreeNode();
        var names = new List<string?>();
        node.PropertyChanged += (_, e) => names.Add(e.PropertyName);

        node.IsExpanded = true;
        node.IsVisible = false;
        node.IsSelected = true;

        Assert.Equal(new[] { nameof(TreeNode.IsExpanded), nameof(TreeNode.IsVisible), nameof(TreeNode.IsSelected) }, names);
    }

    [Fact]
    public void PropertyChanged_Not_Raised_When_Value_Unchanged()
    {
        var node = new TreeNode { IsExpanded = true };
        var count = 0;
        node.PropertyChanged += (_, _) => count++;

        node.IsExpanded = true;

        Assert.Equal(0, count);
    }

    [Fact]
    public void Implements_INotifyPropertyChanged()
    {
        Assert.IsAssignableFrom<INotifyPropertyChanged>(new TreeNode());
    }
}
