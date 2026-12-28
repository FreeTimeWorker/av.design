using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using AvGallery.RouteConfig;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace GalleryShots;

internal static class Program
{
    private const int GridSize = 8;

    [STAThread]
    public static int Main(string[] args)
    {
        var outDir = args.Length > 0 ? args[0] : "Artifacts/showcase";
        var themes = new[] { "light", "dark" };
        var only = args.Length > 1 ? args[1] : null;
        if (args.Length > 1 && (args[1] == "light" || args[1] == "dark"))
        {
            themes = new[] { args[1] };
            only = args.Length > 2 ? args[2] : null;
        }

        var checkPath = Environment.GetEnvironmentVariable("SHOTS_CHECK");
        var writeImages = checkPath is null;
        Dictionary<string, double[]>? baseline = null;
        if (checkPath is not null)
        {
            if (!File.Exists(checkPath))
            {
                Console.Error.WriteLine($"baseline not found: {checkPath}");
                return 2;
            }
            baseline = JsonSerializer.Deserialize<Dictionary<string, double[]>>(File.ReadAllText(checkPath));
        }

        var routes = typeof(Routes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (Name: f.Name, Route: (string)f.GetRawConstantValue()!))
            .Where(r => only is null || r.Route.Contains(only, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var options = new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false };
        var lifetime = new ClassicDesktopStyleApplicationLifetime();
        AppBuilder.Configure<AvGallery.App>()
            .UseHeadless(options)
            .WithInterFont()
            .UseSkia()
            .SetupWithLifetime(lifetime);

        var window = lifetime.MainWindow;
        if (window is null)
        {
            Console.Error.WriteLine("MainWindow was not created.");
            return 1;
        }

        window.Width = int.TryParse(Environment.GetEnvironmentVariable("SHOTS_WIDTH"), out var shotW) ? shotW : 1440;
        window.Height = int.TryParse(Environment.GetEnvironmentVariable("SHOTS_HEIGHT"), out var shotH) ? shotH : 900;
        window.Show();
        Pump();

        var nav = AvGallery.App.NavigationService;
        var themeService = AvGallery.App.ThemeService;
        var stats = new Dictionary<string, double[]>(StringComparer.Ordinal);
        var failures = new List<string>();
        var warnings = new List<string>();

        foreach (var theme in themes)
        {
            themeService.SetTheme(theme == "dark" ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light);
            Pump();
            // 等待主题切换的壳层淡入过渡结束
            Thread.Sleep(220);
            Pump();
            var dir = Path.Combine(outDir, theme);
            if (writeImages) Directory.CreateDirectory(dir);

            foreach (var (name, route) in routes)
            {
                nav.NavigateTo(route);
                Pump();
                // 等待页面切换与表单首次布局的淡入过渡完成，保证基线截图稳定
                for (var i = 0; i < 10; i++)
                {
                    AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                    Dispatcher.UIThread.RunJobs();
                    Thread.Sleep(20);
                }

                var frame = window.CaptureRenderedFrame();
                if (frame is null)
                {
                    failures.Add($"{theme}/{name}: capture failed");
                    continue;
                }

                var key = $"{theme}/{name}";
                var grid = SampleGrid(frame);
                stats[key] = grid;

                if (writeImages)
                {
                    var file = Path.Combine(dir, name + ".png");
                    frame.Save(file);
                    Console.WriteLine($"{key} -> {file}");
                }

                if (Environment.GetEnvironmentVariable("SHOTS_DIAG") == "1")
                {
                    var page = window.GetVisualDescendants().OfType<Avalonia.Controls.StackPanel>()
                        .FirstOrDefault(sp => sp.Classes.Contains("demoPage"));
                    Console.WriteLine($"    page bounds: {page?.Bounds}");
                    var footer = window.GetVisualDescendants().OfType<AvGallery.Controls.DemoFooter>()
                        .FirstOrDefault(f => f.IsVisible);
                    var apiList = footer?.FindControl<Avalonia.Controls.ItemsControl>("ApiList");
                    var codeText = footer?.FindControl<Avalonia.Controls.SelectableTextBlock>("CodeText");
                    Console.WriteLine($"    footer key={footer?.Key} apiRows={apiList?.ItemCount} codeLen={codeText?.Text?.Length}");
                }

                if (theme == "dark")
                {
                    var bright = CountBrightCells(grid);
                    if (bright > 10)
                        failures.Add($"{key}: {bright} bright grid cells in dark theme (possible unthemed light surface)");
                }

                if (baseline is not null)
                {
                    if (!baseline.TryGetValue(key, out var baseGrid))
                        warnings.Add($"{key}: no baseline entry");
                    else
                    {
                        var changed = CountChangedCells(baseGrid, grid);
                        if (changed > 14)
                            failures.Add($"{key}: {changed} grid cells changed vs baseline");
                    }
                }
            }
        }

        if (writeImages)
        {
            var statsPath = Environment.GetEnvironmentVariable("SHOTS_BASELINE") ?? Path.Combine(outDir, "baseline.json");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(statsPath))!);
            File.WriteAllText(statsPath, JsonSerializer.Serialize(stats));
            Console.WriteLine($"baseline stats -> {statsPath}");
        }

        foreach (var w in warnings) Console.Error.WriteLine("WARN " + w);
        foreach (var f in failures) Console.Error.WriteLine("FAIL " + f);
        Console.WriteLine(failures.Count == 0
            ? $"OK ({stats.Count} captures{(baseline is null ? "" : ", checked against baseline")})"
            : $"FAILED ({failures.Count} failures)");
        return failures.Count == 0 ? 0 : 1;
    }

    private static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static double[] SampleGrid(WriteableBitmap bitmap)
    {
        var result = new double[GridSize * GridSize * 3];
        using var fb = bitmap.Lock();
        var w = fb.Size.Width;
        var h = fb.Size.Height;
        if (w <= 0 || h <= 0) return result;

        var rowBytes = fb.RowBytes;
        var row = new byte[rowBytes];
        var bgra = fb.Format != PixelFormat.Rgba8888;

        for (var gy = 0; gy < GridSize; gy++)
        {
            for (var gx = 0; gx < GridSize; gx++)
            {
                long rs = 0, gs = 0, bs = 0, count = 0;
                var x0 = gx * w / GridSize;
                var x1 = gx == GridSize - 1 ? w : (gx + 1) * w / GridSize;
                var y0 = gy * h / GridSize;
                var y1 = gy == GridSize - 1 ? h : (gy + 1) * h / GridSize;
                for (var y = y0; y < y1; y += 4)
                {
                    Marshal.Copy(IntPtr.Add(fb.Address, y * rowBytes), row, 0, Math.Min(rowBytes, w * 4));
                    for (var x = x0; x < x1; x += 4)
                    {
                        var i = x * 4;
                        byte b0 = row[i], b1 = row[i + 1], b2 = row[i + 2];
                        if (bgra) { bs += b2; gs += b1; rs += b0; }
                        else { rs += b0; gs += b1; bs += b2; }
                        count++;
                    }
                }
                var idx = (gy * GridSize + gx) * 3;
                if (count > 0)
                {
                    result[idx] = Math.Round((double)rs / count, 1);
                    result[idx + 1] = Math.Round((double)gs / count, 1);
                    result[idx + 2] = Math.Round((double)bs / count, 1);
                }
            }
        }
        return result;
    }

    private static int CountBrightCells(double[] grid)
    {
        var bright = 0;
        for (var i = 0; i < grid.Length; i += 3)
        {
            if (grid[i] > 205 && grid[i + 1] > 205 && grid[i + 2] > 205)
                bright++;
        }
        return bright;
    }

    private static int CountChangedCells(double[] baseline, double[] current)
    {
        var changed = 0;
        for (var i = 0; i < baseline.Length; i += 3)
        {
            var d = Math.Max(Math.Abs(baseline[i] - current[i]),
                Math.Max(Math.Abs(baseline[i + 1] - current[i + 1]), Math.Abs(baseline[i + 2] - current[i + 2])));
            if (d > 38) changed++;
        }
        return changed;
    }
}
