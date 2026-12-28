using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.CheckBox.Enums;
using Av.CheckBox.Events;

namespace Av.CheckBox.Controls;

/// <summary>
/// AvCheckBox：Av UI 设计系统的复选框控件。
/// <para>骨架实现（Task B2.2）：继承 <see cref="ToggleButton"/> 复用其 <c>IsChecked</c> / <c>IsThreeState</c> 三态语义，
/// 追加 <c>Label</c> / <c>Size</c> / <c>LabelPlacement</c> / <c>HasError</c> 等设计系统属性；
/// 提供 <see cref="CheckState"/> / <see cref="HasFocus"/> 派生只读属性；
/// 通过伪类 <c>:size-*</c> / <c>:label-*</c> / <c>:error</c> / <c>:three-state</c> 驱动主题样式；
/// 模板视觉稍后（B2.3）补齐。</para>
/// </summary>
public partial class AvCheckBox : ToggleButton
{
    #region Styled Properties（不重复声明 ToggleButton 已有的 IsChecked / IsThreeState / IsEnabled / Foreground / Background / BorderBrush 等）

    /// <summary>复选框右侧文字标签（等价于 <c>Content</c>，为语义清晰单独暴露）。</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AvCheckBox, string?>(nameof(Label));

    /// <summary>尺寸变体。默认 <see cref="CheckBoxSize.MD"/>。</summary>
    public static readonly StyledProperty<CheckBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvCheckBox, CheckBoxSize>(nameof(Size), CheckBoxSize.MD);

    /// <summary>
    /// 语义快捷通道：<c>true</c> 等价于 <c>IsChecked=null</c>；双向联动。
    /// </summary>
    public static readonly StyledProperty<bool> IsIndeterminateProperty =
        AvaloniaProperty.Register<AvCheckBox, bool>(
            nameof(IsIndeterminate),
            defaultBindingMode: BindingMode.TwoWay);

    /// <summary>是否处于错误态，触发 <c>:error</c> 伪类，供 FormItem 联动。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvCheckBox, bool>(nameof(HasError));

    /// <summary>错误提示信息（不在自身内展示，由外层 FormItem/Tooltip 消费）。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvCheckBox, string?>(nameof(ErrorMessage));

    /// <summary>组模式下的值键。<c>AvCheckBoxGroup</c> 将该属性与 <c>SelectedValues</c> 匹配。</summary>
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<AvCheckBox, object?>(nameof(Value));

    /// <summary>标签位置：<c>Left</c> / <c>Right</c>。默认 <c>Right</c>。</summary>
    public static readonly StyledProperty<CheckBoxLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvCheckBox, CheckBoxLabelPlacement>(
            nameof(LabelPlacement),
            CheckBoxLabelPlacement.Right);

    /// <summary>图标与标签之间的间距；<c>-1</c> 表示使用尺寸令牌默认值。</summary>
    public static readonly StyledProperty<double> LabelSpacingProperty =
        AvaloniaProperty.Register<AvCheckBox, double>(nameof(LabelSpacing), -1d);

    #endregion

    #region Direct (Read-only) Properties

    private CheckState _checkState = CheckState.Unchecked;
    /// <summary>当前三态枚举形式（<see cref="CheckState.Checked"/> / <see cref="CheckState.Unchecked"/> / <see cref="CheckState.Indeterminate"/>）。</summary>
    public static readonly DirectProperty<AvCheckBox, CheckState> CheckStateProperty =
        AvaloniaProperty.RegisterDirect<AvCheckBox, CheckState>(
            nameof(CheckState),
            o => o._checkState);

    private bool _hasFocus;
    /// <summary>是否拥有键盘焦点。</summary>
    public static readonly DirectProperty<AvCheckBox, bool> HasFocusProperty =
        AvaloniaProperty.RegisterDirect<AvCheckBox, bool>(
            nameof(HasFocus),
            o => o._hasFocus);

    #endregion

    #region Routed Events

    /// <summary>三态变更后触发，附带旧值/新值（Direct 路由）。</summary>
    public static readonly RoutedEvent<CheckStateChangedEventArgs> CheckStateChangedEvent =
        RoutedEvent.Register<AvCheckBox, CheckStateChangedEventArgs>(
            nameof(CheckStateChanged), RoutingStrategies.Direct);

    /// <summary>三态变更事件。</summary>
    public event EventHandler<CheckStateChangedEventArgs>? CheckStateChanged
    {
        add => AddHandler(CheckStateChangedEvent, value);
        remove => RemoveHandler(CheckStateChangedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动注册

    static AvCheckBox()
    {
        // 无障碍默认名称与状态随属性同步
        LabelProperty.Changed.AddClassHandler<AvCheckBox>((o, _) => o.SyncAutomationName());
        ContentControl.ContentProperty.Changed.AddClassHandler<AvCheckBox>((o, _) => o.SyncAutomationName());

        // IsChecked（继承自 ToggleButton）变化 → 派生 CheckState / IsIndeterminate / 伪类 / CheckStateChanged
        IsCheckedProperty.Changed.AddClassHandler<AvCheckBox>((o, e) => o.OnIsCheckedChangedInternal(e));

        // IsIndeterminate → 反向同步 IsChecked=null
        IsIndeterminateProperty.Changed.AddClassHandler<AvCheckBox>((o, e) => o.OnIsIndeterminateChanged(e));

        // 伪类联动
        SizeProperty.Changed.AddClassHandler<AvCheckBox>((o, _) => o.UpdatePseudoClasses());
        LabelPlacementProperty.Changed.AddClassHandler<AvCheckBox>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvCheckBox>((o, _) => o.UpdatePseudoClasses());
        IsThreeStateProperty.Changed.AddClassHandler<AvCheckBox>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    /// <summary>创建 AvCheckBox 实例。</summary>
    public AvCheckBox()
    {
        RecalculateCheckState(IsChecked);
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
        if (!string.IsNullOrWhiteSpace(Label)) return Label!.Trim();
        var contentText = Content switch
        {
            string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
            TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
            _ => null
        };
        if (!string.IsNullOrEmpty(contentText)) return contentText;
        if (!string.IsNullOrWhiteSpace(Name)) return Name!;
        return "复选框";
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = IsChecked switch
        {
            true => "已选中",
            null => "部分选中",
            _ => "未选中"
        };
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    #endregion

    #region 属性联动

    private bool _syncingIndeterminate;

    private void OnIsCheckedChangedInternal(AvaloniaPropertyChangedEventArgs e)
    {
        var oldValue = e.OldValue as bool?;
        var newValue = e.NewValue as bool?;

        RecalculateCheckState(newValue);
        UpdatePseudoClasses();
        SyncAutomationStatus();

        // 同步 IsIndeterminate 语义快捷通道（避免无限递归）
        if (!_syncingIndeterminate)
        {
            _syncingIndeterminate = true;
            try
            {
                var indeterminate = newValue is null;
                if (IsIndeterminate != indeterminate)
                {
                    SetCurrentValue(IsIndeterminateProperty, indeterminate);
                }
            }
            finally
            {
                _syncingIndeterminate = false;
            }
        }

        RaiseEvent(new CheckStateChangedEventArgs(CheckStateChangedEvent, this, oldValue, newValue));
    }

    private void OnIsIndeterminateChanged(AvaloniaPropertyChangedEventArgs e)
    {
        if (_syncingIndeterminate) return;
        var isIndeterminate = e.NewValue is bool b && b;

        _syncingIndeterminate = true;
        try
        {
            if (isIndeterminate)
            {
                // 进入半选态；仅在 IsThreeState 才有意义，但语义上强制置 null
                SetCurrentValue(IsCheckedProperty, (bool?)null);
            }
            else if (IsChecked is null)
            {
                // 由半选跳出，退到未选中
                SetCurrentValue(IsCheckedProperty, false);
            }
        }
        finally
        {
            _syncingIndeterminate = false;
        }
    }

    private void RecalculateCheckState(bool? current)
    {
        var newState = current switch
        {
            true => CheckState.Checked,
            false => CheckState.Unchecked,
            null => CheckState.Indeterminate
        };

        if (_checkState == newState) return;
        var old = _checkState;
        _checkState = newState;
        RaisePropertyChanged(CheckStateProperty, old, _checkState);
    }

    #endregion

    #region 焦点跟踪

    /// <inheritdoc/>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        SetFocusFlag(true);
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        SetFocusFlag(false);
    }

    private void SetFocusFlag(bool value)
    {
        if (_hasFocus == value) return;
        var old = _hasFocus;
        _hasFocus = value;
        RaisePropertyChanged(HasFocusProperty, old, _hasFocus);
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] LabelPlacementClasses = { ":label-left", ":label-right" };

    private void UpdatePseudoClasses()
    {
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        foreach (var c in LabelPlacementClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":size-sm", Size == CheckBoxSize.SM);
        PseudoClasses.Set(":size-md", Size == CheckBoxSize.MD);
        PseudoClasses.Set(":size-lg", Size == CheckBoxSize.LG);

        PseudoClasses.Set(":label-left", LabelPlacement == CheckBoxLabelPlacement.Left);
        PseudoClasses.Set(":label-right", LabelPlacement == CheckBoxLabelPlacement.Right);

        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":three-state", IsThreeState);
    }

    #endregion
}
