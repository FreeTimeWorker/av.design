using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// Select DropDownContent 让位扩展点（G1.2）契约测试。
/// 规格：Document/Av.SelectTable.md §3.1——DropDownContent 非空时 Popup 列表区让位给外部内容
/// （实现 IAvSelectDropDownPanel 的面板），触发框/筛选输入/选中状态机/弹层开关仍由外壳负责；
/// 置空时既有列表路径逐字节不变（Av.Select.Tests 既有 42 用例为回归门槛）。
/// 真实主题注入：视觉类 headless 断言必须 ThemeBuilder + ThemeManager.Apply。
/// </summary>
[Collection("Avalonia")]
public class SelectDropDownContentExtensionTests
{
    private const string KeysTomlPath = @"D:\Avalonia_Project\Design\Design\Themes\keys.toml";

    /// <summary>主题注入（对齐 SelectSelectionVisualIntegrationTests）：真实主题经 ThemeBuilder + ThemeManager 应用，
    /// 否则 Select 模板/States 全静默失效。视觉挂载依赖真实弹层时序，需轮询等待元素上树。</summary>
    private static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Select/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);

        var theme = Av.Theme.Runtime.ThemeBuilder.Build(new Av.Theme.Runtime.ThemeBuilder.Options
        {
            Name = "select-dropdown-content-extension",
            IsDark = false,
            KeysTomlPath = KeysTomlPath,
        }).Theme;
        Av.Theme.Runtime.ThemeManager.Instance.Apply(theme);
    }

    private static Window Mount(Select select)
    {
        EnsureThemeLoaded();
        var window = new Window { Width = 420, Height = 340 };
        window.Content = select;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>弹层内容上树有异步时序（Popup 打开 → 布局 → attach），轮询到出现为止。</summary>
    private static T WaitDescendant<T>(Window window, string? name = null, int maxTries = 40) where T : Control
    {
        for (int i = 0; i < maxTries; i++)
        {
            var found = Descendant<T>(window, name);
            if (found != null) return found;
            Dispatcher.UIThread.RunJobs();
        }
        throw new Xunit.Sdk.XunitException($"等待超时：窗口内未出现 {typeof(T).Name}{(name == null ? "" : $"（{name}）")}（模板未应用或弹层未上树）");
    }

    private static T? Descendant<T>(Visual root, string? name = null) where T : Control
        => root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => name == null || c.Name == name);

    private static Border PopupBorder(Window window)
        => WaitDescendant<Border>(window, "PART_PopupBorder");

    /// <summary>弹层内 SelectItem 容器列表（实现在打开弹层内异步发生，轮询到非空为止）。</summary>
    private static List<SelectItem> WaitForSelectItems(Window window)
    {
        for (int i = 0; i < 40; i++)
        {
            var items = window.GetVisualDescendants().OfType<SelectItem>().ToList();
            if (items.Count > 0) return items;
            Dispatcher.UIThread.RunJobs();
        }
        throw new Xunit.Sdk.XunitException("等待超时：弹层内未实现任何 SelectItem（ItemsControl 未装配或弹层未打开）");
    }

    private static ContentPresenter? PopupHost(Border popupBorder)
        => popupBorder.Child as ContentPresenter;

    /// <summary>记录面板契约调用的假面板（同时作为可挂载控件）。</summary>
    private sealed class FakePanel : Panel, IAvSelectDropDownPanel
    {
        public List<string?> FilterCalls { get; } = new();
        public int OpeningCount { get; private set; }
        public int ClosedCount { get; private set; }

        public void ApplyFilter(string? filterText) => FilterCalls.Add(filterText);
        public void OnDropDownOpening() => OpeningCount++;
        public void OnDropDownClosed() => ClosedCount++;
    }

    /// <summary>回归锚：DropDownContent 默认 null，列表路径原样——Popup 列表区是 ScrollViewer+ItemsControl，无内容宿主。</summary>
    [AvaloniaFact]
    public void Default_Null_Content_Keeps_List_Path_Unchanged()
    {
        var select = new Select { ItemsSource = new[] { "苹果", "香蕉", "樱桃" }, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            Assert.Null(select.DropDownContent);
            Assert.Null(select.DropDownContentTemplate);

            var popupBorder = PopupBorder(window);
            var scrollViewer = Assert.IsType<ScrollViewer>(popupBorder.Child);
            Assert.Equal("PART_ScrollViewer", scrollViewer.Name);
            WaitDescendant<ItemsControl>(window, "PART_ItemsControl");
            Assert.NotEmpty(WaitForSelectItems(window));
            Assert.Null(PopupHost(popupBorder));
        }
        finally { window.Close(); }
    }

    /// <summary>让位模式：DropDownContent 非空 → Popup 列表区被 ContentPresenter 替换并承载外部面板，列表项彻底移出视觉树。</summary>
    [AvaloniaFact]
    public void Content_Mode_Hosts_Panel_Instead_Of_List()
    {
        var panel = new FakePanel { MinWidth = 160, MinHeight = 80 };
        var select = new Select { DropDownContent = panel, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            var popupBorder = PopupBorder(window);
            var host = Assert.IsType<ContentPresenter>(popupBorder.Child);
            Assert.Same(panel, host.Content);
            Assert.Null(host.ContentTemplate);

            // 列表路径元素不在 Popup 列表区（被让位移出）——注意 TextBox 模板内部也有同名 PART_ScrollViewer，须限定弹层子树
            Assert.False(popupBorder.GetVisualDescendants().OfType<ScrollViewer>().Any());
            Assert.False(popupBorder.GetVisualDescendants().OfType<ItemsControl>().Any());
            Assert.False(window.GetVisualDescendants().OfType<SelectItem>().Any());
        }
        finally { window.Close(); }
    }

    /// <summary>运行时切换：已打开列表 ↔ 面板互切，两侧状态都正确恢复。</summary>
    [AvaloniaFact]
    public void Setting_Content_Live_Swaps_Open_List_And_Back()
    {
        var panel = new FakePanel { MinWidth = 160, MinHeight = 80 };
        var select = new Select { ItemsSource = new[] { "苹果", "香蕉", "樱桃" }, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            // 列表态
            var popupBorder = PopupBorder(window);
            Assert.IsType<ScrollViewer>(popupBorder.Child);
            Assert.NotEmpty(WaitForSelectItems(window));

            // 置入面板 → 列表移出，面板挂载
            select.DropDownContent = panel;
            Dispatcher.UIThread.RunJobs();
            var host = Assert.IsType<ContentPresenter>(popupBorder.Child);
            Assert.Same(panel, host.Content);
            Assert.False(window.GetVisualDescendants().OfType<SelectItem>().Any());

            // 置空 → 列表恢复并重新装配（打开状态下重现实项）
            select.DropDownContent = null;
            Dispatcher.UIThread.RunJobs();
            var items = WaitForSelectItems(window);
            Assert.Equal(3, items.Count);
        }
        finally { window.Close(); }
    }

    /// <summary>让位模式：外壳筛选输入不再动内部列表，ApplyFilter 转发给面板契约。</summary>
    [AvaloniaFact]
    public void ApplyFilter_Forwards_To_Panel_In_Content_Mode()
    {
        var panel = new FakePanel();
        var select = new Select { DropDownContent = panel, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            var textBox = WaitDescendant<TextBox>(window, "PART_SingleModeTextBox");
            textBox!.Text = "苹";
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new string?[] { "苹" }, panel.FilterCalls);
        }
        finally { window.Close(); }
    }

    /// <summary>让位模式：弹层打开/关闭经 IAvSelectDropDownPanel 生命周期钩子通知面板。</summary>
    [AvaloniaFact]
    public void Opening_And_Closing_Forward_Panel_Lifecycle()
    {
        var panel = new FakePanel();
        var select = new Select { DropDownContent = panel, Width = 200 };
        var window = Mount(select);
        try
        {
            Assert.Equal(0, panel.OpeningCount);
            Assert.Equal(0, panel.ClosedCount);

            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, panel.OpeningCount);

            select.IsDropDownOpen = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, panel.ClosedCount);

            select.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, panel.OpeningCount);
        }
        finally { window.Close(); }
    }

    /// <summary>让位模式：面板经外壳公共 API 上报单选——外壳完成选中/回显/收起弹层。</summary>
    [AvaloniaFact]
    public void Single_Selection_Bridge_Works_In_Content_Mode()
    {
        var panel = new FakePanel();
        var select = new Select { DropDownContent = panel, Width = 200, IsDropDownOpen = true };
        var window = Mount(select);
        try
        {
            select.SelectSingleItem("目标行");
            Dispatcher.UIThread.RunJobs();

            Assert.Equal("目标行", select.SelectedItem);
            Assert.Equal("目标行", select.SelectedValue);
            Assert.False(select.IsDropDownOpen, "单选选中后面板收起由外壳负责");
        }
        finally { window.Close(); }
    }

    /// <summary>让位模式：面板经外壳公共 API 上报多选切换——选中集合与 Tag 由外壳维护。</summary>
    [AvaloniaFact]
    public void Multi_Selection_Bridge_Works_In_Content_Mode()
    {
        var panel = new FakePanel();
        var select = new Select { DropDownContent = panel, IsMultiSelect = true, IsFilterEnabled = false, Width = 200 };
        var window = Mount(select);
        try
        {
            select.ToggleItemSelection("行A");
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("行A", select.SelectedItems!);
            Assert.False(select.IsDropDownOpen, "多选切换不打开/收起弹层——弹层开关只归外壳触发区管");

            select.ToggleItemSelection("行A");
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain("行A", select.SelectedItems!);
        }
        finally { window.Close(); }
    }

    /// <summary>DropDownContentTemplate：非控件内容经包装模板渲染；模板热更实时生效。</summary>
    [AvaloniaFact]
    public void DropDownContentTemplate_Wraps_NonControl_Content()
    {
        IDataTemplate template = new FuncDataTemplate<string>((data, _) => new TextBlock { Text = $"W:{data}" });
        var select = new Select
        {
            DropDownContent = "hello",
            DropDownContentTemplate = template,
            Width = 200,
            IsDropDownOpen = true,
        };
        var window = Mount(select);
        try
        {
            var host = Assert.IsType<ContentPresenter>(PopupBorder(window).Child);
            Assert.Equal("hello", host.Content);
            Assert.Same(template, host.ContentTemplate);

            // 模板渲染内容轮询出现（弹层打开 + 布局时序）
            Assert.Contains(WaitForTextBlock(window, "W:hello"), t => t.Text == "W:hello");

            // 包装模板热更
            select.DropDownContentTemplate = new FuncDataTemplate<string>((data, _) => new TextBlock { Text = $"X:{data}" });
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(WaitForTextBlock(window, "X:hello"), t => t.Text == "X:hello");
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "W:hello");
        }
        finally { window.Close(); }
    }

    private static List<TextBlock> WaitForTextBlock(Window window, string text)
    {
        for (int i = 0; i < 40; i++)
        {
            var found = window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Text == text).ToList();
            if (found.Count > 0) return found;
            Dispatcher.UIThread.RunJobs();
        }
        throw new Xunit.Sdk.XunitException($"等待超时：弹层内未出现文本 {text}");
    }
}
