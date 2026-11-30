using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Av.Breadcrumb.Controls;
using Av.Breadcrumb.Events;
using Av.Breadcrumb.Models;
using Xunit;

namespace Av.Breadcrumb.Tests;

/// <summary>
/// AvBreadcrumb 容器级集成测试（Av.Breadcrumb.md §5 / §6.3 / §11）：
/// 容器生成与上下文注入（Text/IsLast/IsEllipsis/Separator）、可点击性（§5.4）、点击流（先命令后事件）。
/// <para>使用 FluentTheme 默认 ItemsControl 模板实现容器（组件主题不影响逻辑行为）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvBreadcrumbContainerTests
{
    private static AvBreadcrumbItem ItemAt(AvBreadcrumb bc, int index) =>
        Assert.IsType<AvBreadcrumbItem>(bc.ContainerFromIndex(index));

    [AvaloniaFact]
    public void String_Items_Produce_Containers_With_Text_And_Last_Flag()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "首页", "产品", "详情" } };
        TestSupport.Mount(bc);

        Assert.Equal(3, bc.Items.Count);
        var c0 = ItemAt(bc, 0);
        var c2 = ItemAt(bc, 2);

        Assert.Equal("首页", c0.Text);
        Assert.False(c0.IsLast);
        Assert.False(c0.IsEllipsis);
        Assert.True(c2.IsLast); // 最后一项注入 IsLast
        Assert.Equal("/", c0.Separator); // 分隔符注入
    }

    [AvaloniaFact]
    public void BreadcrumbItem_Model_Properties_Are_Passed_Through()
    {
        var cmd = new RecordingCommand();
        var items = new object[]
        {
            new BreadcrumbItem { Text = "首页", Icon = "home", Command = cmd, CommandParameter = "p0" },
            new BreadcrumbItem { Text = "当前", IsCurrent = true },
            new BreadcrumbItem { Text = "禁用", IsDisabled = true },
        };
        var bc = new AvBreadcrumb { ItemsSource = items };
        TestSupport.Mount(bc);

        var c0 = ItemAt(bc, 0);
        Assert.Equal("首页", c0.Text);
        Assert.Equal("home", c0.Icon);
        Assert.Same(cmd, c0.Command);
        Assert.Equal("p0", c0.CommandParameter);

        var c1 = ItemAt(bc, 1);
        Assert.True(c1.IsCurrent);
        Assert.Contains(":current", c1.Classes);
        Assert.False(c1.Focusable); // §5.4：当前页不可点击

        var c2 = ItemAt(bc, 2);
        Assert.True(c2.IsDisabled);
        Assert.False(c2.IsEnabled);
    }

    [AvaloniaFact]
    public void TextPath_Maps_Object_Properties_IgnoreCase()
    {
        var nodes = new object[]
        {
            new BreadcrumbNode { Name = "首页" },
            new BreadcrumbNode { Name = "产品" },
        };
        var bc = new AvBreadcrumb { ItemsSource = nodes, TextPath = "name" };
        TestSupport.Mount(bc);

        Assert.Equal("首页", ItemAt(bc, 0).Text);
        Assert.Equal("产品", ItemAt(bc, 1).Text);
    }

    [AvaloniaFact]
    public void IsDisabledPath_Is_Respected()
    {
        var nodes = new object[]
        {
            new BreadcrumbNode { Name = "可用" },
            new BreadcrumbNode { Name = "禁用", IsDisabled = true },
        };
        var bc = new AvBreadcrumb { ItemsSource = nodes, TextPath = "name", IsDisabledPath = "IsDisabled" };
        TestSupport.Mount(bc);

        Assert.True(ItemAt(bc, 0).IsEnabled);   // 未禁用项保持可用
        Assert.True(ItemAt(bc, 1).IsDisabled);
        Assert.False(ItemAt(bc, 1).IsEnabled);  // 禁用项同步 IsEnabled
    }

    [AvaloniaFact]
    public void Click_Clickable_Item_Runs_Command_Then_Raises_ItemClicked()
    {
        var cmd = new RecordingCommand();
        var first = new BreadcrumbItem { Text = "首页", Command = cmd, CommandParameter = "p0" };
        var bc = new AvBreadcrumb { ItemsSource = new object[] { first, new BreadcrumbItem { Text = "产品" } } };
        TestSupport.Mount(bc);

        BreadcrumbItemClickedEventArgs? args = null;
        var order = new List<string>();
        bc.ItemClicked += (_, e) => { order.Add("itemclicked"); args = e; };

        var c0 = ItemAt(bc, 0);
        TestSupport.PressKey(c0, Avalonia.Input.Key.Enter);

        // §4：先执行命令，再冒泡 ItemClicked
        Assert.Equal(1, cmd.ExecuteCount);
        Assert.Equal("p0", cmd.LastParameter);
        Assert.Equal(new[] { "itemclicked" }, order);
        Assert.NotNull(args);
        Assert.Same(first, args!.Item);  // 原始数据源对象
        Assert.Equal(0, args.Index);
    }

    [AvaloniaFact]
    public void Click_Last_Item_Does_Not_Raise_Event_Or_Execute_Command()
    {
        var cmd = new RecordingCommand();
        var last = new BreadcrumbItem { Text = "详情", Command = cmd };
        var bc = new AvBreadcrumb { ItemsSource = new object[] { new BreadcrumbItem { Text = "a" }, last } };
        TestSupport.Mount(bc);

        var clicked = false;
        bc.ItemClicked += (_, _) => clicked = true;

        TestSupport.PressKey(ItemAt(bc, 1), Avalonia.Input.Key.Enter);

        Assert.False(clicked);          // 最后一项不触发
        Assert.Equal(0, cmd.ExecuteCount);
        Assert.False(ItemAt(bc, 1).Focusable);
    }

    [AvaloniaFact]
    public void LastItemIsLink_True_Makes_Last_Item_Clickable()
    {
        var cmd = new RecordingCommand();
        var last = new BreadcrumbItem { Text = "详情", Command = cmd };
        var bc = new AvBreadcrumb
        {
            ItemsSource = new object[] { new BreadcrumbItem { Text = "a" }, last },
            LastItemIsLink = true,
        };
        TestSupport.Mount(bc);

        var c1 = ItemAt(bc, 1);
        Assert.True(c1.Focusable);
        Assert.Contains(":link", c1.Classes);

        BreadcrumbItemClickedEventArgs? args = null;
        bc.ItemClicked += (_, e) => args = e;

        TestSupport.PressKey(c1, Avalonia.Input.Key.Enter);

        Assert.Equal(1, cmd.ExecuteCount);
        Assert.NotNull(args);
        Assert.Same(last, args!.Item);
        Assert.Equal(1, args.Index); // 全量索引
    }

    [AvaloniaFact]
    public void IsCurrent_Item_Not_Clickable_Even_With_LastItemIsLink()
    {
        var cmd = new RecordingCommand();
        var current = new BreadcrumbItem { Text = "当前", IsCurrent = true, Command = cmd };
        var bc = new AvBreadcrumb
        {
            ItemsSource = new object[] { new BreadcrumbItem { Text = "a" }, current },
            LastItemIsLink = true,
        };
        TestSupport.Mount(bc);

        var clicked = false;
        bc.ItemClicked += (_, _) => clicked = true;

        TestSupport.PressKey(ItemAt(bc, 1), Avalonia.Input.Key.Enter);

        Assert.False(clicked);          // §2.3：IsCurrent 优先于 LastItemIsLink
        Assert.Equal(0, cmd.ExecuteCount);
        Assert.False(ItemAt(bc, 1).Focusable);
    }

    [AvaloniaFact]
    public void IsDisabled_Item_Does_Not_Raise_Event()
    {
        var cmd = new RecordingCommand();
        var bc = new AvBreadcrumb
        {
            ItemsSource = new object[]
            {
                new BreadcrumbItem { Text = "禁用", IsDisabled = true, Command = cmd },
                new BreadcrumbItem { Text = "产品" },
            },
        };
        TestSupport.Mount(bc);

        var clicked = false;
        bc.ItemClicked += (_, _) => clicked = true;

        TestSupport.PressKey(ItemAt(bc, 0), Avalonia.Input.Key.Enter);

        Assert.False(clicked);
        Assert.Equal(0, cmd.ExecuteCount);
    }

    [AvaloniaFact]
    public void IsClickable_False_Disables_All_Items()
    {
        var bc = new AvBreadcrumb
        {
            ItemsSource = new[] { "首页", "产品", "详情" },
            IsClickable = false,
        };
        TestSupport.Mount(bc);

        for (var i = 0; i < 3; i++)
        {
            Assert.False(ItemAt(bc, i).Focusable, $"第 {i} 项应不可聚焦");
        }
    }

    [AvaloniaFact]
    public void Ellipsis_Container_Is_Focusable_And_Click_Expands()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        TestSupport.Mount(bc);

        var ellipsis = ItemAt(bc, 1);
        Assert.True(ellipsis.IsEllipsis);
        Assert.True(ellipsis.Focusable);
        Assert.Equal("…", ellipsis.Text);

        var ellipsisClicked = false;
        bc.EllipsisClicked += (_, _) => ellipsisClicked = true;

        TestSupport.PressKey(ellipsis, Avalonia.Input.Key.Enter);

        Assert.True(ellipsisClicked);
        Assert.True(bc.IsExpanded);
        Assert.Equal(5, bc.Items.Count); // 展开后全量渲染
    }

    [AvaloniaFact]
    public void Separator_And_IsLast_Control_Separator_Rendering()
    {
        // 逻辑可观察面：Separator 注入到每个容器；IsLast/IsEllipsis 项不渲染分隔符
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c" }, Separator = ">" };
        TestSupport.Mount(bc);

        Assert.Equal(">", ItemAt(bc, 0).Separator);
        Assert.Equal(">", ItemAt(bc, 1).Separator);
        Assert.Equal(">", ItemAt(bc, 2).Separator);
        Assert.True(ItemAt(bc, 2).IsLast);
    }

    [AvaloniaFact]
    public void Collapsed_Sequence_Realizes_First_Ellipsis_Last()
    {
        var bc = new AvBreadcrumb { ItemsSource = new[] { "a", "b", "c", "d", "e" }, MaxVisible = 3 };
        TestSupport.Mount(bc);

        Assert.Equal(3, bc.GetRealizedContainers().Count());
        Assert.Equal("a", ItemAt(bc, 0).Text);
        Assert.True(ItemAt(bc, 1).IsEllipsis);
        Assert.Equal("e", ItemAt(bc, 2).Text);
        Assert.True(ItemAt(bc, 2).IsLast);
    }
}
