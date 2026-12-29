using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Av.Dialog.Services;
using Av.Drawer.Services;
using Av.Notification.Services;
using Av.Toast.Services;
using AvGallery.RouteConfig;
using AvGallery.Services;
using AvGallery.Views.Shared;

namespace AvGallery;

public partial class App : Application
{
    public static NavigationService NavigationService { get; } = new NavigationService();
    public static ThemeService ThemeService { get; } = new ThemeService();

    private static bool _overlaysInitialized;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
        Dispatcher.UIThread.UnhandledException += (_, e) =>
            Console.WriteLine("[AvGallery] UnhandledException: " + e.Exception);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // 浏览器宿主不走 AvDesignHost.Configure()（它依赖临时目录物化主题文件），
        // 改为从嵌入资源在内存中构建主题，并完成同样的组件样式/动画引导。
        BrowserThemeBootstrap.Configure(this);
        ThemeService.InitializeTheme();

        NavigationService.InitializeRoutes(RouteRegistry.GetRouteFactories());

        if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            var shell = new AppShellView
            {
                DataContext = new AppShellViewModel(NavigationService, ThemeService),
            };
            shell.AttachedToVisualTree += (_, _) => InitializeOverlays(shell);
            singleViewPlatform.MainView = shell;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void InitializeOverlays(AppShellView shell)
    {
        if (_overlaysInitialized) return;
        _overlaysInitialized = true;

        // 等首帧布局完成后再挂 OverlayLayer，确保浏览器端单视图 TopLevel 已就绪。
        Dispatcher.UIThread.Post(() =>
        {
            if (TopLevel.GetTopLevel(shell) is not { } topLevel) return;
            ToastService.Initialize(topLevel);
            DialogService.Initialize(topLevel);
            DrawerService.Initialize(topLevel);
            NotificationService.Initialize(topLevel);
        }, DispatcherPriority.Loaded);
    }
}
