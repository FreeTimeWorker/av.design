using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Dialog.Enums;
using Av.Dialog.Events;
using AvButton = Av.Button.Controls.AvButton;
using AvButtonVariant = Av.Button.Controls.ButtonVariant;
using AvButtonSize = Av.Button.Controls.ButtonSize;
using AvlButton = Avalonia.Controls.Button;

namespace Av.Dialog.Controls;

/// <summary>
/// AvDialog：自定义内容对话框控件，继承自 <see cref="ContentControl"/>。
/// <para>承载用户自定义内容（表单/确认/详情等），由 <see cref="Av.Dialog.Services.DialogService"/> 自动创建和管理。</para>
/// </summary>
public partial class AvDialog : ContentControl
{
    #region Styled Properties

    /// <summary>对话框标题。</summary>
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<AvDialog, string?>(nameof(Title));

    /// <summary>是否显示关闭按钮。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowCloseButtonProperty =
        AvaloniaProperty.Register<AvDialog, bool>(nameof(ShowCloseButton), true);

    /// <summary>点击遮罩是否关闭。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> CloseOnMaskProperty =
        AvaloniaProperty.Register<AvDialog, bool>(nameof(CloseOnMask), true);

    /// <summary>按 ESC 是否关闭。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> CloseOnEscapeProperty =
        AvaloniaProperty.Register<AvDialog, bool>(nameof(CloseOnEscape), true);

    /// <summary>尺寸变体。默认 <see cref="DialogSize.MD"/>。</summary>
    public static readonly StyledProperty<DialogSize> SizeProperty =
        AvaloniaProperty.Register<AvDialog, DialogSize>(nameof(Size), DialogSize.MD);

    /// <summary>按钮集合。</summary>
    public static readonly StyledProperty<IList<Models.DialogButton>?> ButtonsProperty =
        AvaloniaProperty.Register<AvDialog, IList<Models.DialogButton>?>(nameof(Buttons));

    /// <summary>默认聚焦按钮（回车触发）。</summary>
    public static readonly StyledProperty<DialogResult?> DefaultButtonProperty =
        AvaloniaProperty.Register<AvDialog, DialogResult?>(nameof(DefaultButton));

    /// <summary>ESC 触发的按钮。默认 <see cref="DialogResult.Cancel"/>。</summary>
    public static readonly StyledProperty<DialogResult?> CancelButtonProperty =
        AvaloniaProperty.Register<AvDialog, DialogResult?>(nameof(CancelButton), DialogResult.Cancel);

    /// <summary>是否打开。</summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AvDialog, bool>(nameof(IsOpen));

    /// <summary>唯一标识。</summary>
    public static readonly StyledProperty<string?> DialogIdProperty =
        AvaloniaProperty.Register<AvDialog, string?>(nameof(DialogId));

    #endregion

    #region Direct Properties

    private bool _hasTitle;
    private bool _hasButtons;

    /// <summary>是否有标题。</summary>
    public static readonly DirectProperty<AvDialog, bool> HasTitleProperty =
        AvaloniaProperty.RegisterDirect<AvDialog, bool>(nameof(HasTitle), o => o._hasTitle);

    /// <summary>是否有按钮。</summary>
    public static readonly DirectProperty<AvDialog, bool> HasButtonsProperty =
        AvaloniaProperty.RegisterDirect<AvDialog, bool>(nameof(HasButtons), o => o._hasButtons);

    #endregion

    #region Routed Events

    /// <summary>对话框打开后触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> OpenedEvent =
        RoutedEvent.Register<AvDialog, RoutedEventArgs>(nameof(Opened), RoutingStrategies.Bubble);

    /// <summary>对话框关闭后触发。</summary>
    public static readonly RoutedEvent<DialogClosedEventArgs> ClosedEvent =
        RoutedEvent.Register<AvDialog, DialogClosedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <summary>对话框即将关闭时触发（可取消）。</summary>
    public static readonly RoutedEvent<DialogClosingEventArgs> ClosingEvent =
        RoutedEvent.Register<AvDialog, DialogClosingEventArgs>(nameof(Closing), RoutingStrategies.Bubble);

    /// <summary>
    /// 对话框打开后触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<RoutedEventArgs>? Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    /// <summary>
    /// 对话框关闭后触发的冒泡路由事件。
    /// </summary>
    public event EventHandler<DialogClosedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <summary>
    /// 对话框即将关闭时触发的冒泡路由事件（可通过事件参数取消关闭）。
    /// </summary>
    public event EventHandler<DialogClosingEventArgs>? Closing
    {
        add => AddHandler(ClosingEvent, value);
        remove => RemoveHandler(ClosingEvent, value);
    }

    #endregion

    #region Static Ctor

    static AvDialog()
    {
        TitleProperty.Changed.AddClassHandler<AvDialog>((o, _) => o.UpdatePseudoClasses());
        ButtonsProperty.Changed.AddClassHandler<AvDialog>((o, _) => o.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvDialog>((o, _) => o.UpdatePseudoClasses());
        ShowCloseButtonProperty.Changed.AddClassHandler<AvDialog>((o, _) => o.UpdatePseudoClasses());
        IsOpenProperty.Changed.AddClassHandler<AvDialog>(OnIsOpenChanged);
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvDialog"/> 实例，设置焦点属性并刷新伪类。
    /// </summary>
    public AvDialog()
    {
        Focusable = true;
        IsTabStop = false;
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 对话框标题。
    /// </summary>
    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// 是否显示关闭按钮，默认 <c>true</c>。
    /// </summary>
    public bool ShowCloseButton
    {
        get => GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    /// <summary>
    /// 点击遮罩是否关闭，默认 <c>true</c>。
    /// </summary>
    public bool CloseOnMask
    {
        get => GetValue(CloseOnMaskProperty);
        set => SetValue(CloseOnMaskProperty, value);
    }

    /// <summary>
    /// 按 ESC 是否关闭，默认 <c>true</c>。
    /// </summary>
    public bool CloseOnEscape
    {
        get => GetValue(CloseOnEscapeProperty);
        set => SetValue(CloseOnEscapeProperty, value);
    }

    /// <summary>
    /// 尺寸变体，默认 <see cref="DialogSize.MD"/>。
    /// </summary>
    public DialogSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// 底部按钮集合。
    /// </summary>
    public IList<Models.DialogButton>? Buttons
    {
        get => GetValue(ButtonsProperty);
        set => SetValue(ButtonsProperty, value);
    }

    /// <summary>
    /// 默认聚焦按钮（回车触发）。
    /// </summary>
    public DialogResult? DefaultButton
    {
        get => GetValue(DefaultButtonProperty);
        set => SetValue(DefaultButtonProperty, value);
    }

    /// <summary>
    /// ESC 触发的按钮，默认 <see cref="DialogResult.Cancel"/>。
    /// </summary>
    public DialogResult? CancelButton
    {
        get => GetValue(CancelButtonProperty);
        set => SetValue(CancelButtonProperty, value);
    }

    /// <summary>
    /// 是否打开。
    /// </summary>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <summary>
    /// 对话框唯一标识。
    /// </summary>
    public string? DialogId
    {
        get => GetValue(DialogIdProperty);
        set => SetValue(DialogIdProperty, value);
    }

    /// <summary>
    /// 是否有标题（只读）。
    /// </summary>
    public bool HasTitle => _hasTitle;
    /// <summary>
    /// 是否有底部按钮（只读）。
    /// </summary>
    public bool HasButtons => _hasButtons;

    #endregion

    #region OnApplyTemplate

    private Border? _partRoot;
    private TextBlock? _partTitle;
    private AvlButton? _partCloseButton;
    private ContentPresenter? _partContentPresenter;
    private StackPanel? _partButtonPanel;

    /// <summary>
    /// 应用控件模板：定位各模板部件、订阅关闭按钮点击并根据按钮集合创建底部按钮。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Border>("PART_Root");
        _partTitle = e.NameScope.Find<TextBlock>("PART_Title");
        _partCloseButton = e.NameScope.Find<AvlButton>("PART_CloseButton");
        _partContentPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
        _partButtonPanel = e.NameScope.Find<StackPanel>("PART_ButtonPanel");

        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseButtonClick;
            AutomationProperties.SetName(_partCloseButton, "关闭对话框");
            AutomationProperties.SetHelpText(_partCloseButton, "关闭当前对话框");
            _partCloseButton.Focusable = true;
            _partCloseButton.IsTabStop = true;
        }

        // 创建按钮
        CreateButtons();
        SyncAutomationLabels();
    }

    #endregion

    #region 关闭按钮

    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        Close(DialogResult.Close, DialogCloseReason.CloseButton);
    }

    #endregion

    #region 按钮

    private void CreateButtons()
    {
        if (_partButtonPanel is null) return;

        _partButtonPanel.Children.Clear();

        var buttons = Buttons;
        if (buttons is null || buttons.Count == 0) return;

        foreach (var btn in buttons)
        {
            var button = new AvButton
            {
                Content = btn.Text,
                Variant = btn.IsPrimary ? AvButtonVariant.Primary : AvButtonVariant.Secondary,
                Size = AvButtonSize.SM,
            };

            button.Click += (s, e) =>
            {
                if (btn.Command?.CanExecute(btn.CommandParameter) == true)
                {
                    btn.Command.Execute(btn.CommandParameter);
                }
                Close(btn.Result, DialogCloseReason.Button);
            };

            _partButtonPanel.Children.Add(button);
        }
    }

    #endregion

    #region 关闭

    private bool _isClosed;

    internal void Close(DialogResult result, DialogCloseReason reason)
    {
        if (_isClosed || !IsOpen) return;

        // 触发 Closing 事件
        var closingArgs = new DialogClosingEventArgs(ClosingEvent, this, result);
        RaiseEvent(closingArgs);
        if (closingArgs.Cancel) return;

        _isClosed = true;
        IsOpen = false;

        // 触发 Closed 事件
        RaiseEvent(new DialogClosedEventArgs(ClosedEvent, this, DialogId, result, reason));
    }

    #endregion

    #region 键盘

    /// <summary>
    /// 处理键盘输入：ESC 按取消按钮关闭，Enter 按默认按钮关闭。
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape && CloseOnEscape)
        {
            Close(CancelButton ?? DialogResult.Cancel, DialogCloseReason.Escape);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            var defaultBtn = DefaultButton;
            if (defaultBtn.HasValue)
            {
                Close(defaultBtn.Value, DialogCloseReason.Button);
                e.Handled = true;
            }
        }
        base.OnKeyDown(e);
    }

    #endregion

    #region 属性联动

    private static void OnIsOpenChanged(AvDialog dialog, AvaloniaPropertyChangedEventArgs e)
    {
        var isOpen = e.NewValue is bool b && b;
        dialog.UpdatePseudoClasses();

        if (isOpen)
        {
            dialog._isClosed = false;
            dialog.RaiseEvent(new RoutedEventArgs(OpenedEvent, dialog));
            dialog.Focus();
        }
        else if (!dialog._isClosed)
        {
            // 外部（TwoWay 绑定等）直接置 IsOpen=false：走与 Close() 一致的关闭契约，
            // 补发 Closed 使 DialogService 的 Task 完成（_isClosed 标记避免与内部 Close 重复触发）
            dialog._isClosed = true;
            dialog.RaiseEvent(new DialogClosedEventArgs(ClosedEvent, dialog, dialog.DialogId, DialogResult.Cancel, DialogCloseReason.Manual));
        }
    }

    #endregion

    #region Pseudo Classes

    /// <summary>
    /// 根据当前属性刷新标题/按钮存在标记及尺寸、可关闭等伪类。
    /// </summary>
    protected virtual void UpdatePseudoClasses()
    {
        _hasTitle = !string.IsNullOrEmpty(Title);
        _hasButtons = Buttons is not null && Buttons.Count > 0;

        RaisePropertyChanged(HasTitleProperty, default, _hasTitle);
        RaisePropertyChanged(HasButtonsProperty, default, _hasButtons);

        PseudoClasses.Set(":size-sm", Size == DialogSize.SM);
        PseudoClasses.Set(":size-md", Size == DialogSize.MD);
        PseudoClasses.Set(":size-lg", Size == DialogSize.LG);
        PseudoClasses.Set(":size-fullwidth", Size == DialogSize.FullWidth);
        PseudoClasses.Set(":has-title", _hasTitle);
        PseudoClasses.Set(":no-title", !_hasTitle);
        PseudoClasses.Set(":has-buttons", _hasButtons);
        PseudoClasses.Set(":no-buttons", !_hasButtons);
        PseudoClasses.Set(":closable", ShowCloseButton);
        PseudoClasses.Set(":not-closable", !ShowCloseButton);
        SyncAutomationLabels();
    }

    #endregion

    #region 无障碍

    private string? _autoAutomationName;

    /// <summary>对话框用于无障碍名称的标题（AvMessageBox 可覆盖为派生标题）。</summary>
    protected virtual string? GetAutomationTitle() => Title;

    private void SyncAutomationLabels()
    {
        var currentName = AutomationProperties.GetName(this);
        var title = GetAutomationTitle();
        var nextName = !string.IsNullOrWhiteSpace(title)
            ? title!.Trim()
            : (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "对话框");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Window);
        }
    }

    #endregion
}
