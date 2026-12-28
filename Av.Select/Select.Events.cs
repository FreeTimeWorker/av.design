using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;

namespace Av.Select;

/// <summary>
/// Select 控件的事件处理部分
/// </summary>
public partial class Select
{
    // 新增: 判断来源是否是清除按钮或其子元素
    private bool IsFromClearButton(Visual? source)
    {
        if (source == null || _clearButton == null) return false;
        var current = source;
        while (current != null)
        {
            if (ReferenceEquals(current, _clearButton)) return true;
            current = current.GetVisualParent() as Visual;
        }
        return false;
    }

    #region Global Event Handling
    /// <summary>
    /// 设置全局点击，在下拉框外部点击，关闭弹出层
    /// </summary>
    private void AttachGlobalPointerHandler()
    {
        if (!_isGlobalPointerHandlerAttached)
        {
            // 获取顶级窗口来监听全局点击
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel != null)
            {
                topLevel.AddHandler(PointerPressedEvent, OnGlobalPointerPressed, RoutingStrategies.Tunnel);
                _isGlobalPointerHandlerAttached = true;
            }
        }
    }

    private void DetachGlobalPointerHandler()
    {
        if (_isGlobalPointerHandlerAttached)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel != null)
            {
                topLevel.RemoveHandler(PointerPressedEvent, OnGlobalPointerPressed);
                _isGlobalPointerHandlerAttached = false;
            }
        }
    }
    /// <summary>
    /// 外部窗口失去焦点后，需要关闭下拉框
    /// </summary>
    private void AttachWindowDeactivationHandler()
    {
        if (!_isWindowDeactivationHandlerAttached)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is WindowBase window)
            {
                window.Deactivated += OnWindowDeactivated;
                _isWindowDeactivationHandlerAttached = true;
            }
        }
    }

    private void DetachWindowDeactivationHandler()
    {
        if (_isWindowDeactivationHandlerAttached)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is WindowBase window)
            {
                window.Deactivated -= OnWindowDeactivated;
                _isWindowDeactivationHandlerAttached = false;
            }
        }
    }

    private void AttachScrollHandler()
    {
        if (!_isScrollHandlerAttached)
        {
            // 查找所有父级ScrollViewer并监听滚动事件
            var scrollViewers = FindAncestorsOfType<ScrollViewer>().ToList();

            if (scrollViewers.Any())
            {
                _parentScrollViewers = scrollViewers;
                foreach (var scrollViewer in scrollViewers)
                {
                    scrollViewer.ScrollChanged += OnParentScrollChanged;
                }
                _isScrollHandlerAttached = true;
            }
        }
    }

    private void DetachScrollHandler()
    {
        if (_isScrollHandlerAttached && _parentScrollViewers != null)
        {
            foreach (var scrollViewer in _parentScrollViewers)
            {
                scrollViewer.ScrollChanged -= OnParentScrollChanged;
            }
            _parentScrollViewers = null;
            _isScrollHandlerAttached = false;
        }
    }

    /// <summary>
    /// 查找指定类型的所有祖先元素
    /// </summary>
    private IEnumerable<T> FindAncestorsOfType<T>() where T : class
    {
        var parent = this.GetVisualParent();
        while (parent != null)
        {
            if (parent is T result)
            {
                yield return result;
            }
            parent = parent.GetVisualParent();
        }
    }

    #endregion

    #region Event Handlers

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == PlaceholderProperty || e.Property == SelectedItemProperty ||
            e.Property == SelectedItemsProperty || e.Property == IsMultiSelectProperty ||
            e.Property == DisplayFormatterProperty)
        {
            SyncAutomationLabels();
        }
        if (e.Property == IsDropDownOpenProperty)
        {
            SyncAutomationStatus();
        }

        // 使用标志位避免重复更新
        var needsDisplayUpdate = false;
        var needsItemsUpdate = false;
        var needsSelectionUpdate = false;

        if (e.Property == ItemsSourceProperty)
        {
            needsItemsUpdate = true;
            needsDisplayUpdate = true;
        }
        else if (e.Property == IsMultiSelectProperty)
        {
            // 立即处理模式切换，确保UI响应迅速
            HandleModeSwitch();
            return;
        }
        else if (e.Property == IsFilterEnabledProperty)
        {
            // 筛选开关变化时，更新控件状态
            Dispatcher.UIThread.Post(() =>
            {
                UpdateFilterControlsState();
            }, DispatcherPriority.Background);
            return;
        }
        else if (e.Property == SelectedItemProperty && !IsMultiSelect)
        {
            needsSelectionUpdate = true;
            needsDisplayUpdate = true;
        }
        else if (e.Property == SelectedItemsProperty && IsMultiSelect)
        {
            // 处理SelectedItems属性变更
            // 移除旧集合的事件监听
            if (e.OldValue is ObservableCollection<object> oldCollection)
            {
                oldCollection.CollectionChanged -= OnSelectedItemsCollectionChanged;
            }

            // 添加新集合的事件监听
            if (e.NewValue is ObservableCollection<object> newCollection)
            {
                newCollection.CollectionChanged += OnSelectedItemsCollectionChanged;
            }

            needsSelectionUpdate = true;
            needsDisplayUpdate = true;
        }
        else if (e.Property == SelectedValueProperty)
        {
            needsSelectionUpdate = true;
            needsDisplayUpdate = true;
        }
        else if (e.Property == IsDropDownOpenProperty)
        {
            if ((bool)(e.NewValue ?? false))
            {
                _lastDropDownOpenTime = DateTime.Now;
                OnDropDownOpened();
            }
            else
                OnDropDownClosed();
            return;
        }
        else if (e.Property == ItemTemplateProperty)
        {
            // 模板变化需要延迟处理，避免立即重建
            Dispatcher.UIThread.Post(() =>
            {
                UpdateItemTemplate();
            }, DispatcherPriority.Background);
            return;
        }
        else if (e.Property == DropDownContentProperty || e.Property == DropDownContentTemplateProperty)
        {
            // 让位内容/包装模板变化：实时交换 Popup 列表区宿主（模板未应用时由 OnApplyTemplate 兜底）
            Dispatcher.UIThread.Post(() => UpdateDropDownContentHost(), DispatcherPriority.Background);
            return;
        }
        else if (e.Property == IsClearEnabledProperty)
        {
            Dispatcher.UIThread.Post(() => UpdateClearButtonVisibility(), DispatcherPriority.Background);
        }
        else if (e.Property == DisplayFormatterProperty)
        {
            // 回显文本由代码写入（非绑定），formatter 变化需重算；下拉项文本走模板 MultiBinding 自动重算
            needsDisplayUpdate = true;
        }

        // 批量处理更新，避免多次重建
        if (needsItemsUpdate || needsSelectionUpdate || needsDisplayUpdate)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (needsItemsUpdate)
                    UpdateItemsControlItems();

                if (needsSelectionUpdate)
                {
                    if (e.Property == SelectedValueProperty)
                    {
                        if (IsMultiSelect)
                            HandleMultiSelectValueChanged(e.NewValue);
                        else
                            UpdateSelectionByValue();
                    }
                    else if (e.Property == SelectedItemsProperty)
                    {
                        UpdateMultiSelection();
                    }
                    else if (e.Property == SelectedItemProperty)
                    {
                        UpdateSingleSelection();
                    }
                }

                if (needsDisplayUpdate)
                    UpdateDisplayText();
                UpdateClearButtonVisibility();
            }, DispatcherPriority.Background);
        }
    }

    /// <summary>
    /// 处理模式切换 - 解决运行时切换问题的核心方法
    /// </summary>
    private void HandleModeSwitch()
    {
        // 立即更新模式可见性
        UpdateModeVisibility();

        // 如果切换到多选模式，确保现有选择转换为多选格式
        if (IsMultiSelect)
        {
            // 将单选的SelectedItem转换为多选格式
            ConvertSingleSelectionToMulti();

            // 立即显示Tags，不等待下拉框关闭
            Dispatcher.UIThread.Post(() =>
            {
                UpdateTagsDisplayInternal();
                if (_multiSelectContainer != null)
                    _multiSelectContainer.IsVisible = true;
            }, DispatcherPriority.Render); // 使用Render优先级确保立即显示
        }
        else
        {
            // 从多选切换到单选：清除多选状态，保留第一个选中项
            ConvertMultiSelectionToSingle();
        }

        // 重新应用模板以添加/移除 CheckBox
        Dispatcher.UIThread.Post(() =>
        {
            UpdateItemTemplate();
            UpdateFilterControlsState();

            // 如果下拉框是打开的，强制刷新内容
            if (IsDropDownOpen)
            {
                RefreshDropDownContent();
            }
            UpdateClearButtonVisibility();
        }, DispatcherPriority.Background);
    }

    /// <summary>
    /// 将单选状态转换为多选状态
    /// </summary>
    private void ConvertSingleSelectionToMulti()
    {
        if (SelectedItem != null && (SelectedItems == null || !SelectedItems.Contains(SelectedItem)))
        {
            if (SelectedItems == null)
            {
                SelectedItems = new ObservableCollection<object>();
                // 重新绑定事件监听
                SelectedItems.CollectionChanged += OnSelectedItemsCollectionChanged;
            }

            SelectedItems.Add(SelectedItem);

            // 同步SelectedValues
            if (SelectedValues == null)
            {
                SelectedValues = new ObservableCollection<object>();
            }

            var value = !string.IsNullOrEmpty(ValueMember) ?
                GetPropertyValue(SelectedItem, ValueMember) : SelectedItem;
            if (value != null && !SelectedValues.Contains(value))
            {
                SelectedValues.Add(value);
            }
        }
    }

    /// <summary>
    /// 将多选状态转换为单选状态
    /// </summary>
    private void ConvertMultiSelectionToSingle()
    {
        if (SelectedItems?.Count > 0)
        {
            // 保留第一个选中项作为单选结果
            var firstItem = SelectedItems.First();
            SelectedItem = firstItem;

            // 更新SelectedValue
            var value = !string.IsNullOrEmpty(ValueMember) ?
                GetPropertyValue(firstItem, ValueMember) : firstItem;
            SelectedValue = value;

            // 清空多选集合（但不触发CollectionChanged事件）
            if (SelectedItems is ObservableCollection<object> collection)
            {
                collection.CollectionChanged -= OnSelectedItemsCollectionChanged;
                collection.Clear();
                collection.CollectionChanged += OnSelectedItemsCollectionChanged;
            }

            SelectedValues?.Clear();
        }
        else
        {
            // 没有选中项时清空所有选择
            SelectedItem = null;
            SelectedValue = null;
        }
    }

    /// <summary>
    /// 刷新下拉框内容 - 用于模式切换时的即时更新
    /// </summary>
    private void RefreshDropDownContent()
    {
        if (_itemsControl == null) return;

        // 强制重新应用模板到所有可见项
        foreach (var container in _itemsControl.GetRealizedContainers())
        {
            if (container.DataContext != null)
            {
                // 移除旧容器
                var index = _itemsControl.Items.IndexOf(container.DataContext);
                if (index >= 0)
                {
                    // 强制重新生成项目容器
                    container.DataContext = null;
                    container.DataContext = _itemsControl.Items[index];
                }
            }
        }
    }
    /// <summary>
    /// 确保在所有点击事件中都获得焦点
    /// </summary>
    private void EnsureFocusOnClick()
    {
        // 如果当前没有焦点，尝试获得焦点
        if (!IsFocused && !IsKeyboardFocusWithin)
        {
            Focus();
        }
    }
    private void OnMainBorderPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 如果来源是清除按钮，跳过展开
        if (IsFromClearButton(e.Source as Visual)) return;
        EnsureFocusOnClick();
        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
            e.Handled = true;
        }
    }

    /// <summary>
    /// 统一的选项选择处理方法
    /// 处理来自 ItemsControl 和 SelectItem 的选择事件
    /// </summary>
    private void HandleItemSelection(object item)
    {
        if (item == null) return;

        if (IsMultiSelect)
        {
            // 多选模式：切换选择状态，保持面板打开，立即更新Tag显示
            ToggleItemSelection(item);

            // 如果自定义模板里本身有 CheckBox，手动同步其视觉状态，避免只点行不点checkbox不同步的问题
            Dispatcher.UIThread.Post(() =>
            {
                if (_itemsControl != null)
                {
                    foreach (var container in _itemsControl.GetRealizedContainers())
                    {
                        if (Equals(container.DataContext, item))
                        {
                            var checkBox = FindCheckBoxInVisual(container);
                            if (checkBox != null)
                            {
                                checkBox.IsChecked = SelectedItems?.Contains(item) == true;
                            }
                            break;
                        }
                    }
                }
            }, DispatcherPriority.Background);

            // 立即更新Tag显示，不等待面板关闭
            Dispatcher.UIThread.Post(() =>
            {
                UpdateTagsDisplayInternal();
                if (_multiSelectContainer != null)
                    _multiSelectContainer.IsVisible = true;
            }, DispatcherPriority.Render); // 使用Render优先级确保立即显示
        }
        else
        {
            // 单选模式：选择项目并关闭下拉框
            SelectSingleItem(item);
        }
        UpdateClearButtonVisibility();
    }
    private void OnItemsControlPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 改进的查找逻辑
        var item = FindDataItemFromVisual(e.Source as Visual);
        if (item == null) return;

        // 统一处理选择逻辑
        HandleItemSelection(item);
        e.Handled = true;
    }

    private void OnFilterTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is TextBox filterTextBox)
        {
            // 如果筛选功能被禁用，直接返回
            if (!IsFilterEnabled)
            {
                return;
            }

            // 单选模式下的特殊处理：防止下拉框打开时意外触发过滤
            if (!IsMultiSelect && filterTextBox == _singleModeTextBox)
            {
                // 如果标志为true，跳过此次TextChanged事件
                if (_skipSingleModeTextChanged)
                {
                    return;
                }

                // 单选模式下，只有当下拉框打开且文本不为空时才应用过滤
                if (!IsDropDownOpen || string.IsNullOrEmpty(filterTextBox.Text))
                {
                    return;
                }
            }

            FilterText = filterTextBox.Text;
            ApplyFilter(FilterText);
        }
    }
    private void OnPopupOpened(object? sender, EventArgs e)
    {
        AttachGlobalPointerHandler();
        AttachWindowDeactivationHandler();
        AttachScrollHandler();
    }

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        DetachGlobalPointerHandler();
        DetachWindowDeactivationHandler();
        DetachScrollHandler();
    }

    private void OnDropDownOpened()
    {
        SyncAutomationStatus();

        // 单选模式下的处理
        if (!IsMultiSelect)
        {
            if (IsFilterEnabled)
            {
                if (_singleModeTextBox != null)
                {
                    _singleModeTextBox.IsReadOnly = false;
                }
                // 筛选启用时，确保在下拉框打开时恢复完整的项目列表
                RestoreOriginalItems();
                FilterText = "";
            }
            // 筛选禁用时不需要特殊处理，保持完整项目列表
        }

        if (IsMultiSelect)
        {
            UpdateTagsDisplayInternal();
            // 确保多选容器可见并正确显示Tags
            if (_multiSelectContainer != null)
                _multiSelectContainer.IsVisible = true;
        }

        // 键盘导航支持：下拉框打开时，如果是键盘导航则高亮第一个项目
        if (_isNavigatingWithKeyboard)
        {
            Dispatcher.UIThread.Post(() =>
            {
                var items = GetFilteredItems();
                if (items.Count > 0)
                {
                    // 如果有已选中的项目，高亮第一个选中项，否则高亮第一项
                    int indexToHighlight = 0;

                    if (!IsMultiSelect && SelectedItem != null)
                    {
                        var selectedIndex = items.IndexOf(SelectedItem);
                        if (selectedIndex >= 0)
                        {
                            indexToHighlight = selectedIndex;
                        }
                    }

                    HighlightItem(indexToHighlight);
                }
            }, DispatcherPriority.Background);
        }
        // 让位模式：面板即将打开——加载/定位/刷新由面板自管
        if (IsDropDownContentMode && DropDownContent is IAvSelectDropDownPanel contentPanel)
        {
            contentPanel.OnDropDownOpening();
        }
        UpdateClearButtonVisibility();
    }

    private void OnDropDownClosed()
    {
        SyncAutomationStatus();
        ExitFilterMode();

        if (!IsMultiSelect && IsFilterEnabled && _singleModeTextBox != null)
        {
            _singleModeTextBox.IsReadOnly = true;
        }
        if (IsMultiSelect)
        {
            // 确保Tags在下拉框关闭后仍然显示
            UpdateTagsDisplayInternal();
            if (_multiSelectContainer != null)
                _multiSelectContainer.IsVisible = true;
        }

        // 清理键盘导航状态
        ClearHighlight();
        _isNavigatingWithKeyboard = false;
        // 让位模式：面板已关闭——清理选中高亮/过滤状态由面板自管
        if (IsDropDownContentMode && DropDownContent is IAvSelectDropDownPanel closedPanel)
        {
            closedPanel.OnDropDownClosed();
        }
    }

    private void OnGlobalPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!IsDropDownOpen)
        {
            return;
        }
        if (IsPointerOverThisControl(e))
        {
            return;
        }
        IsDropDownOpen = false;
        e.Handled = false; // 不阻止其他控件处理该事件
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        // 窗口失去焦点时关闭下拉框 (处理Alt+Tab等情况)
        if (IsDropDownOpen)
        {
            IsDropDownOpen = false;
        }
    }

    // 添加时间记录来防止刚打开就关闭
    private DateTime _lastDropDownOpenTime = DateTime.MinValue;

    private void OnParentScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        // 如果下拉框刚打开（100ms内），忽略滚动事件
        if (IsDropDownOpen && (DateTime.Now - _lastDropDownOpenTime).TotalMilliseconds < 100)
        {
            return;
        }
        if (IsDropDownOpen && _popup != null)
        {
            // 判断Select控件是否在可视区域内
            var root = TopLevel.GetTopLevel(this) as Visual;
            if (root != null)
            {
                // 获取Select在root中的左上角坐标
                var topLeft = this.TranslatePoint(new Point(0, 0), root) ?? new Point(0, 0);
                var selectBounds = new Rect(topLeft, this.Bounds.Size);
                var rootBounds = new Rect(0, 0, root.Bounds.Width, root.Bounds.Height);

                // 如果完全不可见，则关闭下拉
                if (!rootBounds.Intersects(selectBounds))
                {
                    IsDropDownOpen = false;
                    return;
                }
            }

            // 强制刷新Popup位置
            var oldTarget = _popup.PlacementTarget;
            _popup.PlacementTarget = null;
            _popup.PlacementTarget = oldTarget;
            _popup.InvalidateVisual();
        }
    }

    /// <summary>
    /// 改进的数据项查找方法，支持自定义模板
    /// </summary>
    private object? FindDataItemFromVisual(Visual? visual)
    {
        var current = visual;
        while (current != null)
        {
            // 查找具有 DataContext 的控件
            if (current is Control { DataContext: not null } control)
            {
                var dataContext = control.DataContext;

                // 检查是否是我们的数据项
                var currentItemsSource = IsDropDownOpen && _filteredItems != null ?
                    _filteredItems.Cast<object>() :
                    ItemsSource?.Cast<object>();

                if (currentItemsSource?.Contains(dataContext) == true)
                    return dataContext;
            }

            // 继续向上查找
            current = current.GetVisualParent();
        }
        return null;
    }

    #endregion

    #region Template Event Setup

    private void CleanupOldEvents()
    {
        //this.LayoutUpdated-=OnLayoutUpdated;
        this.RemoveHandler(PointerPressedEvent, OnDirectPointerPressed);
        if (_popup != null)
        {
            _popup.Opened -= OnPopupOpened;
            _popup.Closed -= OnPopupClosed;
        }
        if (_singleModeTextBox != null)
        {
            _singleModeTextBox.TextChanged -= OnFilterTextChanged;
            _singleModeTextBox.GotFocus -= OnTextBoxGotFocus;
            _singleModeTextBox.PointerPressed -= OnTextBoxPointerPressed;
        }
        if (_multiFilterTextBox != null)
        {
            _multiFilterTextBox.TextChanged -= OnFilterTextChanged;
            _multiFilterTextBox.GotFocus -= OnTextBoxGotFocus;
            _multiFilterTextBox.PointerPressed -= OnTextBoxPointerPressed;
        }
        if (_mainBorder != null)
        {
            _mainBorder.RemoveHandler(PointerPressedEvent, OnMainBorderPointerPressed);
        }
        if (_itemsControl != null)
        {
            _itemsControl.RemoveHandler(PointerPressedEvent, OnItemsControlPointerPressed);
        }
        if (_tagPanel != null)
        {
            _tagPanel.RemoveHandler(PointerPressedEvent, OnTagPanelPointerPressed);
        }
        if (_multiSelectContainer != null)
        {
            _multiSelectContainer.RemoveHandler(PointerPressedEvent, OnMultiSelectContainerPointerPressed);
        }
        if (_tagScrollViewer != null)
        {
            _tagScrollViewer.RemoveHandler(PointerPressedEvent, OnTagScrollViewerPointerPressed);
        }
    }
    /// <summary>
    /// 移除全局事件处理
    /// </summary>
    private void ClearGlobalEvent()
    {
        DetachGlobalPointerHandler();
        DetachWindowDeactivationHandler();
        DetachScrollHandler();
    }

    private void SetupEventHandlers()
    {
        // Popup 事件
        if (_popup != null)
        {
            _popup.Opened += OnPopupOpened;
            _popup.Closed += OnPopupClosed;
            _popup.PlacementTarget = this;
        }
        //LayoutUpdated += OnLayoutUpdated;
        // 筛选文本框事件
        SetupTextBoxEvents();

        // 各个容器的点击事件 - 全部明确定义
        SetupContainerEvents();

        // 下拉列表项事件
        if (_itemsControl != null)
        {
            _itemsControl.AddHandler(PointerPressedEvent, OnItemsControlPointerPressed, RoutingStrategies.Bubble);
        }
        this.AddHandler(PointerPressedEvent, OnDirectPointerPressed, RoutingStrategies.Direct);
    }
    //private void OnLayoutUpdated(object? sender, EventArgs e)
    //{
    //    Dispatcher.UIThread.Post(() =>
    //    {
    //        CleanupOldEvents();
    //        SetupEventHandlers();
    //    }, DispatcherPriority.Background);
    //}
    private void OnDirectPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 如果来源是清除按钮，且当前关闭，则不展开
        if (IsFromClearButton(e.Source as Visual)) return;
        EnsureFocusOnClick();
        if (IsDropDownOpen) return;
        var position = e.GetPosition(this);
        var bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        if (bounds.Contains(position))
        {
            IsDropDownOpen = true;
            e.Handled = true;
        }
    }

    /// <summary>
    /// 设置文本框相关事件 - 确保筛选文本框的所有交互都能正确展开下拉框
    /// </summary>
    private void SetupTextBoxEvents()
    {
        // 单选模式文本框
        if (_singleModeTextBox != null)
        {
            _singleModeTextBox.TextChanged += OnFilterTextChanged;
            _singleModeTextBox.GotFocus += OnTextBoxGotFocus;
            _singleModeTextBox.PointerPressed += OnTextBoxPointerPressed;
        }

        // 多选模式筛选文本框
        if (_multiFilterTextBox != null)
        {
            _multiFilterTextBox.TextChanged += OnFilterTextChanged;
            _multiFilterTextBox.GotFocus += OnTextBoxGotFocus;
            _multiFilterTextBox.PointerPressed += OnTextBoxPointerPressed;
        }
    }

    /// <summary>
    /// 设置所有容器的点击事件 - 确保任何区域都能稳定展开下拉框
    /// </summary>
    private void SetupContainerEvents()
    {
        // 主边框 - 最外层容器
        if (_mainBorder != null)
        {
            _mainBorder.AddHandler(PointerPressedEvent, OnMainBorderPointerPressed, RoutingStrategies.Tunnel);
        }

        // 多选容器 - 包含标签和筛选框的容器
        if (_multiSelectContainer != null)
        {
            _multiSelectContainer.AddHandler(PointerPressedEvent, OnMultiSelectContainerPointerPressed, RoutingStrategies.Tunnel);
        }

        // 标签面板 - 显示选中标签的面板
        if (_tagPanel != null)
        {
            _tagPanel.AddHandler(PointerPressedEvent, OnTagPanelPointerPressed, RoutingStrategies.Tunnel);
        }

        // 标签滚动视图 - 标签面板的滚动容器
        if (_tagScrollViewer != null)
        {
            _tagScrollViewer.AddHandler(PointerPressedEvent, OnTagScrollViewerPointerPressed, RoutingStrategies.Tunnel);
        }
    }

    #endregion

    #region 新增的事件处理方法

    /// <summary>
    /// 文本框获得焦点时展开下拉框
    /// </summary>
    private void OnTextBoxGotFocus(object? sender, FocusChangedEventArgs e)
    {
        EnsureFocusOnClick();
        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
    }

    /// <summary>
    /// 文本框被点击时展开下拉框 - 确保即使焦点事件被阻止也能正常工作
    /// </summary>
    private void OnTextBoxPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        EnsureFocusOnClick();
        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
        // 不设置 e.Handled = true，允许文本框正常处理光标定位等
    }

    /// <summary>
    /// 多选容器点击事件 - 点击多选区域空白处展开下拉框
    /// </summary>
    private void OnMultiSelectContainerPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 检查是否点击在标签或筛选文本框上，如果是则不处理
        if (IsClickOnInteractiveElement(e.Source as Visual))
        {
            return;
        }
        EnsureFocusOnClick();
        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
        e.Handled = true;
    }

    /// <summary>
    /// 标签面板点击事件 - 点击标签区域空白处展开下拉框
    /// </summary>
    private void OnTagPanelPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 检查是否点击在标签按钮上，如果是则不处理
        if (IsClickOnTag(e.Source as Visual))
        {
            return;
        }
        EnsureFocusOnClick();
        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
        e.Handled = true;
    }

    /// <summary>
    /// 标签滚动视图点击事件 - 确保滚动区域也能展开下拉框
    /// </summary>
    private void OnTagScrollViewerPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 检查是否点击在标签按钮上，如果是则不处理
        if (IsClickOnTag(e.Source as Visual))
        {
            return;
        }
        if (!IsDropDownOpen)
        {
            IsDropDownOpen = true;
        }
        e.Handled = true;
    }

    /// <summary>
    /// 检查点击是否在交互元素上（标签删除按钮、筛选文本框等）
    /// </summary>
    private bool IsClickOnInteractiveElement(Visual? source)
    {
        if (source == null) return false;

        var current = source;
        while (current != null)
        {
            // 检查是否是标签删除按钮
            if (current is Button)
            {
                return true;
            }

            // 检查是否是筛选文本框
            if (current == _multiFilterTextBox || current == _singleModeTextBox)
            {
                return true;
            }

            // 检查是否是其他交互控件
            if (current is TextBox || current is ComboBox || current is CheckBox)
            {
                return true;
            }

            current = current.GetVisualParent() as Visual;
        }

        return false;
    }

    /// <summary>
    /// 检查点击是否在标签按钮上
    /// </summary>
    private bool IsClickOnTag(Visual? source)
    {
        if (source == null) return false;

        var current = source;
        while (current != null)
        {
            // 检查是否是标签相关的按钮
            if (current is Button button)
            {
                // 可以通过 DataContext 或其他方式进一步判断是否是标签按钮
                return true;
            }

            current = current.GetVisualParent() as Visual;
        }

        return false;
    }

    #endregion
}