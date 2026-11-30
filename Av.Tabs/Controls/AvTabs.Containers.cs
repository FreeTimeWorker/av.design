using System;
using System.Reflection;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

namespace Av.Tabs.Controls;

/// <summary>
/// AvTabs 项容器生成与 ItemsSource 映射（Av.Tabs.md §13.1）。
/// 注：Avalonia 12 将容器生成 API 重构为 NeedsContainerOverride / CreateContainerForItemOverride /
/// PrepareContainerForItemOverride(Control, object, int) / ClearContainerForItemOverride(Control)。
/// </summary>
public partial class AvTabs
{
    #region 容器生成

    /// <summary>
    /// AvTabItem 项自身即容器（返回 false 表示无需新建容器）。
    /// </summary>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        if (item is AvTabItem)
        {
            // 项即容器：直接复用该项
            recycleKey = item;
            return false;
        }
        recycleKey = null;
        return true;
    }

    /// <summary>
    /// 创建默认容器 AvTabItem。
    /// </summary>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        => new AvTabItem();

    /// <summary>
    /// 容器准备：string → Header=Content=字符串；对象 → Header=HeaderPath 反射 ?? ToString()、Content=对象本身；
    /// AvTabItem → 直接使用其自身属性；null 项跳过（隐藏容器）。
    /// </summary>
    protected override void PrepareContainerForItemOverride(Control element, object? item, int index)
    {
        base.PrepareContainerForItemOverride(element, item, index);

        if (element is not AvTabItem tabItem) return;

        // null 项：不生成可见容器（Av.Tabs.md §13.1）
        if (item is null)
        {
            tabItem.IsVisible = false;
            return;
        }

        if (!ReferenceEquals(tabItem, item))
        {
            if (item is string str)
            {
                // string → Header = Content = 字符串
                tabItem.Header = str;
                tabItem.Content = str;
            }
            else
            {
                // 对象 → Header 反射 ?? ToString()；Content = 对象本身（内容区以对象为 DataContext 呈现）
                tabItem.Header = ResolveHeader(item);
                tabItem.Content = item;
            }
        }
        // AvTabItem 直用：保留其 Header / Content / Icon / IsClosable / IsDisabled

        // 无障碍名称（Av.Tabs.md §15.1）
        var headerText = tabItem.Header?.ToString() ?? string.Empty;
        AutomationProperties.SetName(tabItem, headerText);

        tabItem.IsVisible = true;

        // 初始状态同步（选中 / 有效可关闭 / 焦点 Tab 停靠）
        SyncSingleItemState(tabItem, index);

        // XAML 先设 SelectedIndex、容器后生成时，选中项内容需在此时挂载
        if (index == SelectedIndex)
        {
            UpdateContent(tabItem);
            ScheduleInkBarUpdate(false);
        }

        // 订阅项交互事件（选中 / 关闭 / 状态变化）
        tabItem.SelectRequested += OnItemSelectRequestedHandler;
        tabItem.CloseRequested += OnItemCloseRequestedHandler;
        tabItem.ClosableStateChanged += OnItemClosableStateChangedHandler;
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control element)
    {
        if (element is AvTabItem tabItem)
        {
            tabItem.SelectRequested -= OnItemSelectRequestedHandler;
            tabItem.CloseRequested -= OnItemCloseRequestedHandler;
            tabItem.ClosableStateChanged -= OnItemClosableStateChangedHandler;
            tabItem.IsContentRealized = false;
        }
        base.ClearContainerForItemOverride(element);
    }

    #endregion

    #region 项事件转发

    private void OnItemSelectRequestedHandler(object? sender, EventArgs e)
    {
        if (sender is AvTabItem item) OnItemSelectRequested(item);
    }

    private void OnItemCloseRequestedHandler(object? sender, EventArgs e)
    {
        if (sender is AvTabItem item) CloseTab(item);
    }

    private void OnItemClosableStateChangedHandler(object? sender, EventArgs e)
    {
        if (sender is AvTabItem item)
        {
            item.SetEffectiveClosable(EffectiveClosable(item));
        }
    }

    #endregion

    #region HeaderPath 反射

    /// <summary>
    /// 解析对象项的 Header：HeaderPath 反射读取（属性不存在时回退 ToString()）。
    /// </summary>
    private object? ResolveHeader(object item)
    {
        if (!string.IsNullOrEmpty(HeaderPath))
        {
            try
            {
                var prop = item.GetType().GetProperty(HeaderPath, BindingFlags.Public | BindingFlags.Instance);
                if (prop is not null && prop.CanRead)
                {
                    return prop.GetValue(item);
                }
            }
            catch
            {
                // 反射异常 → 回退 ToString()
            }
        }
        return item.ToString();
    }

    #endregion

    #region 状态同步

    /// <summary>
    /// 全量同步所有已实现容器的选中 / 有效可关闭 / Tab 停靠状态。
    /// </summary>
    private void SyncItemStates()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is AvTabItem item)
            {
                SyncSingleItemState(item, i);
            }
        }
    }

    /// <summary>
    /// 同步单个容器：IsSelected（:selected）、有效 :closable、变体/尺寸（:variant-* / :size-*）、
    /// IsTabStop（焦点链单停靠点）。
    /// </summary>
    private void SyncSingleItemState(AvTabItem item, int index)
    {
        item.SetIsSelected(index == SelectedIndex);
        item.SyncVariantSize(Variant, Size);

        if (item.IsVisible)
        {
            item.SetEffectiveClosable(EffectiveClosable(item));
        }

        // 焦点链（Av.Tabs.md §9.1）：Tab 进入时聚焦当前选中项；无选中时聚焦第一项（跳过禁用）。
        // 实现方式：仅选中项（或无选中时的首项）作为 Tab 停靠点。
        var isTabStop = index == SelectedIndex;
        if (SelectedIndex < 0 && index == FirstNonDisabledIndex())
        {
            isTabStop = true;
        }
        item.IsTabStop = isTabStop;
    }

    private int FirstNonDisabledIndex()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is AvTabItem item && !item.IsDisabled)
            {
                return i;
            }
        }
        return -1;
    }

    #endregion
}
