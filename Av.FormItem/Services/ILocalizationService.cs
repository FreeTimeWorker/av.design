using System.Globalization;

namespace Av.FormItem.Services
{
    /// <summary>
    /// 本地化服务接口
    /// </summary>
    public interface ILocalizationService
    {
        /// <summary>
        /// 当前文化信息
        /// </summary>
        CultureInfo CurrentCulture { get; set; }

        /// <summary>
        /// 支持的文化列表
        /// </summary>
        CultureInfo[] SupportedCultures { get; }

        /// <summary>
        /// 文化变更事件
        /// </summary>
        event EventHandler<CultureChangedEventArgs> CultureChanged;

        /// <summary>
        /// 获取本地化字符串
        /// </summary>
        /// <param name="key">资源键</param>
        /// <returns>本地化字符串</returns>
        string GetString(string key);

        /// <summary>
        /// 获取格式化的本地化字符串
        /// </summary>
        /// <param name="key">资源键</param>
        /// <param name="args">格式化参数</param>
        /// <returns>格式化的本地化字符串</returns>
        string GetString(string key, params object[] args);

        /// <summary>
        /// 检查是否支持指定文化
        /// </summary>
        /// <param name="culture">文化信息</param>
        /// <returns>是否支持</returns>
        bool IsCultureSupported(CultureInfo culture);

        /// <summary>
        /// 设置文化
        /// </summary>
        /// <param name="culture">文化信息</param>
        void SetCulture(CultureInfo culture);
    }

    /// <summary>
    /// 文化变更事件参数
    /// </summary>
    public class CultureChangedEventArgs : EventArgs
    {
        /// <summary>变更前生效的文化信息（即服务内部记录的当前文化，可为 <c>null</c> 仅当实现未做过初始化）。</summary>
        public CultureInfo OldCulture { get; }

        /// <summary>变更后生效的文化信息。<b>不一定是调用方请求的那个</b>：若请求的文化不在 <c>SupportedCultures</c> 中，实现会先降级为精确匹配、再降级为同语言匹配（<c>GetBestMatchCulture</c>）。</summary>
        public CultureInfo NewCulture { get; }

        /// <summary>
        /// 初始化 <see cref="CultureChangedEventArgs"/> 实例。
        /// </summary>
        /// <param name="oldCulture">变更前生效的文化信息。</param>
        /// <param name="newCulture">变更后生效的文化信息。</param>
        public CultureChangedEventArgs(CultureInfo oldCulture, CultureInfo newCulture)
        {
            OldCulture = oldCulture;
            NewCulture = newCulture;
        }
    }
}