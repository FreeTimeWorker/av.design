using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Av.Space.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Divider.Tests;

/// <summary>
/// SpaceItemContainer（AvSpace 条目容器）契约测试。
/// <para>详细规格：<c>Av.Space.md</c> §6.2 —— 两个子元素：PART_Content（ContentPresenter）
/// + PART_Split（Border）；分隔符默认隐藏；IsLastItem 为普通实例属性。</para>
/// </summary>
[Collection("Avalonia")]
public class SpaceItemContainerTests
{
    [AvaloniaFact]
    public void Ctor_Builds_Content_And_Split_Children()
    {
        var c = new SpaceItemContainer();
        Assert.Equal(2, c.Children.Count);
        Assert.IsType<ContentPresenter>(c.Children[0]);
        var split = Assert.IsType<Border>(c.Children[1]);
        Assert.IsType<ContentPresenter>(split.Child);
    }

    [AvaloniaFact]
    public void Split_Default_Is_Hidden()
    {
        var c = new SpaceItemContainer();
        var split = (Border)c.Children[1];
        Assert.False(split.IsVisible);
    }

    [AvaloniaFact]
    public void IsLastItem_Default_Is_False_And_Settable()
    {
        var c = new SpaceItemContainer();
        Assert.False(c.IsLastItem);

        c.IsLastItem = true;
        Assert.True(c.IsLastItem);
    }

    [AvaloniaFact]
    public void SetContent_Sets_ContentPresenter_Content()
    {
        var c = new SpaceItemContainer();
        var button = new Button { Content = "A" };

        c.SetContent(button, null);

        Assert.Same(button, ((ContentPresenter)c.Children[0]).Content);
    }

    [AvaloniaFact]
    public void SetSplit_Sets_Split_Content()
    {
        var c = new SpaceItemContainer();
        c.SetSplit("|");

        var split = (Border)c.Children[1];
        Assert.Equal("|", ((ContentPresenter)split.Child!).Content);
    }

    [AvaloniaFact]
    public void UpdateSplitVisibility_Toggles_Split()
    {
        var c = new SpaceItemContainer();
        var split = (Border)c.Children[1];
        Assert.False(split.IsVisible);

        c.UpdateSplitVisibility(true);
        Assert.True(split.IsVisible);

        c.UpdateSplitVisibility(false);
        Assert.False(split.IsVisible);
    }

    [AvaloniaFact]
    public void SetContentTemplate_Updates_Template_Without_Touching_Content()
    {
        var c = new SpaceItemContainer();
        var button = new Button { Content = "A" };
        c.SetContent(button, null);
        Assert.Same(button, ((ContentPresenter)c.Children[0]).Content);

        var template = new FuncDataTemplate<object>((o, _) => new TextBlock());
        c.SetContentTemplate(template);

        Assert.Same(template, ((ContentPresenter)c.Children[0]).ContentTemplate);
        Assert.Same(button, ((ContentPresenter)c.Children[0]).Content);
    }
}
