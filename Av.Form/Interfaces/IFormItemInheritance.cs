using Avalonia;
using Av.FormItem.Controls;

namespace Av.Form.Interfaces;

/// <summary>
/// FormItem属性继承接口
/// 用于支持NewForm向子FormItem传播属性
/// </summary>
public interface IFormItemInheritance
{
    /// <summary>
    /// 通知FormItem父Form的属性发生变化
    /// </summary>
    /// <param name="property">变化的属性</param>
    /// <param name="value">新的属性值</param>
    void NotifyFormPropertyChanged(AvaloniaProperty property, object? value);
}

/// <summary>
/// FormItem继承扩展方法
/// </summary>
public static class FormItemInheritanceExtensions
{
    /// <summary>
    /// 检查FormItem是否支持属性继承
    /// </summary>
    public static bool SupportsInheritance(this Av.FormItem.Controls.FormItem formItem)
    {
        return formItem is IFormItemInheritance;
    }

    /// <summary>
    /// 尝试应用继承属性
    /// </summary>
    public static bool TryApplyInheritedProperty(this Av.FormItem.Controls.FormItem formItem, AvaloniaProperty property, object? value)
    {
        if (formItem is IFormItemInheritance inheritanceItem)
        {
            try
            {
                inheritanceItem.NotifyFormPropertyChanged(property, value);
                return true;
            }
            catch
            {
                return false;
            }
        }
        return false;
    }
}