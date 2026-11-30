using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Av.Alert.Tests;

/// <summary>
/// Av.Alert 测试辅助：动态加载组件主题（avares://Av.Alert/Themes/Generic.axaml）并挂载控件到 Window。
/// <para>主题文件全部使用 DynamicResource 引用令牌，缺少令牌时仅回退默认值，不会抛异常，故可安全加载。</para>
/// </summary>
internal static class AlertTestHelper
{
    /// <summary>
    /// 把 Av.Alert 的 Generic.axaml 载入 Application.Current.Styles。
    /// <para>注意：每个 [AvaloniaFact] 测试运行在全新 headless 会话（全新 Application），
    /// 因此这里必须每次调用都加载，不能做静态缓存。</para>
    /// </summary>
    public static void EnsureThemeLoaded()
    {
        var styles = (Avalonia.Styling.Styles)AvaloniaXamlLoader.Load(new Uri("avares://Av.Alert/Themes/Generic.axaml"));
        Application.Current!.Styles.Add(styles);
    }

    /// <summary>把控件挂载到 Window 并 Show + RunJobs，返回 window（模板随之应用）。</summary>
    public static Window Mount(Control content, double width = 420, double height = 240)
    {
        var window = new Window { Width = width, Height = height, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>枚举控件的全部可视后代（含模板内部）。</summary>
    public static IEnumerable<T> Descendants<T>(Control root) where T : Control
        => root.GetVisualDescendants().OfType<T>();
}
