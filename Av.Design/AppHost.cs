using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Av.Animation;
using Av.FormItem.Services;
using Av.Theme.Runtime;

namespace Av.Design;

/// <summary>
/// Av 组件库单包消费入口：一行引导 —— 合并全部组件样式 + 应用默认主题 + 初始化动画/主题变体跟踪。
/// 使用方在 App 初始化完成后调用一次：
/// <code>AvDesignHost.Configure();</code>
/// <para>要用主题编辑器导出的自定义主题，再接一行 <see cref="UseUserTheme"/>（宿主会记住该覆盖，
/// <see cref="SetThemeVariant"/> 切明暗时自动带上）：</para>
/// <code>AvDesignHost.UseUserTheme(Path.Combine(AppContext.BaseDirectory, "Themes", "MyTheme.user.toml"));</code>
/// </summary>
public static class AvDesignHost
{
    /// <summary>组件样式清单（avares://…/Themes/Generic.axaml）——新增组件后在此登记。</summary>
    public static readonly IReadOnlyList<string> ComponentStyles = new[]
    {
        // 基础输入控件先注册：DatePicker / NumberInput / Pagination 等模板内嵌 AvTextBox，
        // 它们通过 /template/ 选择器覆盖内部 TextBox 样式，需声明在 AvTextBox 样式之后才不被覆盖。
        "avares://Av.TextBox/Themes/Generic.axaml",
        "avares://Av.Alert/Themes/Generic.axaml",
        "avares://Av.Breadcrumb/Themes/Generic.axaml",
        "avares://Av.Button/Themes/Generic.axaml",
        "avares://Av.Card/Themes/Generic.axaml",
        "avares://Av.CheckBox/Themes/Generic.axaml",
        "avares://Av.DataGrid/Themes/Generic.axaml",
        "avares://Av.DatePicker/Themes/Generic.axaml",
        "avares://Av.Dialog/Themes/Generic.axaml",
        "avares://Av.Divider/Themes/Generic.axaml",
        "avares://Av.Drawer/Themes/Generic.axaml",
        "avares://Av.Dropdown/Themes/Generic.axaml",
        "avares://Av.Empty/Themes/Generic.axaml",
        "avares://Av.Form/Themes/Generic.axaml",
        "avares://Av.FormItem/Themes/Generic.axaml",
        "avares://Av.Loading/Themes/Generic.axaml",
        "avares://Av.Marker/Themes/Generic.axaml",
        "avares://Av.NavMenu/Themes/Generic.axaml",
        "avares://Av.Notification/Themes/Generic.axaml",
        "avares://Av.NumberInput/Themes/Generic.axaml",
        "avares://Av.Pagination/Themes/Generic.axaml",
        "avares://Av.Progress/Themes/Generic.axaml",
        "avares://Av.RadioButton/Themes/Generic.axaml",
        "avares://Av.Select/Themes/Generic.axaml",
        "avares://Av.SelectTable/Themes/Generic.axaml",
        "avares://Av.SelectTree/Themes/Generic.axaml",
        "avares://Av.Skeleton/Themes/Generic.axaml",
        "avares://Av.Slider/Themes/Generic.axaml",
        "avares://Av.Steps/Themes/Generic.axaml",
        "avares://Av.Switch/Themes/Generic.axaml",
        "avares://Av.Tabs/Themes/Generic.axaml",
        "avares://Av.Toast/Themes/Generic.axaml",
        "avares://Av.Tooltip/Themes/Generic.axaml",
        "avares://Av.TopMenu/Themes/Generic.axaml",
        "avares://Av.Tree/Themes/Generic.axaml",
    };

    /// <summary>已引导完成（幂等保护，绑定具体 Application——测试环境每用例新建 App 时需重新引导）。</summary>
    public static bool IsConfigured { get; private set; }

    private static Application? _configuredApp;
    private static readonly List<IStyle> AddedStyles = new();
    private static ThemeOverrides? _userTheme;

    /// <summary>默认主题名。</summary>
    public const string DefaultThemeName = "AvDesign";

    /// <summary>
    /// 当前生效的用户主题文件（<c>*.user.toml</c>）路径——由 <see cref="UseUserTheme"/> 设置，
    /// <see cref="ClearUserTheme"/> 清空；未应用用户主题时为 <c>null</c>。
    /// </summary>
    public static string? UserThemePath { get; private set; }

    /// <summary>当前是否已应用用户主题覆盖（<see cref="UseUserTheme"/> 成功后为 true）。</summary>
    public static bool HasUserTheme => _userTheme != null;

    /// <summary>
    /// 内置默认主题的 keys.toml 物化路径（<c>%TEMP%\Av.Design\&lt;包版本&gt;\keys.toml</c>）。
    /// 需要自定义主题 / 换主色 / 做主题编辑器时，把它传给
    /// <c>ThemeBuilder.Options.KeysTomlPath</c>，即可以包的默认主题为基底构建自己的主题。
    /// 首次访问会触发物化（幂等，同版本只写一次）。
    /// </summary>
    public static string ThemeKeysPath => EmbeddedThemeSource.EnsureMaterialized();

    /// <summary>
    /// 内置默认主题所在目录（keys.toml 与 tokens/*.toml）。自定义主题要保留 <c>#include</c> 相对引用时，
    /// 以本目录为基准解析相对路径。
    /// </summary>
    public static string ThemesDirectory => Path.GetDirectoryName(ThemeKeysPath)!;

    /// <summary>引导入口：以当前 Application 为宿主。等价于 Configure(Application.Current)。</summary>
    public static void Configure()
    {
        var app = Application.Current
            ?? throw new InvalidOperationException("AvDesignHost.Configure(): Application.Current 为 null，请在 Avalonia 应用初始化后调用。");
        Configure(app);
    }

    /// <summary>引导入口：合并组件样式 + 应用默认主题 + 初始化动画/主题变体跟踪。
    /// 对同一 Application 幂等；换新 Application（如测试环境每用例新建 App）会重新完整引导。</summary>
    public static void Configure(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (IsConfigured && ReferenceEquals(app, _configuredApp)) return;
        if (IsConfigured && !ReferenceEquals(app, _configuredApp))
        {
            // 换宿主：旧实例上的样式残留不清理（旧 App 已弃用），状态重置后对新宿主完整引导。
            IsConfigured = false;
            AddedStyles.Clear();
        }

        try
        {
            // 0. FormItem 变体跟踪（与 Design 宿主启动顺序一致：先于主题应用）。
            ThemeService.Initialize(app);

            // 1. 合并全部组件样式（替代宿主 App.axaml 里手工的 35 行 StyleInclude）。
            foreach (var uri in ComponentStyles)
            {
                var styles = (Styles)AvaloniaXamlLoader.Load(new Uri(uri));
                app.Styles.Add(styles);
                AddedStyles.Add(styles);
            }

            // 2. 物化默认主题（嵌入资源 → 临时目录），走既有文件路径管线。
            var keysPath = EmbeddedThemeSource.EnsureMaterialized();

            // 3. 按当前请求变体构建并应用主题；不强制改 RequestedThemeVariant（尊重 App.axaml 声明）。
            var isDark = app.RequestedThemeVariant == ThemeVariant.Dark;
            ApplyTheme(app, keysPath, isDark);

            _configuredApp = app;
            IsConfigured = true;
        }
        catch
        {
            // 失败回滚本次已挂样式，允许修复后重试完整引导。
            foreach (var s in AddedStyles) app.Styles.Remove(s);
            AddedStyles.Clear();
            IsConfigured = false;
            _configuredApp = null;
            throw;
        }
    }

    /// <summary>切换明暗主题：重建主题字典（颜色按 IsDark 重新生成）+ 设置请求变体 + 重同步动画。
    /// 已应用用户主题时，用户覆盖会在新变体下重新套用（<see cref="UseUserTheme"/>）。</summary>
    public static void SetThemeVariant(bool isDark)
    {
        var app = RequireConfiguredApplication(nameof(SetThemeVariant));
        var keysPath = EmbeddedThemeSource.EnsureMaterialized();
        ApplyTheme(app, keysPath, isDark);
        app.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    /// <summary>
    /// 应用主题编辑器导出的用户主题覆盖文件（<c>*.user.toml</c>）：以内置主题为底座 + 文件里的覆盖集构建主题。
    /// <para>与手工调 <c>ThemeBuilder.Build</c> 的差别：宿主**记住**这份覆盖，之后
    /// <see cref="SetThemeVariant"/> 切明暗会自动带上它重建——不会被悄悄打回默认主题。</para>
    /// <para>需先调用 <see cref="Configure()"/>。文件不存在/格式非法直接抛异常（启动即暴露，不静默降级）。</para>
    /// </summary>
    /// <param name="userThemePath"><c>*.user.toml</c> 路径。推荐放在项目 <c>Themes/</c> 目录并复制到输出目录，
    /// 启动时用 <c>Path.Combine(AppContext.BaseDirectory, "Themes", "MyTheme.user.toml")</c> 定位
    /// （见包内 <c>documentation/guides/user-theme.md</c>）。</param>
    /// <param name="isDark">明暗变体；null = 沿用当前 <c>RequestedThemeVariant</c>（与 <see cref="Configure()"/> 判定一致），
    /// 显式传值时同时把请求变体切过去。</param>
    public static void UseUserTheme(string userThemePath, bool? isDark = null)
    {
        if (string.IsNullOrWhiteSpace(userThemePath))
            throw new ArgumentException("AvDesignHost.UseUserTheme(): 主题文件路径为空。", nameof(userThemePath));

        var app = RequireConfiguredApplication(nameof(UseUserTheme));
        if (!File.Exists(userThemePath))
            throw new FileNotFoundException("AvDesignHost.UseUserTheme(): 用户主题文件不存在。", userThemePath);

        var overrides = ThemeUserFile.Load(userThemePath);   // 解析失败抛 FormatException：启动即暴露，便于定位
        _userTheme = overrides;
        UserThemePath = Path.GetFullPath(userThemePath);

        ApplyTheme(app, EmbeddedThemeSource.EnsureMaterialized(), isDark ?? app.RequestedThemeVariant == ThemeVariant.Dark);
        if (isDark is { } dark)
            app.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    /// <summary>移除用户主题，回到内置默认主题（<see cref="SetThemeVariant"/> 不再带用户覆盖）。</summary>
    /// <param name="isDark">同 <see cref="UseUserTheme"/>；null = 沿用当前请求变体。</param>
    public static void ClearUserTheme(bool? isDark = null)
    {
        var app = RequireConfiguredApplication(nameof(ClearUserTheme));
        _userTheme = null;
        UserThemePath = null;

        ApplyTheme(app, EmbeddedThemeSource.EnsureMaterialized(), isDark ?? app.RequestedThemeVariant == ThemeVariant.Dark);
        if (isDark is { } dark)
            app.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    private static Application RequireConfiguredApplication(string caller)
    {
        if (!IsConfigured || _configuredApp is null)
            throw new InvalidOperationException($"AvDesignHost.{caller}(): 请先调用 Configure()。");
        return _configuredApp;
    }

    private static void ApplyTheme(Application app, string keysPath, bool isDark)
    {
        var theme = ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = _userTheme is null || string.IsNullOrWhiteSpace(_userTheme.Name) ? DefaultThemeName : _userTheme.Name,
            IsDark = isDark,
            KeysTomlPath = keysPath,
            Overrides = _userTheme,
        }).Theme;
        ThemeManager.Instance.Apply(theme);

        // 动画引导：先按 keys 构建（注册转场/缓动），再从资源同步（订阅 ThemeManager 变更自动刷新）。
        var rd = app.Resources as ResourceDictionary;
        if (rd == null)
            throw new InvalidOperationException("AvDesignHost: Application.Resources 不是 ResourceDictionary。");
        if (!AnimationBootstrap.IsInitialized)
            AnimationBootstrap.InitializeFromKeys(keysPath, rd);
        else
            AnimationBootstrap.ReinitializeFromKeys(keysPath, rd);
        AnimationBootstrap.InitializeFromResources(rd);
    }
}
