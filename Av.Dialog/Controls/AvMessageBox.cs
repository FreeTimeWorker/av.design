using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Av.Dialog.Enums;
using Av.Dialog.Events;
using Av.Dialog.Models;

namespace Av.Dialog.Controls;

/// <summary>
/// AvMessageBox：消息对话框控件，继承自 <see cref="AvDialog"/>。
/// <para>提供预设模板（Info/Warning/Error/Question）+ 按钮组（OK/Cancel/Yes/No），简化常见确认/提示场景。</para>
/// </summary>
public class AvMessageBox : AvDialog
{
    #region Styled Properties

    /// <summary>消息文字（替代 Content，简化使用）。</summary>
    public static readonly StyledProperty<string?> MessageProperty =
        AvaloniaProperty.Register<AvMessageBox, string?>(nameof(Message));

    /// <summary>消息类型：Info / Warning / Error / Question。默认 <see cref="MessageBoxType.Info"/>。</summary>
    public static readonly StyledProperty<MessageBoxType> TypeProperty =
        AvaloniaProperty.Register<AvMessageBox, MessageBoxType>(nameof(Type), MessageBoxType.Info);

    /// <summary>自定义图标，覆盖默认类型图标。</summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvMessageBox, object?>(nameof(Icon));

    /// <summary>是否显示图标。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowIconProperty =
        AvaloniaProperty.Register<AvMessageBox, bool>(nameof(ShowIcon), true);

    /// <summary>按钮组配置。默认 <see cref="MessageBoxButtons.OK"/>。</summary>
    public static readonly StyledProperty<MessageBoxButtons> MessageBoxButtonsProperty =
        AvaloniaProperty.Register<AvMessageBox, MessageBoxButtons>(nameof(MessageBoxButtons), MessageBoxButtons.OK);

    #endregion

    #region Direct Properties

    private object? _effectiveIcon;
    private string? _effectiveTitle;
    private IList<DialogButton>? _effectiveButtons;

    /// <summary>实际显示图标。</summary>
    public static readonly DirectProperty<AvMessageBox, object?> EffectiveIconProperty =
        AvaloniaProperty.RegisterDirect<AvMessageBox, object?>(
            nameof(EffectiveIcon), o => o._effectiveIcon);

    /// <summary>实际显示标题。</summary>
    public static readonly DirectProperty<AvMessageBox, string?> EffectiveTitleProperty =
        AvaloniaProperty.RegisterDirect<AvMessageBox, string?>(
            nameof(EffectiveTitle), o => o._effectiveTitle);

    /// <summary>实际按钮集合。</summary>
    public static readonly DirectProperty<AvMessageBox, IList<DialogButton>?> EffectiveButtonsProperty =
        AvaloniaProperty.RegisterDirect<AvMessageBox, IList<DialogButton>?>(
            nameof(EffectiveButtons), o => o._effectiveButtons);

    #endregion

    #region Static Ctor

    static AvMessageBox()
    {
        MessageProperty.Changed.AddClassHandler<AvMessageBox>((o, _) => o.UpdatePseudoClasses());
        TypeProperty.Changed.AddClassHandler<AvMessageBox>((o, _) =>
        {
            o.UpdateEffectiveIcon();
            o.UpdateEffectiveTitle();
            o.UpdateEffectiveButtons();
            o.UpdatePseudoClasses();
        });
        IconProperty.Changed.AddClassHandler<AvMessageBox>((o, _) => o.UpdateEffectiveIcon());
        ShowIconProperty.Changed.AddClassHandler<AvMessageBox>((o, _) => o.UpdatePseudoClasses());
        MessageBoxButtonsProperty.Changed.AddClassHandler<AvMessageBox>((o, _) =>
        {
            o.UpdateEffectiveButtons();
            o.UpdatePseudoClasses();
        });
        TitleProperty.Changed.AddClassHandler<AvMessageBox>((o, _) => o.UpdateEffectiveTitle());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvMessageBox"/> 实例，计算默认图标、标题与按钮并刷新伪类。
    /// </summary>
    public AvMessageBox()
    {
        UpdateEffectiveIcon();
        UpdateEffectiveTitle();
        UpdateEffectiveButtons();
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="MessageProperty"/>
    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    /// <inheritdoc cref="TypeProperty"/>
    public MessageBoxType Type
    {
        get => GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <inheritdoc cref="IconProperty"/>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <inheritdoc cref="ShowIconProperty"/>
    public bool ShowIcon
    {
        get => GetValue(ShowIconProperty);
        set => SetValue(ShowIconProperty, value);
    }

    /// <inheritdoc cref="MessageBoxButtonsProperty"/>
    public MessageBoxButtons MessageBoxButtons
    {
        get => GetValue(MessageBoxButtonsProperty);
        set => SetValue(MessageBoxButtonsProperty, value);
    }

    /// <inheritdoc cref="EffectiveIconProperty"/>
    public object? EffectiveIcon => _effectiveIcon;

    /// <inheritdoc cref="EffectiveTitleProperty"/>
    public string? EffectiveTitle => _effectiveTitle;

    /// <inheritdoc cref="EffectiveButtonsProperty"/>
    public IList<DialogButton>? EffectiveButtons => _effectiveButtons;

    #endregion

    #region 属性联动

    private void UpdateEffectiveIcon()
    {
        var icon = Icon;
        if (icon is not null)
        {
            SetAndRaise(EffectiveIconProperty, ref _effectiveIcon, icon);
            return;
        }

        var defaultIcon = Type switch
        {
            MessageBoxType.Info => "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 15h-2v-6h2v6zm0-8h-2V7h2v2z",
            MessageBoxType.Warning => "M1 21h22L12 2 1 21zm12-3h-2v-2h2v2zm0-4h-2v-4h2v4z",
            MessageBoxType.Error => "M12 2C6.47 2 2 6.47 2 12s4.47 10 10 10 10-4.47 10-10S17.53 2 12 2zm5 13.59L15.59 17 12 13.41 8.41 17 7 15.59 10.59 12 7 8.41 8.41 7 12 10.59 15.59 7 17 8.41 13.41 12 17 15.59z",
            MessageBoxType.Question => "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 17h-2v-2h2v2zm2.07-7.75l-.9.92C13.45 12.9 13 13.5 13 15h-2v-.5c0-1.1.45-2.1 1.17-2.83l1.24-1.26c.37-.36.59-.86.59-1.41 0-1.1-.9-2-2-2s-2 .9-2 2H8c0-2.21 1.79-4 4-4s4 1.79 4 4c0 .88-.36 1.68-.93 2.25z",
            _ => null
        };
        SetAndRaise(EffectiveIconProperty, ref _effectiveIcon, defaultIcon);
    }

    private void UpdateEffectiveTitle()
    {
        var title = Title;
        if (!string.IsNullOrEmpty(title))
        {
            SetAndRaise(EffectiveTitleProperty, ref _effectiveTitle, title);
            return;
        }

        var defaultTitle = Type switch
        {
            MessageBoxType.Info => "提示",
            MessageBoxType.Warning => "警告",
            MessageBoxType.Error => "错误",
            MessageBoxType.Question => "确认",
            _ => null
        };
        SetAndRaise(EffectiveTitleProperty, ref _effectiveTitle, defaultTitle);
    }

    private void UpdateEffectiveButtons()
    {
        var buttons = MessageBoxButtons switch
        {
            MessageBoxButtons.OK => new List<DialogButton>
            {
                new("确定", DialogResult.OK, true)
            },
            MessageBoxButtons.OKCancel => new List<DialogButton>
            {
                new("取消", DialogResult.Cancel),
                new("确定", DialogResult.OK, true)
            },
            MessageBoxButtons.YesNo => new List<DialogButton>
            {
                new("否", DialogResult.No),
                new("是", DialogResult.Yes, true)
            },
            MessageBoxButtons.YesNoCancel => new List<DialogButton>
            {
                new("取消", DialogResult.Cancel),
                new("否", DialogResult.No),
                new("是", DialogResult.Yes, true)
            },
            _ => new List<DialogButton>()
        };

        SetAndRaise(EffectiveButtonsProperty, ref _effectiveButtons, buttons);

        // 同步到基类 Buttons 属性
        Buttons = buttons;
        DefaultButton = MessageBoxButtons switch
        {
            MessageBoxButtons.OK => DialogResult.OK,
            MessageBoxButtons.OKCancel => DialogResult.OK,
            MessageBoxButtons.YesNo => DialogResult.Yes,
            MessageBoxButtons.YesNoCancel => DialogResult.Yes,
            _ => (DialogResult?)null
        };
        CancelButton = DialogResult.Cancel;
    }

    #endregion

    #region OnApplyTemplate

    private Viewbox? _partIcon;
    private TextBlock? _partMessage;

    /// <summary>
    /// 应用控件模板：定位图标与消息文本部件。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partIcon = e.NameScope.Find<Viewbox>("PART_Icon");
        _partMessage = e.NameScope.Find<TextBlock>("PART_Message");
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] TypeClasses = { ":info", ":warning", ":error", ":question" };
    private static readonly string[] ButtonClasses = { ":buttons-ok", ":buttons-okcancel", ":buttons-yesno", ":buttons-yesnocancel" };

    /// <inheritdoc/>
    protected override string? GetAutomationTitle() =>
        string.IsNullOrWhiteSpace(Title) ? EffectiveTitle : Title;

    /// <summary>
    /// 刷新类型、图标显隐与按钮组合对应的伪类。
    /// </summary>
    protected override void UpdatePseudoClasses()
    {
        base.UpdatePseudoClasses();

        foreach (var c in TypeClasses) PseudoClasses.Remove(c);
        foreach (var c in ButtonClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":info", Type == MessageBoxType.Info);
        PseudoClasses.Set(":warning", Type == MessageBoxType.Warning);
        PseudoClasses.Set(":error", Type == MessageBoxType.Error);
        PseudoClasses.Set(":question", Type == MessageBoxType.Question);

        PseudoClasses.Set(":has-icon", ShowIcon && _effectiveIcon is not null);
        PseudoClasses.Set(":not-has-icon", !ShowIcon || _effectiveIcon is null);

        PseudoClasses.Set(":buttons-ok", MessageBoxButtons == MessageBoxButtons.OK);
        PseudoClasses.Set(":buttons-okcancel", MessageBoxButtons == MessageBoxButtons.OKCancel);
        PseudoClasses.Set(":buttons-yesno", MessageBoxButtons == MessageBoxButtons.YesNo);
        PseudoClasses.Set(":buttons-yesnocancel", MessageBoxButtons == MessageBoxButtons.YesNoCancel);
    }

    #endregion
}
