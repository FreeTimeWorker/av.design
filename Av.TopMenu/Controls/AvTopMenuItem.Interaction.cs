using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Av.NavMenu.Models;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.TopMenu.Controls;

/// <summary>
/// AvTopMenuItem 交互部分：模板挂载 / 图标与标题渲染 / 箭头旋转 / 指针输入。
/// </summary>
public partial class AvTopMenuItem
{
    #region 模板

    /// <summary>
    /// 应用控件模板：定位项根容器、图标/标题/箭头部件，并刷新图标、内容与箭头方向。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _itemRoot = e.NameScope.Get<Border>(TopMenuItemParts.ItemRoot);
        _iconPresenter = e.NameScope.Get<ContentPresenter>(TopMenuItemParts.ItemIcon);
        _titlePresenter = e.NameScope.Get<ContentPresenter>(TopMenuItemParts.ItemTitle);
        _arrow = e.NameScope.Get<Path>(TopMenuItemParts.ItemArrow);

        // 箭头方向由 UpdateArrow 切换几何 Data（数据级旋转，绕几何中心 (6,6)），
        // 不设控件 RenderTransform——旋转轴心恒等于几何中心，切换零偏移。

        UpdateIcon();
        UpdateContent();
        UpdateArrow();
        UpdatePseudoClasses();
    }

    #endregion

    #region 图标 / 标题 / 箭头

    /// <summary>
    /// 默认图标分派（§6.3）：Geometry → Path；string → 字体图标文本；IImage → Image；其他不渲染。
    /// 颜色一律走主题类样式（Path.topmenu-icon / TextBlock.topmenu-icon），保证主题热切换。
    /// </summary>
    private void UpdateIcon()
    {
        if (_iconPresenter == null) return;

        _iconPresenter.ContentTemplate = null;
        var icon = BuildDefaultIcon(Item?.Icon);
        _iconPresenter.Content = icon;
        // 无图标时不占位：模板图标 presenter 带固定 Width+IconMargin，留空会把标题推到右侧
        _iconPresenter.IsVisible = icon != null;
    }

    private static Control? BuildDefaultIcon(object? icon)
    {
        switch (icon)
        {
            case null:
                return null;
            case Geometry geometry:
                return new Path
                {
                    Data = geometry,
                    Stretch = Stretch.Uniform,
                    Classes = { "topmenu-icon" },
                };
            case string text:
                return new TextBlock
                {
                    Text = text,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Classes = { "topmenu-icon" },
                };
            case IImage image:
                return new Image
                {
                    Source = image,
                    Stretch = Stretch.Uniform,
                    Classes = { "topmenu-icon" },
                };
            default:
                return null;
        }
    }

    private void UpdateContent()
    {
        if (_titlePresenter == null) return;
        _titlePresenter.Content = Item?.Title;
    }

    /// <summary>
    /// 箭头几何切换（数据级旋转，绕几何中心 (6,6)）：
    /// 一级项（:root）收起 ▾、打开 ▴；子级项（:sub）收起 ▸、级联打开 ▾。
    /// 切换 Data 而非旋转控件——旋转轴心恒为几何中心，切换零偏移。
    /// </summary>
    private void UpdateArrow()
    {
        if (_arrow == null) return;

        string key;
        if (IsRoot)
        {
            key = IsOpen ? "TopMenuArrowOpenGeometry" : "TopMenuArrowGeometry";
        }
        else
        {
            key = IsOpen ? "TopMenuArrowGeometry" : "TopMenuArrowSubGeometry";
        }

        if (ResourceNodeExtensions.TryFindResource(this, key, out var value) && value is Geometry geometry)
        {
            _arrow.Data = geometry;
        }
    }

    #endregion

    #region 指针输入

    /// <summary>
    /// 处理指针按下：左键按下且菜单项可用时进入按下态、获取焦点并通知所属菜单。
    /// </summary>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var item = Item;
        if (item == null || item.IsDisabled) return;

        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            e.Handled = true;
            PseudoClasses.Set(":pressed", true);
            // 点击项获得焦点，保证键盘连续导航
            Focus(NavigationMethod.Pointer, KeyModifiers.None);
            Owner?.HandleItemPressed(this);
        }
    }

    /// <summary>
    /// 处理指针释放：清除按下态。
    /// </summary>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        PseudoClasses.Set(":pressed", false);
    }

    /// <summary>
    /// 处理指针捕获丢失：清除按下态。
    /// </summary>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        PseudoClasses.Set(":pressed", false);
    }

    /// <summary>
    /// 处理指针进入：悬停有子级的可用父项时，通知所属菜单安排延迟展开。
    /// </summary>
    protected override void OnPointerEntered(PointerEventArgs e)
    {
        base.OnPointerEntered(e);
        var item = Item;
        if (item == null || !item.HasChildren() || item.IsDisabled) return;

        // Hover 模式：悬停有子级的父项 → 延迟展开（Trigger 判断在容器内，§12.2）
        Owner?.SchedulePopupOpen(this);
    }

    /// <summary>
    /// 处理指针离开：通知所属菜单安排延迟关闭弹出面板。
    /// </summary>
    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        Owner?.SchedulePopupClose(this);
    }

    #endregion
}
