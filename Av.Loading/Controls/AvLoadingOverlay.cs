using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Av.Loading.Controls;

/// <summary>
/// Loading 叠加层内容控件（G3.1）：小号转圈 + 可选提示文案。
/// 视觉模板在 Themes/Generic.axaml（PART_Tip 提示文字，颜色 Av.Brush.Loading.TextFg）；
/// 实例由 AvLoading.IsLoading 附加属性经 AdornerLayer 挂到任意目标 Control 上，使用方一般不直接实例化。
/// </summary>
public class AvLoadingOverlay : ContentControl
{
    private const string PartTip = "PART_Tip";

    /// <summary>提示文案（null/空白 = 只显示转圈，模板隐藏文字）。</summary>
    public static readonly StyledProperty<string?> TipProperty =
        AvaloniaProperty.Register<AvLoadingOverlay, string?>(nameof(Tip));

    /// <summary>提示文案（<c>null</c> / 空白 = 只显示转圈，模板隐藏文字部分）。</summary>
    public string? Tip
    {
        get => GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }

    private TextBlock? _tip;

    static AvLoadingOverlay()
    {
        TipProperty.Changed.AddClassHandler<AvLoadingOverlay>((o, _) => o.SyncTip());
    }

    /// <summary>
    /// 初始化 <see cref="AvLoadingOverlay"/> 实例，并禁用焦点。
    /// </summary>
    public AvLoadingOverlay()
    {
        Focusable = false;
        SyncAutomationLabels();
    }

    private string? _autoAutomationName;

    private void SyncAutomationLabels()
    {
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.ProgressBar);
        }
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);
        AutomationProperties.SetItemStatus(this, "加载中");

        var currentName = AutomationProperties.GetName(this);
        var tip = string.IsNullOrWhiteSpace(Tip) ? null : Tip!.Trim();
        var nextName = tip ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "加载中");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }
    }

    /// <summary>
    /// 应用控件模板：定位提示文本部件并同步提示文案显示。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _tip = e.NameScope.Find<TextBlock>(PartTip);
        SyncTip();
    }

    private void SyncTip()
    {
        if (_tip != null)
        {
            bool hasTip = !string.IsNullOrWhiteSpace(Tip);
            _tip.Text = Tip;
            _tip.IsVisible = hasTip;
        }
        SyncAutomationLabels();
    }
}
