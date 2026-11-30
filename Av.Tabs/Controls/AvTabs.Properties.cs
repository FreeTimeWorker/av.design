using Avalonia;
using Avalonia.Controls;
using Av.Tabs.Enums;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabs 属性访问器与联动逻辑（Av.Tabs.md §2 / §7）。
/// </summary>
public partial class AvTabs
{
    #region 属性访问器

    /// <inheritdoc cref="HeaderPathProperty"/>
    public string? HeaderPath
    {
        get => GetValue(HeaderPathProperty);
        set => SetValue(HeaderPathProperty, value);
    }

    /// <inheritdoc cref="SelectedIndexProperty"/>
    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <inheritdoc cref="SelectedItemProperty"/>
    public object? SelectedItem
    {
        get => _selectedItem;
        set => SetValue(SelectedItemProperty, value);
    }

    /// <inheritdoc cref="PositionProperty"/>
    public TabsPosition Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <inheritdoc cref="VariantProperty"/>
    public TabsVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <inheritdoc cref="ClosableProperty"/>
    public bool Closable
    {
        get => GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <inheritdoc cref="AddButtonProperty"/>
    public bool AddButton
    {
        get => GetValue(AddButtonProperty);
        set => SetValue(AddButtonProperty, value);
    }

    /// <inheritdoc cref="LazyLoadProperty"/>
    public bool LazyLoad
    {
        get => GetValue(LazyLoadProperty);
        set => SetValue(LazyLoadProperty, value);
    }

    /// <inheritdoc cref="IsScrollableProperty"/>
    public bool IsScrollable
    {
        get => GetValue(IsScrollableProperty);
        set => SetValue(IsScrollableProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public TabsSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    #endregion

    #region 属性联动

    private void OnPositionChanged()
    {
        UpdatePseudoClasses();
        ApplyScrollBarVisibility();
        // 行/列定义随位置反转（Bottom 行反转 / Right 列反转，避免 TabArea 落入 star 轴被拉伸）
        ApplyPositionGrid();
        // 轴向切换：强制重建 ItemsPresenter 面板（样式 Setter 存在时序竞态，见 ApplyItemsPanel）
        ApplyItemsPanel();
        // 轴向切换后重定位（直跳，不滑动）（Av.Tabs.md §12.5）
        CancelInkBarAnimation();
        ScheduleInkBarUpdate(false);
    }

    private void OnVariantChanged()
    {
        UpdatePseudoClasses();
        RefreshAllItemsVariantSize();
        // 切到 Card → 隐藏指示条；切回 Line/Segment → 显示并重定位
        if (Variant == TabsVariant.Card)
        {
            CancelInkBarAnimation();
            if (_partInkBar is not null) _partInkBar.IsVisible = false;
        }
        else
        {
            ScheduleInkBarUpdate(false);
        }
    }

    private void OnSizeChanged()
    {
        UpdatePseudoClasses();
        RefreshAllItemsVariantSize();
        // 项尺寸变化 → LayoutUpdated 后重定位（动画）（Av.Tabs.md §12.5）
        _inkBarPending = true;
        _inkBarPendingAnimate = !_firstInkBarLayout;
    }

    /// <summary>
    /// 把当前 Variant / Size 状态同步到所有已实现容器（变体/尺寸视觉由项自身伪类驱动）。
    /// </summary>
    private void RefreshAllItemsVariantSize()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is AvTabItem item)
            {
                item.SyncVariantSize(Variant, Size);
            }
        }
    }

    private void OnClosableChanged()
    {
        // AvTabs.Closable 变化 → 统一刷新各项 :closable 伪类（Av.Tabs.md §7.2）
        RefreshEffectiveClosableForAll();
    }

    private void OnAddButtonChanged()
    {
        // 模板中 PART_AddButton 的 IsVisible 已 TemplateBinding 到 AddButton，此处无需处理
    }

    private void OnIsScrollableChanged()
    {
        ApplyScrollBarVisibility();
        // 开启滚动时确保当前选中项在可视区内
        if (IsScrollable && ContainerFromIndex(SelectedIndex) is { } container)
        {
            container.BringIntoView();
        }
    }

    private void OnLazyLoadChanged()
    {
        // LazyLoad 开关影响后续选中时的内容挂载策略，无需即时刷新
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] PositionClasses = { ":position-top", ":position-right", ":position-bottom", ":position-left" };
    private static readonly string[] VariantClasses = { ":variant-line", ":variant-card", ":variant-segment" };
    private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };

    /// <summary>
    /// 维护 AvTabs 的 10 个伪类（每组唯一生效）。Position / Variant / Size 变更时刷新；
    /// SelectedIndex / ItemsSource 变更不触发本组伪类（Av.Tabs.md §7.1）。
    /// </summary>
    private void UpdatePseudoClasses()
    {
        foreach (var c in PositionClasses) PseudoClasses.Remove(c);
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":position-top", Position == TabsPosition.Top);
        PseudoClasses.Set(":position-right", Position == TabsPosition.Right);
        PseudoClasses.Set(":position-bottom", Position == TabsPosition.Bottom);
        PseudoClasses.Set(":position-left", Position == TabsPosition.Left);

        PseudoClasses.Set(":variant-line", Variant == TabsVariant.Line);
        PseudoClasses.Set(":variant-card", Variant == TabsVariant.Card);
        PseudoClasses.Set(":variant-segment", Variant == TabsVariant.Segment);

        PseudoClasses.Set(":size-sm", Size == TabsSize.SM);
        PseudoClasses.Set(":size-md", Size == TabsSize.MD);
        PseudoClasses.Set(":size-lg", Size == TabsSize.LG);
    }

    #endregion
}
