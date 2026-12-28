using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Av.RadioButton.Enums;

namespace Av.RadioButton.Controls;

/// <summary>
/// AvRadioButton：Av UI 设计系统的单选按钮控件。
/// <para>骨架实现（Task B3.2）：继承 <c>Avalonia.Controls.RadioButton</c> 复用其 <c>IsChecked</c>（基类 <c>bool?</c>，本控件仅呈现两态 —
/// 圆点 Scale 0/1 不使用三态视觉）/ <c>GroupName</c> / <c>Checked</c> / <c>Unchecked</c> / <c>IsCheckedChanged</c> / <c>Click</c>；
/// 追加 <c>Label</c> / <c>Size</c> / <c>LabelPlacement</c> / <c>LabelSpacing</c> / <c>Value</c> / <c>HasError</c> / <c>ErrorMessage</c> 等设计系统属性；
/// 提供 <see cref="HasFocus"/> 派生只读属性；
/// 通过伪类 <c>:size-*</c> / <c>:label-*</c> / <c>:error</c> 驱动主题样式；
/// 模板视觉稍后（B3.3）补齐。</para>
/// </summary>
public partial class AvRadioButton : Avalonia.Controls.RadioButton
{
    #region Styled Properties

    /// <summary>单选按钮右侧文字标签（等价于 <c>Content</c>，为语义清晰单独暴露）。</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AvRadioButton, string?>(nameof(Label));

    /// <summary>尺寸变体。默认 <see cref="RadioButtonSize.MD"/>。</summary>
    public static readonly StyledProperty<RadioButtonSize> SizeProperty =
        AvaloniaProperty.Register<AvRadioButton, RadioButtonSize>(nameof(Size), RadioButtonSize.MD);

    /// <summary>是否处于错误态，触发 <c>:error</c> 伪类，供 FormItem 联动。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvRadioButton, bool>(nameof(HasError));

    /// <summary>错误提示信息（不在自身内展示，由外层 FormItem/Tooltip 消费）。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvRadioButton, string?>(nameof(ErrorMessage));

    /// <summary>组模式下的值键。<c>AvRadioGroup</c> 会将该属性与 <c>SelectedValue</c> 比较。</summary>
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<AvRadioButton, object?>(nameof(Value));

    /// <summary>标签位置：<c>Left</c> / <c>Right</c>。默认 <c>Right</c>。</summary>
    public static readonly StyledProperty<RadioButtonLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvRadioButton, RadioButtonLabelPlacement>(
            nameof(LabelPlacement),
            RadioButtonLabelPlacement.Right);

    /// <summary>圆环与标签之间的间距；<c>-1</c> 表示使用尺寸令牌默认值。</summary>
    public static readonly StyledProperty<double> LabelSpacingProperty =
        AvaloniaProperty.Register<AvRadioButton, double>(nameof(LabelSpacing), -1d);

    #endregion

    #region Direct (Read-only) Properties

    private bool _hasFocus;
    /// <summary>是否拥有键盘焦点。</summary>
    public static readonly DirectProperty<AvRadioButton, bool> HasFocusProperty =
        AvaloniaProperty.RegisterDirect<AvRadioButton, bool>(
            nameof(HasFocus),
            o => o._hasFocus);

    #endregion

    #region Static Ctor — 属性联动注册

    static AvRadioButton()
    {
        // 伪类联动
        SizeProperty.Changed.AddClassHandler<AvRadioButton>((o, _) => o.UpdatePseudoClasses());
        LabelPlacementProperty.Changed.AddClassHandler<AvRadioButton>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvRadioButton>((o, _) => o.UpdatePseudoClasses());

        // 无障碍默认名称随标签/内容同步
        LabelProperty.Changed.AddClassHandler<AvRadioButton>((o, _) => o.SyncAutomationName());
        ContentControl.ContentProperty.Changed.AddClassHandler<AvRadioButton>((o, _) => o.SyncAutomationName());

        // 基类 IsChecked 变化同步推送自身内部状态（不修改 IsChecked 值）
        IsCheckedProperty.Changed.AddClassHandler<AvRadioButton>((o, e) => o.OnIsCheckedChangedInternal(e));
    }

    #endregion

    #region Ctor

    /// <summary>创建 AvRadioButton 实例。</summary>
    public AvRadioButton()
    {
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
        return "单选框";
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = IsChecked == true ? "已选中" : "未选中";
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    #endregion

    #region 联动 / 状态处理

    private void OnIsCheckedChangedInternal(AvaloniaPropertyChangedEventArgs e)
    {
        // 单选按钮对外只暴露两态视觉（圆点 Scale 0/1），IsChecked 在基类已是 bool?。
        // 这里仅更新伪类；不修改 IsChecked 值以避免与基类 GroupName 互斥逻辑冲突。
        UpdatePseudoClasses();
        SyncAutomationStatus();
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

        PseudoClasses.Set(":size-sm", Size == RadioButtonSize.SM);
        PseudoClasses.Set(":size-md", Size == RadioButtonSize.MD);
        PseudoClasses.Set(":size-lg", Size == RadioButtonSize.LG);

        PseudoClasses.Set(":label-left", LabelPlacement == RadioButtonLabelPlacement.Left);
        PseudoClasses.Set(":label-right", LabelPlacement == RadioButtonLabelPlacement.Right);

        PseudoClasses.Set(":error", HasError);
    }

    #endregion
}
