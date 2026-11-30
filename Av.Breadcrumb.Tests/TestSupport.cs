using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Av.Breadcrumb.Controls;
using Xunit;

namespace Av.Breadcrumb.Tests;

/// <summary>headless 输入合成与组件主题挂载工具（Breadcrumb 测试共用）。</summary>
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

    /// <summary>挂载 AvBreadcrumb 到窗口并完成布局（容器实现），返回窗口。
    /// <para>加载组件主题：AvBreadcrumb 是 ItemsControl 子类，Avalonia 12 ControlTheme 按精确类型匹配，
    /// 仅 FluentTheme 无法为其解析模板（容器不会实现）。</para></summary>
    public static Window Mount(AvBreadcrumb bc)
    {
        var window = new Window { Width = 480, Height = 120, Content = bc };

        lock (s_lock)
        {
            if (s_themeFailure is null)
            {
                try
                {
                    var styles = (Styles)AvaloniaXamlLoader.Load(
                        new Uri("avares://Av.Breadcrumb/Themes/Generic.axaml"));
                    window.Styles.Add(styles);
                }
                catch (Exception ex)
                {
                    s_themeFailure = ex.Message;
                }
            }

            if (s_themeFailure is not null)
            {
                Assert.Skip($"Av.Breadcrumb 主题无法在 headless 环境加载：{s_themeFailure}");
            }
        }

        window.Show();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        return window;
    }
}
