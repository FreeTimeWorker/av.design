using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using Avalonia.Media;
using AvGallery;

internal sealed partial class Program
{
    // 浏览器没有系统字体可枚举：把嵌入的 Noto Sans CJK SC 子集设为默认字体并作为全局逐字符回退，
    // 避免组件/示例里写死的 Consolas、Microsoft YaHei UI 等字体在 Web 端解析不到而回退到无中文字形的 Inter。
    private const string EmbeddedFontFamily = "avares://AvGallery/Assets/Fonts#Noto Sans CJK SC";

    private static Task Main(string[] args) => BuildAvaloniaApp().StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .With(new FontManagerOptions
            {
                DefaultFamilyName = EmbeddedFontFamily,
                FontFallbacks = new[]
                {
                    new FontFallback
                    {
                        FontFamily = new FontFamily(EmbeddedFontFamily),
                        UnicodeRange = UnicodeRange.Parse("0000-10FFFF")
                    }
                }
            })
            .LogToTrace(level: Avalonia.Logging.LogEventLevel.Warning);
}
