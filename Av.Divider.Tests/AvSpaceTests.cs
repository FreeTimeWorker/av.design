using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Space.Controls;
using Av.Space.Enums;
using Xunit;

namespace Av.Divider.Tests;

/// <summary>
/// AvSpace 契约测试：默认值、伪类、容器生成、IsLastItem 与 Split 分隔符可见性。
/// <para>详细规格：<c>Av.Space.md</c> §2.1 / §6.2 / §7.1（注意 AvSpace 命名空间为 <c>Av.Space.Controls</c>）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSpaceTests
{
    #region 默认值与伪类

    [AvaloniaFact]
    public void Size_Default_Is_MD()
    {
        var space = new AvSpace();
        Assert.Equal(SpaceSize.MD, space.Size);
    }

    [AvaloniaFact]
    public void Direction_Default_Is_Horizontal()
    {
        var space = new AvSpace();
        Assert.Equal(SpaceDirection.Horizontal, space.Direction);
    }

    [AvaloniaFact]
    public void Wrap_Default_Is_False()
    {
        var space = new AvSpace();
        Assert.False(space.Wrap);
    }

    [AvaloniaFact]
    public void Split_Default_Is_Null()
    {
        var space = new AvSpace();
        Assert.Null(space.Split);
    }

    [AvaloniaFact]
    public void Default_PseudoClasses()
    {
        var space = new AvSpace();
        Assert.Contains(":direction-horizontal", space.Classes);
        Assert.Contains(":size-md", space.Classes);
        Assert.DoesNotContain(":direction-vertical", space.Classes);
        Assert.DoesNotContain(":size-xs", space.Classes);
        Assert.DoesNotContain(":size-sm", space.Classes);
        Assert.DoesNotContain(":size-lg", space.Classes);
        Assert.DoesNotContain(":wrap", space.Classes);
        Assert.DoesNotContain(":has-split", space.Classes);
    }

    [AvaloniaFact]
    public void Size_Switch_Updates_PseudoClasses()
    {
        var space = new AvSpace { Size = SpaceSize.SM };
        Assert.Contains(":size-sm", space.Classes);
        Assert.DoesNotContain(":size-md", space.Classes);

        space.Size = SpaceSize.LG;
        Assert.Contains(":size-lg", space.Classes);
        Assert.DoesNotContain(":size-sm", space.Classes);

        space.Size = SpaceSize.XS;
        Assert.Contains(":size-xs", space.Classes);
    }

    [AvaloniaFact]
    public void Direction_Vertical_Switches_PseudoClasses()
    {
        var space = new AvSpace { Direction = SpaceDirection.Vertical };
        Assert.Contains(":direction-vertical", space.Classes);
        Assert.DoesNotContain(":direction-horizontal", space.Classes);
    }

    [AvaloniaFact]
    public void Wrap_True_Sets_Wrap_PseudoClass()
    {
        var space = new AvSpace { Wrap = true };
        Assert.Contains(":wrap", space.Classes);

        space.Wrap = false;
        Assert.DoesNotContain(":wrap", space.Classes);
    }

    [AvaloniaFact]
    public void Split_NonNull_Sets_HasSplit_PseudoClass()
    {
        var space = new AvSpace { Split = "|" };
        Assert.Contains(":has-split", space.Classes);

        space.Split = null;
        Assert.DoesNotContain(":has-split", space.Classes);
    }

    #endregion

    #region 容器生成与 Split 注入（模板应用）

    /// <summary>构建含 ItemsPresenter（ItemsPanel = AvSpacePanel）的最小模板并挂载到窗口。</summary>
    private static (AvSpace space, Window window) Mount()
    {
        var space = new AvSpace
        {
            Template = new FuncControlTemplate<AvSpace>((s, scope) =>
            {
                var presenter = new ItemsPresenter();
                scope.Register("PART_ItemsPresenter", presenter);
                presenter.ItemsPanel = new FuncTemplate<Panel?>(() => new AvSpacePanel());
                return presenter;
            }),
        };
        var window = new Window { Content = space };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (space, window);
    }

    private static List<SpaceItemContainer> Containers(AvSpace space)
        => space.GetVisualDescendants().OfType<SpaceItemContainer>().ToList();

    private static Border SplitPart(SpaceItemContainer c) => (Border)c.Children[1];

    private static ContentPresenter ContentPart(SpaceItemContainer c) => (ContentPresenter)c.Children[0];

    [AvaloniaFact]
    public void Declared_Items_Generate_One_Container_Per_Item()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        space.Items.Add("C");
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        Assert.Equal(3, containers.Count);
        // 每个容器承载对应条目内容
        Assert.Equal("A", ContentPart(containers[0]).Content);
        Assert.Equal("C", ContentPart(containers[2]).Content);
    }

    [AvaloniaFact]
    public void IsLastItem_Is_False_Except_Last_Container()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        space.Items.Add("C");
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        Assert.Equal(3, containers.Count);
        Assert.False(containers[0].IsLastItem);
        Assert.False(containers[1].IsLastItem);
        Assert.True(containers[2].IsLastItem);
    }

    [AvaloniaFact]
    public void Split_Injects_Visible_Split_On_All_But_Last_Container()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        space.Items.Add("C");
        space.Split = "|";
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        Assert.Equal(3, containers.Count);
        Assert.True(SplitPart(containers[0]).IsVisible);
        Assert.True(SplitPart(containers[1]).IsVisible);
        Assert.False(SplitPart(containers[2]).IsVisible); // 最后一项无分隔符

        // 分隔符内容正确注入
        Assert.Equal("|", ((ContentPresenter)SplitPart(containers[0]).Child!).Content);
    }

    [AvaloniaFact]
    public void Split_Null_Hides_All_Splits()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        Assert.Equal(2, containers.Count);
        Assert.All(containers, c => Assert.False(SplitPart(c).IsVisible));
    }

    [AvaloniaFact]
    public void Split_Change_Updates_Visibility_Without_Recreating_Containers()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        space.Items.Add("C");
        Dispatcher.UIThread.RunJobs();

        var before = Containers(space);
        Assert.Equal(3, before.Count);
        Assert.All(before, c => Assert.False(SplitPart(c).IsVisible));

        space.Split = "|";
        Dispatcher.UIThread.RunJobs();

        var after = Containers(space);
        Assert.Equal(before.Count, after.Count);
        for (int i = 0; i < before.Count; i++)
        {
            Assert.Same(before[i], after[i]); // 不重建容器
        }
        Assert.True(SplitPart(after[0]).IsVisible);
        Assert.True(SplitPart(after[1]).IsVisible);
        Assert.False(SplitPart(after[2]).IsVisible);
    }

    [AvaloniaFact]
    public void ItemsSource_Works_With_Containers()
    {
        var (space, _) = Mount();
        space.ItemsSource = new[] { "A", "B" };
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        Assert.Equal(2, containers.Count);
        Assert.Equal("A", ContentPart(containers[0]).Content);
        Assert.Equal("B", ContentPart(containers[1]).Content);
    }

    [AvaloniaFact]
    public void Direction_Is_Injected_Into_Panel_And_Containers()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        Dispatcher.UIThread.RunJobs();

        var panel = Assert.IsType<AvSpacePanel>(space.ItemsPanelRoot);
        Assert.Equal(SpaceDirection.Horizontal, panel.Direction);

        space.Direction = SpaceDirection.Vertical;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(SpaceDirection.Vertical, panel.Direction);
        var containers = Containers(space);
        Assert.Equal(2, containers.Count);
        Assert.All(containers, c => Assert.Equal(Orientation.Vertical, c.Orientation));
    }

    [AvaloniaFact]
    public void Container_Spacing_Is_Split_Gap_Default_8()
    {
        var (space, _) = Mount();
        space.Items.Add("A");
        space.Items.Add("B");
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        // Av.Double.Space.Split.Gap 令牌缺失 → 回退 8（§6.2）
        Assert.All(containers, c => Assert.Equal(8d, c.Spacing));
    }

    /// <summary>
    /// 【已知组件缺陷】Control 类型子元素不会被包装为 SpaceItemContainer。
    /// <para>规格 <c>Av.Space.md</c> §6.2 要求所有条目（含声明式 <c>&lt;Button/&gt;</c> 子元素）经
    /// 容器生成流程创建 SpaceItemContainer 并注入 Split。但 Avalonia 12 的 ItemsControl 用
    /// <c>NeedsContainerOverride</c>（默认 <c>NeedsContainer&lt;Control&gt;</c>）判定：item 是 Control 时
    /// 直接用作自身容器，<c>CreateContainerForItemOverride</c> 不被调用；AvSpace 未覆写
    /// <c>NeedsContainerOverride</c>，导致 Button 等 Control 项不生成 SpaceItemContainer，
    /// Split / IsLastItem / 间距注入对其完全失效。</para>
    /// <para>根因：<c>Av.Divider/Controls/AvSpace.cs</c>（组件源码，按测试规则不修复）。</para>
    /// </summary>
    [AvaloniaFact]
    public void Control_Items_Should_Be_Wrapped_In_SpaceItemContainer()
    {
        var (space, _) = Mount();
        space.Items.Add(new Button { Content = "A" });
        space.Items.Add(new Button { Content = "B" });
        space.Split = "|";
        Dispatcher.UIThread.RunJobs();

        var containers = Containers(space);
        Assert.Equal(2, containers.Count); // 期望 2 个 SpaceItemContainer（规格 §6.2）；实际 0 —— 组件缺陷
    }

    #endregion
}
