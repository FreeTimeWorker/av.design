using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;

namespace Av.Empty.Controls;

/// <summary>
/// AvEmpty：空状态占位控件，用于列表/详情无数据时给出提示，避免出现大片空白。
/// </summary>
/// <example>
/// <code>
/// &lt;av:AvEmpty Description="暂无数据" Icon="📭" /&gt;
/// &lt;av:AvEmpty Description="没有匹配的记录"&gt;
///     &lt;av:AvButton Content="新建一条" Variant="Primary" /&gt;
/// &lt;/av:AvEmpty&gt;
/// </code>
/// </example>
/// <remarks>
/// 图标经 <see cref="Avalonia.Controls.ContentControl"/> 呈现，因此 <see cref="Icon"/> 可传字形字符串、矢量图或任意控件；
/// 颜色走主题令牌 <c>Av.Brush.Empty.Icon</c> 与 <c>Av.Brush.Empty.Description</c>。
/// 供自定义样式使用的伪类：<c>:has-description</c>、<c>:no-description</c>。
/// </remarks>
public class AvEmpty : ContentControl
{
    /// <summary>
    /// 描述文字的样式属性。
    /// </summary>
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<AvEmpty, string?>(nameof(Description));

    /// <summary>
    /// 图标内容的样式属性。
    /// </summary>
    public static readonly StyledProperty<object?> IconProperty =
        AvaloniaProperty.Register<AvEmpty, object?>(nameof(Icon));

    static AvEmpty()
    {
        DescriptionProperty.Changed.AddClassHandler<AvEmpty>((o, _) => o.UpdatePseudoClasses());
    }

    /// <summary>
    /// 初始化 <see cref="AvEmpty"/> 实例并刷新伪类。
    /// </summary>
    public AvEmpty()
    {
        UpdatePseudoClasses();
    }

    /// <summary>描述文字（图标下方一行提示）。为空时伪类切到 <c>:no-description</c>，模板可隐藏该行。</summary>
    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>图标内容：可为字形字符串（如 emoji / 图标字体字符）、<see cref="Avalonia.Media.Geometry"/> 或任意控件。</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    private string? _autoAutomationName;

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":has-description", !string.IsNullOrEmpty(Description));
        PseudoClasses.Set(":no-description", string.IsNullOrEmpty(Description));

        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Pane);
        }
        var currentName = AutomationProperties.GetName(this);
        var nextName = !string.IsNullOrWhiteSpace(Description)
            ? Description!.Trim()
            : (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "暂无数据");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }
    }
}