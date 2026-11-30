using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SelectShell = Av.Select.Select;
using Xunit;

namespace Av.SelectTable.Tests;

/// <summary>
/// 顶部插槽（<c>FilterFormContent</c>）交互契约（2026-09-19 用户反馈）：
/// ① <b>插槽里的操作一律不关弹层</b>——尤其是插槽自己的下拉（ComboBox 等，选完一项焦点会进嵌套弹层）；
/// ② <b>回车 = 提交筛选表单</b>（<c>FilterFormSubmitted</c> / 无订阅者时退化为 <c>Query()</c>）；
/// ③ 「确定」按钮贴弹层右上角（插槽内容需铺满面板宽度才能右对齐）。
///
/// ① 的根因在 <c>Av.Select/Select.Accessibility.cs IsFocusInDropDownContent</c>：原判定只沿可视父链走到本弹层的
/// <c>Popup.Child</c>，而嵌套弹层的内容挂在它自己的 PopupRoot（另一个 TopLevel），父链永远走不到 →
/// 被误判成"外部失焦"→ 整个面板被关（同源旧反馈：多选勾第二项弹层即关）。
/// </summary>
public class SelectTableTopSlotTests
{
    private static AvSelectTable PanelWithFilterForm(out ComboBox combo)
    {
        combo = new ComboBox
        {
            Width = 120,
            ItemsSource = new List<string> { "氮肥", "钾肥", "磷肥" },
            SelectedIndex = 0,
        };
        return new AvSelectTable
        {
            ItemsSource = Material.Samples(),
            FilterFormContent = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { new TextBlock { Text = "分类", VerticalAlignment = VerticalAlignment.Center }, combo },
            },
        };
    }

    // ---------- ① 插槽里的操作不关弹层 ----------

    /// <summary>用户反馈回归：在面板顶部筛选表单的下拉里展开/选中一项 → 弹层必须保持打开。</summary>
    [AvaloniaFact]
    public void Selecting_In_Filter_Form_DropDown_Keeps_Panel_Open()
    {
        var panel = PanelWithFilterForm(out var combo);
        var select = new SelectShell { DropDownContent = panel, Width = 380 };
        var outside = new Button { Content = "面板外的按钮" };
        var window = TestHost.Mount(new StackPanel { Children = { select, outside } }, 900, 620);
        try
        {
            select.Focus();
            select.IsDropDownOpen = true;
            TestHost.WaitUntil(() => select.IsDropDownOpen, "弹层应已打开");
            TestHost.DataGridOf(window);

            // ① 展开插槽里的下拉：不得关闭外层弹层（缺陷现状：连展开都会被判成"外部失焦"而关掉面板，
            //    下拉因此根本没机会展开——用户看到的就是"选一下筛选下拉，整个面板被关"）
            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(select.IsDropDownOpen,
                "在面板顶部筛选表单里展开下拉，外层弹层不应被关闭");

            // ② 焦点落到下拉自己的列表项上（等价于用户"选中一项"：焦点随之进入嵌套弹层，
            //    真机上 LostFocus 关闭判定正是在这一刻被触发）：外层弹层同样不得关闭
            var popup = combo.GetVisualDescendants().OfType<Popup>().First(p => p.IsOpen);
            var item = popup.Child!.GetVisualDescendants().OfType<ComboBoxItem>().First();
            Assert.True(item.Focus(), "测试前置：嵌套弹层里的列表项应能获得焦点");
            Dispatcher.UIThread.RunJobs();
            Assert.True(select.IsDropDownOpen,
                "筛选表单的下拉选中一项后，外层弹层不应被关闭（查询相关的操作不能关弹层）");

            // ③ 对照分支：焦点移到面板外的控件 → 关闭通道必须照常生效
            //    （否则上面两条断言就是"通道没通电"的假绿）
            Assert.True(outside.Focus(), "测试前置：面板外控件应能获得焦点");
            Dispatcher.UIThread.RunJobs();
            Assert.False(select.IsDropDownOpen, "对照分支：焦点落到面板外应正常关闭弹层");
        }
        finally { window.Close(); }
    }

    /// <summary>聚焦插槽里的普通控件（下拉本体 / 按钮）同样不得关闭弹层。</summary>
    [AvaloniaFact]
    public void Clicking_Filter_Form_Controls_Keeps_Panel_Open()
    {
        var panel = PanelWithFilterForm(out var combo);
        var queryButton = new Button { Content = "查询" };
        ((StackPanel)panel.FilterFormContent!).Children.Add(queryButton);
        var select = new SelectShell { DropDownContent = panel, Width = 380 };
        var window = TestHost.Mount(select, 900, 620);
        try
        {
            select.Focus();
            select.IsDropDownOpen = true;
            TestHost.WaitUntil(() => select.IsDropDownOpen, "弹层应已打开");
            TestHost.DataGridOf(window);

            combo.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.True(select.IsDropDownOpen, "聚焦筛选下拉本体不应关闭弹层");

            queryButton.Focus();
            Dispatcher.UIThread.RunJobs();
            Assert.True(select.IsDropDownOpen, "聚焦「查询」按钮不应关闭弹层");
        }
        finally { window.Close(); }
    }

    // ---------- ② 回车 = 提交筛选表单 ----------

    /// <summary>回车触发 <c>FilterFormSubmitted</c>，由使用方复用「查询」按钮的处理器。</summary>
    [AvaloniaFact]
    public void Enter_Raises_FilterFormSubmitted()
    {
        var panel = PanelWithFilterForm(out var combo);
        var window = TestHost.Mount(panel, 800, 500);
        try
        {
            int fired = 0;
            panel.FilterFormSubmitted += (_, _) => fired++;

            RaiseEnter(combo); // 从插槽里的控件按回车 → 隧道路由经面板（插槽里的下拉会吃掉冒泡）
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, fired);

            RaiseEscape(combo);
            Assert.Equal(1, fired); // 非回车键不触发
        }
        finally { window.Close(); }
    }

    /// <summary>没有订阅者时，回车退化为 <c>Query()</c>：按当前关键字 + 条件重查页 0。</summary>
    [AvaloniaFact]
    public void Enter_Without_Handler_Falls_Back_To_Query()
    {
        var log = new List<AvSelectTableQuery>();
        var panel = new AvSelectTable
        {
            FilterMode = SelectTableFilterMode.Server,
            DebounceMilliseconds = 0,
            // 注意：本仓库存在 Av.TextBox 命名空间，简单名 TextBox 会被解析成命名空间（CS0118）
            FilterFormContent = new StackPanel { Children = { new Avalonia.Controls.TextBox { Text = "尿素" } } },
            ItemsLoader = async (q, ct) =>
            {
                await Task.Yield();
                ct.ThrowIfCancellationRequested();
                log.Add(q);
                return new AvSelectTableResult { Items = new List<object>(), TotalCount = 0 };
            },
        };
        var window = TestHost.Mount(panel, 800, 500);
        try
        {
            panel.OnDropDownOpening();
            TestHost.WaitUntil(() => log.Count == 1, "首屏加载页 0");

            RaiseEnter(panel);
            TestHost.WaitUntil(() => log.Count == 2, "回车应触发一次主动查询");
            Assert.Equal(0, log[1].PageIndex);
        }
        finally { window.Close(); }
    }

    /// <summary>插槽里的下拉正展开时，回车是"选中该项"，不得当成提交。</summary>
    [AvaloniaFact]
    public void Enter_While_Nested_Popup_Open_Does_Not_Submit()
    {
        var panel = PanelWithFilterForm(out var combo);
        var window = TestHost.Mount(panel, 800, 500);
        try
        {
            int fired = 0;
            panel.FilterFormSubmitted += (_, _) => fired++;

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(combo.GetVisualDescendants().OfType<Popup>().Any(candidate => candidate.IsOpen),
                "测试前置：插槽里的下拉应已展开");

            // 从下拉本体发回车（事件源必须在面板子树里，否则到不了面板、用例会假绿）
            RaiseEnter(combo);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, fired);
        }
        finally { window.Close(); }
    }

    // ---------- ③ 「确定」按钮贴弹层右上角 ----------

    /// <summary>插槽内容铺满面板宽度：右对齐的「确定」按钮应贴到弹层右上角。</summary>
    [AvaloniaFact]
    public void Slot_Commit_Button_Sits_At_Panel_Top_Right()
    {
        var combo = new ComboBox { Width = 120, ItemsSource = new List<string> { "氮肥" }, SelectedIndex = 0 };
        var confirm = new Button { Content = "确定", HorizontalAlignment = HorizontalAlignment.Right };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(combo, 0);
        Grid.SetColumn(confirm, 1);
        grid.Children.Add(combo);
        grid.Children.Add(confirm);

        var panel = new AvSelectTable
        {
            ItemsSource = Material.Samples(),
            FilterFormContent = new Border { Padding = new Thickness(8, 4), Child = grid },
        };
        var select = new SelectShell { DropDownContent = panel, Width = 420 };
        var window = TestHost.Mount(select, 900, 620);
        try
        {
            select.IsDropDownOpen = true;
            TestHost.WaitUntil(() => select.IsDropDownOpen, "弹层应已打开");
            TestHost.DataGridOf(window);
            Dispatcher.UIThread.RunJobs();

            var panelRight = panel.Bounds.Width;
            var buttonRight = confirm.TranslatePoint(new Point(confirm.Bounds.Width, 0), panel)!.Value.X;
            Assert.True(panelRight - buttonRight <= 12,
                $"「确定」按钮应贴弹层右上角：面板宽 {panelRight:0.#}，按钮右缘 {buttonRight:0.#}（差值 {panelRight - buttonRight:0.#}）");
        }
        finally { window.Close(); }
    }

    private static void RaiseEnter(Control source) => RaiseKey(source, Key.Enter);

    private static void RaiseEscape(Control source) => RaiseKey(source, Key.Escape);

    private static void RaiseKey(Control source, Key key)
    {
        source.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            Source = source,
        });
    }
}
