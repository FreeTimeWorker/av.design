using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avalonia.Interactivity;
using System.Linq;
using System.Collections.Specialized;
using System.Collections.Generic;

namespace Av.Select;

/// <summary>
/// Select 控件的显示逻辑部分
/// </summary>
public partial class Select
{
    #region 统一状态管理器
    
    /// <summary>
    /// 统一的选择状态管理器
    /// </summary>
    private readonly SelectionStateManager _stateManager = new();
    
    /// <summary>
    /// 选择状态管理器 - 解决所有状态同步问题的核心
    /// </summary>
    private class SelectionStateManager
    {
        private readonly object _lockObject = new object();
        private bool _isSynchronizing = false;
        private readonly Dictionary<object, bool> _pendingStates = new();
        
        /// <summary>
        /// 请求状态变更
        /// </summary>
        public bool RequestStateChange(object item, bool newState, Action<object, bool> actualChangeCallback)
        {
            lock (_lockObject)
            {
                if (_isSynchronizing) return false;
                
                // 记录待处理状态
                _pendingStates[item] = newState;
                
                // 立即执行变更
                actualChangeCallback(item, newState);
                
                return true;
            }
        }
        
        /// <summary>
        /// 同步所有状态
        /// </summary>
        public void SynchronizeAll(IEnumerable<object> selectedItems, Action<Dictionary<object, bool>> syncCallback)
        {
            lock (_lockObject)
            {
                _isSynchronizing = true;
                try
                {
                    var currentStates = selectedItems?.ToDictionary(item => item, item => true) ?? new Dictionary<object, bool>();
                    
                    // 合并待处理状态
                    foreach (var pending in _pendingStates)
                    {
                        if (pending.Value)
                            currentStates[pending.Key] = true;
                        else
                            currentStates.Remove(pending.Key);
                    }
                    
                    syncCallback(currentStates);
                    _pendingStates.Clear();
                }
                finally
                {
                    _isSynchronizing = false;
                }
            }
        }
        
        /// <summary>
        /// 检查是否正在同步
        /// </summary>
        public bool IsSynchronizing => _isSynchronizing;
    }
    
    #endregion

    #region Display Logic

    private void UpdateDisplayText()
    {
        SyncAutomationLabels();

        if (IsMultiSelect)
        {
            UpdateTagsDisplayInternal();
        }
        else
        {
            // 单选模式更新TextBox内容
            UpdateSingleModeDisplayInternal();
        }
    }

    private void UpdateSingleModeDisplayInternal()
    {
        try
        {
            if (_singleModeTextBox == null)
            {
                return;
            }
            
            if (!IsFilterEnabled)
            {
                // 筛选禁用时，始终显示选中项且设为只读
                _skipSingleModeTextChanged = true;
                try
                {
                    _singleModeTextBox.IsReadOnly = true;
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
                return;
            }
            
            if (IsDropDownOpen)
            {
                // 下拉框打开时，显示选中项作为placeholder，清空text，不获得焦点
                // 设置标志，防止TextChanged事件触发意外的过滤
                _skipSingleModeTextChanged = true;
                
                try
                {
                    if (SelectedItem != null)
                    {
                        _singleModeTextBox!.PlaceholderText = GetDisplayText(SelectedItem);
                        _singleModeTextBox!.Text = "";
                    }
                    else
                    {
                        _singleModeTextBox!.PlaceholderText = Placeholder ?? "请选择...";
                        _singleModeTextBox!.Text = "";
                    }
                    _singleModeTextBox!.IsReadOnly = false;
                }
                finally
                {
                    // 延迟重置标志，确保TextChanged事件完成
                    Dispatcher.UIThread.Post(() =>
                    {
                        _skipSingleModeTextChanged = false;
                    }, DispatcherPriority.Background);
                }
            }
            else
            {
                // 下拉框关闭时，显示选中项内容，设为只读
                _skipSingleModeTextChanged = true;
                
                try
                {
                    if (SelectedItem != null)
                    {
                        _singleModeTextBox!.Text = GetDisplayText(SelectedItem);
                        _singleModeTextBox!.PlaceholderText = "";
                    }
                    else
                    {
                        // 没有选中项时，显示 Placeholder
                        _singleModeTextBox!.Text = "";
                        _singleModeTextBox!.PlaceholderText = Placeholder ?? "请选择...";
                    }
                    _singleModeTextBox!.IsReadOnly = true;
                }
                finally
                {
                    // 延迟重置标志
                    Dispatcher.UIThread.Post(() =>
                    {
                        _skipSingleModeTextChanged = false;
                    }, DispatcherPriority.Background);
                }
            }
            _singleModeTextBox.CaretIndex = _singleModeTextBox.Text?.Length ?? 0;
        }
        catch (Exception)
        {
            // 记录异常信息以便调试
            // 确保标志被重置
            _skipSingleModeTextChanged = false;
        }
    }

    private void UpdateTagsDisplayInternal()
    {
        if (!IsMultiSelect || _tagPanel == null) 
        {
            return;
        }
        try
        {
            _tagPanel.IsVisible = true;
            _tagPanel.Children.Clear();
            

            if (SelectedItems?.Count > 0)
            {
                foreach (var item in SelectedItems)
                {
                    try
                    {
                        var tag = CreateTag(item);
                        _tagPanel.Children.Add(tag);
                        
                    }
                    catch (Exception)
                    {

                    }
                }

                // 确保滚动到最后
                ScrollTagsToEnd();
            }
            
            // 更新多选模式 placeholder 的显示状态
            UpdateMultiSelectPlaceholderVisibility();
            
            // 确保多选容器可见
            if (_multiSelectContainer != null)
            {
                _multiSelectContainer.IsVisible = true;
                
            }
        }
        finally
        {
        }
    }

    /// <summary>
    /// 更新多选模式 placeholder 的显示状态
    /// </summary>
    private void UpdateMultiSelectPlaceholderVisibility()
    {
        if (_multiSelectPlaceholder == null) return;

        // 只有在多选模式、筛选禁用、且没有选中项时才显示 placeholder
        bool shouldShowPlaceholder = IsMultiSelect && 
                                   !IsFilterEnabled && 
                                   (SelectedItems?.Count ?? 0) == 0;

        _multiSelectPlaceholder.IsVisible = shouldShowPlaceholder;
        
        // 当显示 placeholder 时，设置正确的文本
        if (shouldShowPlaceholder)
        {
            _multiSelectPlaceholder.Text = Placeholder ?? "请选择...";
        }
    }

    private void ScrollTagsToEnd()
    {
        if (_tagScrollViewer != null)
        {
            Dispatcher.UIThread.Post(() =>
            {
                var extent = _tagScrollViewer.Extent.Width;
                var viewport = _tagScrollViewer.Viewport.Width;
                _tagScrollViewer.Offset = new Avalonia.Vector(extent - viewport, 0);
            }, DispatcherPriority.Background);
        }
    }

    private Border CreateTag(object item)
    {
        var displayText = GetDisplayText(item);
        
        var border = new Border
        {
            BorderThickness = new Thickness(0.5),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(4, 2),
            Margin = new Thickness(2, 1),
            VerticalAlignment = VerticalAlignment.Center,
            BorderBrush = TagBorderBrush,
            Background = TagBackgroundBrush,
        };

        var stack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center
        };

        var textBlock = new TextBlock
        {
            Text = displayText,
            FontSize = 10,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = TagForegroundBrush
        };

        var closeButton = new Button
        {
            Content = "×",
            FontSize = 10,
            Width = 15,
            Height = 15,
            Padding = new Thickness(0),
            Margin = new Thickness(4, 0, 0, 0),
            BorderThickness = new Thickness(0),
            Cursor = new Cursor(StandardCursorType.Hand),
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Foreground = TagCloseButtonForegroundBrush,
            Background = Brushes.Transparent,
        };

        // 设置关闭按钮的悬停效果
        closeButton.PointerEntered += (s, e) =>
        {
            closeButton.Background = TagCloseButtonPointerOverBackgroundBrush;
        };

        closeButton.PointerExited += (s, e) =>
        {
            closeButton.Background = Brushes.Transparent;
        };

        closeButton.Click += (s, e) =>
        {
            // 使用统一状态管理器处理Tag关闭
            RequestSelectionChange(item, false);
        };

        stack.Children.Add(textBlock);
        stack.Children.Add(closeButton);
        border.Child = stack;

        // 支持拖拽滚动
        SetupTagDragScroll(border);
        return border;
    }

    #endregion

    #region 统一状态管理接口

    /// <summary>
    /// 统一的选择状态变更请求入口
    /// </summary>
    private void RequestSelectionChange(object item, bool isSelected)
    {
        if (item == null || SelectedItems == null || !IsMultiSelect) return;

        // 通过状态管理器请求变更
        bool success = _stateManager.RequestStateChange(item, isSelected, (itm, selected) =>
        {
            if (selected)
            {
                if (!SelectedItems.Contains(itm))
                {
                    SelectedItems.Add(itm);
                }
            }
            else
            {
                SelectedItems.Remove(itm);
            }
        });

        if (success)
        {
            // 立即更新Tag显示
            Dispatcher.UIThread.Post(() =>
            {
                UpdateTagsDisplayInternal();
                if (_multiSelectContainer != null)
                    _multiSelectContainer.IsVisible = true;
            }, DispatcherPriority.Render); // 使用Render优先级确保立即显示
            
            // 触发UI同步和事件
            Dispatcher.UIThread.Post(() =>
            {
                SynchronizeAllStates();
                
                // 触发选择变化事件
                var args = new SelectionChangedEventArgs(SelectionChangedEvent,
                    isSelected ? Array.Empty<object>() : new[] { item },
                    isSelected ? new[] { item } : Array.Empty<object>());
                RaiseEvent(args);
                ExecuteSelectionChangedCommand(args);
            }, DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// 同步所有状态 - 通过状态管理器统一协调
    /// </summary>
    private void SynchronizeAllStates()
    {
        if (!IsMultiSelect || _stateManager.IsSynchronizing) return;

        _stateManager.SynchronizeAll(SelectedItems!, currentStates =>
        {
            // 1. 同步Tags
            UpdateTagsDisplayInternal();

            // 2. 同步所有已实现下拉项容器（选中伪类 + 复选框勾选）
            SyncRealizedItemContainers();

            // 3. 更新SelectedValues
            UpdateSelectedValues();
        });
    }

    /// <summary>
    /// 同步所有已实现下拉项容器的选中状态（容器 :selected + 默认 SelectItem 内容 + 复选框勾选）。
    /// </summary>
    private void SyncRealizedItemContainers()
    {
        if (_itemsControl == null) return;

        foreach (var container in _itemsControl.GetRealizedContainers())
        {
            var itemContainer = ResolveItemContainer(container);
            if (itemContainer != null)
            {
                SyncItemContainerState(itemContainer);
            }
        }
    }

    /// <summary>
    /// 同步单个下拉项容器：选中状态（容器 :selected 伪类 + 默认 SelectItem 内容 IsSelected）+ 复选框勾选。
    /// <para>
    /// SelectItem.IsSelected 不能依赖 XAML MultiBinding 驱动：SelectedItems 是同一集合实例，
    /// 集合内容增删不触发 MultiBinding 重算（仅 SelectedItem 属性/集合整体替换会），多选勾选后将永不更新。
    /// 因此由 Select 在选中变化时统一代码同步（单选/多选共用通道）。
    /// </para>
    /// </summary>
    private void SyncItemContainerState(SelectItemContainer itemContainer)
    {
        if (itemContainer?.DataContext == null) return;

        bool isSelected = IsMultiSelect
            ? (SelectedItems?.Contains(itemContainer.DataContext) ?? false)
            : Equals(SelectedItem, itemContainer.DataContext);

        itemContainer.IsSelected = isSelected;

        // 默认 SelectItem 内容：IsSelected 同步驱动 accent 文字 + 右端勾样式
        if (itemContainer.Content is SelectItem selectItem)
        {
            selectItem.IsSelected = isSelected;
        }

        // 多选补复选框场景：同步勾选（直接赋值，依赖状态管理器避免事件循环）
        if (IsMultiSelect)
        {
            var checkBox = FindCheckBoxInVisual(itemContainer);
            if (checkBox != null)
            {
                SetCheckBoxStateWithoutEvent(checkBox, isSelected);
            }
        }
    }

    /// <summary>
    /// 设置CheckBox状态而不触发事件
    /// </summary>
    private void SetCheckBoxStateWithoutEvent(CheckBox checkBox, bool isChecked)
    {
        // 简化版本：直接设置属性，依赖状态管理器防止循环
        checkBox.IsChecked = isChecked;
    }

    #endregion

    #region CheckBox事件处理 - 重构版

    /// <summary>
    /// 改进的CheckBox状态变化处理 - 使用统一状态管理
    /// </summary>
    private void HandleCheckBoxStateChanged(object item, bool isChecked)
    {
        if (item == null || _stateManager.IsSynchronizing) return;

        // 通过统一入口处理
        RequestSelectionChange(item, isChecked);
    }

    /// <summary>
    /// SelectedItems集合变更事件处理 - 重构版
    /// </summary>
    private void OnSelectedItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_stateManager.IsSynchronizing) return;

        SyncAutomationLabels();

        // 立即更新Tag显示（多选模式下）
        if (IsMultiSelect)
        {
            Dispatcher.UIThread.Post(() =>
            {
                UpdateTagsDisplayInternal();
                if (_multiSelectContainer != null)
                    _multiSelectContainer.IsVisible = true;
            }, DispatcherPriority.Render); // 使用Render优先级确保立即显示
        }

        // 延迟同步其他状态，避免在集合变更过程中同时修改
        Dispatcher.UIThread.Post(() =>
        {
            SynchronizeAllStates();
        }, DispatcherPriority.Loaded);
        
        // 新增：更新清除按钮可见性
        UpdateClearButtonVisibility();
    }

    #endregion

    #region 保持现有方法兼容性

    /// <summary>
    /// 刷新下拉面板中所有下拉项容器的状态（选中伪类 / 复选框勾选）。背景色由容器伪类样式驱动，此处无需刷色。
    /// </summary>
    private void RefreshDropDownItemsBackground()
    {
        SyncRealizedItemContainers();
    }

    /// <summary>
    /// 同步单个下拉项容器的选中状态（容器创建时初始化，语义同 SyncItemContainerState）。
    /// </summary>
    private void UpdateItemContainerState(SelectItemContainer container)
        => SyncItemContainerState(container);

    /// <summary>
    /// 从 ItemsControl 容器（ContentPresenter）解析 SelectItemContainer；无包装时容器自身即是。
    /// </summary>
    private static SelectItemContainer? ResolveItemContainer(Control container)
        => container switch
        {
            ContentPresenter { Child: SelectItemContainer child } => child,
            SelectItemContainer direct => direct,
            _ => null
        };

    /// <summary>
    /// 在视觉树中查找 CheckBox
    /// </summary>
    /// <param name="parent">父控件</param>
    /// <returns>找到的 CheckBox，如果没有则返回 null</returns>
    private CheckBox? FindCheckBoxInVisual(Control parent)
    {
        if (parent is CheckBox checkBox)
            return checkBox;

        foreach (var child in parent.GetVisualChildren().OfType<Control>())
        {
            var result = FindCheckBoxInVisual(child);
            if (result != null)
                return result;
        }

        return null;
    }

    private void SetupTagDragScroll(Border tag)
    {
        if (_tagScrollViewer == null) return;
        PointerPoint? startPoint = null;
        double startOffset = 0;
        bool isDragging = false;

        tag.PointerPressed += (s, e) =>
        {
            if (e.GetCurrentPoint(tag).Properties.IsLeftButtonPressed)
            {
                startPoint = e.GetCurrentPoint(_tagScrollViewer);
                startOffset = _tagScrollViewer.Offset.X;
                isDragging = true;
                e.Handled = true;
            }
        };

        tag.PointerMoved += (s, e) =>
        {
            if (startPoint.HasValue && isDragging)
            {
                var currentPoint = e.GetCurrentPoint(_tagScrollViewer);
                var deltaX = startPoint.Value.Position.X - currentPoint.Position.X;
                var newOffset = startOffset + deltaX;
                _tagScrollViewer.Offset = _tagScrollViewer.Offset.WithX(Math.Max(0, newOffset));
                e.Handled = true;
            }
        };

        tag.PointerReleased += (s, e) =>
        {
            if (startPoint.HasValue && isDragging)
            {
                startPoint = null;
                isDragging = false;
                e.Handled = true;
            }
        };
    }

    private void UpdateItemsControlItems()
    {
        if (_itemsControl != null)
            _itemsControl.ItemsSource = ItemsSource;
    }

    #endregion
}