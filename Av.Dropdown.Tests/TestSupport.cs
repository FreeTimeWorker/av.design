using System;
using System.Collections.Generic;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Dropdown.Controls;
using Av.Dropdown.Models;
using Xunit;

namespace Av.Dropdown.Tests;

/// <summary>
/// <see cref="IMenuItem"/> 测试实现（数据驱动菜单源）。
/// </summary>
public sealed class TestMenuItem : IMenuItem
{
    public object? Header { get; set; }
    public object? Icon { get; set; }
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsSeparator { get; set; }
    public bool? IsChecked { get; set; }
    public string? InputGestureText { get; set; }
    public string? GroupName { get; set; }
    public IEnumerable<IMenuItem>? Children { get; set; }
}

/// <summary>
/// 记录执行次数与参数的命令。
/// </summary>
public sealed class RecordingCommand : ICommand
{
    public int ExecuteCount { get; private set; }
    public object? LastParameter { get; private set; }
    public bool CanExecuteResult { get; set; } = true;

    public bool CanExecute(object? parameter) => CanExecuteResult;

    public void Execute(object? parameter)
    {
        ExecuteCount++;
        LastParameter = parameter;
    }

    public event EventHandler? CanExecuteChanged;
}

/// <summary>
/// headless 输入合成与组件主题挂载工具。
/// <para>模板视觉不测；核心交互路径（激活管线 / 键盘导航）需要真实模板部件，故动态加载组件主题。</para>
/// </summary>
public static class TestSupport
{
    public static readonly IPointer Mouse = new Pointer(1, PointerType.Mouse, isPrimary: true);

    public static readonly PointerPointProperties LeftPress =
        new(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);

    /// <summary>向目标控件合成一次 KeyDown 并处理调度队列。</summary>
    public static void PressKey(Control target, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        var args = new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
            KeyModifiers = modifiers,
            Source = target,
        };
        target.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>向目标控件合成一次左键按下并处理调度队列。</summary>
    public static void PressLeft(Control target, Control root)
    {
        var args = new PointerPressedEventArgs(
            source: target,
            pointer: Mouse,
            rootVisual: root,
            rootVisualPosition: new Point(5, 5),
            timestamp: 0,
            properties: LeftPress,
            modifiers: KeyModifiers.None,
            clickCount: 1);
        target.RaiseEvent(args);
        Dispatcher.UIThread.RunJobs();
    }

    private static readonly object s_stylesLock = new();
    private static string? s_dropdownThemeFailure;
    private static string? s_stepsThemeFailure;

    /// <summary>把 Av.Dropdown 组件主题挂到窗口（模板必需；加载失败则跳过测试）。
    /// <para>注意：Styles 实例只能有一个 owner，故每次加载新实例（不缓存复用）。</para></summary>
    public static void AttachDropdownTheme(Window window)
    {
        lock (s_stylesLock)
        {
            if (s_dropdownThemeFailure is null)
            {
                try
                {
                    var styles = (Styles)AvaloniaXamlLoader.Load(
                        new Uri("avares://Av.Dropdown/Themes/Generic.axaml"));
                    window.Styles.Add(styles);
                    return;
                }
                catch (Exception ex)
                {
                    s_dropdownThemeFailure = ex.Message;
                }
            }

            Assert.Skip($"Av.Dropdown 主题无法在 headless 环境加载：{s_dropdownThemeFailure}");
        }
    }

    /// <summary>把 Av.Steps 组件主题挂到窗口（模板必需；加载失败则跳过测试）。</summary>
    public static void AttachStepsTheme(Window window)
    {
        lock (s_stylesLock)
        {
            if (s_stepsThemeFailure is null)
            {
                try
                {
                    var styles = (Styles)AvaloniaXamlLoader.Load(
                        new Uri("avares://Av.Steps/Themes/Generic.axaml"));
                    window.Styles.Add(styles);
                    return;
                }
                catch (Exception ex)
                {
                    s_stepsThemeFailure = ex.Message;
                }
            }

            Assert.Skip($"Av.Steps 主题无法在 headless 环境加载：{s_stepsThemeFailure}");
        }
    }

    /// <summary>
    /// 测试脚手架：为模板内所有 <see cref="AvMenuItemsControl"/> 注入 ItemsPresenter 模板。
    /// <para>历史背景：Avalonia 12 的 ControlTheme 按精确类型匹配（FluentTheme 只为 ItemsControl 定义主题），
    /// AvMenuItemsControl 子类曾无法解析到模板 → 容器永不实现。2026-08-13 起组件已在
    /// Dropdown.Template.axaml 自带模板（AvDropdownThemeTests 回归覆盖），本方法不再生效（Template 非 null），
    /// 仅保留以防旧测试路径遗漏。</para>
    /// <para>模板内容不在逻辑树中，需从 AvDropdown 模板的 Popup.Child 沿逻辑子树查找。</para>
    /// </summary>
    public static void EnsureMenuTemplates(Window window, AvDropdown? dropdown = null)
    {
        var mics = new List<AvMenuItemsControl>();

        if (dropdown is not null)
        {
            var popup = dropdown.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
            if (popup?.Child is ILogical root)
            {
                mics.AddRange(LogicalDescendants(root).OfType<AvMenuItemsControl>());
            }
        }

        mics.AddRange(window.GetVisualDescendants().OfType<AvMenuItemsControl>());

        foreach (var mic in mics.Distinct())
        {
            if (mic.Template is null)
            {
                var presenter = new ItemsPresenter();
                presenter.Bind(ItemsPresenter.ItemsPanelProperty,
                    new TemplateBinding(ItemsControl.ItemsPanelProperty));
                mic.Template = new FuncControlTemplate<AvMenuItemsControl>((_, _) => presenter);
            }
        }
    }

    /// <summary>沿 ILogical 逻辑子树做深度遍历。</summary>
    private static IEnumerable<object> LogicalDescendants(object root)
    {
        var stack = new Stack<object>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (current is ILogical logical)
            {
                foreach (var child in logical.LogicalChildren)
                {
                    yield return child;
                    stack.Push(child);
                }
            }
        }
    }

    /// <summary>从下拉弹出层中查找根菜单 ItemsControl（先搜 Popup.Child，再逻辑树兜底）。</summary>
    public static AvMenuItemsControl? FindMenuItemsControl(Window window, AvDropdown dropdown)
    {
        var popup = dropdown.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        if (popup?.Child is Visual v)
        {
            var found = v.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault();
            if (found is not null) return found;
        }

        return window.GetVisualDescendants().OfType<AvMenuItemsControl>().FirstOrDefault()
               ?? window.GetLogicalDescendants().OfType<AvMenuItemsControl>().FirstOrDefault();
    }

    /// <summary>按容器索引排序返回已实现的 AvMenuItem 容器。</summary>
    public static List<AvMenuItem> RealizedMenuItems(AvMenuItemsControl? menu)
    {
        if (menu is null) return new List<AvMenuItem>();
        return menu.GetRealizedContainers()
            .OfType<AvMenuItem>()
            .OrderBy(menu.IndexFromContainer)
            .ToList();
    }

    /// <summary>调试辅助：已实现容器的类型与数据。</summary>
    public static string DescribeRealized(AvMenuItemsControl? menu)
    {
        if (menu is null) return "<no menu>";
        var list = menu.GetRealizedContainers().ToList();
        return string.Join(" | ", list.Select(c =>
            $"{c.GetType().Name}(idx={menu.IndexFromContainer(c)},dc={c.DataContext?.GetType().Name ?? "<null>"})"));
    }
}
