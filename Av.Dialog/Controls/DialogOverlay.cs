using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Av.Dialog.Enums;

namespace Av.Dialog.Controls;

/// <summary>
/// DialogOverlay：对话框遮罩层控件，继承自 <see cref="Panel"/>。
/// <para>挂载到 Window 的 Overlay 层，负责遮罩、焦点陷阱、ESC 关闭调度。</para>
/// </summary>
public class DialogOverlay : Panel
{
    #region Styled Properties

    /// <summary>遮罩画刷。</summary>
    public static readonly StyledProperty<IBrush?> MaskBrushProperty =
        AvaloniaProperty.Register<DialogOverlay, IBrush?>(nameof(MaskBrush));

    /// <summary>点击遮罩是否关闭对话框。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> MaskClosableProperty =
        AvaloniaProperty.Register<DialogOverlay, bool>(nameof(MaskClosable), true);

    /// <summary>当前显示的对话框。</summary>
    public static readonly StyledProperty<AvDialog?> CurrentDialogProperty =
        AvaloniaProperty.Register<DialogOverlay, AvDialog?>(nameof(CurrentDialog));

    #endregion

    #region Routed Events

    /// <summary>遮罩点击事件。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> MaskClickEvent =
        RoutedEvent.Register<DialogOverlay, RoutedEventArgs>(nameof(MaskClick), RoutingStrategies.Bubble);

    /// <summary>
    /// 遮罩被点击时触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? MaskClick
    {
        add => AddHandler(MaskClickEvent, value);
        remove => RemoveHandler(MaskClickEvent, value);
    }

    #endregion

    #region Static Ctor

    static DialogOverlay()
    {
        MaskClosableProperty.Changed.AddClassHandler<DialogOverlay>((o, _) => o.UpdatePseudoClasses());
        CurrentDialogProperty.Changed.AddClassHandler<DialogOverlay>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    private readonly Border _mask;
    private readonly Panel _dialogContainer;

    /// <summary>
    /// 初始化 <see cref="DialogOverlay"/> 实例，构建遮罩与对话框容器并刷新伪类。
    /// </summary>
    public DialogOverlay()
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

        _dialogContainer = new Panel
        {
            Name = "PART_DialogContainer",
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
        };

        Children.Add(_mask);
        Children.Add(_dialogContainer);

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="MaskBrushProperty"/>
    public IBrush? MaskBrush
    {
        get => GetValue(MaskBrushProperty);
        set => SetValue(MaskBrushProperty, value);
    }

    /// <inheritdoc cref="MaskClosableProperty"/>
    public bool MaskClosable
    {
        get => GetValue(MaskClosableProperty);
        set => SetValue(MaskClosableProperty, value);
    }

    /// <inheritdoc cref="CurrentDialogProperty"/>
    public AvDialog? CurrentDialog
    {
        get => GetValue(CurrentDialogProperty);
        set => SetValue(CurrentDialogProperty, value);
    }

    #endregion

    #region 遮罩点击

    private void OnMaskPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        RaiseEvent(new RoutedEventArgs(MaskClickEvent, this));

        if (MaskClosable && CurrentDialog is not null)
        {
            CurrentDialog.Close(CurrentDialog.CancelButton ?? DialogResult.Cancel, DialogCloseReason.Mask);
            e.Handled = true;
        }
    }

    #endregion

    #region 对话框管理

    /// <summary>将对话框添加到遮罩层。</summary>
    internal void AddDialog(AvDialog dialog)
    {
        CurrentDialog = dialog;
        IsHitTestVisible = true;
        _mask.IsVisible = true;
        if (!_dialogContainer.Children.Contains(dialog))
        {
            _dialogContainer.Children.Add(dialog);
        }
        Focus();
    }

    /// <summary>从遮罩层移除对话框。</summary>
    internal void RemoveDialog(AvDialog dialog)
    {
        _dialogContainer.Children.Remove(dialog);
        if (CurrentDialog == dialog)
        {
            CurrentDialog = null;
        }

        if (_dialogContainer.Children.Count == 0)
        {
            IsHitTestVisible = false;
            _mask.IsVisible = false;
        }
    }

    #endregion

    #region 焦点陷阱

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Tab)
        {
            if (CurrentDialog is not null)
            {
                e.Handled = true;

                var focusable = GetFocusableElements(CurrentDialog);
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
            if (CurrentDialog is { CloseOnEscape: true })
            {
                CurrentDialog.Close(CurrentDialog.CancelButton ?? DialogResult.Cancel, DialogCloseReason.Escape);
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
        PseudoClasses.Set(":has-dialog", CurrentDialog is not null);
        PseudoClasses.Set(":mask-closable", MaskClosable);
    }

    #endregion
}
