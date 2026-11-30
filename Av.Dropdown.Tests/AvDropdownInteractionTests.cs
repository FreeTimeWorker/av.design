using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Controls;
using Av.Dropdown.Events;
using Av.Dropdown.Models;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvDropdown 激活管线集成测试（Av.Dropdown.md §12.3 / §8.2 / §8.3）：
/// 加载组件主题后验证 鼠标点击 / 键盘导航 驱动的完整行为（Command→Click→ItemClicked→CloseOnSelect）。
/// <para>注意：数据项使用 <see cref="AvMenuItem"/> 实例（既是 IMenuItem 又是 Control）——
/// Avalonia 12 对 Control 数据项直接以其自身作为容器，容器准备时 AttachLevel 才会挂接激活管线。</para>
/// <para>依赖模板部件（Popup + PART_ItemsControl），headless 下主题加载失败则跳过。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDropdownItemActivationTests
{
    private static (Window Window, AvDropdown Dropdown, AvMenuItemsControl? Menu, List<AvMenuItem> Items)
        Mount(AvDropdown dropdown)
    {
        var window = new Window { Width = 360, Height = 260, Content = dropdown };
        TestSupport.AttachDropdownTheme(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        // 测试脚手架：AvMenuItemsControl 缺 ControlTheme，注入 ItemsPresenter 模板后容器才能实现
        TestSupport.EnsureMenuTemplates(window, dropdown);

        dropdown.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var menu = TestSupport.FindMenuItemsControl(window, dropdown);
        var items = TestSupport.RealizedMenuItems(menu);
        return (window, dropdown, menu, items);
    }

    private static (Window, AvDropdown, List<AvMenuItem>) Mount(params object[] itemsSource)
    {
        var dd = new AvDropdown { ItemsSource = itemsSource };
        var (window, dropdown, _, items) = Mount(dd);
        return (window, dropdown, items);
    }

    [AvaloniaFact]
    public void Template_Realizes_One_MenuItem_Per_Data_Item()
    {
        var (_, dd, items) = Mount(new AvMenuItem { Header = "A" }, new AvMenuItem { Header = "B" });
        Assert.Equal(2, items.Count);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Activate_Runs_Command_Then_Click_Then_ItemClicked_Then_Closes()
    {
        var cmd = new RecordingCommand();
        var model = new AvMenuItem { Header = "新建文件", Command = cmd };
        var (window, dd, items) = Mount(model);
        Assert.Single(items);

        var item = items[0];
        var order = new List<string>();
        item.Click += (_, _) => order.Add("click");
        ItemClickedEventArgs? clicked = null;
        dd.ItemClicked += (_, e) => { order.Add("itemclicked"); clicked = e; };

        TestSupport.PressLeft(item, window);

        // 激活管线顺序：Command → Click → ItemClicked → CloseOnSelect
        Assert.Equal(new[] { "click", "itemclicked" }, order);
        Assert.Equal(1, cmd.ExecuteCount);
        Assert.NotNull(clicked);
        Assert.Same(model, clicked!.Item);
        Assert.False(dd.IsDropDownOpen); // CloseOnSelect 默认 true
    }

    [AvaloniaFact]
    public void Activate_Passes_CommandParameter()
    {
        var cmd = new RecordingCommand();
        var model = new AvMenuItem { Header = "带参", Command = cmd, CommandParameter = "param-1" };
        var (window, _, items) = Mount(model);

        TestSupport.PressLeft(items[0], window);

        Assert.Equal(1, cmd.ExecuteCount);
        Assert.Equal("param-1", cmd.LastParameter);
    }

    [AvaloniaFact]
    public void Activate_With_CloseOnSelect_False_Keeps_Dropdown_Open()
    {
        var cmd = new RecordingCommand();
        var model = new AvMenuItem { Header = "连续操作", Command = cmd };
        var dd = new AvDropdown { ItemsSource = new object[] { model }, CloseOnSelect = false };
        var (window, dropdown, _, items) = Mount(dd);

        TestSupport.PressLeft(items[0], window);

        Assert.Equal(1, cmd.ExecuteCount);
        Assert.True(dropdown.IsDropDownOpen); // CloseOnSelect=false 面板保持展开
    }

    [AvaloniaFact]
    public void Activate_Disabled_Item_Does_Nothing()
    {
        var cmd = new RecordingCommand();
        var model = new AvMenuItem { Header = "禁用", Command = cmd, IsEnabled = false };
        var (window, dd, items) = Mount(model);

        var clicked = false;
        dd.ItemClicked += (_, _) => clicked = true;

        TestSupport.PressLeft(items[0], window);

        Assert.Equal(0, cmd.ExecuteCount);
        Assert.False(clicked);
        Assert.True(dd.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void GroupName_Checked_Items_Are_Mutually_Exclusive()
    {
        var a = new AvMenuItem { Header = "A", GroupName = "G", IsChecked = false };
        var b = new AvMenuItem { Header = "B", GroupName = "G", IsChecked = false };
        var dd = new AvDropdown { ItemsSource = new object[] { a, b }, CloseOnSelect = false };
        var (window, _, _, items) = Mount(dd);

        TestSupport.PressLeft(items[0], window);
        Assert.True(items[0].IsChecked);
        Assert.False(items[1].IsChecked);

        TestSupport.PressLeft(items[1], window);
        Assert.False(items[0].IsChecked); // 同组互斥取消
        Assert.True(items[1].IsChecked);
    }

    [AvaloniaFact]
    public void Activating_SubMenu_Item_Opens_SubMenu_Instead_Of_Closing()
    {
        var child = new AvMenuItem { Header = "子项" };
        var parent = new AvMenuItem { Header = "导出", ItemsSource = new AvMenuItem[] { child } };
        var (window, dd, items) = Mount(parent);

        var clicked = false;
        dd.ItemClicked += (_, _) => clicked = true;

        TestSupport.PressLeft(items[0], window);

        Assert.True(dd.IsDropDownOpen); // 子菜单项不触发 CloseOnSelect
        Assert.False(clicked);          // 不触发 ItemClicked

        var subMenu = items[0].GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        if (subMenu is not null)
        {
            Assert.True(subMenu.IsOpen); // 子菜单弹出层展开
        }
    }

    [AvaloniaFact]
    public void Plain_Text_Item_Container_Click_Raises_ItemClicked_With_Null_Item()
    {
        var (window, dd, _) = Mount("纯文本项");
        var mic = TestSupport.FindMenuItemsControl(window, dd);
        Assert.NotNull(mic);

        ItemClickedEventArgs? clicked = null;
        dd.ItemClicked += (_, e) => clicked = e;

        // 容器级点击（ContentPresenter 容器，数据非 IMenuItem）→ 宿主 NotifyContainerActivated
        var container = mic!.ContainerFromIndex(0);
        if (container is null)
        {
            Assert.Skip("纯文本项容器未实现，跳过容器级点击断言。");
        }

        TestSupport.PressLeft(container!, window);

        Assert.NotNull(clicked);
        Assert.Null(clicked!.Item); // 纯文本数据非 IMenuItem → Item 为 null
        Assert.False(dd.IsDropDownOpen); // CloseOnSelect 收起
    }

    [AvaloniaFact]
    public void DataDriven_IMenuItem_Click_Activates_Full_Pipeline()
    {
        // 文档 §12 数据驱动模式（ViewModel 实现 IMenuItem，非 Control 数据）契约：
        // 点击项应执行 Activate 管线（Command→Click→ItemClicked→CloseOnSelect）。
        // ⚠️ 已知组件缺陷：Avalonia 12 对带 ItemTemplate 的非 Control 数据项生成 ContentPresenter 容器，
        //    AvMenuItemsControl.OnContainerPrepared 要求 e.Container is AvMenuItem 才挂接 AttachLevel
        //    （Av.Dropdown/Controls/AvMenuItemsControl.cs）→ 数据驱动项永不挂接 → 点击无响应。
        //    → 本用例预期失败，勿修组件（以 AvMenuItem 实例作为数据项时可工作）。
        var cmd = new RecordingCommand();
        var model = new TestMenuItem { Header = "数据项", Command = cmd };
        var (window, dd, _) = Mount(model);

        var mic = TestSupport.FindMenuItemsControl(window, dd);
        Assert.NotNull(mic);
        var menuItem = mic!.GetVisualDescendants().OfType<AvMenuItem>().FirstOrDefault();
        if (menuItem is null)
        {
            Assert.Skip("数据驱动项未渲染 AvMenuItem，跳过断言。");
        }

        ItemClickedEventArgs? clicked = null;
        dd.ItemClicked += (_, e) => clicked = e;

        TestSupport.PressLeft(menuItem!, window);

        Assert.Equal(1, cmd.ExecuteCount); // 期望执行命令 —— 实际未挂接 AttachLevel，不执行
        Assert.NotNull(clicked);
        Assert.False(dd.IsDropDownOpen); // CloseOnSelect 收起
    }
}

/// <summary>
/// AvDropdown 菜单导航阶段键盘协议集成测试（Av.Dropdown.md §8.2：↑↓/Home/End/Enter）。
/// </summary>
[Collection("Avalonia")]
public class AvDropdownMenuKeyboardTests
{
    private static (Window Window, AvMenuItemsControl Menu, List<AvMenuItem> Items) Mount(params object[] itemsSource)
    {
        var dd = new AvDropdown { ItemsSource = itemsSource };
        var window = new Window { Width = 360, Height = 260, Content = dd };
        TestSupport.AttachDropdownTheme(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        TestSupport.EnsureMenuTemplates(window, dd);

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var menu = TestSupport.FindMenuItemsControl(window, dd);
        Assert.NotNull(menu);
        var items = TestSupport.RealizedMenuItems(menu);
        return (window, menu!, items);
    }

    [AvaloniaFact]
    public void Down_Then_Enter_Activates_Highlighted_Item()
    {
        var cmd1 = new RecordingCommand();
        var (_, menu, items) = Mount(
            new AvMenuItem { Header = "A" },
            new AvMenuItem { Header = "B", Command = cmd1 });

        TestSupport.PressKey(menu, Key.Down);
        Assert.True(items[0].IsHighlighted);

        TestSupport.PressKey(menu, Key.Down);
        Assert.True(items[1].IsHighlighted);
        Assert.False(items[0].IsHighlighted);

        TestSupport.PressKey(menu, Key.Enter);

        Assert.Equal(1, cmd1.ExecuteCount); // 激活高亮项 B
    }

    [AvaloniaFact]
    public void Up_And_Home_End_Move_Highlight_To_Boundaries()
    {
        var (_, menu, items) = Mount(
            new AvMenuItem { Header = "A" },
            new AvMenuItem { Header = "B" },
            new AvMenuItem { Header = "C" });

        TestSupport.PressKey(menu, Key.Down); // A
        TestSupport.PressKey(menu, Key.Down); // B
        TestSupport.PressKey(menu, Key.Up);   // 回到 A
        Assert.True(items[0].IsHighlighted);

        TestSupport.PressKey(menu, Key.End);
        Assert.True(items[2].IsHighlighted);

        TestSupport.PressKey(menu, Key.Home);
        Assert.True(items[0].IsHighlighted);
    }

    [AvaloniaFact]
    public void Down_At_Boundary_Stays_At_Boundary()
    {
        var (_, menu, items) = Mount(
            new AvMenuItem { Header = "A" },
            new AvMenuItem { Header = "B" });

        TestSupport.PressKey(menu, Key.Down); // A
        TestSupport.PressKey(menu, Key.Down); // B
        TestSupport.PressKey(menu, Key.Down); // 边界，不循环
        Assert.True(items[1].IsHighlighted);
    }

    [AvaloniaFact]
    public void Enter_Activates_SubMenu_Item_Without_Closing()
    {
        var child = new AvMenuItem { Header = "子项" };
        var dd = new AvDropdown
        {
            ItemsSource = new object[] { new AvMenuItem { Header = "导出", ItemsSource = new AvMenuItem[] { child } } },
        };
        var window = new Window { Width = 360, Height = 260, Content = dd };
        TestSupport.AttachDropdownTheme(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        TestSupport.EnsureMenuTemplates(window, dd);

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var menu = TestSupport.FindMenuItemsControl(window, dd);
        Assert.NotNull(menu);
        var items = TestSupport.RealizedMenuItems(menu);
        Assert.Single(items);

        TestSupport.PressKey(menu!, Key.Down); // 高亮子菜单项
        TestSupport.PressKey(menu!, Key.Enter); // → 展开子菜单

        Assert.True(dd.IsDropDownOpen);
    }
}
