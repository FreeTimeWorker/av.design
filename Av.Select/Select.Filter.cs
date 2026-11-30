using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;

namespace Av.Select;

/// <summary>
/// Select 控件的筛选逻辑部分
/// </summary>
public partial class Select
{
    #region Filter Logic
    
    /// <summary>
    /// 应用筛选
    /// </summary>
    private void ApplyFilter(string? filterText)
    {
        // 让位模式（DropDownContent 非空）：过滤不再替换内部 ItemsSource，转发给面板契约执行
        if (IsDropDownContentMode)
        {
            if (DropDownContent is IAvSelectDropDownPanel contentPanel)
            {
                contentPanel.ApplyFilter(filterText);
            }
            return;
        }

        // 确保ItemsControl存在
        if (_itemsControl == null) return;

        // 保存原始数据源
        if (_originalItemsSource == null && ItemsSource != null)
            _originalItemsSource = ItemsSource;

        try
        {
            if (string.IsNullOrWhiteSpace(filterText))
            {
                // 没有筛选条件，恢复原始项目
                RestoreOriginalItems();
                return;
            }

            // 确保有原始数据源
            if (_originalItemsSource == null) return;

            // 执行筛选逻辑
            var filteredItems = PerformFilter(_originalItemsSource, filterText);
            _filteredItems = filteredItems;
            _itemsControl.ItemsSource = _filteredItems;

            // 清除键盘导航状态，因为项目列表已更改
            ClearHighlight();
        }
        catch
        {
            // 出错时恢复原始项目
            RestoreOriginalItems();
        }
    }

    /// <summary>
    /// 执行具体的筛选操作
    /// </summary>
    private List<object> PerformFilter(IEnumerable originalItems, string filterText)
    {
        var filteredItems = new List<object>();
        var searchText = filterText.ToLowerInvariant().Trim();

        foreach (var item in originalItems)
        {
            if (item == null) continue;

            var displayText = GetDisplayText(item).ToLowerInvariant();
            if (displayText.Contains(searchText))
                filteredItems.Add(item);
        }

        return filteredItems;
    }

    /// <summary>
    /// 恢复原始项目列表
    /// </summary>
    private void RestoreOriginalItems()
    {
        if (_itemsControl != null && _originalItemsSource != null)
        {
            _itemsControl.ItemsSource = _originalItemsSource;
            _filteredItems = null;
        }
    }

    /// <summary>
    /// 退出筛选模式
    /// </summary>
    private void ExitFilterMode()
    {
        // 清空筛选文本
        FilterText = "";
        
        // 恢复原始项目列表
        RestoreOriginalItems();
        
        // 清理文本框内容
        if (_singleModeTextBox != null && !IsMultiSelect)
        {
            // 在单选模式下，设置标志防止TextChanged触发过滤
            _skipSingleModeTextChanged = true;
            try
            {
                if (SelectedItem != null)
                {
                    _singleModeTextBox.Text = GetDisplayText(SelectedItem);
                    _singleModeTextBox.PlaceholderText = "";
                }
                else
                {
                    // 没有选中项时，显示 Placeholder
                    _singleModeTextBox.Text = "";
                    _singleModeTextBox.PlaceholderText = Placeholder ?? "请选择...";
                }
            }
            finally
            {
                Dispatcher.UIThread.Post(() =>
                {
                    _skipSingleModeTextChanged = false;
                }, DispatcherPriority.Background);
            }
        }
        if (_multiFilterTextBox != null && IsMultiSelect)
        {
            _multiFilterTextBox.Text = "";
        }
        
        // 更新显示文本
        UpdateDisplayText();
    }

    #endregion
}