using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Dropdown.Models;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvMenuItem 交互：模板 PART / 层级挂接 / 高亮 / 子菜单展开收起 / 激活管线（见 Av.Dropdown.md §6.2 / §8.3 / §12.3 / §13）。
/// </summary>
public partial class AvMenuItem
{
    #region 常量

    /// <summary>子菜单悬停展开延迟（实现常量，不入主题令牌，见 §11.2）。</summary>
    internal const int SubMenuOpenDelayMs = 200;

    #endregion

    #region PART 字段

    private Border? _partRoot;
    private AvSubMenu? _subMenu;

    private Border? _partCheckSlot;
    private Border? _partGapSlot;
    private ContentPresenter? _partIconPresenter;

    // 模板初始槽位宽度（DynamicResource 解析后），用于 §7.2 按需占位时恢复
    private double _checkSlotWidth;
    private double _gapSlotWidth;
    private double _iconSlotWidth;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Border>(MenuItemParts.Root);
        _subMenu = e.NameScope.Find<AvSubMenu>(MenuItemParts.SubMenu);
        _partCheckSlot = e.NameScope.Find<Border>(MenuItemParts.CheckSlot);
        _partGapSlot = e.NameScope.Find<Border>(MenuItemParts.GapSlot);
        _partIconPresenter = e.NameScope.Find<ContentPresenter>(MenuItemParts.IconPresenter);

        _checkSlotWidth = _partCheckSlot?.Width ?? 0;
        _gapSlotWidth = _partGapSlot?.Width ?? 0;
        _iconSlotWidth = _partIconPresenter?.Width ?? 0;

        if (_subMenu is not null)
        {
            _subMenu.ParentItem = this;
            _subMenu.IsEmbedded = true; // 嵌入模式：标题行仅作锚点，避免出现重复的二级标题
        }

        UpdatePseudoClasses(); // 应用当前 Icon / GroupName / IsChecked 对应的槽位宽度
    }

    #endregion

    #region 层级挂接

    private AvMenuItemsControl? _level;
    private AvDropdown? _root;
    private bool _isAttached;

    /// <summary>所在层级的 ItemsControl（根层或子菜单层）。</summary>
    internal AvMenuItemsControl? Level => _level;

    /// <summary>根 AvDropdown（激活 / CloseOnSelect / Tab 收面板用）。</summary>
    internal AvDropdown? RootDropdown => _root;

    internal void AttachLevel(AvMenuItemsControl level)
    {
        if (_isAttached && _level == level) return;

        if (_isAttached) DetachLevel(_level!);

        _level = level;
        _isAttached = true;
        _root = (level.LevelHost as AvDropdown) ?? (level.LevelHost as AvSubMenu)?.RootDropdown;

        PointerEntered += OnPointerEntered;
        PointerExited += OnPointerExited;
        AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    internal void DetachLevel(AvMenuItemsControl level)
    {
        if (!_isAttached || _level != level) return;

        PointerEntered -= OnPointerEntered;
        PointerExited -= OnPointerExited;
        RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);

        _isAttached = false;
        _level = null;
        _root = null;

        CancelOpenTimer();
        CloseSubMenu(immediate: true);
        SetIsHighlightedInternal(false, fromPointer: false);
    }

    /// <summary>子菜单控件（嵌入模式由模板挂载；滚动级联刷新定位用）。</summary>
    internal AvSubMenu? SubMenuControl => _subMenu;

    private void OnPointerEntered(object? sender, PointerEventArgs e)
    {
        if (!IsEnabled || IsSeparator) return;
        _level?.SetHighlight(this, fromPointer: true);
    }

    private void OnPointerExited(object? sender, PointerEventArgs e)
    {
        // 鼠标移出后高亮保留（§8.3：高亮与鼠标悬停共用状态，移出不清除）
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // 鼠标激活（§12.3）：左键点击菜单项 → 激活
        if (!IsEnabled || IsSeparator) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Activate();
    }

    #endregion

    #region 高亮

    internal void SetIsHighlightedInternal(bool value, bool fromPointer)
    {
        if (_isHighlighted == value) return;

        var old = _isHighlighted;
        _isHighlighted = value;
        RaisePropertyChanged(IsHighlightedProperty, old, _isHighlighted);
        UpdatePseudoClasses();

        if (value)
        {
            // 悬停（fromPointer）高亮子菜单项 → OpenDelay 后展开（§13.1）；键盘高亮仅由 → 展开（§8.2）
            if (HasItems && fromPointer)
            {
                StartOpenTimer();
            }
        }
        else
        {
            CancelOpenTimer();
            CloseSubMenu();
        }
    }

    #endregion

    #region 子菜单展开 / 收起

    private DispatcherTimer? _openTimer;
    private bool _subMenuOpen;

    private void StartOpenTimer()
    {
        CancelOpenTimer();
        _openTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(SubMenuOpenDelayMs) };
        _openTimer.Tick += OnOpenTimerTick;
        _openTimer.Start();
    }

    private void CancelOpenTimer()
    {
        if (_openTimer is null) return;
        _openTimer.Stop();
        _openTimer.Tick -= OnOpenTimerTick;
        _openTimer = null;
    }

    private void OnOpenTimerTick(object? sender, EventArgs e)
    {
        CancelOpenTimer();
        OpenSubMenu();
    }

    /// <summary>展开子菜单弹出层（同步数据 + 打开宿主 Popup）。</summary>
    internal void OpenSubMenu()
    {
        if (!HasItems) return;

        // 确保模板已应用：数据驱动项可能因延迟挂接导致 OnApplyTemplate 尚未执行
        if (_subMenu is null)
        {
            ApplyTemplate();
            if (_subMenu is null) return;
        }

        if (_subMenu.RootDropdown is null)
        {
            _subMenu.RootDropdown = _root;
        }
        _subMenu.SetIsHighlightedInternal(true);

        if (!_subMenuOpen)
        {
            _subMenuOpen = true;
            UpdatePseudoClasses();
        }

        _subMenu.IsOpen = true;
    }

    /// <summary>收起子菜单（级联收起子孙子菜单）。</summary>
    internal void CloseSubMenu(bool immediate = false)
    {
        CancelOpenTimer();

        if (!_subMenuOpen && !immediate) return;

        _subMenuOpen = false;
        UpdatePseudoClasses();

        if (_subMenu is not null)
        {
            _subMenu.SetIsHighlightedInternal(false);
            _subMenu.CloseCascade();
        }
    }

    /// <summary>子菜单是否已展开（驱动 :open 伪类）。</summary>
    internal bool IsSubMenuOpen => _subMenuOpen;

    /// <summary>展开子菜单并把高亮/焦点移入其第一项（等价 → 键，§8.2）。</summary>
    internal void OpenSubMenuAndFocus()
    {
        OpenSubMenu();
        _subMenu?.FocusAndHighlightFirst();
    }

    /// <summary>收起子菜单并把高亮/焦点退回父项（等价 ← 键，§8.2）。</summary>
    internal void CloseSubMenuAndRefocus()
    {
        if (!_subMenuOpen) return;
        CloseSubMenu();
        _level?.Focus();
    }

    #endregion

    #region 激活管线（§12.3）

    /// <summary>
    /// 激活项（点击 / Enter / Space）。
    /// <para>子菜单项 → 展开（等价 →）；叶子项 → 勾选切换 → 命令执行 → Click/ItemClicked → CloseOnSelect 收起。</para>
    /// </summary>
    internal void Activate()
    {
        if (!IsEnabled || IsSeparator) return;

        // 子菜单项：等价 → 键展开
        if (HasItems)
        {
            OpenSubMenuAndFocus();
            return;
        }

        // 1. 可勾选（IsChecked 非 null）：切换勾选，同 GroupName 单选互斥
        if (IsChecked is not null)
        {
            ToggleChecked();
        }

        // 2. 命令执行（带 CommandParameter）
        if (Command is { } cmd && cmd.CanExecute(CommandParameter))
        {
            cmd.Execute(CommandParameter);
        }

        // 3. 路由事件：Click（自身）→ ItemClicked（冒泡到根 AvDropdown）
        RaiseClick();
        NotifyItemClicked();

        // 4. CloseOnSelect 决定是否收起
        _root?.HandleItemActivated(this);
    }

    private void ToggleChecked()
    {
        var newValue = IsChecked != true;

        // 同 GroupName 单选联动：勾选前取消同组其他已勾选项
        if (newValue && !string.IsNullOrEmpty(GroupName) && _level is not null)
        {
            var siblings = _level.MenuItems
                .Where(m => m != this && m.GroupName == GroupName && m.IsChecked == true)
                .ToList();
            foreach (var sibling in siblings)
            {
                sibling.SetCurrentValue(IsCheckedProperty, false);
            }
        }

        SetCurrentValue(IsCheckedProperty, newValue);
    }

    private void NotifyItemClicked()
    {
        var data = (DataContext as IMenuItem) ?? this;
        _root?.RaiseItemClicked(data);
    }

    #endregion
}
