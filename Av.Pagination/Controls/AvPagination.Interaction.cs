using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Av.Pagination.Enums;
using Av.Pagination.Models;
using AvTextBox = Av.TextBox.Controls.AvTextBox;
using SelectControl = Av.Select.Select;

namespace Av.Pagination.Controls;

/// <summary>
/// AvPagination 交互部分（文档 §7 / §10）：PART 挂载、页号生成与复用、点击/键盘、下拉与输入联动。
/// </summary>
public partial class AvPagination
{
    private StackPanel? _root;
    private TextBlock? _totalText;
    private StackPanel? _sizeChanger;
    private SelectControl? _pageSizeBox;
    private Button? _prevButton;
    private Button? _nextButton;
    private StackPanel? _pagesHost;
    private StackPanel? _quickJumper;
    private AvTextBox? _jumpBox;

    /// <summary>页号/省略号控件复用池（窗口内容随翻页变化，避免每次重建控件）。</summary>
    private readonly List<Control> _pageItemPool = new();

    private bool _suspendSizeChanger;

    /// <summary>
    /// 应用控件模板：解绑旧模板事件、定位各部件并重新订阅按钮、下拉框与输入框事件。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachParts();

        base.OnApplyTemplate(e);

        _root = e.NameScope.Find<StackPanel>(PaginationParts.Root);
        _totalText = e.NameScope.Find<TextBlock>(PaginationParts.Total);
        _sizeChanger = e.NameScope.Find<StackPanel>(PaginationParts.SizeChanger);
        _pageSizeBox = e.NameScope.Find<SelectControl>(PaginationParts.PageSizeBox);
        _prevButton = e.NameScope.Find<Button>(PaginationParts.Prev);
        _nextButton = e.NameScope.Find<Button>(PaginationParts.Next);
        _pagesHost = e.NameScope.Find<StackPanel>(PaginationParts.Pages);
        _quickJumper = e.NameScope.Find<StackPanel>(PaginationParts.QuickJumper);
        _jumpBox = e.NameScope.Find<AvTextBox>(PaginationParts.JumpBox);

        if (_prevButton != null) _prevButton.Click += OnPrevClick;
        if (_nextButton != null) _nextButton.Click += OnNextClick;
        if (_pagesHost != null) _pagesHost.AddHandler(Button.ClickEvent, OnPageButtonClick, RoutingStrategies.Bubble);
        if (_pageSizeBox != null) _pageSizeBox.SelectionChanged += OnPageSizeSelectionChanged;
        if (_jumpBox != null) _jumpBox.KeyDown += OnJumpBoxKeyDown;

        if (_pageSizeBox != null)
        {
            AutomationProperties.SetName(_pageSizeBox, "每页条数");
            AutomationProperties.SetHelpText(_pageSizeBox, "选择每页显示的条数");
        }
        if (_jumpBox != null)
        {
            AutomationProperties.SetName(_jumpBox, "跳转页码");
            AutomationProperties.SetHelpText(_jumpBox, "输入页码后按 Enter 跳转");
        }

        UpdateSectionVisibility();
        UpdateSizeChangerOptions();
        RecomputeDerived();
    }

    /// <summary>模板重应用：先摘掉旧实例的事件（避免重复订阅 / 悬空订阅）。</summary>
    private void DetachParts()
    {
        if (_prevButton != null) _prevButton.Click -= OnPrevClick;
        if (_nextButton != null) _nextButton.Click -= OnNextClick;
        if (_pagesHost != null) _pagesHost.RemoveHandler(Button.ClickEvent, OnPageButtonClick);
        if (_pageSizeBox != null) _pageSizeBox.SelectionChanged -= OnPageSizeSelectionChanged;
        if (_jumpBox != null) _jumpBox.KeyDown -= OnJumpBoxKeyDown;
    }

    #region 页号生成（文档 §7）

    private Control CreatePageItem() => new Button { Classes = { "pagination-item" } };

    private Control CreateEllipsisItem() => new TextBlock { Classes = { "pagination-ellipsis" }, Text = "…" };

    /// <summary>按 <see cref="VisiblePages"/> 刷新页号宿主（池复用 + 多余项隐藏）。</summary>
    private void RebuildPages()
    {
        if (_pagesHost == null) return;

        var index = 0;
        foreach (var entry in VisiblePages)
        {
            Control control;
            if (index < _pageItemPool.Count)
            {
                control = _pageItemPool[index];
                // 条目类型可能变化（页号 ↔ 省略号）→ 类型不符时换新控件
                if (entry.IsEllipsis != control is TextBlock)
                {
                    _pagesHost.Children.Remove(control);
                    control = entry.IsEllipsis ? CreateEllipsisItem() : CreatePageItem();
                    _pageItemPool[index] = control;
                    _pagesHost.Children.Insert(index, control);
                }
            }
            else
            {
                control = entry.IsEllipsis ? CreateEllipsisItem() : CreatePageItem();
                _pageItemPool.Add(control);
                _pagesHost.Children.Add(control);
            }

            ConfigurePageItem(control, entry);
            index++;
        }

        for (; index < _pageItemPool.Count; index++)
        {
            _pageItemPool[index].IsVisible = false;
        }
    }

    private void ConfigurePageItem(Control control, PaginationEntry entry)
    {
        control.IsVisible = true;
        if (entry.IsEllipsis) return;

        if (control is not Button button) return;
        var isCurrent = entry.PageIndex == PageIndex;
        button.IsEnabled = !IsDisabled;
        button.Content = entry.PageIndex.ToString(CultureInfo.InvariantCulture);
        button.Tag = entry.PageIndex;
        button.Classes.Set("active", isCurrent);
        AutomationProperties.SetName(button, $"第 {entry.PageIndex} 页");
        AutomationProperties.SetHelpText(button, isCurrent ? "当前页" : null);
        var status = isCurrent ? "当前页" : string.Empty;
        if (IsDisabled) status = string.IsNullOrEmpty(status) ? "已禁用" : $"{status}，已禁用";
        AutomationProperties.SetItemStatus(button, string.IsNullOrEmpty(status) ? null : status);
    }

    private void OnPageButtonClick(object? sender, RoutedEventArgs e)
    {
        if (IsDisabled) return;
        if (e.Source is not Button { Tag: int page }) return;
        if (page == PageIndex) return;

        _pendingReason = PaginationChangeReason.Page;
        SetCurrentValue(PageIndexProperty, page);
        _pendingReason = PaginationChangeReason.Page;
    }

    #endregion

    #region 上一页 / 下一页

    private void OnPrevClick(object? sender, RoutedEventArgs e) => MovePage(-1, PaginationChangeReason.Prev);

    private void OnNextClick(object? sender, RoutedEventArgs e) => MovePage(+1, PaginationChangeReason.Next);

    private void MovePage(int delta, PaginationChangeReason reason)
    {
        if (IsDisabled) return;
        var target = PageIndex + delta;
        if (target < 1 || target > Math.Max(PageCount, 1)) return; // 边界：按钮本身也已禁用

        _pendingReason = reason;
        SetCurrentValue(PageIndexProperty, target);
        _pendingReason = PaginationChangeReason.Page;
    }

    /// <summary>导航按钮可用态 + 无障碍文案（文档 §11）。</summary>
    private void UpdateNavigationState()
    {
        if (_prevButton != null)
        {
            var enabled = !IsDisabled && HasPrevPage;
            _prevButton.IsEnabled = enabled;
            AutomationProperties.SetName(_prevButton, "上一页");
            AutomationProperties.SetItemStatus(_prevButton, enabled ? null : "已禁用");
        }

        if (_nextButton != null)
        {
            var enabled = !IsDisabled && HasNextPage;
            _nextButton.IsEnabled = enabled;
            AutomationProperties.SetName(_nextButton, "下一页");
            AutomationProperties.SetItemStatus(_nextButton, enabled ? null : "已禁用");
        }

        if (_root != null)
        {
            AutomationProperties.SetName(this, "分页");
            AutomationProperties.SetHelpText(this, $"共 {TotalCount} 条，当前第 {PageIndex} 页，共 {PageCount} 页");
        }
    }

    private void OnDisabledChanged()
    {
        UpdatePseudoClasses();
        UpdateNavigationState();
        UpdateSizeChangerSelection();
        RebuildPages();
    }

    #endregion

    #region 每页条数 / 快速跳页 / 文案

    private void UpdateSectionVisibility()
    {
        if (_totalText != null) _totalText.IsVisible = ShowTotal;
        if (_sizeChanger != null) _sizeChanger.IsVisible = ShowSizeChanger;
        if (_quickJumper != null) _quickJumper.IsVisible = ShowQuickJumper;
    }

    private void UpdateTotalText()
    {
        if (_totalText != null) _totalText.Text = $"共 {TotalCount} 条";
    }

    private void UpdateSizeChangerOptions()
    {
        if (_pageSizeBox != null) _pageSizeBox.ItemsSource = PageSizeOptions;
    }

    /// <summary>把控件选中项同步为当前每页条数（程序化写入用 _suspendSizeChanger 防回环）。</summary>
    private void UpdateSizeChangerSelection()
    {
        if (_pageSizeBox == null) return;
        _suspendSizeChanger = true;
        try
        {
            _pageSizeBox.SelectedItem = EffectivePageSize;
            _pageSizeBox.IsEnabled = !IsDisabled;
        }
        finally
        {
            _suspendSizeChanger = false;
        }
    }

    private void OnPageSizeSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suspendSizeChanger || IsDisabled) return;
        if (_pageSizeBox?.SelectedItem is not int size) return;
        if (size == EffectivePageSize) return;

        SetCurrentValue(PageSizeProperty, size); // 走 OnPageSizeChanged → 发 PageSize 事件
    }

    private void OnJumpBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        GoToPage(_jumpBox?.Text, PaginationChangeReason.Jump);
    }

    /// <summary>跳页输入的可用态与文本同步（文本回显"生效页码"，非法/越界输入被还原）。</summary>
    private void UpdateQuickJumperState()
    {
        if (_jumpBox == null) return;
        _jumpBox.IsEnabled = !IsDisabled;
        _jumpBox.Text = PageIndex.ToString(CultureInfo.InvariantCulture);
    }

    #endregion

    #region 键盘（文档 §10）

    /// <summary>
    /// 处理键盘输入：方向键在页按钮间移动焦点，Home/End 跳到首/末页等。
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || IsDisabled) return;

        switch (e.Key)
        {
            case Key.Left:
                FocusRelativePage(-1);
                e.Handled = true;
                break;
            case Key.Right:
                FocusRelativePage(+1);
                e.Handled = true;
                break;
            case Key.Home:
                FocusPageBoundary(first: true);
                e.Handled = true;
                break;
            case Key.End:
                FocusPageBoundary(first: false);
                e.Handled = true;
                break;
        }
    }

    private List<Button> VisiblePageButtons()
        => _pagesHost?.Children.OfType<Button>().Where(b => b.IsVisible).ToList() ?? new List<Button>();

    private void FocusRelativePage(int delta)
    {
        var buttons = VisiblePageButtons();
        if (buttons.Count == 0) return;

        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        var index = buttons.FindIndex(b => ReferenceEquals(b, focused));
        var next = index < 0
            ? (delta > 0 ? 0 : buttons.Count - 1)
            : Math.Clamp(index + delta, 0, buttons.Count - 1);
        buttons[next].Focus();
    }

    private void FocusPageBoundary(bool first)
    {
        var buttons = VisiblePageButtons();
        if (buttons.Count == 0) return;
        buttons[first ? 0 : buttons.Count - 1].Focus();
    }

    #endregion
}
