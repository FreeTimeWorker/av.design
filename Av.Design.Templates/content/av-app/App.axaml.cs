using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Av.Design;
using AvApp.Views;

namespace AvApp;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // 一行引导：合并全部 Av 组件样式 + 应用默认主题（随包嵌入的 keys.toml）+ 初始化动画。
        // 必须在此位置调用（窗口创建之前、base 之前）。
        AvDesignHost.Configure();

        // 自定义主题：主题编辑器（av-gallery 的「主题编辑器」页）导出的 *.user.toml 放进本项目的
        // Themes/ 目录即自动生效——目录里放多个时取文件名最小的那个。
        // 之后 AvDesignHost.SetThemeVariant(isDark) 会带着这份覆盖重建，不会被切回默认主题。
        // 详见包内 documentation/guides/user-theme.md。
        var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
        if (Directory.Exists(themeDir))
        {
            var userTheme = Directory.EnumerateFiles(themeDir, "*.user.toml")
                                     .OrderBy(static f => f, StringComparer.Ordinal)
                                     .FirstOrDefault();
            if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
