using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using System.ComponentModel;

namespace Av.FormItem.Services
{
    /// <summary>
    /// 主题服务，处理主题变更和自适应
    /// FormItem 语义画刷由 Av.Theme (ThemeManager) 统一注入，本服务只负责跟踪并切换 Avalonia 主题变体。
    /// </summary>
    public static class ThemeService
    {
        private static Application? _application;
        private static ThemeVariant? _currentTheme;

        /// <summary>
        /// 主题变更事件
        /// </summary>
        public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;

        /// <summary>
        /// 当前主题
        /// </summary>
        public static ThemeVariant? CurrentTheme
        {
            get => _currentTheme;
            private set
            {
                var oldTheme = _currentTheme;
                _currentTheme = value;
                if (oldTheme != value)
                {
                    ThemeChanged?.Invoke(null, new ThemeChangedEventArgs(oldTheme, value));
                }
            }
        }

        /// <summary>
        /// 是否为深色主题
        /// </summary>
        public static bool IsDarkTheme => CurrentTheme == ThemeVariant.Dark;

        /// <summary>
        /// 是否为浅色主题
        /// </summary>
        public static bool IsLightTheme => CurrentTheme == ThemeVariant.Light;

        /// <summary>
        /// 初始化主题服务
        /// </summary>
        /// <param name="application">应用程序实例</param>
        public static void Initialize(Application application)
        {
            _application = application ?? throw new ArgumentNullException(nameof(application));

            // 监听主题变更
            if (_application is INotifyPropertyChanged notifyPropertyChanged)
            {
                notifyPropertyChanged.PropertyChanged += OnApplicationPropertyChanged;
            }

            // 获取当前主题
            UpdateCurrentTheme();
        }

        /// <summary>
        /// 设置主题
        /// </summary>
        /// <param name="theme">主题变体</param>
        public static void SetTheme(ThemeVariant theme)
        {
            if (_application != null)
            {
                _application.RequestedThemeVariant = theme;
                UpdateCurrentTheme();
            }
        }

        /// <summary>
        /// 切换主题（浅色/深色）
        /// </summary>
        public static void ToggleTheme()
        {
            var newTheme = CurrentTheme == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
            SetTheme(newTheme);
        }

        /// <summary>
        /// 应用程序属性变更处理
        /// </summary>
        private static void OnApplicationPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Application.ActualThemeVariant) ||
                e.PropertyName == nameof(Application.RequestedThemeVariant))
            {
                UpdateCurrentTheme();
            }
        }

        /// <summary>
        /// 更新当前主题
        /// </summary>
        private static void UpdateCurrentTheme()
        {
            if (_application != null)
            {
                CurrentTheme = _application.ActualThemeVariant;
            }
        }

        /// <summary>
        /// 获取主题特定的资源
        /// </summary>
        /// <param name="resourceKey">资源键</param>
        /// <returns>资源值</returns>
        public static object? GetThemeResource(string resourceKey)
        {
            if (_application?.TryGetResource(resourceKey, CurrentTheme, out var resource) == true)
            {
                return resource;
            }
            return null;
        }

        /// <summary>
        /// 获取主题特定的资源
        /// </summary>
        /// <typeparam name="T">资源类型</typeparam>
        /// <param name="resourceKey">资源键</param>
        /// <returns>资源值</returns>
        public static T? GetThemeResource<T>(string resourceKey) where T : class
        {
            return GetThemeResource(resourceKey) as T;
        }
    }

    /// <summary>
    /// 主题变更事件参数
    /// </summary>
    public class ThemeChangedEventArgs : EventArgs
    {
        /// <summary>变更前的主题变体。首次触发（<c>Initialize</c> 里首次 <c>UpdateCurrentTheme</c>）时为 <c>null</c>，表示此前没有记录。</summary>
        public ThemeVariant? OldTheme { get; }

        /// <summary>变更后生效的主题变体。<c>ThemeService</c> 内唯一写入点是 <c>Application.ActualThemeVariant</c>，故实际不会是 <c>null</c>；
        /// 保留可空是为与 Avalonia 的 <c>ThemeVariant?</c> 约定对齐（<c>null</c> = 跟随系统）。</summary>
        public ThemeVariant? NewTheme { get; }

        /// <summary>
        /// 初始化 <see cref="ThemeChangedEventArgs"/> 实例。
        /// </summary>
        /// <param name="oldTheme">变更前的主题变体；首次触发时为 <c>null</c>。</param>
        /// <param name="newTheme">变更后生效的主题变体。</param>
        public ThemeChangedEventArgs(ThemeVariant? oldTheme, ThemeVariant? newTheme)
        {
            OldTheme = oldTheme;
            NewTheme = newTheme;
        }
    }
}
