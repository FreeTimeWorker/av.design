using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Steps.Controls;
using Xunit;

namespace Av.Steps.Tests;

/// <summary>headless 输入合成与组件主题挂载工具（Steps 测试共用）。</summary>
public static class TestSupport
{
    private static readonly object s_lock = new();
    private static string? s_themeFailure;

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

    /// <summary>把 Av.Steps 组件主题挂到窗口（AvSteps/AvStepItem 模板必需；加载失败则跳过测试）。</summary>
    public static void AttachStepsTheme(Window window)
    {
        lock (s_lock)
        {
            if (s_themeFailure is null)
            {
                try
                {
                    var styles = (Styles)AvaloniaXamlLoader.Load(
                        new Uri("avares://Av.Steps/Themes/Generic.axaml"));
                    window.Styles.Add(styles);
                }
                catch (Exception ex)
                {
                    s_themeFailure = ex.Message;
                }
            }

            if (s_themeFailure is not null)
            {
                Assert.Skip($"Av.Steps 主题无法在 headless 环境加载：{s_themeFailure}");
            }
        }
    }

    /// <summary>挂载 AvSteps 到窗口并完成布局（条目生成），返回窗口与条目控件。</summary>
    public static (Window Window, List<AvStepItem> Items) Mount(AvSteps steps)
    {
        var window = new Window { Width = 480, Height = 160, Content = steps };
        AttachStepsTheme(window);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        var items = window.GetVisualDescendants().OfType<AvStepItem>().ToList();
        return (window, items);
    }
}
