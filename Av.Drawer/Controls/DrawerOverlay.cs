using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Av.Drawer.Enums;

namespace Av.Drawer.Controls;

/// <summary>
/// DrawerOverlay：抽屉遮罩层控件，继承自 <see cref="Panel"/>。
/// <para>挂载到 Window 的 Overlay 层，负责遮罩、焦点陷阱、ESC 关闭调度。</para>
/// </summary>
public class DrawerOverlay : Panel
{
    #region Styled Properties

    /// <summary>遮罩画刷。</summary>
    public static readonly StyledProperty<IBrush?> MaskBrushProperty =
        AvaloniaProperty.Register<DrawerOverlay, IBrush?>(nameof(MaskBrush));

    /// <summary>点击遮罩是否关闭抽屉。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> MaskClosableProperty =
        AvaloniaProperty.Register<DrawerOverlay, bool>(nameof(MaskClosable), true);

    /// <summary>当前显示的抽屉。</summary>
    public static readonly StyledProperty<AvDrawer?> CurrentDrawerProperty =
        AvaloniaProperty.Register<DrawerOverlay, AvDrawer?>(nameof(CurrentDrawer));

    #endregion

    #region Static Ctor

    static DrawerOverlay()
    {
        MaskClosableProperty.Changed.AddClassHandler<DrawerOverlay>((o, _) => o.UpdatePseudoClasses());
        CurrentDrawerProperty.Changed.AddClassHandler<DrawerOverlay>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    private readonly Border _mask;
    private readonly Panel _drawerContainer;

    /// <summary>
    /// 初始化 <see cref="DrawerOverlay"/> 实例，构建遮罩与抽屉容器并刷新伪类。
    /// </summary>
    public DrawerOverlay()
    {
        Focusable = true;
        IsHitTestVisible = false;
        IsTabStop = false;
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
        ClipToBounds = true;
        ZIndex = 1000;

        // 直接构建遮罩层
        _mask = new Border
        {
            Name = "PART_Mask",
            Background = new SolidColorBrush(Color.FromArgb(128, 0, 0, 0)),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
            IsVisible = false,
        };
        _mask.PointerPressed += OnMaskPointerPressed;

        _drawerContainer = new Panel
        {
            Name = "PART_DrawerContainer",
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
        };

        Children.Add(_mask);
        Children.Add(_drawerContainer);

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 遮罩画刷。
    /// </summary>
    public IBrush? MaskBrush
    {
        get => GetValue(MaskBrushProperty);
        set => SetValue(MaskBrushProperty, value);
    }

    /// <summary>
    /// 点击遮罩是否关闭抽屉，默认 <c>true</c>。
    /// </summary>
    public bool MaskClosable
    {
        get => GetValue(MaskClosableProperty);
        set => SetValue(MaskClosableProperty, value);
    }

    /// <summary>
    /// 当前显示的抽屉。
    /// </summary>
    public AvDrawer? CurrentDrawer
    {
        get => GetValue(CurrentDrawerProperty);
        set => SetValue(CurrentDrawerProperty, value);
    }

    #endregion

    #region 遮罩点击

    private void OnMaskPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (MaskClosable && CurrentDrawer is not null)
        {
            CurrentDrawer.Close(DrawerCloseReason.Mask);
            e.Handled = true;
        }
    }

    #endregion

    #region 抽屉管理

    /// <summary>将抽屉添加到遮罩层。</summary>
    internal void AddDrawer(AvDrawer drawer)
    {
        CurrentDrawer = drawer;
        IsHitTestVisible = true;
        _mask.IsVisible = true;
        if (!_drawerContainer.Children.Contains(drawer))
        {
            _drawerContainer.Children.Add(drawer);
        }
        Focus();
    }

    /// <summary>从遮罩层移除抽屉。</summary>
    internal void RemoveDrawer(AvDrawer drawer)
    {
        _drawerContainer.Children.Remove(drawer);
        if (CurrentDrawer == drawer)
        {
            CurrentDrawer = null;
        }

        if (_drawerContainer.Children.Count == 0)
        {
            IsHitTestVisible = false;
            _mask.IsVisible = false;
        }
    }

    #endregion

    #region 焦点陷阱

    /// <summary>
    /// 处理键盘输入：Tab 在抽屉内循环焦点形成焦点陷阱，ESC 按配置关闭当前抽屉。
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
        {
            if (CurrentDrawer is not null)
            {
                e.Handled = true;

                var focusable = GetFocusableElements(CurrentDrawer);
                if (focusable.Count == 0) return;

                var currentFocus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
                var currentIndex = -1;
                for (var i = 0; i < focusable.Count; i++)
                {
                    if (ReferenceEquals(focusable[i], currentFocus))
                    {
                        currentIndex = i;
                        break;
                    }
                }

                var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
                int nextIndex;
                if (currentIndex < 0)
                {
                    nextIndex = shift ? focusable.Count - 1 : 0;
                }
                else
                {
                    nextIndex = shift
                        ? (currentIndex - 1 + focusable.Count) % focusable.Count
                        : (currentIndex + 1) % focusable.Count;
                }

                focusable[nextIndex].Focus();
            }
        }
        else if (e.Key == Key.Escape)
        {
            if (CurrentDrawer is { CloseOnEscape: true })
            {
                CurrentDrawer.Close(DrawerCloseReason.Escape);
                e.Handled = true;
            }
        }

        base.OnKeyDown(e);
    }

    private static List<Control> GetFocusableElements(Control root)
    {
        var result = new List<Control>();
        CollectFocusable(root, result);
        return result;
    }

    private static void CollectFocusable(Control control, List<Control> result)
    {
        if (control.Focusable && control.IsEffectivelyEnabled && control.IsVisible)
        {
            result.Add(control);
        }

        if (control is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                if (child is Control c) CollectFocusable(c, result);
            }
        }
        else if (control is ContentControl cc && cc.Content is Control content)
        {
            CollectFocusable(content, result);
        }
    }

    #endregion

    #region Pseudo Classes

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":has-drawer", CurrentDrawer is not null);
        PseudoClasses.Set(":mask-closable", MaskClosable);
    }

    #endregion
}
