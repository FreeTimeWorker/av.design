using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Av.Theme.Coloring;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvGallery.Services;

/// <summary>
/// 浏览器端壳层主题服务：与桌面 Gallery 的 ThemeService 保持同一组公开成员（顶栏色板/明暗开关
/// 与 AppShellViewModel 直接复用），但主题构建全部走内存资源（见 BrowserThemeBootstrap），
/// 不触碰磁盘文件。
/// </summary>
public partial class ThemeService : ObservableObject
{
    [ObservableProperty]
    private ThemeVariant _currentTheme = ThemeVariant.Default;

    [ObservableProperty]
    private bool _isDarkTheme;

    /// <summary>当前主色基准（仅 C/H 参与调色板生成，L 由调色板分布决定）。</summary>
    private OklchColor _primaryBase = new(0.6231, 0.1880, 259.8);

    public event Action<ThemeVariant>? ThemeChanged;

    public OklchColor PrimaryBase => _primaryBase;

    /// <summary>WASM 无本地文件系统；主题源为 Av.Design 嵌入资源，不暴露文件路径。</summary>
    public string? KeysTomlPath => null;

    public void InitializeTheme()
    {
        if (Application.Current == null) return;
        var current = Application.Current.RequestedThemeVariant ?? ThemeVariant.Default;
        CurrentTheme = current;
        IsDarkTheme = current == ThemeVariant.Dark;
    }

    public void ToggleTheme() => SetTheme(IsDarkTheme ? ThemeVariant.Light : ThemeVariant.Dark);

    public void SetPrimaryColor(Color color)
    {
        if (Application.Current == null) return;
        _primaryBase = OklchColor.FromRgb(color);
        BrowserThemeBootstrap.Apply(Application.Current, IsDarkTheme, _primaryBase);
    }

    public void SetTheme(ThemeVariant theme)
    {
        if (Application.Current == null) return;
        var isDark = theme == ThemeVariant.Dark;
        CurrentTheme = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
        IsDarkTheme = isDark;
        BrowserThemeBootstrap.Apply(Application.Current, isDark, _primaryBase);
        ThemeChanged?.Invoke(theme);
    }

    public string GetThemeDisplayName() => IsDarkTheme ? "暗色模式" : "浅色模式";
    public string GetToggleButtonText() => IsDarkTheme ? "亮色" : "浅色";
}
