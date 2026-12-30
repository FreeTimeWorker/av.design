using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
using Av.Animation.Core.Parser;
using Av.Animation.Core.Registry;
using Av.Animation.Runtime.Adapters;
using Av.Animation.Runtime.Easing;
using Av.Animation.Runtime.Runner;
using Av.Animation.Runtime.Service;
using Av.Animation.Runtime.ValueDurations;
using Av.Animation.Core.Diagnostics;
using Av.Animation.Runtime.Options;
using Av.Theme.Tokens;
using Av.Theme.Runtime;
using Avalonia;
using Avalonia.Controls; // ResourceDictionary
using Av.Animation.Core.Model; // added for TransitionDescriptor / steps

namespace Av.Animation;

/// <summary>
/// 动画系统引导入口（静态）：把主题里 <c>Av.Transition.*</c> 的声明解析成过渡描述符并注册，
/// 同时创建 <see cref="Service"/> 供播放。应用侧通常由 <c>AvDesignHost.Configure()</c> 代劳，无需直接调用。
/// </summary>
/// <remarks>
/// <para><b>分层导航</b>（想知道"该改哪里"时按此定位）：</para>
/// <list type="bullet">
/// <item>声明过渡：主题 TOML 里的 <c>Av.Transition.&lt;名称&gt; = Kind:Duration:Easing</c> 字面量，不需要写代码。</item>
/// <item>播放 / 取消：<see cref="Service"/>（见 <see cref="IAnimationService"/>）。</item>
/// <item>在 XAML 里挂交互：<see cref="Behaviors.TransitionBehavior"/>。</item>
/// <item>扩展机制：<see cref="ConfigureProviders"/> 可替换时长 / 取值 / 高程 / 缓动 / 兜底 / 表达式六类提供者；
/// 新增动画种类需实现 <see cref="Runtime.Adapters.IAnimationAdapter"/>。</item>
/// </list>
/// <para>初始化有两条路径：<see cref="InitializeFromKeys"/>（从 keys.toml 构建，正式路径）与
/// <see cref="Initialize"/>（直接喂 DSL 行，调试/测试用）。两者在已初始化时都会直接返回；
/// 需要重新加载请用 <see cref="Reinitialize"/> / <see cref="ReinitializeFromKeys"/>。</para>
/// </remarks>
public static partial class AnimationBootstrap // made partial
{
    /// <summary>动画播放服务；未初始化时为 <c>null</c>。过渡描述符缺失时 <c>Play</c> 静默返回 <c>false</c> 而非抛异常。</summary>
    public static IAnimationService? Service { get; private set; }

    /// <summary>过渡注册表（按名查找描述符）；未初始化时为 <c>null</c>。</summary>
    public static ITransitionRegistry? Registry { get; private set; }

    /// <summary>DSL 解析器（含最近一次解析的问题清单 <see cref="Issues"/>）；未初始化时为 <c>null</c>。</summary>
    public static TransitionParser? Parser { get; private set; }

    /// <summary>时长提供者：把时长令牌键解析为毫秒数。可经 <see cref="ConfigureProviders"/> 替换。</summary>
    public static IDurationProvider DurationProvider { get; private set; } = new DefaultDurationProvider();

    /// <summary>取值提供者：把取值令牌键解析为数值。可经 <see cref="ConfigureProviders"/> 替换。</summary>
    public static IValueResolver ValueResolver { get; private set; } = new DefaultValueResolver();

    /// <summary>高程应用者：把高程值落到阴影。可经 <see cref="ConfigureProviders"/> 替换。</summary>
    public static IElevationApplier ElevationApplier { get; private set; } = new DefaultElevationApplier();

    /// <summary>缓动注册表：可用 <c>AddOrReplace</c> 注册自定义曲线。</summary>
    public static IEasingRegistry EasingRegistry { get; private set; } = new DefaultEasingProvider();

    /// <summary>兜底策略：资源缺失时的取值回退规则。</summary>
    public static IFallbackPolicy FallbackPolicy { get; private set; } = new DefaultFallbackPolicy();

    /// <summary>表达式取值解析器：处理取值令牌中的表达式。</summary>
    public static IExpressionValueResolver ExpressionResolver { get; private set; } = new DefaultExpressionValueResolver();

    /// <summary>运行时选项（冲突策略、混合模式、运动缩放等）。</summary>
    public static AnimationOptions Options { get; private set; } = new();

    /// <summary>是否已完成初始化。</summary>
    public static bool IsInitialized => _initialized; // expose state

    /// <summary>
    /// 从 Application.Current.Resources 读取 Av.Transition.* 资源进行初始化。
    /// 主题切换后调用此方法可让动画系统自动使用新主题的运动配置。
    /// </summary>
    public static void InitializeFromResources(ResourceDictionary? resources = null, AnimationOptions? options = null)
    {
        if (options != null) Options = options;
        resources = resources ?? (Application.Current?.Resources as ResourceDictionary);
        if (resources == null) throw new InvalidOperationException("Application.Current or resources is null");

        var lines = CollectTransitionLinesFromResources(resources);
        if (!_initialized)
        {
            InternalInitialize(lines);
            _initialized = true;
        }
        else
        {
            Reinitialize(lines);
        }
        _lastTransitionLinesFingerprint = string.Join("\n", lines);

        // Update DurationProvider with resources
        UpdateDurationProviderFromResources(resources);

        // Subscribe to ThemeManager.ThemeChanged for auto-sync
        SubscribeToThemeChanges();
    }

    /// <summary>
    /// 设置动画运动缩放 (0=禁用, 1=正常)。同步更新 ThemeManager 和内部 DurationProvider。
    /// </summary>
    public static void SetMotionScale(double scale)
    {
        ThemeManager.Instance.SetMotionScale(scale);
        if (_resourceDurationProvider != null)
            _resourceDurationProvider.SetMotionScale(scale);
    }

    private static void SubscribeToThemeChanges()
    {
        if (_themeSubscribed) return;
        _themeSubscribed = true;
        ThemeManager.Instance.ThemeChanged += OnThemeChanged;
    }

    private static string? _lastTransitionLinesFingerprint;

    private static void OnThemeChanged(object? sender, ThemeDefinition? theme)
    {
        if (Application.Current?.Resources is ResourceDictionary rd)
        {
            var lines = CollectTransitionLinesFromResources(rd);
            if (lines.Count > 0)
            {
                // 明暗切换通常不改变转场令牌：内容一致时跳过重新解析，避免 WASM 下每次切主题都重放初始化。
                var fingerprint = string.Join("\n", lines);
                if (fingerprint == _lastTransitionLinesFingerprint) return;
                _lastTransitionLinesFingerprint = fingerprint;
                Reinitialize(lines);
                UpdateDurationProviderFromResources(rd);
            }
        }
    }

    private static List<string> CollectTransitionLinesFromResources(ResourceDictionary resources)
    {
        var lines = new List<string>();
        foreach (var kvp in resources)
        {
            if (kvp.Key is string key && key.StartsWith("Av.Transition.", StringComparison.OrdinalIgnoreCase))
            {
                var name = key.Substring("Av.Transition.".Length);
                var value = kvp.Value?.ToString() ?? string.Empty;
                lines.Add(name + "=" + value);
            }
        }
        return lines;
    }

    private static void UpdateDurationProviderFromResources(ResourceDictionary resources)
    {
        if (_resourceDurationProvider == null)
        {
            _resourceDurationProvider = new ResourceDurationProvider(new DefaultDurationProvider());
            DurationProvider = _resourceDurationProvider;
        }
        // Sync motion scale from ThemeManager
        if (ThemeManager.Instance.Current is { } theme)
        {
            // ThemeManager doesn't expose MotionScale, but we can check resources for hint
            // Default: keep scale at 1.0 unless explicitly set via SetMotionScale
        }
    }

    private static bool _initialized;
    private static FileSystemWatcher? _watcher;
    private static Timer? _debounceTimer;
    private static string[] _lastFiles = Array.Empty<string>();
    private static ResourceDurationProvider? _resourceDurationProvider;
    private static bool _themeSubscribed;

    /// <summary>最近一次解析发现的问题（错误 / 警告 / 缺失资源等）。</summary>
    public static IReadOnlyList<ParseIssue> Issues => Parser?.Issues ?? Array.Empty<ParseIssue>();

    private static AnimationRunner? _runner;
    private static CompositionTimeSource? _timeSource;

    /// <summary>【调试 / 测试用】直接用 DSL 行初始化（每行形如 <c>Button.Press=Scale:Button.Press:Linear</c>）。
    /// 已初始化时直接返回；正式路径请用 <see cref="InitializeFromKeys"/>。</summary>
    public static void Initialize(IEnumerable<string> transitionLines, Action<IEasingRegistry>? configureEasings = null, AnimationOptions? options = null)
    {
        if (_initialized) return;
        if (options != null) Options = options;
        configureEasings?.Invoke(EasingRegistry);
        InternalInitialize(transitionLines);
        _initialized = true;
    }

    /// <summary>正式初始化路径：从 keys.toml（含 <c>#include</c> 展开）构建过渡与动画资源后初始化。
    /// 文件不存在抛 <see cref="FileNotFoundException"/>；已初始化时直接返回。</summary>
    public static void InitializeFromKeys(string keysTomlPath, ResourceDictionary targetResources, Action<IEasingRegistry>? configureEasings = null, AnimationOptions? options = null)
    {
        if (_initialized) return;
        if (!File.Exists(keysTomlPath)) throw new FileNotFoundException("keys.toml not found", keysTomlPath);
        if (options != null) Options = options;
        configureEasings?.Invoke(EasingRegistry);
        BuildFromKeys(keysTomlPath, targetResources, out var lines);
        InternalInitialize(lines);
        _initialized = true;
    }

    /// <summary>重新从 keys.toml 构建并覆盖注册表（不检查是否已初始化）。主题热重载 / 主题切换后用它刷新。</summary>
    public static void ReinitializeFromKeys(string keysTomlPath, ResourceDictionary targetResources, Action<IEasingRegistry>? reconfigureEasings = null, AnimationOptions? options = null)
    {
        if (!File.Exists(keysTomlPath)) throw new FileNotFoundException("keys.toml not found", keysTomlPath);
        if (options != null) Options = options;
        reconfigureEasings?.Invoke(EasingRegistry);
        BuildFromKeys(keysTomlPath, targetResources, out var lines);
        Reinitialize(lines);
    }

    private static void BuildFromKeys(string keysTomlPath, ResourceDictionary targetResources, out List<string> transitionLines)
    {
        var merged = ExpandIncludes(keysTomlPath);
        var graph = KeysTomlParser.Parse(merged, keysTomlPath, null);
        AnimationResourceBuilder.Emit(graph, targetResources);
        transitionLines = new List<string>();
        foreach (var kv in graph.LiteralValues)
        {
            if (kv.Key.StartsWith("Av.Transition.", StringComparison.OrdinalIgnoreCase))
            {
                var name = kv.Key.Substring("Av.Transition.".Length);
                transitionLines.Add(name + "=" + kv.Value);
            }
        }
    }

    private static string ExpandIncludes(string rootPath)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sb = new StringBuilder();
        void Expand(string path)
        {
            var full = Path.GetFullPath(path);
            if (!File.Exists(full)) return;
            if (!visited.Add(full)) return;
            var dir = Path.GetDirectoryName(full)!;
            foreach (var raw in File.ReadAllLines(full))
            {
                var trimmed = raw.TrimStart();
                if (trimmed.StartsWith("#include", StringComparison.Ordinal))
                {
                    var rest = trimmed.Substring("#include".Length).Trim();
                    if (rest.StartsWith('"') && rest.EndsWith('"'))
                    {
                        var rel = rest.Trim('"');
                        var child = Path.Combine(dir, rel);
                        Expand(child);
                    }
                }
                else sb.AppendLine(raw);
            }
        }
        Expand(rootPath);
        return sb.ToString();
    }

    private static void InternalInitialize(IEnumerable<string> transitionLines)
    {
        Parser = new TransitionParser();
        var descriptors = Parser.ParseLines(transitionLines, "inline");
        var registry = new InMemoryTransitionRegistry();
        registry.Load(descriptors);
        InjectDefaultButtonTransitions(registry); // P5 ensure baseline transitions
        InjectExtendedButtonTransitions(registry); // P5+ extended coverage of all kinds
        Registry = registry;
        _timeSource = new CompositionTimeSource();
        _runner = new AnimationRunner(_timeSource, EasingRegistry, DurationProvider, ValueResolver, Options, new IAnimationAdapter[]
        {
            new ScaleAnimationAdapter(),
            new ScaleXYAnimationAdapter(),
            new OpacityAnimationAdapter(),
            new ElevationAnimationAdapter(),
            new TranslateAnimationAdapter(),
            new RotateAnimationAdapter(),
            new MarginAnimationAdapter(),
            new CornerRadiusAnimationAdapter(),
            new ColorAnimationAdapter(),
            new RippleAnimationAdapter(),
            new PulsateAnimationAdapter()
        });
        Service = new AnimationService(registry, _runner, new DummyServices());
    }

    private static void InjectDefaultButtonTransitions(InMemoryTransitionRegistry registry)
    {
        // Only add if missing to avoid overriding theme-defined tokens.
        void AddIfMissing(string name, TransitionDescriptor descriptor)
        {
            if (!registry.TryGet(name, out _)) registry.AddOrReplace(descriptor);
        }
        // Press: Scale + Elevation parallel
        var press = new TransitionDescriptor("Button.Press", new[]{ new TransitionStepGroup(new[]{
            new TransitionStep(TransitionKind.Scale, "Button.Press", "Accelerate"),
            new TransitionStep(TransitionKind.Elevation, "Button.Press", "Accelerate")
        })});
        AddIfMissing(press.Name, press);

        // Release: chain Scale then Elevation drop
        var release = new TransitionDescriptor("Button.Release", new[]{
            new TransitionStepGroup(new[]{ new TransitionStep(TransitionKind.Scale, "Button.Release", "Decelerate", null,1.05,1) }),
            new TransitionStepGroup(new[]{ new TransitionStep(TransitionKind.Elevation, "Button.Release", "Decelerate") })
        });
        AddIfMissing(release.Name, release);

        // Hover: parallel Scale + Elevation + Color background
        var hover = new TransitionDescriptor("Button.Hover", new[]{ new TransitionStepGroup(new[]{
            new TransitionStep(TransitionKind.Scale, "Button.Hover", "AccelerateDecelerate"),
            new TransitionStep(TransitionKind.Elevation, "Button.Hover", "AccelerateDecelerate"),
            new TransitionStep(TransitionKind.Color, "Button.Hover", "Linear", "Av.Color.Button.HoverBackground")
        })});
        AddIfMissing(hover.Name, hover);

        // HoverLeave: simple scale/ elevation revert
        var hoverLeave = new TransitionDescriptor("Button.HoverLeave", new[]{ new TransitionStepGroup(new[]{
            new TransitionStep(TransitionKind.Scale, "Button.HoverLeave", "Decelerate", null,1.0,1.0),
            new TransitionStep(TransitionKind.Elevation, "Button.HoverLeave", "Decelerate")
        })});
        AddIfMissing(hoverLeave.Name, hoverLeave);

        // Ripple: single ripple logical step (adapter handles visuals)
        var ripple = TransitionDescriptorFactory.Single("Button.Ripple", new TransitionStep(TransitionKind.Ripple, "Button.Press", "Linear"));
        AddIfMissing(ripple.Name, ripple);

        // Wave: translateY keyframe + curve (spring). Use Progress keyframes to bounce.
        var waveFrames = new[]{
            new TransitionKeyframe(0,0),
            new TransitionKeyframe(0.25, -6),
            new TransitionKeyframe(0.5,0),
            new TransitionKeyframe(0.75,6),
            new TransitionKeyframe(1,0)
        };
        var waveStep = new TransitionStep(TransitionKind.TranslateY, "Button.Hover", "Linear", null, null, null, waveFrames, RepeatCount:1, CurveKey:"SpringMedium");
        var wave = TransitionDescriptorFactory.Single("Button.Wave", waveStep);
        AddIfMissing(wave.Name, wave);
    }

    /// <summary>用 DSL 行重新加载注册表（不检查是否已初始化）。</summary>
    public static void Reinitialize(IEnumerable<string> transitionLines, Action<IEasingRegistry>? reconfigureEasings = null, AnimationOptions? options = null)
    {
        if (options != null) Options = options;
        reconfigureEasings?.Invoke(EasingRegistry);
        Parser = new TransitionParser();
        var descriptors = Parser.ParseLines(transitionLines, "reinit");
        if (Registry is InMemoryTransitionRegistry mem)
            mem.Load(descriptors);
        else
        {
            var registry = new InMemoryTransitionRegistry();
            registry.Load(descriptors);
            Registry = registry;
        }
    }

    /// <summary>替换扩展点提供者：传 <c>null</c> 的参数保持原值不变。</summary>
    public static void ConfigureProviders(IDurationProvider? duration = null, IValueResolver? value = null, IElevationApplier? elevation = null, IEasingRegistry? easingRegistry = null, IFallbackPolicy? fallback = null, IExpressionValueResolver? expression = null, AnimationOptions? options = null)
    {
        if (duration != null) DurationProvider = duration;
        if (value != null) ValueResolver = value;
        if (elevation != null) ElevationApplier = elevation;
        if (easingRegistry != null) EasingRegistry = easingRegistry;
        if (fallback != null) FallbackPolicy = fallback;
        if (expression != null) ExpressionResolver = expression;
        if (options != null) Options = options;
    }

    /// <summary>开启 DSL 文件热重载：监视目录下匹配文件的增改删，去抖后重新加载。目录不存在时直接返回。</summary>
    /// <param name="directory">监视目录（不递归子目录）。</param>
    /// <param name="searchPattern">文件匹配模式。默认 <c>*.toml</c>。</param>
    /// <param name="debounceMs">去抖延时（毫秒）。默认 300，避免编辑器保存过程中的多次触发。</param>
    public static void EnableAutoReload(string directory, string searchPattern = "*.toml", int debounceMs = 300)
    {
        if (!Directory.Exists(directory)) return;
        _watcher?.Dispose();
        _watcher = new FileSystemWatcher(directory, searchPattern)
        {
            IncludeSubdirectories = false,
            EnableRaisingEvents = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
        };
        FileSystemEventHandler handler = (_, _) => ScheduleReload(debounceMs, directory, searchPattern);
        _watcher.Changed += handler;
        _watcher.Created += handler;
        _watcher.Renamed += (_, __) => ScheduleReload(debounceMs, directory, searchPattern);
        _watcher.Deleted += handler;
        _lastFiles = Directory.GetFiles(directory, searchPattern).OrderBy(f => f).ToArray();
    }

    private static void ScheduleReload(int debounceMs, string directory, string searchPattern)
    {
        _debounceTimer?.Dispose();
        _debounceTimer = new Timer(_ => ReloadFromFiles(directory, searchPattern), null, debounceMs, Timeout.Infinite);
    }

    private static void ReloadFromFiles(string directory, string searchPattern)
    {
        try
        {
            var files = Directory.GetFiles(directory, searchPattern).OrderBy(f => f).ToArray();
            if (files.SequenceEqual(_lastFiles) == false)
            {
                _lastFiles = files;
            }
            var lines = new List<string>();
            foreach (var f in files)
            {
                try { lines.AddRange(File.ReadAllLines(f)); }
                catch { }
            }
            Reinitialize(lines);
        }
        catch { }
    }

    /// <summary>关闭动画系统：取消主题变更订阅、释放文件监视与去抖计时器、停止服务与时间源，
    /// 并清空注册表/解析器、复位初始化状态（应用退出时调用）。</summary>
    public static void Shutdown()
    {
        if (_themeSubscribed)
        {
            ThemeManager.Instance.ThemeChanged -= OnThemeChanged;
            _themeSubscribed = false;
        }
        _watcher?.Dispose();
        _debounceTimer?.Dispose();
        _watcher = null;
        _debounceTimer = null;
        Service?.Shutdown();
        _timeSource?.Shutdown();
        _runner = null;
        Service = null;
        Registry = null;
        Parser = null;
        _resourceDurationProvider = null;
        // 复位为默认实现：Shutdown 后重新 Initialize（非 FromResources）不应残留资源型 DurationProvider
        DurationProvider = new DefaultDurationProvider();
        _initialized = false;
    }

    private sealed class DummyServices : IServiceProvider
    {
        public object? GetService(Type serviceType) => null;
    }
}
