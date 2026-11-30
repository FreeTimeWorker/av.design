using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;

namespace Av.Select;

/// <summary>
/// Select 控件的选择逻辑部分
/// </summary>
public partial class Select
{
    #region Selection Logic

    /// <summary>单选模式下选中指定项：更新显示文本、收起下拉，并触发 <see cref="SelectionChanged"/> 与
    /// <see cref="SelectionChangedCommand"/>。<b>多选模式下不做任何事</b>（直接返回）。</summary>
    public void SelectSingleItem(object item)
    {
        if (IsMultiSelect) return;

        try
        {
            var previousItem = SelectedItem;
            SelectedItem = item;
            UpdateDisplayText();
            IsDropDownOpen = false;

            // 触发事件
            var args = new SelectionChangedEventArgs(SelectionChangedEvent,
                previousItem != null ? new[] { previousItem } : Array.Empty<object>(),
                new[] { item });
            RaiseEvent(args);
            ExecuteSelectionChangedCommand(args);
        }
        catch { }
    }

    /// <summary>多选模式下切换指定项的选中态（已选则取消、未选则选中）；<b>单选模式下不做任何事</b>。
    /// 内部走与 CheckBox 相同的选择入口，因此行点击与勾选的行为、事件时机一致。</summary>
    public void ToggleItemSelection(object item)
    {
        if (!IsMultiSelect || item == null) return;
        try
        {
            var newState = !(SelectedItems?.Contains(item) ?? false);
            // 使用统一入口，确保行点击与 CheckBox 行为一致（立即更新 CheckBox 与触发事件）
            RequestSelectionChange(item, newState);
        }
        catch
        {
            // 静默处理异常
        }
    }

    private void UpdateSingleSelection()
    {
        try
        {
            if (SelectedItem != null && !string.IsNullOrEmpty(ValueMember))
            {
                var value = GetPropertyValue(SelectedItem, ValueMember);
                SelectedValue = value;
            }
            else
            {
                SelectedValue = SelectedItem;
            }
            UpdateDisplayText();
            // 单选选中变化：同步已实现下拉项容器的 :selected 伪类（背景由样式驱动）
            SyncRealizedItemContainers();
        }
        finally
        {
        }
    }

    private void UpdateMultiSelection()
    {
        try
        {
            UpdateSelectedValues();
            UpdateDisplayText();
            // 多选选中变化：同步已实现下拉项容器（选中伪类 + 复选框勾选）
            SyncRealizedItemContainers();
        }
        finally
        {
        }
    }

    private void ClearSelection()
    {
        try
        {
            SelectedItem = null;
            SelectedValue = null;
            SelectedItems?.Clear();
            SelectedValues?.Clear();
        }
        finally
        {
        }
    }

    private void UpdateSelectedValues()
    {
        if (SelectedItems != null && SelectedValues != null)
        {
            SelectedValues.Clear();
            
            foreach (var item in SelectedItems)
            {
                var value = !string.IsNullOrEmpty(ValueMember) ?
                    GetPropertyValue(item, ValueMember) : item;
                if (value != null)
                    SelectedValues.Add(value);
            }
            UpdateFlagEnumSelectedValue();
        }
    }
    private void UpdateFlagEnumSelectedValue()
    {
        if (SelectedValues == null || SelectedValues.Count == 0) return;

        // 检查是否所有选中值都是同一个枚举类型且为 Flag 枚举
        var firstValue = SelectedValues.FirstOrDefault();
        if (firstValue is Enum firstEnum && IsFlagEnum(firstEnum.GetType()))
        {
            var enumType = firstEnum.GetType();
            var allSameType = SelectedValues.All(v => v != null && v.GetType() == enumType);

            if (allSameType)
            {
                // 合并所有 Flag 值
                long combinedValue = 0;
                foreach (var value in SelectedValues)
                {
                    if (value is Enum enumVal)
                    {
                        combinedValue |= Convert.ToInt64(enumVal);
                    }
                }

                // 更新 SelectedValue 为合并后的 Flag 枚举值
                var combinedEnum = Enum.ToObject(enumType, combinedValue);
                if (!Equals(SelectedValue, combinedEnum))
                {
                    SelectedValue = combinedEnum;
                }
            }
        }
    }
    private void UpdateSelectionByValue()
    {
        if (ItemsSource == null || SelectedValue == null) return;
        
        foreach (var item in ItemsSource)
        {
            var itemValue = !string.IsNullOrEmpty(ValueMember) ?
                GetPropertyValue(item, ValueMember) : item;
                
            if (itemValue != null && itemValue.Equals(SelectedValue))
            {
                if (!Equals(SelectedItem, item))
                    SelectedItem = item;
                return;
            }
        }
        
        SelectedItem = null;
    }

    private void HandleMultiSelectValueChanged(object? newValue)
    {
        // 简化的多选值处理
        if (newValue == null)
        {
            if (SelectedItems?.Count > 0 || SelectedValues?.Count > 0)
                ClearSelection();
        }
        if (newValue is Enum enumValue && IsFlagEnum(enumValue.GetType()))
        {
            HandleFlagEnumValue(enumValue);
            return;
        }
    }
    private void HandleFlagEnumValue(Enum flagValue)
    {
        if (ItemsSource == null) return;

        try
        {
            // 确保集合已初始化
            if (SelectedItems == null)
            {
                SelectedItems = new ObservableCollection<object>();
                SelectedItems.CollectionChanged += OnSelectedItemsCollectionChanged;
            }

            if (SelectedValues == null)
            {
                SelectedValues = new ObservableCollection<object>();
            }

            // 清空现有选择
            SelectedItems.Clear();
            SelectedValues.Clear();

            // 获取 Flag 枚举的所有设置位
            var flagType = flagValue.GetType();
            var allFlags = Enum.GetValues(flagType).Cast<Enum>();

            foreach (var flag in allFlags)
            {
                var numericValue = Convert.ToInt64(flag);
                if (numericValue != 0 && flagValue.HasFlag(flag))
                {
                    // 在 ItemsSource 中找到对应的项
                    foreach (var item in ItemsSource)
                    {
                        var itemValue = !string.IsNullOrEmpty(ValueMember) ?
                            GetPropertyValue(item, ValueMember) : item;

                        if (itemValue != null && itemValue.Equals(flag))
                        {
                            SelectedItems.Add(item);
                            SelectedValues.Add(itemValue);
                            break;
                        }
                    }
                }
            }

            UpdateDisplayText();
        }
        catch (Exception ex)
        {
            // 记录错误但不中断程序
            System.Diagnostics.Debug.WriteLine($"Flag enum handling error: {ex.Message}");
        }
    }

    private bool IsFlagEnum(Type enumType)
    {
        return enumType.IsEnum &&
               enumType.GetCustomAttributes(typeof(FlagsAttribute), false).Length > 0;
    }
    private void InitializeSelection()
    {
        if (IsMultiSelect)
        {
            if (SelectedValues?.Count > 0 && (SelectedItems == null || SelectedItems.Count == 0))
                UpdateMultiSelectionFromValues();
        }
        else
        {
            if (SelectedValue != null && SelectedItem == null)
                UpdateSelectionByValue();
        }
        
        UpdateDisplayText();
    }

    private void UpdateMultiSelectionFromValues()
    {
        if (ItemsSource == null || SelectedValues == null) return;
        try
        {
            SelectedItems ??= new ObservableCollection<object>();
            SelectedItems.Clear();

            foreach (var value in SelectedValues)
            {
                foreach (var item in ItemsSource)
                {
                    var itemValue = !string.IsNullOrEmpty(ValueMember) ?
                        GetPropertyValue(item, ValueMember) : item;

                    if (itemValue != null && itemValue.Equals(value))
                    {
                        SelectedItems.Add(item);
                        break;
                    }
                }
            }

            UpdateDisplayText();
        }
        finally
        {
        }
    }

    private void ExecuteSelectionChangedCommand(SelectionChangedEventArgs e)
    {
        if (SelectionChangedCommand?.CanExecute(SelectionChangedCommandParameter ?? e) == true)
            SelectionChangedCommand.Execute(SelectionChangedCommandParameter ?? e);
    }

    #endregion
}