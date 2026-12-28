using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Av.Select;

/// <summary>
/// Select 控件的无障碍和键盘导航支持
/// </summary>
public partial class Select
{
    #region Private Fields for Accessibility

    /// <summary>
    /// 当前高亮的项目索引（用于键盘导航）
    /// </summary>
    private int _highlightedIndex = -1;

    /// <summary>
    /// 当前高亮的项目容器
    /// </summary>
    private SelectItemContainer? _highlightedWrapper = null;

    /// <summary>
    /// 是否正在使用键盘导航
    /// </summary>
    private bool _isNavigatingWithKeyboard = false;

    private string? _autoAutomationName;
    private string? _autoItemStatus;
    private string? _autoHelpText;

    /// <summary>同步默认无障碍名称与帮助文本（不覆盖调用方显式设置的值）。</summary>
    private void SyncAutomationLabels()
    {
        var currentName = AutomationProperties.GetName(this);
        var currentHelp = AutomationProperties.GetHelpText(this);

        var placeholder = string.IsNullOrWhiteSpace(Placeholder) ? null : Placeholder!.Trim();
        var selectedText = BuildSelectedText();
        string nextName;
        string? nextHelp;
        if (placeholder != null)
        {
            nextName = placeholder;
            nextHelp = selectedText;
        }
        else if (selectedText != null)
        {
            nextName = selectedText;
            nextHelp = null;
        }
        else
        {
            nextName = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "选择框";
            nextHelp = null;
        }

        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        if (string.IsNullOrEmpty(currentHelp) || currentHelp == _autoHelpText)
        {
            _autoHelpText = nextHelp;
            if (nextHelp == null)
            {
                if (!string.IsNullOrEmpty(currentHelp)) AutomationProperties.SetHelpText(this, string.Empty);
            }
            else if (currentHelp != nextHelp)
            {
                AutomationProperties.SetHelpText(this, nextHelp);
            }
        }
    }

    private string? BuildSelectedText()
    {
        if (IsMultiSelect)
        {
            if (SelectedItems is { Count: > 0 })
            {
                var parts = SelectedItems.Select(item => GetDisplayText(item))
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .Select(t => t.Trim())
                    .ToArray();
                if (parts.Length > 0) return string.Join("、", parts);
            }
            return null;
        }

        if (SelectedItem != null)
        {
            var text = GetDisplayText(SelectedItem);
            if (!string.IsNullOrWhiteSpace(text)) return text.Trim();
        }
        return null;
    }

    /// <summary>同步弹层展开/折叠状态到无障碍状态字段（不覆盖调用方显式设置的值）。</summary>
    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = IsDropDownOpen ? "已展开" : "已折叠";
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    #endregion

    #region Keyboard Navigation Methods

    /// <summary>
    /// 设置键盘事件处理
    /// </summary>
    private void SetupKeyboardHandlers()
    {
        // 设置控件为可聚焦
        Focusable = true;
        TabIndex = 0;

        // 添加键盘事件处理
        KeyDown += OnSelectKeyDown;
        GotFocus += OnSelectGotFocus;
        LostFocus += OnSelectLostFocus;

        // 为主边框添加键盘事件
        if (_mainBorder != null)
        {
            _mainBorder.KeyDown += OnSelectKeyDown;
        }
    }

    /// <summary>
    /// 处理键盘按下事件
    /// </summary>
    private void OnSelectKeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsEnabled) return;

        // 让位模式（DropDownContent 非空）：外壳键盘只保留「触发框 + 弹层开关」语义——
        // 列表导航/高亮/快速定位不适用（数据在面板内，导航由面板自管）。
        if (IsDropDownContentMode)
        {
            switch (e.Key)
            {
                case Key.Enter:
                case Key.Space:
                    if (!IsDropDownOpen)
                    {
                        IsDropDownOpen = true;
                        e.Handled = true;
                    }
                    break;
                case Key.Escape:
                    if (IsDropDownOpen)
                    {
                        IsDropDownOpen = false;
                        Focus(); // 确保焦点回到Select控件
                        e.Handled = true;
                    }
                    break;
                case Key.Tab:
                    if (IsDropDownOpen)
                    {
                        IsDropDownOpen = false;
                        // 不处理事件，让Tab继续传递给下一个控件
                    }
                    break;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                HandleEnterOrSpace(e);
                break;

            case Key.Escape:
                HandleEscape(e);
                break;

            case Key.Up:
                HandleUpArrow(e);
                break;

            case Key.Down:
                HandleDownArrow(e);
                break;

            case Key.Home:
                HandleHome(e);
                break;

            case Key.End:
                HandleEnd(e);
                break;

            case Key.Tab:
                HandleTab(e);
                break;

            default:
                HandleCharacterKey(e);
                break;
        }
    }

    /// <summary>
    /// 处理回车或空格键
    /// </summary>
    private void HandleEnterOrSpace(KeyEventArgs e)
    {
        if (!IsDropDownOpen)
        {
            // 下拉框未打开时，回车或空格打开下拉框
            IsDropDownOpen = true;
            _isNavigatingWithKeyboard = true;
            e.Handled = true;
        }
        else
        {
            // 下拉框已打开时，选择当前高亮项
            if (_highlightedIndex >= 0)
            {
                var items = GetFilteredItems();
                if (_highlightedIndex < items.Count)
                {
                    var selectedItem = items[_highlightedIndex];
                    
                    if (IsMultiSelect)
                    {
                        // 多选模式：需要特殊处理以确保CheckBox状态同步
                        HandleKeyboardMultiSelection(selectedItem);
                    }
                    else
                    {
                        // 单选模式：直接处理选择
                        HandleItemSelection(selectedItem);
                        IsDropDownOpen = false;
                        Focus(); // 保持焦点在Select控件上
                    }
                    
                    e.Handled = true;
                }
            }
        }
    }

    /// <summary>
    /// 处理键盘多选操作，确保CheckBox状态正确同步
    /// </summary>
    private void HandleKeyboardMultiSelection(object item)
    {
        if (item == null) return;

        // 执行选择切换
        ToggleItemSelection(item);
        
        // 延迟更新当前高亮项目的CheckBox状态，确保同步
        Dispatcher.UIThread.Post(() =>
        {
            if (_highlightedWrapper != null && _highlightedWrapper.DataContext == item)
            {
                UpdateSpecificItemCheckBoxState(_highlightedWrapper, item);
            }
            
            // 强制刷新所有相关状态
            RefreshDropDownItemsBackground();
        }, DispatcherPriority.Background);
    }

    /// <summary>
    /// 更新指定下拉项容器中复选框的状态
    /// </summary>
    private void UpdateSpecificItemCheckBoxState(SelectItemContainer container, object item)
    {
        if (container == null || item == null) return;

        var checkBox = FindCheckBoxInVisual(container);
        if (checkBox != null)
        {
            var isSelected = SelectedItems?.Contains(item) == true;

            // 直接设置状态，依赖状态管理器防止循环
            checkBox.IsChecked = isSelected;
        }
    }

    /// <summary>
    /// 处理Escape键
    /// </summary>
    private void HandleEscape(KeyEventArgs e)
    {
        if (IsDropDownOpen)
        {
            IsDropDownOpen = false;
            Focus(); // 确保焦点回到Select控件
            e.Handled = true;
        }
    }

    /// <summary>
    /// 处理上箭头键
    /// </summary>
    private void HandleUpArrow(KeyEventArgs e)
    {
        if (!IsDropDownOpen)
        {
            // 下拉框未打开时，打开并选择最后一项
            IsDropDownOpen = true;
            _isNavigatingWithKeyboard = true;
            Dispatcher.UIThread.Post(() =>
            {
                var items = GetFilteredItems();
                if (items.Count > 0)
                {
                    HighlightItem(items.Count - 1);
                }
            }, DispatcherPriority.Background);
        }
        else
        {
            // 向上导航
            NavigateUp();
        }
        e.Handled = true;
    }

    /// <summary>
    /// 处理下箭头键
    /// </summary>
    private void HandleDownArrow(KeyEventArgs e)
    {
        if (!IsDropDownOpen)
        {
            // 下拉框未打开时，打开并选择第一项
            IsDropDownOpen = true;
            _isNavigatingWithKeyboard = true;
            Dispatcher.UIThread.Post(() =>
            {
                var items = GetFilteredItems();
                if (items.Count > 0)
                {
                    HighlightItem(0);
                }
            }, DispatcherPriority.Background);
        }
        else
        {
            // 向下导航
            NavigateDown();
        }
        e.Handled = true;
    }

    /// <summary>
    /// 处理Home键
    /// </summary>
    private void HandleHome(KeyEventArgs e)
    {
        if (IsDropDownOpen)
        {
            HighlightItem(0);
            e.Handled = true;
        }
    }

    /// <summary>
    /// 处理End键
    /// </summary>
    private void HandleEnd(KeyEventArgs e)
    {
        if (IsDropDownOpen)
        {
            var items = GetFilteredItems();
            if (items.Count > 0)
            {
                HighlightItem(items.Count - 1);
            }
            e.Handled = true;
        }
    }

    /// <summary>
    /// 处理Tab键
    /// </summary>
    private void HandleTab(KeyEventArgs e)
    {
        if (IsDropDownOpen)
        {
            // 下拉框打开时Tab键关闭下拉框
            IsDropDownOpen = false;
            // 不处理事件，让Tab继续传递给下一个控件
        }
    }

    /// <summary>
    /// 处理字符键（用于快速定位）
    /// </summary>
    private void HandleCharacterKey(KeyEventArgs e)
    {
        if (IsDropDownOpen && char.IsLetterOrDigit((char)e.Key))
        {
            // 快速定位到以该字符开头的项目
            var items = GetFilteredItems();
            var searchChar = char.ToLower((char)e.Key);
            
            for (int i = 0; i < items.Count; i++)
            {
                var displayText = GetDisplayText(items[i]);
                if (!string.IsNullOrEmpty(displayText) && 
                    char.ToLower(displayText[0]) == searchChar)
                {
                    HighlightItem(i);
                    e.Handled = true;
                    break;
                }
            }
        }
    }

    #endregion

    #region Navigation Helper Methods

    /// <summary>
    /// 向上导航
    /// </summary>
    private void NavigateUp()
    {
        var items = GetFilteredItems();
        if (items.Count == 0) return;

        int newIndex = _highlightedIndex - 1;
        if (newIndex < 0)
        {
            newIndex = items.Count - 1; // 循环到最后一项
        }

        HighlightItem(newIndex);
    }

    /// <summary>
    /// 向下导航
    /// </summary>
    private void NavigateDown()
    {
        var items = GetFilteredItems();
        if (items.Count == 0) return;

        int newIndex = _highlightedIndex + 1;
        if (newIndex >= items.Count)
        {
            newIndex = 0; // 循环到第一项
        }

        HighlightItem(newIndex);
    }

    /// <summary>
    /// 高亮指定索引的项目
    /// </summary>
    private void HighlightItem(int index)
    {
        var items = GetFilteredItems();
        if (index < 0 || index >= items.Count) return;

        // 清除之前的高亮
        ClearHighlight();

        _highlightedIndex = index;
        _isNavigatingWithKeyboard = true;

        // 查找并高亮新项目
        var targetItem = items[index];
        var container = FindItemContainer(targetItem);

        if (container != null)
        {
            _highlightedWrapper = container;
            ApplyKeyboardHighlight(container);
            EnsureItemVisible(container);
        }
    }

    /// <summary>
    /// 清除当前高亮
    /// </summary>
    private void ClearHighlight()
    {
        if (_highlightedWrapper != null)
        {
            RemoveKeyboardHighlight(_highlightedWrapper);
            _highlightedWrapper = null;
        }
        _highlightedIndex = -1;
    }

    /// <summary>
    /// 应用键盘导航高亮效果：代码直接托管高亮底色（键盘色为 Select 实例属性，非主题键），
    /// 并置 :highlighted 伪类供样式钩子；移除时 ClearValue 把背景交还样式驱动。
    /// </summary>
    private void ApplyKeyboardHighlight(SelectItemContainer container)
    {
        if (container == null) return;

        container.Background = KeyboardHighlightBackground ??
            new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.FromArgb(80, 0, 120, 215));
        container.IsHighlighted = true;
    }

    /// <summary>
    /// 移除键盘导航高亮效果：ClearValue 后背景由样式自动回退到选中/hover/默认状态（无存原色 hack）。
    /// </summary>
    private void RemoveKeyboardHighlight(SelectItemContainer container)
    {
        if (container == null) return;

        container.ClearValue(Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty);
        container.IsHighlighted = false;
    }

    /// <summary>
    /// 确保项目在视图中可见
    /// </summary>
    private void EnsureItemVisible(SelectItemContainer container)
    {
        if (container == null || _itemsControl == null) return;

        // 查找ScrollViewer
        var scrollViewer = _itemsControl.FindAncestorOfType<ScrollViewer>();
        if (scrollViewer == null) return;

        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                // 获取项目在ScrollViewer中的位置
                var itemPosition = container.TranslatePoint(new Point(0, 0), scrollViewer);
                if (!itemPosition.HasValue) return;

                var itemBounds = new Rect(itemPosition.Value, container.Bounds.Size);
                var viewportBounds = new Rect(0, 0, scrollViewer.Viewport.Width, scrollViewer.Viewport.Height);

                // 如果项目不在视图中，滚动到项目位置
                if (!viewportBounds.Contains(itemBounds))
                {
                    var targetOffset = scrollViewer.Offset;

                    if (itemBounds.Y < 0)
                    {
                        // 项目在视图上方，向上滚动
                        targetOffset = targetOffset.WithY(scrollViewer.Offset.Y + itemBounds.Y);
                    }
                    else if (itemBounds.Bottom > viewportBounds.Height)
                    {
                        // 项目在视图下方，向下滚动
                        targetOffset = targetOffset.WithY(scrollViewer.Offset.Y + itemBounds.Bottom - viewportBounds.Height);
                    }

                    scrollViewer.Offset = targetOffset;
                }
            }
            catch
            {
                // 忽略滚动过程中的异常
            }
        }, DispatcherPriority.Background);
    }

    /// <summary>
    /// 查找指定数据项对应的下拉项容器
    /// </summary>
    private SelectItemContainer? FindItemContainer(object item)
    {
        if (_itemsControl == null || item == null) return null;

        foreach (var container in _itemsControl.GetRealizedContainers())
        {
            if (container.DataContext == item)
            {
                var itemContainer = ResolveItemContainer(container);
                if (itemContainer != null)
                {
                    return itemContainer;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// 获取过滤后的项目列表
    /// </summary>
    private System.Collections.Generic.List<object> GetFilteredItems()
    {
        var items = new System.Collections.Generic.List<object>();
        
        if (_filteredItems != null)
        {
            items.AddRange(_filteredItems);
        }
        else if (ItemsSource != null)
        {
            items.AddRange(ItemsSource.Cast<object>());
        }

        return items;
    }

    #endregion

    #region Focus Event Handlers

    /// <summary>
    /// 获得焦点时的处理
    /// </summary>
    private void OnSelectGotFocus(object? sender, FocusChangedEventArgs e)
    {
        // 当控件获得焦点时，添加焦点视觉效果
        if (_mainBorder != null)
        {
            _mainBorder.Classes.Add("focused");
        }
    }

    /// <summary>
    /// 失去焦点时的处理
    /// </summary>
    private void OnSelectLostFocus(object? sender, RoutedEventArgs e)
    {
        // 当控件失去焦点时，移除焦点视觉效果并关闭下拉框
        if (_mainBorder != null)
        {
            _mainBorder.Classes.Remove("focused");
        }

        // 延迟关闭下拉框，允许用户在下拉项目间导航
        Dispatcher.UIThread.Post(() =>
        {
            if (!IsKeyboardFocusWithin && IsDropDownOpen && !IsFocusInDropDownContent())
            {
                IsDropDownOpen = false;
                ClearHighlight();
                _isNavigatingWithKeyboard = false;
            }
        }, DispatcherPriority.Background);
    }

    /// <summary>键盘焦点是否落在本弹层内容（Popup.Child）内——含内容里再挂出来的嵌套弹层（顶部插槽的筛选
    /// 下拉等）。弹层内容挂 overlay，不属于 Select 可视子树，勾选框等可聚焦控件获得焦点时
    /// <c>IsKeyboardFocusWithin</c> 恒为 false——若不作豁免，面板内点选会把弹层误判为"外部失焦"而关闭
    /// （旧反馈：多选勾第二项弹层即关）。判定口径见 <see cref="IsInDropDownContent"/>。
    /// </summary>
    private bool IsFocusInDropDownContent()
    {
        if (_popup?.IsOpen != true) return false;
        var focus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Visual;
        return IsInDropDownContent(focus);
    }

    #endregion

    #region Public Accessibility Methods

    /// <summary>
    /// 程序化设置焦点到控件
    /// </summary>
    public bool Focus()
    {
        var result = base.Focus();
        
        // 确保主边框也获得焦点样式
        if (result && _mainBorder != null)
        {
            _mainBorder.Classes.Add("focused");
        }
        
        return result;
    }

    /// <summary>
    /// 重置键盘导航状态
    /// </summary>
    public void ResetKeyboardNavigation()
    {
        ClearHighlight();
        _isNavigatingWithKeyboard = false;
    }

    #endregion
}