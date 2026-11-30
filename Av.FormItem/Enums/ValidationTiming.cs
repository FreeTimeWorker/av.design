namespace Av.FormItem.Enums
{
    /// <summary>
    /// 校验时机
    /// </summary>
    public enum ValidationTiming
    {
        /// <summary>
        /// 输入时校验（实时校验）
        /// </summary>
        OnInput,
        
        /// <summary>
        /// 失去焦点时校验
        /// </summary>
        OnBlur
    }
}