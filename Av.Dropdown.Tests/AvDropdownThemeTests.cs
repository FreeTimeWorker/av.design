using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Controls;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// AvMenuItemsControl 主题装配回归测试（模拟真实运行环境：FluentTheme + 组件主题，无测试模板注入）。
/// <para>背景：Avalonia 12 的 ControlTheme 按精确类型匹配，FluentTheme 只为 ItemsControl 定义主题，
/// ItemsControl 子类解析不到模板 → 容器永不实现 → 菜单空白（demo 显示行为错误，测试此前靠
/// <see cref="TestSupport.EnsureMenuTemplates"/> 手动注入模板掩盖）。组件已在 Dropdown.Template.axaml
/// 自带模板，本测试确保该缺口不回归。</para>
/// </summary>
[Collection("Avalonia")]
public class AvDropdownThemeTests
{
    private static (Window Window, AvDropdown Dropdown) Mount(AvDropdown dd)
    {
        var window = new Window { Width = 360, Height = 260 };
        window.Styles.Add(new FluentTheme());
        window.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));

        window.Content = dd;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return (window, dd);
    }

    private static AvMenuItemsControl? FindMenu(Window window, AvDropdown dd)
    {
        var popup = dd.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        if (popup?.Child is Visual v)
        {
            var found = v.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault();
            if (found is not null) return found;
        }
        return window.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault();
    }

    [AvaloniaFact]
    public void RealEnvironment_RootMenu_Containers_Are_Realized()
    {
        var (window, dd) = Mount(new AvDropdown
        {
            Content = "操作菜单 ▼",
            ItemsSource = new object[]
            {
                new AvMenuItem { Header = "新建文件" },
                new AvMenuItem { Header = "打开文件…" },
            },
        });

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var menu = FindMenu(window, dd);
        Assert.NotNull(menu);
        Assert.NotNull(menu!.Template); // 组件自带模板，而非测试注入
        var realized = menu.GetRealizedContainers().ToList();
        Assert.Equal(2, realized.Count);
        Assert.All(realized, c => Assert.IsType<AvMenuItem>(c));
    }

    [AvaloniaFact]
    public void RealEnvironment_SubMenu_Containers_Are_Realized()
    {
        var child = new AvMenuItem { Header = "PNG 格式" };
        var parent = new AvMenuItem { Header = "导出 ▸", ItemsSource = new AvMenuItem[] { child } };
        var (window, dd) = Mount(new AvDropdown
        {
            Content = "导出菜单 ▼",
            ItemsSource = new object[] { parent },
        });

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);
        var items = rootMenu!.GetRealizedContainers().OfType<AvMenuItem>().ToList();
        Assert.Single(items);

        // 键盘路径展开子菜单：↓ 高亮父项 → → 展开并聚焦
        TestSupport.PressKey(rootMenu, Key.Down);
        TestSupport.PressKey(rootMenu, Key.Right);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        // AvSubMenu 是 AvMenuItem 的直接子控件（IsVisible=False），不再嵌套在 PART_SubMenuHost Popup 内
        var subMenu = items[0].GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.NotNull(subMenu);
        Assert.True(subMenu!.IsOpen);

        // 子层 ItemsControl 在 AvSubMenu 模板的 PART_Popup.Child 内
        var subPopup = subMenu.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        var subItemsControl = subPopup?.Child is Visual v
            ? v.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault()
            : null;
        Assert.NotNull(subItemsControl);
        Assert.NotNull(subItemsControl!.Template);
        Assert.Single(subItemsControl.GetRealizedContainers());
    }

    [AvaloniaFact]
    public void Shared_Control_Data_Items_Across_Dropdowns_Throw()
    {
        // demo 曾踩的坑：多个 AvDropdown 绑定同一批 AvMenuItem 实例（Control 数据项直接作为容器），
        // 第二个 Dropdown 打开时容器重挂 → "already has a visual parent"。
        var shared = new object[]
        {
            new AvMenuItem { Header = "新建文件" },
            new AvMenuItem { Header = "打开文件…" },
        };
        var dd1 = new AvDropdown { Content = "操作菜单 1 ▼", ItemsSource = shared };
        var dd2 = new AvDropdown { Content = "操作菜单 2 ▼", ItemsSource = shared };

        var window2 = new Window { Width = 360, Height = 260, Content = new StackPanel { Children = { dd1, dd2 } } };
        window2.Styles.Add(new FluentTheme());
        window2.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));
        window2.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        dd1.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var exception = Record.Exception(() =>
        {
            dd2.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Dispatcher.UIThread.RunJobs();
            Dispatcher.UIThread.RunJobs();
        });

        // 框架级约束（与 WPF 一致）：Control 数据项不可跨 ItemsControl 共享
        Assert.NotNull(exception);
        Assert.Contains("already has a visual parent", exception!.Message);
    }

    [AvaloniaFact]
    public void Shared_NonControl_Data_Across_Dropdowns_Is_Safe()
    {
        // 非 Control 数据（ViewModel 实现 IMenuItem）：容器由默认模板新建，实例不挂视觉树 → 跨 Dropdown 共享安全
        var shared = new object[]
        {
            new TestMenuItem { Header = "新建文件" },
            new TestMenuItem { Header = "打开文件…" },
        };
        var dd1 = new AvDropdown { Content = "操作菜单 1 ▼", ItemsSource = shared };
        var dd2 = new AvDropdown { Content = "操作菜单 2 ▼", ItemsSource = shared };

        var window = new Window { Width = 360, Height = 260, Content = new StackPanel { Children = { dd1, dd2 } } };
        window.Styles.Add(new FluentTheme());
        window.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        dd1.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var exception = Record.Exception(() =>
        {
            dd2.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Dispatcher.UIThread.RunJobs();
            Dispatcher.UIThread.RunJobs();
        });

        Assert.Null(exception);
        Assert.True(dd1.IsDropDownOpen && dd2.IsDropDownOpen);
    }

    [AvaloniaFact]
    public void Embedded_SubMenu_TitleRow_Hidden_Standalone_Visible()
    {
        // §6.3：AvSubMenu 作为 AvMenuItem 子菜单嵌入时，标题行（PART_Root）仅作子面板定位锚点、
        // 视觉透明——父项标题已在根菜单呈现，再渲染会出现重复的"二级标题"（demo 区 5 曾暴露）。
        var child = new AvMenuItem { Header = "PNG 格式" };
        var parent = new AvMenuItem { Header = "导出 ▸", ItemsSource = new AvMenuItem[] { child } };
        var (window, dd) = Mount(new AvDropdown { Content = "导出菜单 ▼", ItemsSource = new object[] { parent } });

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);
        var item = rootMenu!.GetRealizedContainers().OfType<AvMenuItem>().Single();

        // 键盘路径展开子菜单：↓ 高亮父项 → → 展开
        TestSupport.PressKey(rootMenu, Key.Down);
        TestSupport.PressKey(rootMenu, Key.Right);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var subMenu = item.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.NotNull(subMenu);
        Assert.True(subMenu!.IsOpen);

        var root = subMenu.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_Root");
        var header = subMenu.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault(c => c.Name == "PART_HeaderPresenter");
        var arrow = subMenu.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>().FirstOrDefault(p => p.Name == "PART_Arrow");
        Assert.NotNull(root);
        Assert.NotNull(header);
        Assert.NotNull(arrow);

        // 嵌入模式：标题行透明、不可命中，内容隐藏
        Assert.False(root!.IsHitTestVisible);
        Assert.Equal(Brushes.Transparent, root.Background);
        Assert.False(header!.IsVisible);
        Assert.False(arrow!.IsVisible);

        // 独立使用（IsEmbedded=false）：标题行正常显示
        var standalone = new AvSubMenu { Header = "独立子菜单", ItemsSource = new AvMenuItem[] { new() { Header = "子项" } } };
        var sw = new Window { Width = 400, Height = 300 };
        sw.Styles.Add(new FluentTheme());
        sw.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));
        sw.Content = standalone;
        sw.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var sRoot = standalone.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "PART_Root");
        var sHeader = standalone.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault(c => c.Name == "PART_HeaderPresenter");
        Assert.NotNull(sRoot);
        Assert.True(sRoot!.IsHitTestVisible);
        Assert.True(sHeader!.IsVisible);
    }

    [AvaloniaFact]
    public void Embedded_SubMenu_Panel_Anchors_To_ParentItem()
    {
        // §6.3 修复：子面板（第三层 Popup）锚定第二层 Popup 内容的标题行会导致坐标错位（跑到窗口左上角），
        // 嵌入模式改锚定父项（跨一层 Popup 定位可靠）→ 子面板紧贴父项右边缘展开。
        var child = new AvMenuItem { Header = "PNG 格式" };
        var parent = new AvMenuItem { Header = "导出 ▸", ItemsSource = new AvMenuItem[] { child } };
        var (window, dd) = Mount(new AvDropdown { Content = "导出菜单 ▼", ItemsSource = new object[] { parent } });

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);
        var item = rootMenu!.GetRealizedContainers().OfType<AvMenuItem>().Single();

        TestSupport.PressKey(rootMenu, Key.Down);
        TestSupport.PressKey(rootMenu, Key.Right);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var subMenu = item.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.NotNull(subMenu);
        Assert.True(subMenu!.IsOpen);

        var subPopup = subMenu.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        Assert.NotNull(subPopup);
        Assert.Same(item, subPopup!.PlacementTarget); // 锚定父项而非标题行

        var panel = subPopup.Child as Visual;
        Assert.NotNull(panel);
        var panelOrigin = panel!.TranslatePoint(new Point(0, 0), window)!.Value;
        var itemRect = new Rect(item.TranslatePoint(new Point(0, 0), window)!.Value, item.Bounds.Size);

        // 子面板紧贴父项右边缘（容差 30px，涵盖 Popup 层坐标换算误差）
        Assert.True(panelOrigin.X - itemRect.Right < 30 && panelOrigin.X - itemRect.Right > -30,
            $"子面板左边缘={panelOrigin.X:F1}，父项右边缘={itemRect.Right:F1}，间隙={panelOrigin.X - itemRect.Right:F1}px");
    }

    [AvaloniaFact]
    public void Item_Slot_Widths_Follow_Icon_And_Checkable()
    {
        // §7.2：无图标且无勾选功能的行，勾选/间距/图标槽位收为 0 宽（文本从内边距起始）；
        // 有图标或可勾选时按模板宽度占位。
        var withIcon = new AvMenuItem { Header = "带图标", Icon = new TextBlock { Text = "★" } };
        var checkable = new AvMenuItem { Header = "分组项", GroupName = "view" };
        var checkedItem = new AvMenuItem { Header = "已勾选", IsChecked = true };
        var plain = new AvMenuItem { Header = "普通项" };
        var dd = new AvDropdown
        {
            Content = "菜单 ▼",
            ItemsSource = new object[] { withIcon, checkable, checkedItem, plain },
        };

        var (window, _) = Mount(dd);
        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);
        var items = rootMenu!.GetRealizedContainers().OfType<AvMenuItem>().ToList();
        Assert.Equal(4, items.Count);

        Control Slot(AvMenuItem item, string name) =>
            Assert.IsAssignableFrom<Control>(item.GetVisualDescendants().OfType<Control>().First(c => c.Name == name));

        // 带图标：图标槽位 16，间距 8，勾选槽位 0，标题左侧留 8px（图标与文字间距）
        Assert.Equal(16, Slot(items[0], "PART_IconPresenter").Width);
        Assert.Equal(8, Slot(items[0], "PART_GapSlot").Width);
        Assert.Equal(0, Slot(items[0], "PART_CheckSlot").Width);
        Assert.Equal(8, Slot(items[0], "PART_HeaderPresenter").Margin.Left);

        // 勾选分组 / 已勾选：勾选槽位 16，间距 8
        Assert.Equal(16, Slot(items[1], "PART_CheckSlot").Width);
        Assert.Equal(8, Slot(items[1], "PART_GapSlot").Width);
        Assert.Equal(16, Slot(items[2], "PART_CheckSlot").Width);

        // 普通项：全部 0 宽（文本从内边距起始），标题无额外左间距
        Assert.Equal(0, Slot(items[3], "PART_CheckSlot").Width);
        Assert.Equal(0, Slot(items[3], "PART_GapSlot").Width);
        Assert.Equal(0, Slot(items[3], "PART_IconPresenter").Width);
        Assert.Equal(0, Slot(items[3], "PART_HeaderPresenter").Margin.Left);
    }

    [AvaloniaFact]
    public void Panel_Follows_Trigger_On_Parent_Scroll()
    {
        // 滚动页面时面板必须跟随触发器（Select 同款机制）：Avalonia Popup 不自动跟随 ScrollViewer 平移，
        // 组件监听父级 ScrollViewer.ScrollChanged 强制重定位。曾出现滚动后面板停留在原屏幕位置（漂移）。
        var dd = new AvDropdown
        {
            Content = "操作菜单 ▼",
            ItemsSource = new object[] { new TestMenuItem { Header = "菜单项 A" }, new TestMenuItem { Header = "菜单项 B" } },
            Margin = new Thickness(24, 0, 0, 0),
        };

        var window = new Window { Width = 600, Height = 500 };
        window.Styles.Add(new FluentTheme());
        window.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));

        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(new Border { Height = 400, Background = Brushes.LightGray });
        stack.Children.Add(dd);
        stack.Children.Add(new Border { Height = 400, Background = Brushes.LightGray });
        var scroll = new ScrollViewer { Content = stack };
        window.Content = scroll;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        scroll.Offset = new Vector(0, 200); // 滚动使触发器可见
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        Rect PanelRect()
        {
            var popup = dd.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
            var panel = popup?.Child as Visual;
            var origin = panel?.TranslatePoint(new Point(0, 0), window)!.Value;
            return origin is { } o ? new Rect(o, panel!.Bounds.Size) : default;
        }

        var trigger = dd.TranslatePoint(new Point(0, 0), window)!.Value;
        var before = PanelRect();
        var gapBefore = before.Top - (trigger.Y + dd.Bounds.Height);

        System.Threading.Thread.Sleep(150); // 越过 100ms 打开防抖窗口

        scroll.Offset = new Vector(0, 300);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var triggerAfter = dd.TranslatePoint(new Point(0, 0), window)!.Value;
        var after = PanelRect();
        var gapAfter = after.Top - (triggerAfter.Y + dd.Bounds.Height);

        Assert.True(Math.Abs(gapBefore - gapAfter) < 5,
            $"滚动前间隙={gapBefore:F1}，滚动后间隙={gapAfter:F1} → 面板未跟随触发器");
    }

    [AvaloniaFact]
    public void SubMenu_Panel_Follows_Trigger_On_Parent_Scroll()
    {
        // 子面板级联跟随：根面板滚动重定位后，打开的子菜单面板也要跟随（锚定父项，父项随根面板平移）
        var child = new AvMenuItem { Header = "PNG 格式" };
        var parent = new AvMenuItem { Header = "导出 ▸", ItemsSource = new AvMenuItem[] { child } };
        var dd = new AvDropdown
        {
            Content = "导出菜单 ▼",
            ItemsSource = new object[] { parent },
            Margin = new Thickness(24, 0, 0, 0),
        };

        var window = new Window { Width = 700, Height = 500 };
        window.Styles.Add(new FluentTheme());
        window.Styles.Add((Styles)AvaloniaXamlLoader.Load(
            new Uri("avares://Av.Dropdown/Themes/Generic.axaml")));

        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(new Border { Height = 400, Background = Brushes.LightGray });
        stack.Children.Add(dd);
        stack.Children.Add(new Border { Height = 400, Background = Brushes.LightGray });
        var scroll = new ScrollViewer { Content = stack };
        window.Content = scroll;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        scroll.Offset = new Vector(0, 200);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);
        var item = rootMenu!.GetRealizedContainers().OfType<AvMenuItem>().Single();
        TestSupport.PressKey(rootMenu, Key.Down);
        TestSupport.PressKey(rootMenu, Key.Right);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var subMenu = item.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.NotNull(subMenu);
        Assert.True(subMenu!.IsOpen);

        Rect SubPanelRect()
        {
            var subPopup = subMenu.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
            var panel = subPopup?.Child as Visual;
            var origin = panel?.TranslatePoint(new Point(0, 0), window)!.Value;
            return origin is { } o ? new Rect(o, panel!.Bounds.Size) : default;
        }

        var itemBefore = item.TranslatePoint(new Point(0, 0), window)!.Value;
        var subBefore = SubPanelRect();
        var subGapBefore = subBefore.Left - (itemBefore.X + item.Bounds.Width);

        System.Threading.Thread.Sleep(150); // 越过 100ms 打开防抖窗口

        scroll.Offset = new Vector(0, 300);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var itemAfter = item.TranslatePoint(new Point(0, 0), window)!.Value;
        var subAfter = SubPanelRect();
        var subGapAfter = subAfter.Left - (itemAfter.X + item.Bounds.Width);

        Assert.True(Math.Abs(subGapBefore - subGapAfter) < 30,
            $"滚动前子面板间隙={subGapBefore:F1}，滚动后={subGapAfter:F1} → 子面板未跟随父项");
    }

    [AvaloniaFact]
    public void DataDriven_Third_Level_SubMenu_Keyboard_Opens()
    {
        // §8.2：数据驱动子菜单层级导航——进入二级面板时容器尚未实现（延迟挂接），MoveToBoundary 失败
        // 导致无高亮 → → 键无法进入三级。修复：MoveToBoundary 空结果时记录 pending，延迟挂接完成后补高亮。
        var png = new TestMenuItem { Header = "PNG 格式" };
        var image = new TestMenuItem { Header = "图片 ▸", Children = new TestMenuItem[] { png } };
        var pdf = new TestMenuItem { Header = "PDF 文档" };
        var export = new TestMenuItem { Header = "导出 ▸", Children = new TestMenuItem[] { image, pdf } };
        var (window, dd) = Mount(new AvDropdown { Content = "导出菜单 ▼", ItemsSource = new object[] { export } });

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);

        TestSupport.PressKey(rootMenu!, Key.Down);   // 高亮"导出"
        TestSupport.PressKey(rootMenu!, Key.Right);  // → 进二级（pending 补高亮"图片"）
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var exportItem = rootMenu!.GetVisualDescendants().OfType<AvMenuItem>().First();
        var subMenu1 = exportItem.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.True(subMenu1 is { IsOpen: true }, "二级面板未打开（数据驱动）");

        var sub1Popup = subMenu1!.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        var level2Menu = sub1Popup?.Child is Visual v2
            ? v2.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault()
            : null;
        Assert.NotNull(level2Menu);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        TestSupport.PressKey(level2Menu!, Key.Right); // 直接 →（无手动 ↓）应展开三级
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var imageItem = level2Menu!.GetVisualDescendants().OfType<AvMenuItem>()
            .FirstOrDefault(m => m.Header is string s && s.Contains("图片"));
        Assert.NotNull(imageItem);
        var subMenu2 = imageItem!.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.True(subMenu2 is { IsOpen: true },
            $"数据驱动三级子菜单未打开（键盘路径，IsOpen={subMenu2?.IsOpen}）");
    }

    [AvaloniaFact]
    public void DataDriven_Third_Level_SubMenu_Hover_Opens()
    {
        // 鼠标悬停路径（demo 区 5 主用法）：悬停"导出"→ 二级 → 悬停"图片"→ 三级
        var png = new TestMenuItem { Header = "PNG 格式" };
        var image = new TestMenuItem { Header = "图片 ▸", Children = new TestMenuItem[] { png } };
        var pdf = new TestMenuItem { Header = "PDF 文档" };
        var export = new TestMenuItem { Header = "导出 ▸", Children = new TestMenuItem[] { image, pdf } };
        var (window, dd) = Mount(new AvDropdown { Content = "导出菜单 ▼", ItemsSource = new object[] { export } });

        dd.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var rootMenu = FindMenu(window, dd);
        Assert.NotNull(rootMenu);

        var exportItem = rootMenu!.GetVisualDescendants().OfType<AvMenuItem>().First();
        Hover(exportItem);
        Thread.Sleep(250); // 越过 200ms 悬停展开延迟
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var subMenu1 = exportItem.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.True(subMenu1 is { IsOpen: true }, "二级面板未展开（悬停导出，数据驱动）");

        var sub1Popup = subMenu1!.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        var level2Menu = sub1Popup?.Child is Visual v2
            ? v2.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault()
            : null;
        Assert.NotNull(level2Menu);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var imageItem = level2Menu!.GetVisualDescendants().OfType<AvMenuItem>()
            .FirstOrDefault(m => m.Header is string s && s.Contains("图片"));
        Assert.NotNull(imageItem);

        Hover(imageItem!);
        Thread.Sleep(250);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var subMenu2 = imageItem.GetVisualDescendants().OfType<AvSubMenu>().FirstOrDefault();
        Assert.True(subMenu2 is { IsOpen: true },
            $"三级子菜单未打开（悬停图片，数据驱动，IsOpen={subMenu2?.IsOpen}）");
    }

    private static void Hover(InputElement target)
    {
        var pointer = new Pointer(1, PointerType.Mouse, true);
        var args = new PointerEventArgs(
            InputElement.PointerEnteredEvent, target, pointer, target, new Point(), 0,
            new PointerPointProperties(), KeyModifiers.None);
        target.RaiseEvent(args);
    }
}
