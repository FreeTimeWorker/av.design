using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using System.Collections;
using System.Collections.ObjectModel;

namespace Av.Select;

/// <summary>
/// 支持单选/多选筛选的选择控件
/// </summary>
public partial class Select : TemplatedControl
{
    #region Private Fields
    private Popup? _popup;
    private ItemsControl? _itemsControl;
    private Border? _mainBorder;
    private WrapPanel? _tagPanel;
    private Grid? _multiSelectContainer;
    private TextBox? _singleModeTextBox;
    private TextBox? _multiFilterTextBox;
    private TextBlock? _multiSelectPlaceholder;
    private Button? _toggleButton;
    private Button? _clearButton; // 新增清除按钮
    // 筛选相关
    private IEnumerable? _originalItemsSource;
    private List<object>? _filteredItems;

    // 全局事件处理
    private bool _isGlobalPointerHandlerAttached = false;
    
    // 窗口失去焦点处理 (Alt+Tab等)
    private bool _isWindowDeactivationHandlerAttached = false;
    private ScrollViewer? _tagScrollViewer = null;
    // 滚动处理 - 支持多个父级ScrollViewer
    private bool _isScrollHandlerAttached = false;
    private List<ScrollViewer>? _parentScrollViewers = null;
    
    // 防止单选模式下意外触发过滤的标志
    private bool _skipSingleModeTextChanged = false;

    // 🔧 新增：生命周期保护机制
    private int _templateApplyCount = 0;

    #endregion

    #region Constructor

    /// <summary>初始化 <see cref="Select"/> 的新实例，并创建默认的选中项集合。</summary>
    public Select()
    {
        SelectedItems = new ObservableCollection<object>();
        SelectedValues = new ObservableCollection<object>();

        SyncAutomationLabels();
        SyncAutomationStatus();

        // 监听属性变化
        PropertyChanged += OnPropertyChanged;
        
        // 监听SelectedItems集合变化 - 使用新的状态管理器
        if (SelectedItems is ObservableCollection<object> collection)
        {
            collection.CollectionChanged += OnSelectedItemsCollectionChanged;
        }
    }

    #endregion

    #region Template Methods

    /// <summary>应用控件模板时绑定模板部件，并初始化事件、键盘导航与选中状态显示。</summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 🔧 关键修复：保护生命周期，防止重复初始化
        _templateApplyCount++;

        try
        {
            base.OnApplyTemplate(e);

            // 清理旧事件（如果存在）
            if (_templateApplyCount > 1)
            {
                CleanupOldEvents();
                ClearGlobalEvent();
            }

            // 获取模板元素
            _mainBorder = e.NameScope.Find<Border>("PART_MainBorder");
            _popup = e.NameScope.Find<Popup>("PART_Popup");
            _itemsControl = e.NameScope.Find<ItemsControl>("PART_ItemsControl");
            _tagPanel = e.NameScope.Find<WrapPanel>("PART_TagPanel");
            _multiSelectContainer = e.NameScope.Find<Grid>("PART_MultiSelectContainer");
            _tagScrollViewer = e.NameScope.Find<ScrollViewer>("PART_TagScrollViewer");
            _multiSelectPlaceholder = e.NameScope.Find<TextBlock>("PART_MultiSelectPlaceholder");
            _singleModeTextBox = e.NameScope.Find<TextBox>("PART_SingleModeTextBox");
            _multiFilterTextBox = e.NameScope.Find<TextBox>("PART_FilterTextBox");
            _toggleButton = e.NameScope.Find<Button>("PART_ToggleButton");
            _clearButton = e.NameScope.Find<Button>("PART_ClearButton");
            if (_clearButton != null)
            {
                _clearButton.Click += OnClearButtonClick;
            }
            _popupBorder = e.NameScope.Find<Border>("PART_PopupBorder");
            _popupScrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");

            SetControlVisibility();

            // 让位模式（DropDownContent 非空）：内部列表装配跳过，列表区让位给外部内容宿主；
            // 触发框/筛选输入/弹层开关仍由外壳负责。null = 既有列表路径逐字节不变。
            bool contentMode = DropDownContent != null;

            // 设置默认模板（如果没有设置自定义模板）
            if (!contentMode)
            {
                UpdateItemTemplate();
            }
            SetupEventHandlers();

            // 设置键盘和无障碍支持
            SetupKeyboardHandlers();

            // 初始化（让位模式：数据归面板所有，外壳不做值→项解析，仅保证回显）
            if (!contentMode)
            {
                UpdateItemsControlItems();
                InitializeSelection();
            }
            else
            {
                UpdateDisplayText();
            }
            SetMultiSelectScrollViewer();

            // 初始化筛选控件状态
            UpdateFilterControlsState();

            // 让位宿主交换：把 Popup 列表区（ScrollViewer）换成 DropDownContent 宿主（内容非空时）
            ResetDropDownContentHost();
            // 强制更新显示内容
            Dispatcher.UIThread.Post(() =>
            {
                UpdateDisplayText();
                UpdateClearButtonVisibility();
            }, DispatcherPriority.Background);
        }
        catch (Exception)
        {

        }
    }

    private void UpdateClearButtonVisibility()
    {
        if (_clearButton == null || _toggleButton == null) return;
        bool hasSelection = IsMultiSelect ? (SelectedItems?.Count ?? 0) > 0 : SelectedItem != null;
        bool showClear = IsClearEnabled && hasSelection;
        _clearButton.IsVisible = showClear;
        _toggleButton.IsVisible = !showClear;
    }

    private void OnClearButtonClick(object? sender, RoutedEventArgs e)
    {
        var wasOpen = IsDropDownOpen; // 记录清除前状态

        if (IsMultiSelect)
        {
            SelectedItems?.Clear();
            SelectedValues?.Clear();
        }
        else
        {
            SelectedItem = null;
            SelectedValue = null;
        }

        UpdateDisplayText();
        UpdateClearButtonVisibility();

        if (wasOpen)
        {
            // 如果清除过程中被关闭，重新打开
            if (!IsDropDownOpen)
            {
                IsDropDownOpen = true;
            }

            // 异步刷新视觉状态并恢复焦点
            Dispatcher.UIThread.Post(() =>
            {
                try
                {
                    RefreshDropDownItemsBackground();
                    if (IsMultiSelect)
                    {
                        _multiFilterTextBox?.Focus();
                    }
                    else
                    {
                        _singleModeTextBox?.Focus();
                    }
                }
                catch { }
            }, DispatcherPriority.Background);
        }
    }

    /// <summary>控件重新附加到视觉树时恢复事件处理并刷新显示状态。</summary>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // 🔧 修复：当重新附加到视觉树时，确保事件处理器正确设置
        if (_templateApplyCount > 0) // 如果模板已经应用过
        {
            Dispatcher.UIThread.Post(() =>
            {
                // 重新设置事件处理器
                SetupEventHandlers();

                // 重新初始化显示状态
                UpdateDisplayText();
                UpdateFilterControlsState();
                UpdateClearButtonVisibility();
            }, DispatcherPriority.Background);
        }
    }

    /// <summary>控件从视觉树分离时重置键盘导航并清理事件订阅。</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ResetKeyboardNavigation();
        // 清理事件但保留模板应用计数
        if (_clearButton != null) _clearButton.Click -= OnClearButtonClick;
        CleanupOldEvents();
        ClearGlobalEvent();
    }

    /// <summary>
    /// 多选容器的滚动视图设置
    /// </summary>
    private void SetMultiSelectScrollViewer()
    {
        if (_multiSelectContainer != null && _tagScrollViewer != null && _multiFilterTextBox != null)
        {
            _multiSelectContainer.LayoutUpdated += (s, ev) =>
            {
                // 根据筛选状态动态调整标签滚动视图的最大宽度
                if (!IsFilterEnabled && IsMultiSelect)
                {
                    _tagScrollViewer.MaxWidth = double.PositiveInfinity;
                }
                else
                {
                    double containerWidth = _multiSelectContainer.Bounds.Width;
                    double maxTagWidth = Math.Max(100, containerWidth / 2); // 最少100px
                    _tagScrollViewer.MaxWidth = maxTagWidth;
                }
            };
        }
    }

    //更新状态：可见性
    private void SetControlVisibility()
    {
        if (IsMultiSelect)
        {
            _singleModeTextBox!.IsVisible = false;
            _multiSelectContainer!.IsVisible = true;

        }
        else
        {
            _singleModeTextBox!.IsVisible = true;
            _multiSelectContainer!.IsVisible = false;
        }
    }

    /// <summary>
    /// 更新模式可见性
    /// </summary>
    private void UpdateModeVisibility()
    {
        if (_multiSelectContainer != null)
        {
            _multiSelectContainer.IsVisible = IsMultiSelect;
        }
        if (_singleModeTextBox != null)
        {
            _singleModeTextBox.IsVisible = !IsMultiSelect;
        }
        UpdateDisplayText();
        UpdateFilterControlsState();
        UpdateClearButtonVisibility();
    }

    /// <summary>
    /// 更新筛选控件的状态（可见性和可用性）
    /// </summary>
    private void UpdateFilterControlsState()
    {
        if (!IsFilterEnabled)
        {
            if (!IsMultiSelect && _singleModeTextBox != null)
            {
                _singleModeTextBox.IsReadOnly = true;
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
            else if (IsMultiSelect && _multiFilterTextBox != null)
            {
                _multiFilterTextBox.PlaceholderText = Placeholder ?? "请选择...";
                UpdateTagContainerLayout();
            }
            RestoreOriginalItems();
            FilterText = "";
        }
        else
        {
            if (!IsMultiSelect && _singleModeTextBox != null)
            {
                _singleModeTextBox.IsReadOnly = !IsDropDownOpen;
            }
            else if (IsMultiSelect && _multiFilterTextBox != null)
            {
                UpdateTagContainerLayout();
            }
        }
        if (IsMultiSelect)
        {
            UpdateMultiSelectPlaceholderVisibility();
        }
        UpdateClearButtonVisibility();
    }

    private void UpdateTagContainerLayout()
    {
        if (_multiSelectContainer == null) return;

        if (!IsFilterEnabled && IsMultiSelect)
        {
            if (_tagScrollViewer != null)
            {
                Grid.SetColumnSpan(_tagScrollViewer, 2);
                Grid.SetColumn(_tagScrollViewer, 0);
            }
            if (_multiFilterTextBox != null)
            {
                _multiFilterTextBox.IsVisible = false;
            }
        }
        else
        {
            if (_tagScrollViewer != null)
            {
                Grid.SetColumnSpan(_tagScrollViewer, 1);
                Grid.SetColumn(_tagScrollViewer, 0);
            }
            if (_multiFilterTextBox != null)
            {
                _multiFilterTextBox.IsVisible = true;
            }
        }
        UpdateMultiSelectPlaceholderVisibility();
    }
    /// <summary>
    /// 更新ItemsControl的模板：每个下拉项 = SelectItemContainer（承载内容 + :selected/:highlighted 状态伪类），
    /// hover/选中背景由样式驱动，不再代码刷色。
    /// </summary>
    private void UpdateItemTemplate()
    {
        if (_itemsControl == null) return;

        _itemsControl.ItemTemplate = new FuncDataTemplate<object>((data, scope) =>
        {
            if (ItemTemplate != null)
            {
                // 自定义模板：组件不解析内容内部；仅在模板未自含状态表达时由容器兜底
                var contentControl = ItemTemplate.Build(data)!;
                contentControl.DataContext = data;

                var selfExpressing = HasCheckBoxInTemplate(contentControl);
                if (IsMultiSelect && !selfExpressing)
                {
                    // 多选且模板无复选框：行首补复选框辅助表达选中（选中同时保留容器淡底）
                    return CreateItemContainer(CreateCheckBoxContent(contentControl, data), data, custom: true);
                }
                // 模板自含状态表达 → 组件完全让位（不补、不兜底）
                return CreateItemContainer(contentControl, data, custom: !selfExpressing);
            }

            if (this.TryFindResource("SelectItemTemplate", out var resource) && resource is IDataTemplate defaultTemplate)
            {
                // 默认 SelectItem 内容：选中视觉由内容自绘（accent 文字 + 勾），容器不铺选中底
                var contentControl = defaultTemplate.Build(data)!;
                contentControl.DataContext = data;
                return CreateItemContainer(contentControl, data, custom: false);
            }

            // 兜底：组件资源缺失的极端场景，直接显示纯文本
            var textBlock = new TextBlock
            {
                Text = GetDisplayText(data),
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                Margin = new Thickness(8, 4)
            };
            textBlock.DataContext = data;
            var content = IsMultiSelect ? CreateCheckBoxContent(textBlock, data) : textBlock;
            return CreateItemContainer(content, data, custom: true);
        });
    }

    /// <summary>
    /// 构建下拉项容器：承载内容，标记是否由组件兜底绘制 hover/选中底（custom 类），并同步选中状态。
    /// </summary>
    private SelectItemContainer CreateItemContainer(Control content, object data, bool custom)
    {
        var container = new SelectItemContainer
        {
            Content = content,
            DataContext = data
        };
        if (custom)
        {
            // custom：hover 中性底与选中淡主题底由容器兜底绘制（内容不自绘状态）
            container.Classes.Add("custom");
        }
        UpdateItemContainerState(container);
        return container;
    }

    /// <summary>
    /// 多选补复选框的内容组合（自定义模板未自含复选框时）。
    /// </summary>
    private Control CreateCheckBoxContent(Control contentControl, object data)
    {
        var mainContainer = new Grid();
        mainContainer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        mainContainer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        var checkBox = new CheckBox
        {
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0),
            IsHitTestVisible = true,
            DataContext = data
        };

        checkBox.IsChecked = SelectedItems?.Contains(data) == true;

        checkBox.IsCheckedChanged += (sender, e) =>
        {
            if (checkBox.DataContext == data)
            {
                HandleCheckBoxStateChanged(data, checkBox.IsChecked == true);
            }
        };

        Grid.SetColumn(checkBox, 0);
        Grid.SetColumn(contentControl, 1);

        mainContainer.Children.Add(checkBox);
        mainContainer.Children.Add(contentControl);
        return mainContainer;
    }

    private bool HasCheckBoxInTemplate(Control control)
    {
        if (control is CheckBox)
            return true;

        if (control is SelectItem)
            return true;

        return FindCheckBoxInVisual(control) != null;
    }

    #endregion
}