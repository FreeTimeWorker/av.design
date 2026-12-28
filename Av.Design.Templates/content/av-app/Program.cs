using System;
using Avalonia;
using Avalonia.X11;

namespace AvApp;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Linux/X11：弹出层改用窗口内 Overlay，避免 Hyprland/Omarchy 将原生 Popup 窗口当作普通浮窗重排而错位。
            .With(new X11PlatformOptions { OverlayPopups = true })
            .LogToTrace(Avalonia.Logging.LogEventLevel.Warning);
}
