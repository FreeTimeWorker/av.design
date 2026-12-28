using Avalonia;
using Avalonia.X11;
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
            // Linux/X11：弹出层改用窗口内 Overlay，避免 Hyprland/Omarchy 将原生 Popup 窗口当作普通浮窗重排而错位。
            .With(new X11PlatformOptions { OverlayPopups = true })
            .WithInterFont()
            .LogToTrace(level: Avalonia.Logging.LogEventLevel.Warning);
}
