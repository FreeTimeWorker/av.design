using System;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Av.Progress.Enums;

namespace Av.Progress.Controls;

/// <summary>
/// AvProgress：进度条，支持线性 / 环形两种形态、三档尺寸与四种状态色，可显示自定义格式的进度文本。
/// </summary>
/// <example>
/// <code>
/// &lt;av:AvProgress Value="30" Max="100" /&gt;
/// &lt;av:AvProgress Type="Circle" Size="LG" Value="{Binding Uploaded}" Max="{Binding Total}" /&gt;
/// &lt;av:AvProgress Status="Error" ShowText="False" Value="100" /&gt;
/// &lt;av:AvProgress Format="{}{0:F0}%（{1}/{2}）" Value="3" Max="10" /&gt;
/// </code>
/// </example>
/// <remarks>
/// 供自定义样式使用的伪类：<c>:type-line|circle</c>、<c>:size-sm|md|lg</c>、<c>:status-active|success|warning|error</c>。
/// </remarks>
public class AvProgress : TemplatedControl
{
    #region Styled Properties

    /// <summary>
    /// 当前进度值的样式属性，默认 <c>0</c>。
    /// </summary>
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<AvProgress, double>(nameof(Value), 0);

    /// <summary>
    /// 最大值的样式属性，默认 <c>100</c>。
    /// </summary>
    public static readonly StyledProperty<double> MaxProperty =
        AvaloniaProperty.Register<AvProgress, double>(nameof(Max), 100);

    /// <summary>
    /// 进度形态（线性/环形）的样式属性。
    /// </summary>
    public static readonly StyledProperty<ProgressType> TypeProperty =
        AvaloniaProperty.Register<AvProgress, ProgressType>(nameof(Type), ProgressType.Line);

    /// <summary>
    /// 尺寸档位的样式属性。
    /// </summary>
    public static readonly StyledProperty<ProgressSize> SizeProperty =
        AvaloniaProperty.Register<AvProgress, ProgressSize>(nameof(Size), ProgressSize.MD);

    /// <summary>
    /// 进度状态（语义色）的样式属性。
    /// </summary>
    public static readonly StyledProperty<ProgressStatus> StatusProperty =
        AvaloniaProperty.Register<AvProgress, ProgressStatus>(nameof(Status), ProgressStatus.Active);

    /// <summary>
    /// 是否显示进度文本的样式属性，默认 <c>true</c>。
    /// </summary>
    public static readonly StyledProperty<bool> ShowTextProperty =
        AvaloniaProperty.Register<AvProgress, bool>(nameof(ShowText), true);

    /// <summary>
    /// 进度文本格式串的样式属性。
    /// </summary>
    public static readonly StyledProperty<string?> FormatProperty =
        AvaloniaProperty.Register<AvProgress, string?>(nameof(Format));

    /// <summary>
    /// 描边宽度的样式属性，默认 <c>6</c>。
    /// </summary>
    public static readonly StyledProperty<double> StrokeWidthProperty =
        AvaloniaProperty.Register<AvProgress, double>(nameof(StrokeWidth), 6);

    #endregion

    #region Direct Properties

    private double _percent;
    private string _percentText = "0%";

    /// <summary>
    /// 只读进度百分比（0~100）的直连属性。
    /// </summary>
    public static readonly DirectProperty<AvProgress, double> PercentProperty =
        AvaloniaProperty.RegisterDirect<AvProgress, double>(nameof(Percent), o => o._percent);

    /// <summary>
    /// 只读进度文本的直连属性。
    /// </summary>
    public static readonly DirectProperty<AvProgress, string> PercentTextProperty =
        AvaloniaProperty.RegisterDirect<AvProgress, string>(nameof(PercentText), o => o._percentText);

    #endregion

    #region Static Ctor

    static AvProgress()
    {
        ValueProperty.Changed.AddClassHandler<AvProgress>(OnValueChanged);
        MaxProperty.Changed.AddClassHandler<AvProgress>(OnValueChanged);
        // Format 变更同样需要刷新文本，否则 XAML 中 Format 写在 Value/Max 之后不会生效
        FormatProperty.Changed.AddClassHandler<AvProgress>((o, _) => o.UpdatePercent());
        TypeProperty.Changed.AddClassHandler<AvProgress>((o, _) => o.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvProgress>((o, _) => o.UpdatePseudoClasses());
        StatusProperty.Changed.AddClassHandler<AvProgress>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvProgress"/> 实例，并刷新百分比、文本与伪类。
    /// </summary>
    public AvProgress()
    {
        UpdatePercent();
        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>当前值。默认 0。</summary>
    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>最大值。默认 100。进度百分比按 <c>Value / Max</c> 计算并钳制到 0~100；<c>Max ≤ 0</c> 时百分比按 0 处理。</summary>
    public double Max
    {
        get => GetValue(MaxProperty);
        set => SetValue(MaxProperty, value);
    }

    /// <summary>形态：线性或环形。默认 <see cref="ProgressType.Line"/>。</summary>
    public ProgressType Type
    {
        get => GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    /// <summary>尺寸。默认 <see cref="ProgressSize.MD"/>。</summary>
    public ProgressSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>状态（语义色）：进行中 / 成功 / 警告 / 错误。默认 <see cref="ProgressStatus.Active"/>。</summary>
    public ProgressStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>是否显示进度文本（<see cref="PercentText"/>）。默认 <c>true</c>。</summary>
    public bool ShowText
    {
        get => GetValue(ShowTextProperty);
        set => SetValue(ShowTextProperty, value);
    }

    /// <summary>进度文本格式串。占位符：<c>{0}</c>=百分比数字（0-100）、<c>{1}</c>=当前值、<c>{2}</c>=最大值。
    /// 默认 <c>"{0:F0}%"</c>；格式串非法（如缺右括号）时回退为默认文本，不会抛异常。</summary>
    public string? Format
    {
        get => GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    /// <summary>描边宽度（环形线宽）。默认 6。</summary>
    public double StrokeWidth
    {
        get => GetValue(StrokeWidthProperty);
        set => SetValue(StrokeWidthProperty, value);
    }

    /// <summary>只读：当前进度百分比（0~100，已按 <see cref="Max"/> 归一化并钳制）。</summary>
    public double Percent => _percent;

    /// <summary>只读：按 <see cref="Format"/> 生成的进度显示文本。</summary>
    public string PercentText => _percentText;

    #endregion

    #region OnApplyTemplate

    private Grid? _partTrackGrid;

    /// <summary>
    /// 应用控件模板：定位轨道网格部件并刷新视觉状态。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partTrackGrid = e.NameScope.Find<Grid>("PART_TrackGrid");

        UpdateVisualState();
    }

    #endregion

    #region 属性联动

    private static void OnValueChanged(AvProgress progress, AvaloniaPropertyChangedEventArgs e)
    {
        progress.UpdatePercent();
        progress.UpdateVisualState();
    }

    private void UpdatePercent()
    {
        var max = Max;
        var value = Value;
        var percent = max > 0 ? Math.Clamp(value / max * 100, 0, 100) : 0;

        var oldPercent = _percent;
        _percent = percent;
        RaisePropertyChanged(PercentProperty, oldPercent, _percent);

        var oldText = _percentText;
        _percentText = BuildPercentText(percent, value, max);
        RaisePropertyChanged(PercentTextProperty, oldText, _percentText);
        SyncAutomationLabels();
    }

    /// <summary>
    /// 生成进度文本。
    /// 占位符约定：{0}=百分比数字（Percent，0-100）、{1}=当前值（Value）、{2}=最大值（Max）。
    /// Format 为 null 时使用默认格式 "{0:F0}%"（保持旧行为）；
    /// 用户格式串非法（如 "{0:x"）时捕获 FormatException 并回退默认文本，避免崩溃。
    /// </summary>
    private string BuildPercentText(double percent, double value, double max)
    {
        const string defaultFormat = "{0:F0}%";
        var format = Format;
        if (format is null)
        {
            return string.Format(CultureInfo.CurrentCulture, defaultFormat, percent);
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, percent, value, max);
        }
        catch (FormatException)
        {
            // 格式串非法，回退默认百分比文本，保证组件不抛异常
            return string.Format(CultureInfo.CurrentCulture, defaultFormat, percent);
        }
    }

    private void UpdateVisualState()
    {
        if (Type == ProgressType.Line && _partTrackGrid is not null && _partTrackGrid.ColumnDefinitions.Count >= 2)
        {
            _partTrackGrid.ColumnDefinitions[0].Width = new GridLength(Percent, GridUnitType.Star);
            _partTrackGrid.ColumnDefinitions[1].Width = new GridLength(Math.Max(0, 100 - Percent), GridUnitType.Star);
        }
    }

    #endregion

    #region Pseudo Classes

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":type-line", Type == ProgressType.Line);
        PseudoClasses.Set(":type-circle", Type == ProgressType.Circle);
        PseudoClasses.Set(":size-sm", Size == ProgressSize.SM);
        PseudoClasses.Set(":size-md", Size == ProgressSize.MD);
        PseudoClasses.Set(":size-lg", Size == ProgressSize.LG);
        PseudoClasses.Set(":status-active", Status == ProgressStatus.Active);
        PseudoClasses.Set(":status-success", Status == ProgressStatus.Success);
        PseudoClasses.Set(":status-warning", Status == ProgressStatus.Warning);
        PseudoClasses.Set(":status-error", Status == ProgressStatus.Error);
        SyncAutomationLabels();
    }

    #endregion

    #region 无障碍

    private string? _autoAutomationName;
    private string? _autoItemStatus;
    private string? _autoHelpText;

    private string GetStatusText() => Status switch
    {
        ProgressStatus.Success => "已完成",
        ProgressStatus.Warning => "警告",
        ProgressStatus.Error => "出错",
        _ => "进行中",
    };

    private void SyncAutomationLabels()
    {
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.ProgressBar);
        }

        var currentName = AutomationProperties.GetName(this);
        var nextName = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "进度条";
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var currentStatus = AutomationProperties.GetItemStatus(this);
        var nextStatus = _percentText;
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }

        var currentHelp = AutomationProperties.GetHelpText(this);
        var nextHelp = GetStatusText();
        if (string.IsNullOrEmpty(currentHelp) || currentHelp == _autoHelpText)
        {
            _autoHelpText = nextHelp;
            if (currentHelp != nextHelp) AutomationProperties.SetHelpText(this, nextHelp);
        }
    }

    #endregion
}
