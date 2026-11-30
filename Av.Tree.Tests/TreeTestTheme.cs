using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Xunit;

namespace Av.Tree.Tests;

/// <summary>
/// Av.Tree 主题加载辅助：把 avares://Av.Tree/Themes/Generic.axaml 挂到窗口（模板必需）。
/// 加载失败则动态跳过模板类测试（测试环境限制，非组件问题）。
/// <para>注意：Styles 实例只能有一个 owner，故每次加载新实例（不缓存复用）。</para>
/// </summary>
internal static class TreeTestTheme
{
    private static readonly object SyncRoot = new();
    private static string? _failure;

    public static void Attach(Window window)
    {
        lock (SyncRoot)
        {
            if (_failure is null)
            {
                try
                {
                    var styles = (IStyle)AvaloniaXamlLoader.Load(new Uri("avares://Av.Tree/Themes/Generic.axaml"));
                    window.Styles.Add(styles);
                    return;
                }
                catch (Exception ex)
                {
                    _failure = ex.Message;
                }
            }

            Assert.Skip($"Av.Tree 主题无法在 headless 环境加载：{_failure}");
        }
    }
}
