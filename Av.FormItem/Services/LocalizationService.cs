using System.Globalization;
using System.Resources;
using Av.FormItem.Resources;

namespace Av.FormItem.Services
{
    /// <summary>
    /// 本地化服务，提供多语言支持的静态门面
    /// </summary>
    public static class LocalizationService
    {
        private static ILocalizationService? _service;
        private static readonly object _lockObject = new();

        /// <summary>
        /// 当前本地化服务实例
        /// </summary>
        public static ILocalizationService Instance
        {
            get
            {
                lock (_lockObject)
                {
                    return _service ??= new AdvancedLocalizationService();
                }
            }
            set
            {
                lock (_lockObject)
                {
                    _service = value ?? throw new ArgumentNullException(nameof(value));
                }
            }
        }

        /// <summary>
        /// 获取或设置当前文化信息
        /// </summary>
        public static CultureInfo CurrentCulture
        {
            get => Instance.CurrentCulture;
            set => Instance.CurrentCulture = value;
        }

        /// <summary>
        /// 支持的文化列表
        /// </summary>
        public static CultureInfo[] SupportedCultures => Instance.SupportedCultures;

        /// <summary>
        /// 文化变更事件
        /// </summary>
        public static event EventHandler<CultureChangedEventArgs> CultureChanged
        {
            add => Instance.CultureChanged += value;
            remove => Instance.CultureChanged -= value;
        }

        /// <summary>
        /// 获取本地化字符串
        /// </summary>
        /// <param name="key">资源键</param>
        /// <returns>本地化后的字符串</returns>
        public static string GetString(string key)
        {
            return Instance.GetString(key);
        }

        /// <summary>
        /// 获取格式化的本地化字符串
        /// </summary>
        /// <param name="key">资源键</param>
        /// <param name="args">格式化参数</param>
        /// <returns>格式化后的本地化字符串</returns>
        public static string GetString(string key, params object[] args)
        {
            return Instance.GetString(key, args);
        }

        /// <summary>
        /// 设置自定义本地化服务
        /// </summary>
        /// <param name="service">本地化服务实例</param>
        public static void SetService(ILocalizationService service)
        {
            Instance = service;
        }

        /// <summary>
        /// 配置本地化服务
        /// </summary>
        /// <param name="options">配置选项</param>
        public static void Configure(LocalizationOptions options)
        {
            Instance = new AdvancedLocalizationService(options);
        }

        /// <summary>
        /// 检查是否支持指定文化
        /// </summary>
        /// <param name="culture">文化信息</param>
        /// <returns>是否支持</returns>
        public static bool IsCultureSupported(CultureInfo culture)
        {
            return Instance.IsCultureSupported(culture);
        }

        /// <summary>
        /// 设置文化
        /// </summary>
        /// <param name="culture">文化信息</param>
        public static void SetCulture(CultureInfo culture)
        {
            Instance.SetCulture(culture);
        }

        #region 常用验证消息

        /// <summary>
        /// 必填项验证消息
        /// </summary>
        public static string Required => GetString("Validation.Required");

        /// <summary>
        /// 字符串长度验证消息
        /// </summary>
        /// <param name="minLength">最小长度</param>
        /// <param name="maxLength">最大长度</param>
        /// <returns>验证消息</returns>
        public static string StringLength(int minLength, int maxLength)
        {
            return GetString("Validation.StringLength", minLength, maxLength);
        }

        /// <summary>
        /// 范围验证消息
        /// </summary>
        /// <param name="minimum">最小值</param>
        /// <param name="maximum">最大值</param>
        /// <returns>验证消息</returns>
        public static string Range(object minimum, object maximum)
        {
            return GetString("Validation.Range", minimum, maximum);
        }

        /// <summary>
        /// 正则表达式验证消息
        /// </summary>
        public static string RegularExpression => GetString("Validation.InvalidFormat");

        /// <summary>
        /// 邮箱验证消息
        /// </summary>
        public static string Email => GetString("Validation.Email");

        /// <summary>
        /// 手机号验证消息
        /// </summary>
        public static string Phone => GetString("Validation.Phone");

        /// <summary>
        /// URL验证消息
        /// </summary>
        public static string Url => GetString("Validation.Url");

        /// <summary>
        /// 无效字段验证消息
        /// </summary>
        public static string InvalidField => GetString("Validation.InvalidFormat");

        #endregion

        #region 表单相关消息

        /// <summary>
        /// 提交按钮文本
        /// </summary>
        public static string Submit => GetString("Form.Submit");

        /// <summary>
        /// 重置按钮文本
        /// </summary>
        public static string Reset => GetString("Form.Reset");

        /// <summary>
        /// 取消按钮文本
        /// </summary>
        public static string Cancel => GetString("Form.Cancel");

        /// <summary>
        /// 加载中文本
        /// </summary>
        public static string Loading => GetString("Form.Loading");

        /// <summary>
        /// 校验中文本
        /// </summary>
        public static string Validating => GetString("Form.Validating");

        /// <summary>
        /// 提交中文本
        /// </summary>
        public static string Submitting => GetString("Form.Submitting");

        /// <summary>
        /// 提交成功文本
        /// </summary>
        public static string SubmitSuccess => GetString("Form.SubmitSuccess");

        /// <summary>
        /// 错误摘要文本
        /// </summary>
        /// <param name="errorCount">错误数量</param>
        /// <returns>错误摘要消息</returns>
        public static string ErrorSummary(int errorCount)
        {
            return GetString("Form.ErrorSummary", errorCount);
        }

        #endregion

        #region 输入助手消息

        /// <summary>
        /// 邮箱输入占位符
        /// </summary>
        public static string EmailPlaceholder => GetString("Input.Placeholder.Email");

        /// <summary>
        /// 密码输入占位符
        /// </summary>
        public static string PasswordPlaceholder => GetString("Input.Placeholder.Password");

        /// <summary>
        /// 手机号输入占位符
        /// </summary>
        public static string PhonePlaceholder => GetString("Input.Placeholder.Phone");

        /// <summary>
        /// 清空按钮文本
        /// </summary>
        public static string Clear => GetString("Input.Clear");

        /// <summary>
        /// 显示密码按钮文本
        /// </summary>
        public static string ShowPassword => GetString("Input.ShowPassword");

        /// <summary>
        /// 隐藏密码按钮文本
        /// </summary>
        public static string HidePassword => GetString("Input.HidePassword");

        #endregion

        #region 状态消息

        /// <summary>
        /// 自动保存状态消息
        /// </summary>
        public static string AutoSaved => GetString("Status.AutoSaved");

        /// <summary>
        /// 草稿恢复状态消息
        /// </summary>
        public static string DraftRestored => GetString("Status.DraftRestored");

        /// <summary>
        /// 无数据状态消息
        /// </summary>
        public static string NoData => GetString("Status.NoData");

        #endregion

        #region 键盘快捷键

        /// <summary>
        /// 提交快捷键提示
        /// </summary>
        public static string SubmitShortcut => GetString("Shortcut.Submit");

        /// <summary>
        /// 重置快捷键提示
        /// </summary>
        public static string ResetShortcut => GetString("Shortcut.Reset");

        /// <summary>
        /// 下一个错误快捷键提示
        /// </summary>
        public static string NextErrorShortcut => GetString("Shortcut.NextError");

        #endregion
    }
}