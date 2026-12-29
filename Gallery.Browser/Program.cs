using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using AvGallery;

internal sealed partial class Program
{
    private static Task Main(string[] args) => BuildAvaloniaApp()
        .WithInterFont()
        .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .LogToTrace(level: Avalonia.Logging.LogEventLevel.Warning);
}
