using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Dropdown.Enums;

namespace Av.Dropdown.Controls;

/// <summary>
/// AvDropdown：下拉菜单主控件（见 Av.Dropdown.md §1 / §2 / §7.1）。
/// <para>包裹任意触发器内容（<see cref="Content"/>）+ 弹出菜单面板（<see cref="ItemsSource"/>）。</para>
/// <para>支持 2 种触发模式（Click / Hover）、12 方位弹出 + 自动翻转、子菜单递归嵌套、分组与分隔线、</para>
/// <para>键盘导航（↑↓←→ / Enter / Esc / Home / End）、点击外部关闭、展开/收起缩放 + 透明度动画。</para>
/// </summary>
public partial class AvDropdown : TemplatedControl, IMenuLevelHost
{
    #region 静态构造 — 属性联动

    static AvDropdown()
    {
        ContentProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.SyncAutomationName());
        IsDropDownOpenProperty.Changed.AddClassHandler<AvDropdown>((o, e) =>
        {
            o.OnIsDropDownOpenChanged(e);
            o.SyncAutomationStatus();
        });
        ItemsSourceProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.OnItemsSourceChanged());
        ItemTemplateProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.SyncItemsControl());
        TriggerProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.UpdatePseudoClasses());
        PlacementProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.OnPlacementChanged());
        HorizontalOffsetProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.OnOffsetChanged());
        VerticalOffsetProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.OnOffsetChanged());
        IsEnabledProperty.Changed.AddClassHandler<AvDropdown>((o, _) => o.UpdatePseudoClasses());

        // 附加属性联动（见 AvDropdown.Attached.cs）
        StaticAttachedCtor();
    }

    /// <summary>附加属性联动的分部方法声明（实现见 AvDropdown.Attached.cs）。</summary>
    private static partial void StaticAttachedCtor();

    #endregion

    #region 构造

    /// <summary>创建 <see cref="AvDropdown"/> 实例。</summary>
    public AvDropdown()
    {
        // 打开阶段键盘：Enter/Space/↓/↑/Alt+↓/Alt+↑/Esc（焦点在触发器或控件自身时，§8.1）
        AddHandler(InputElement.KeyDownEvent, OnSelfKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        UpdatePseudoClasses();
        SyncAutomationName();
        SyncAutomationStatus();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private void SyncAutomationName()
    {
        var current = AutomationProperties.GetName(this);
        if (!string.IsNullOrEmpty(current) && current != _autoAutomationName) return;

        var next = BuildAutomationName();
        _autoAutomationName = next;
        if (current != next) AutomationProperties.SetName(this, next);
    }

    private string BuildAutomationName()
    {
        var contentText = Content switch
        {
            string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
            TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
            _ => null
        };
        if (!string.IsNullOrEmpty(contentText)) return contentText;
        if (!string.IsNullOrWhiteSpace(Name)) return Name!.Trim();
        return "下拉菜单";
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = IsDropDownOpen ? "已展开" : "已折叠";
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    #endregion

    #region 伪类更新

    private static readonly string[] PlacementClasses =
    {
        ":placement-top", ":placement-bottom", ":placement-left", ":placement-right"
    };

    private static readonly string[] OpenClasses = { ":open", ":closed" };

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":open", IsDropDownOpen);
        PseudoClasses.Set(":closed", !IsDropDownOpen);

        PseudoClasses.Set(":trigger-click", Trigger == DropdownTrigger.Click);
        PseudoClasses.Set(":trigger-hover", Trigger == DropdownTrigger.Hover);

        PseudoClasses.Set(":has-items", _hasItems);
        PseudoClasses.Set(":no-items", !_hasItems);

        PseudoClasses.Set(":disabled", !IsEnabled);

        var p = _actualPlacement;
        foreach (var c in PlacementClasses) PseudoClasses.Remove(c);
        PseudoClasses.Set(":placement-top", p is DropdownPlacement.Top or DropdownPlacement.TopLeft or DropdownPlacement.TopRight);
        PseudoClasses.Set(":placement-bottom", p is DropdownPlacement.Bottom or DropdownPlacement.BottomLeft or DropdownPlacement.BottomRight);
        PseudoClasses.Set(":placement-left", p is DropdownPlacement.Left or DropdownPlacement.LeftTop or DropdownPlacement.LeftBottom);
        PseudoClasses.Set(":placement-right", p is DropdownPlacement.Right or DropdownPlacement.RightTop or DropdownPlacement.RightBottom);
    }

    #endregion

    #region 键盘宿主（IMenuLevelHost，根层）

    /// <inheritdoc/>
    bool IMenuLevelHost.HandleLeftKey(AvMenuItemsControl level)
    {
        // 根菜单 ← 无操作（§8.2）
        return false;
    }

    /// <inheritdoc/>
    bool IMenuLevelHost.HandleEscapeKey(AvMenuItemsControl level)
    {
        // 根菜单按 CloseOnEscape 收起整个面板（§8.2）
        if (CloseOnEscape)
        {
            CloseDropDown();
            return true;
        }
        return false;
    }

    /// <inheritdoc/>
    bool IMenuLevelHost.HandleTabKey(AvMenuItemsControl level, bool shift)
    {
        // Tab / Shift+Tab：收起面板，焦点恢复触发器（§8.2 / §9.3）
        CloseDropDown();
        return true;
    }

    /// <inheritdoc/>
    void IMenuLevelHost.NotifyContainerActivated(AvMenuItemsControl level, object? data)
    {
        // 自定义模板 / 纯文本项激活：无命令/勾选，仅 ItemClicked + CloseOnSelect 收起
        RaiseItemClicked(data as Models.IMenuItem);
        if (CloseOnSelect)
        {
            CloseDropDown();
        }
    }

    #endregion

    #region 打开阶段键盘（§8.1）

    private void OnSelfKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;
        if (!IsEnabled) return;

        var alt = (e.KeyModifiers & KeyModifiers.Alt) != 0;

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                // Trigger=Click 时切换开合
                if (!IsDropDownOpen && Trigger == DropdownTrigger.Click)
                {
                    OpenDropDown();
                    e.Handled = true;
                }
                break;
            case Key.Down:
                if (alt || !IsDropDownOpen)
                {
                    if (!IsDropDownOpen)
                    {
                        OpenDropDown();
                        _partItemsControl?.MoveToBoundary(first: true);
                    }
                    else
                    {
                        _partItemsControl?.MoveHighlight(+1);
                    }
                    e.Handled = true;
                }
                break;
            case Key.Up:
                if (alt || !IsDropDownOpen)
                {
                    if (!IsDropDownOpen)
                    {
                        OpenDropDown();
                        _partItemsControl?.MoveToBoundary(first: false);
                    }
                    else
                    {
                        _partItemsControl?.MoveHighlight(-1);
                    }
                    e.Handled = true;
                }
                break;
            case Key.Escape:
                if (IsDropDownOpen && CloseOnEscape)
                {
                    CloseDropDown();
                    e.Handled = true;
                }
                break;
        }
    }

    #endregion
}
