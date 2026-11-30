using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvGallery.RouteConfig;
using AvGallery.Services;
using AvGallery.Views.Main;
using Av.Animation;  // AnimationBootstrap.Shutdown
using Av.Design;     // AvDesignHost
using Av.Inspector;  // InspectorHost（AV_INSPECT_PORT 触发）

namespace AvGallery;

public partial class App : Application
{
    public static NavigationService NavigationService { get; private set; } = new NavigationService();
    public static ThemeService ThemeService { get; private set; } = new ThemeService();

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        // 全局挂接 Avalonia Developer Tools（F12 打开）
        this.AttachDeveloperTools();
#endif
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Avalonia 12: DataAnnotations 验证默认不启用（原 11.x 需 BindingPlugins.DataValidators.RemoveAt(0)
        // 用于避免和 CommunityToolkit.MVVM ObservableValidator 冲突），如需启用可在 AppBuilder 上调用
        // .WithDataAnnotationsValidation()。此处沿用不启用策略，故无需操作。

        // 一行引导（库公开入口）：并入全部组件样式 + 应用包内置默认主题 + 初始化动画/主题变体跟踪。
        // 必须在 base 之前调用，保证首帧渲染时主题键已就位。
        AvDesignHost.Configure();

        // 壳层主题服务：不做任何磁盘 Themes/ 目录探测，keys 路径一律取包内置主题的物化路径。
        ThemeService.InitializeTheme();

        // 自定义主题：Themes/ 下的 *.user.toml 存在即应用——本工程以此示范「主题编辑器产物 → 业务项目」
        // 的落地路径（目录为空时就是包内置默认主题）。见 Themes/README.md 与包内 documentation/guides/user-theme.md。
        var userThemeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
        if (Directory.Exists(userThemeDir))
        {
            var userTheme = Directory.EnumerateFiles(userThemeDir, "*.user.toml")
                                     .OrderBy(static f => f, StringComparer.Ordinal)
                                     .FirstOrDefault();
            if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
        }

        // 初始化所有页面 ViewModel
        NavigationService.InitializeRoutes(RouteRegistry.GetRouteFactories());

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
            // 注册退出事件，清理资源
            desktop.Exit += OnApplicationExit;
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();

        InspectorHost.StartIfRequested();
    }

    private void OnApplicationExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        // 清理动画系统资源（停止 DispatcherTimer 等）
        AnimationBootstrap.Shutdown();
    }
}
