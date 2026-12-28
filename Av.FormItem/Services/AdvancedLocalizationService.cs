using System.Globalization;
using System.Resources;
using Av.FormItem.Resources;

namespace Av.FormItem.Services
{
    /// <summary>
    /// 高级本地化服务实现
    /// </summary>
    public class AdvancedLocalizationService : ILocalizationService
    {
        private readonly ResourceManager _resourceManager;
        private CultureInfo _currentCulture;
        private readonly LocalizationOptions _options;

        /// <summary>
        /// 文化变更事件
        /// </summary>
        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        /// <summary>
        /// 当前文化信息
        /// </summary>
        public CultureInfo CurrentCulture
        {
            get => _currentCulture;
            set => SetCulture(value);
        }

        /// <summary>
        /// 支持的文化列表
        /// </summary>
        public CultureInfo[] SupportedCultures => _options.SupportedCultures;

        /// <summary>
        /// 初始化 <see cref="AdvancedLocalizationService"/> 实例。
        /// </summary>
        /// <param name="options">本地化选项；为 <c>null</c> 时使用默认配置。</param>
        public AdvancedLocalizationService(LocalizationOptions? options = null)
        {
            _options = options ?? new LocalizationOptions();
            _resourceManager = new ResourceManager(_options.ResourceBaseName, typeof(Strings).Assembly);
            
            // 初始化当前文化
            _currentCulture = _options.EnableAutoCultureDetection 
                ? GetBestMatchCulture(CultureInfo.CurrentUICulture)
                : _options.DefaultCulture;
        }

        /// <summary>
        /// 获取本地化字符串
        /// </summary>
        /// <param name="key">资源键</param>
        /// <returns>本地化字符串</returns>
        public string GetString(string key)
        {
            try
            {
                var result = _resourceManager.GetString(key, _currentCulture);
                return result ?? key;
            }
            catch (Exception)
            {
                return key;
            }
        }

        /// <summary>
        /// 获取格式化的本地化字符串
        /// </summary>
        /// <param name="key">资源键</param>
        /// <param name="args">格式化参数</param>
        /// <returns>格式化的本地化字符串</returns>
        public string GetString(string key, params object[] args)
        {
            try
            {
                var format = _resourceManager.GetString(key, _currentCulture);
                if (format != null && args.Length > 0)
                {
                    return string.Format(format, args);
                }
                return format ?? key;
            }
            catch (Exception)
            {
                return key;
            }
        }

        /// <summary>
        /// 检查是否支持指定文化
        /// </summary>
        /// <param name="culture">文化信息</param>
        /// <returns>是否支持</returns>
        public bool IsCultureSupported(CultureInfo culture)
        {
            return _options.SupportedCultures.Any(c => 
                c.Name.Equals(culture.Name, StringComparison.OrdinalIgnoreCase) ||
                c.TwoLetterISOLanguageName.Equals(culture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 设置文化
        /// </summary>
        /// <param name="culture">文化信息</param>
        public void SetCulture(CultureInfo culture)
        {
            if (culture == null)
                throw new ArgumentNullException(nameof(culture));

            var oldCulture = _currentCulture;
            var newCulture = IsCultureSupported(culture) ? culture : GetBestMatchCulture(culture);

            if (!newCulture.Equals(_currentCulture))
            {
                _currentCulture = newCulture;
                CultureInfo.CurrentUICulture = _currentCulture;
                
                // 触发文化变更事件
                CultureChanged?.Invoke(this, new CultureChangedEventArgs(oldCulture, newCulture));
            }
        }

        /// <summary>
        /// 获取最佳匹配的文化
        /// </summary>
        /// <param name="requestedCulture">请求的文化</param>
        /// <returns>最佳匹配的文化</returns>
        private CultureInfo GetBestMatchCulture(CultureInfo requestedCulture)
        {
            // 首先尝试完全匹配
            var exactMatch = _options.SupportedCultures.FirstOrDefault(c => 
                c.Name.Equals(requestedCulture.Name, StringComparison.OrdinalIgnoreCase));
            if (exactMatch != null) return exactMatch;

            // 然后尝试语言匹配
            var languageMatch = _options.SupportedCultures.FirstOrDefault(c =>
                c.TwoLetterISOLanguageName.Equals(requestedCulture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase));
            if (languageMatch != null) return languageMatch;

            // 返回默认文化
            return _options.DefaultCulture;
        }
    }
}