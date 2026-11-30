using Avalonia;
using System;

namespace AvGallery;

internal static class Program
{
    // Avalonia 构建配置初始化：不要删掉下面的 Initialize 调用（Designer 依赖它）。
    [STAThread]
    public static int Main(string[] args) => BuildAvaloniaApp()
        .StartWithClassicDesktopLifetime(args);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace(level: Avalonia.Logging.LogEventLevel.Warning);
}
