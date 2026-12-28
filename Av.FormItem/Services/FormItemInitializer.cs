using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using System.Globalization;

namespace Av.FormItem.Services
{
    /// <summary>
    /// FormItem 组件初始化服务
    /// </summary>
    public static class FormItemInitializer
    {
        private static bool _isInitialized = false;
        private static readonly object _lockObject = new();

        /// <summary>
        /// 初始化 FormItem 组件
        /// </summary>
        /// <param name="application">应用程序实例</param>
        /// <param name="localizationOptions">本地化配置</param>
        public static void Initialize(Application application, LocalizationOptions? localizationOptions = null)
        {
            lock (_lockObject)
            {
                if (_isInitialized) return;

                // 初始化主题服务
                ThemeService.Initialize(application);

                // 初始化本地化服务
                if (localizationOptions != null)
                {
                    LocalizationService.Configure(localizationOptions);
                }

                // 加载主题资源
                LoadThemeResources(application);

                _isInitialized = true;
            }
        }

        /// <summary>
        /// 快速初始化（使用默认配置）
        /// </summary>
        /// <param name="application">应用程序实例</param>
        public static void QuickInitialize(Application application)
        {
            Initialize(application, new LocalizationOptions
            {
                EnableAutoCultureDetection = true,
                DefaultCulture = new CultureInfo("en-US"),
                SupportedCultures = new[]
                {
                    new CultureInfo("en-US"),
                    new CultureInfo("zh-CN")
                }
            });
        }

        /// <summary>
        /// 配置中文环境
        /// </summary>
        /// <param name="application">应用程序实例</param>
        public static void InitializeForChinese(Application application)
        {
            Initialize(application, new LocalizationOptions
            {
                EnableAutoCultureDetection = false,
                DefaultCulture = new CultureInfo("zh-CN"),
                SupportedCultures = new[]
                {
                    new CultureInfo("zh-CN"),
                    new CultureInfo("en-US")
                }
            });
        }

        /// <summary>
        /// 加载主题资源
        /// </summary>
        private static void LoadThemeResources(Application application)
        {
            try
            {
                // 简化的资源加载方式
                // 在实际使用中，主题资源通常通过 App.axaml 或者手动在应用中加载
                // 这里我们只是确保组件可以正常工作，资源加载留给使用者处理
                System.Diagnostics.Debug.WriteLine("FormItem theme resources should be loaded in App.axaml");
            }
            catch (Exception ex)
            {
                // 记录但不抛出异常，允许应用继续运行
                System.Diagnostics.Debug.WriteLine($"Note: FormItem theme resources loading: {ex.Message}");
            }
        }

        /// <summary>
        /// 检查是否已初始化
        /// </summary>
        public static bool IsInitialized => _isInitialized;

        /// <summary>
        /// 重置初始化状态（主要用于测试）
        /// </summary>
        public static void Reset()
        {
            lock (_lockObject)
            {
                _isInitialized = false;
            }
        }
    }
}