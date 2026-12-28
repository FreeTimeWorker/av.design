using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Av.Alert.Enums;

namespace Av.Alert.Controls;

/// <summary>
/// AvAlert：页面内联提示条（Inline Alert），命名空间 Av.Alert.Controls。
/// <para>用于在页面内容流中就地展示某类信息（表单校验错误汇总、页面顶部全局提示、保存成功提示等）。
/// 可关闭（<see cref="Closable"/>）、可带类型图标（<see cref="ShowIcon"/>）、可带右侧操作区（<see cref="Action"/>）。
/// 参考 Ant Design Alert / Element Plus Alert；关闭语义为「隐藏自身 + 触发 Closed 路由事件」（文档 §4）。</para>
/// </summary>
public partial class AvAlert : TemplatedControl
{
    #region Styled Properties（§2.1，6 个）

    /// <summary>
    /// 提示类型：Info / Success / Warning / Error。决定成套配色（背景/边框/图标/左强调条）与默认图标几何。
    /// 变化时更新 <c>:type-*</c> 互斥伪类并刷新 PART_Icon.Data。默认 <see cref="AlertType.Info"/>。
    /// </summary>
    public static readonly StyledProperty<AlertType> TypeProperty =
        AvaloniaProperty.Register<AvAlert, AlertType>(nameof(Type), AlertType.Info);

    /// <summary>
    /// 提示标题（object?，经 ContentPresenter 呈现：字符串 → 自动 TextBlock，也可传任意控件）。
    /// <c>null</c> 时不渲染标题行（联动 <c>:has-title</c> 伪类）。
    /// </summary>
    public static readonly StyledProperty<object?> TitleProperty =
        AvaloniaProperty.Register<AvAlert, object?>(nameof(Title));

    /// <summary>
    /// 提示正文（object?，可选），位于标题下方，自动换行。
    /// <c>null</c> 时不渲染正文行（联动 <c>:has-description</c> 伪类）。与 <see cref="Title"/> 均 null 时仅显示图标 + 操作区/关闭按钮。
    /// </summary>
    public static readonly StyledProperty<object?> DescriptionProperty =
        AvaloniaProperty.Register<AvAlert, object?>(nameof(Description));

    /// <summary>
    /// 是否显示关闭按钮。true 时渲染 PART_CloseButton（可聚焦），点击 → <c>Close()</c> → 触发 <c>Closed</c> 路由事件。
    /// 联动 <c>:closable</c> 伪类。默认 false（与 Ant Design / Element Plus 一致）。
    /// </summary>
    public static readonly StyledProperty<bool> ClosableProperty =
        AvaloniaProperty.Register<AvAlert, bool>(nameof(Closable), false);

    /// <summary>
    /// 是否显示类型图标（PART_Icon）。false 时隐藏图标、内容整体左移。
    /// 由模板 TemplateBinding 直绑控制，无伪类。默认 true。
    /// </summary>
    public static readonly StyledProperty<bool> ShowIconProperty =
        AvaloniaProperty.Register<AvAlert, bool>(nameof(ShowIcon), true);

    /// <summary>
    /// 右侧操作区内容（object?，如「查看详情」按钮、链接文本），位于标题行右侧、关闭按钮左侧。
    /// <c>null</c> 时不渲染操作区（联动 <c>:has-action</c> 伪类）。
    /// </summary>
    public static readonly StyledProperty<object?> ActionProperty =
        AvaloniaProperty.Register<AvAlert, object?>(nameof(Action));

    #endregion

    #region Static Ctor

    static AvAlert()
    {
        // Type → 互斥伪类 + 图标几何（§7.3）
        TypeProperty.Changed.AddClassHandler<AvAlert>((o, _) => o.OnTypeChanged());

        // 其余内容/交互属性 → 仅刷新伪类
        ClosableProperty.Changed.AddClassHandler<AvAlert>((o, _) => o.UpdatePseudoClasses());
        TitleProperty.Changed.AddClassHandler<AvAlert>((o, _) => o.UpdatePseudoClasses());
        DescriptionProperty.Changed.AddClassHandler<AvAlert>((o, _) => o.UpdatePseudoClasses());
        ActionProperty.Changed.AddClassHandler<AvAlert>((o, _) => o.UpdatePseudoClasses());

        // 显隐 → 重新显示时复位防重入标志与不透明度（§4.4）
        IsVisibleProperty.Changed.AddClassHandler<AvAlert>((o, e) => o.OnIsVisibleChanged(e.GetNewValue<bool>()));
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvAlert"/> 实例，设置无障碍标识并刷新伪类。
    /// </summary>
    public AvAlert()
    {
        // §12 无障碍：语义角色
        AutomationProperties.SetAutomationId(this, "Alert");

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 提示类型：信息、成功、警告或错误，决定配色与默认图标。
    /// </summary>
    public AlertType Type
    {
        get => GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>
    /// 提示标题；为 <c>null</c> 时不渲染标题行。
    /// </summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// 提示正文（可选），位于标题下方并自动换行；为 <c>null</c> 时不渲染正文行。
    /// </summary>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// 是否显示关闭按钮，默认 <c>false</c>。
    /// </summary>
    public bool Closable
    {
        get => GetValue(ClosableProperty);
        set => SetValue(ClosableProperty, value);
    }

    /// <summary>
    /// 是否显示类型图标，默认 <c>true</c>。
    /// </summary>
    public bool ShowIcon
    {
        get => GetValue(ShowIconProperty);
        set => SetValue(ShowIconProperty, value);
    }

    /// <summary>
    /// 右侧操作区内容；为 <c>null</c> 时不渲染操作区。
    /// </summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    #endregion

    #region 无障碍

    private string? _autoAutomationName;
    private string? _autoHelpText;
    private string? _autoItemStatus;

    private static string? ExtractText(object? value) => value switch
    {
        string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
        TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
        _ => null,
    };

    private string GetTypeText() => Type switch
    {
        AlertType.Success => "成功",
        AlertType.Warning => "警告",
        AlertType.Error => "错误",
        _ => "信息",
    };

    private void SyncAutomationLabels()
    {
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Pane);
        }
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);

        var title = ExtractText(Title);
        var description = ExtractText(Description);
        var currentName = AutomationProperties.GetName(this);
        var nextName = title ?? description ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "提示");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var currentHelp = AutomationProperties.GetHelpText(this);
        var nextHelp = title != null ? description : null;
        if (string.IsNullOrEmpty(currentHelp) || currentHelp == _autoHelpText)
        {
            _autoHelpText = nextHelp;
            if (nextHelp == null)
            {
                if (!string.IsNullOrEmpty(currentHelp)) AutomationProperties.SetHelpText(this, string.Empty);
            }
            else if (currentHelp != nextHelp)
            {
                AutomationProperties.SetHelpText(this, nextHelp);
            }
        }

        var currentStatus = AutomationProperties.GetItemStatus(this);
        var nextStatus = GetTypeText();
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }

    #endregion
}
