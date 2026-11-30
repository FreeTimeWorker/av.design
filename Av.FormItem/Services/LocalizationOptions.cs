using System.Globalization;

namespace Av.FormItem.Services
{
    /// <summary>
    /// 本地化配置选项
    /// </summary>
    public class LocalizationOptions
    {
        /// <summary>
        /// 支持的文化列表
        /// </summary>
        public CultureInfo[] SupportedCultures { get; set; } = 
        {
            new CultureInfo("en-US"),
            new CultureInfo("zh-CN")
        };

        /// <summary>
        /// 默认文化
        /// </summary>
        public CultureInfo DefaultCulture { get; set; } = new CultureInfo("en-US");

        /// <summary>
        /// 是否启用自动文化检测
        /// </summary>
        public bool EnableAutoCultureDetection { get; set; } = true;

        /// <summary>
        /// 资源基础名称
        /// </summary>
        public string ResourceBaseName { get; set; } = "Av.FormItem.Resources.Strings";
    }
}