using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Av.Form.Models;

namespace Av.Form.Services;

/// <summary>
/// 表单验证服务
/// 提供统一的表单验证API，不涉及UI展示
/// </summary>
public class FormValidationService
{

    #region 验证方法

    /// <summary>
    /// 异步验证FormItem集合
    /// </summary>
    public async Task<ValidationResult> ValidateAsync(IEnumerable<Av.FormItem.Controls.FormItem> formItems)
    {
        if (formItems == null)
            throw new ArgumentNullException(nameof(formItems));

        var startTime = DateTime.Now;
        var result = new ValidationResult
        {
            ValidationTime = startTime
        };

        var itemsToValidate = formItems.ToList();
        result.ValidatedItemsCount = itemsToValidate.Count;

        // 如果没有FormItem，直接返回成功结果
        if (itemsToValidate.Count == 0)
        {
            result.ElapsedMilliseconds = (DateTime.Now - startTime).TotalMilliseconds;
            return result;
        }

        try
        {
            // 并行验证所有FormItem（如果支持异步验证）
            var validationTasks = itemsToValidate.Select(ValidateFormItemAsync).ToArray();
            var validationResults = await Task.WhenAll(validationTasks);

            // 收集验证结果
            foreach (var itemResult in validationResults)
            {
                if (itemResult != null)
                {
                    result.IsValid = false;
                    result.Errors.Add(itemResult);
                }
            }
        }
        catch (Exception ex)
        {
            // 验证过程中发生异常
            result.IsValid = false;
            result.Errors.Add(new ValidationError
            {
                FieldName = "System",
                ErrorMessage = $"验证过程中发生错误: {ex.Message}",
                ErrorCode = "VALIDATION_EXCEPTION",
                FieldValue = null
            });
        }

        result.ElapsedMilliseconds = (DateTime.Now - startTime).TotalMilliseconds;
        return result;
    }

    /// <summary>
    /// 同步验证FormItem集合（兼容性方法）
    /// </summary>
    public ValidationResult Validate(IEnumerable<Av.FormItem.Controls.FormItem> formItems)
    {
        try
        {
            return ValidateAsync(formItems).GetAwaiter().GetResult();
        }
        catch (AggregateException ex) when (ex.InnerException != null)
        {
            // 展开AggregateException
            throw ex.InnerException;
        }
    }

    /// <summary>
    /// 验证单个FormItem
    /// </summary>
    public ValidationError? ValidateSingleItem(Av.FormItem.Controls.FormItem formItem)
    {
        if (formItem == null)
            return null;

        try
        {
            var errorMessage = formItem.Validate();
            
            if (!string.IsNullOrEmpty(errorMessage))
            {
                return new ValidationError
                {
                    FieldName = GetFieldName(formItem),
                    ErrorMessage = errorMessage,
                    FieldValue = GetFormItemValue(formItem),
                    ErrorCode = "VALIDATION_FAILED"
                };
            }

            return null;
        }
        catch (Exception ex)
        {
            return new ValidationError
            {
                FieldName = GetFieldName(formItem),
                ErrorMessage = $"验证时发生异常: {ex.Message}",
                FieldValue = GetFormItemValue(formItem),
                ErrorCode = "VALIDATION_EXCEPTION"
            };
        }
    }

    /// <summary>
    /// 异步验证单个FormItem
    /// </summary>
    private async Task<ValidationError?> ValidateFormItemAsync(Av.FormItem.Controls.FormItem formItem)
    {
        // 在UI线程上执行验证
        return await Task.Run(() => ValidateSingleItem(formItem));
    }

    #endregion

    #region 实用方法

    /// <summary>
    /// 获取FormItem的字段名称
    /// </summary>
    private string GetFieldName(Av.FormItem.Controls.FormItem formItem)
    {
        // 优先使用Name属性
        if (!string.IsNullOrWhiteSpace(formItem.Name))
            return formItem.Name;

        // 其次使用Label属性
        if (!string.IsNullOrWhiteSpace(formItem.Label))
            return formItem.Label;

        // 最后使用类型名称加索引
        return $"FormItem_{formItem.GetHashCode()}";
    }

    /// <summary>
    /// 获取FormItem的当前值
    /// </summary>
    private object? GetFormItemValue(Av.FormItem.Controls.FormItem formItem)
    {
        try
        {
            // 尝试从DataContext和绑定路径获取值
            if (formItem.DataContext != null && formItem.ActualBinding is Avalonia.Data.Binding binding)
            {
                var propertyPath = binding.Path;
                if (!string.IsNullOrEmpty(propertyPath))
                {
                    var propertyName = propertyPath.Split('.').Last();
                    var property = formItem.DataContext.GetType().GetProperty(propertyName);
                    return property?.GetValue(formItem.DataContext);
                }
            }

            // 尝试从Content控件获取值
            return GetValueFromContent(formItem.Content);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 从Content控件获取值
    /// </summary>
    private object? GetValueFromContent(object? content)
    {
        return content switch
        {
            Avalonia.Controls.TextBox textBox => textBox.Text,
            Avalonia.Controls.ComboBox comboBox => comboBox.SelectedItem,
            Avalonia.Controls.Primitives.ToggleButton toggleButton => toggleButton.IsChecked,
            Avalonia.Controls.Primitives.RangeBase rangeBase => rangeBase.Value,
            Avalonia.Controls.DatePicker datePicker => datePicker.SelectedDate,
            Avalonia.Controls.TimePicker timePicker => timePicker.SelectedTime,
            _ => null
        };
    }

    #endregion

    #region 验证结果分析

    /// <summary>
    /// 按字段分组验证错误
    /// </summary>
    public Dictionary<string, List<ValidationError>> GroupErrorsByField(ValidationResult result)
    {
        return result.Errors
            .GroupBy(e => e.FieldName)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>
    /// 获取验证摘要信息
    /// </summary>
    public ValidationSummary GetValidationSummary(ValidationResult result)
    {
        return new ValidationSummary
        {
            TotalFields = result.ValidatedItemsCount,
            ValidFields = result.ValidatedItemsCount - result.Errors.Count,
            InvalidFields = result.Errors.Count,
            ValidationTime = result.ValidationTime,
            ElapsedMilliseconds = result.ElapsedMilliseconds,
            IsValid = result.IsValid
        };
    }

    #endregion
}

/// <summary>
/// 验证摘要信息
/// </summary>
public class ValidationSummary
{
    /// <summary>Gets or sets the total number of validated fields.</summary>
    public int TotalFields { get; set; }
    /// <summary>Gets or sets the number of valid fields.</summary>
    public int ValidFields { get; set; }
    /// <summary>Gets or sets the number of invalid fields.</summary>
    public int InvalidFields { get; set; }
    /// <summary>Gets or sets the validation time.</summary>
    public DateTime ValidationTime { get; set; }
    /// <summary>Gets or sets the elapsed milliseconds for the validation.</summary>
    public double ElapsedMilliseconds { get; set; }
    /// <summary>Gets or sets whether the validation passed.</summary>
    public bool IsValid { get; set; }

    /// <summary>Gets the success rate of the validation.</summary>
    public double SuccessRate => TotalFields > 0 ? (double)ValidFields / TotalFields : 1.0;

    /// <inheritdoc/>
    public override string ToString()
    {
        return $"验证结果: {ValidFields}/{TotalFields} 通过，耗时 {ElapsedMilliseconds:F2}ms";
    }
}