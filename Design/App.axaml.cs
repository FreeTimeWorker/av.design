using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Design.RouteConfig;
using Design.Services;
using Design.Views.Main;
using Av.Animation; // added for AnimationBootstrap
using Av.Inspector;
using System; // for AppDomain

namespace Design;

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

        Av.FormItem.Services.ThemeService.Initialize(this);

        // 初始化主题服务
        ThemeService.InitializeTheme();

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
