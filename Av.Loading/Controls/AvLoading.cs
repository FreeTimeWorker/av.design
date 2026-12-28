using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;

namespace Av.Loading.Controls;

/// <summary>
/// AvLoading：加载指示器控件（旋转圆环：背景轨道 + 1/4 前景弧）。
/// 也可作为**附加属性**给任意控件叠加加载遮罩，无需改动目标模板与布局。
/// </summary>
/// <example>
/// <code>
/// &lt;!-- 直接使用：独立转圈 --&gt;
/// &lt;av:AvLoading Size="40" /&gt;
///
/// &lt;!-- 推荐用法：给任意控件叠遮罩（AdornerLayer 承载，附加属性挂在目标控件上） --&gt;
/// &lt;Grid av:AvLoading.IsLoading="{Binding IsBusy}" av:AvLoading.Tip="加载中…"&gt;
///     &lt;av:AvDataGrid ItemsSource="{Binding Rows}" /&gt;
/// &lt;/Grid&gt;
/// </code>
/// </example>
/// <remarks>
/// 供自定义样式使用的伪类：<c>:size-sm|md|lg</c>（按 <see cref="Size"/> 分档：≤24 / ≤32 / &gt;32）、<c>:active</c>。
/// 遮罩由 <c>AvLoading.IsLoading</c> 附加属性经 <c>AdornerLayer</c> 挂载：目标尚未挂入可视树或无 AdornerLayer 时会挂起，
/// 待挂树后自动补挂；目标离开可视树时自动卸载，不会残留孤儿 Adorner。
/// </remarks>
public partial class AvLoading : TemplatedControl
{
    #region Styled Properties

    /// <summary>
    /// 转圈直径（像素）的样式属性，默认 <c>32</c>。
    /// </summary>
    public static readonly StyledProperty<double> SizeProperty =
        AvaloniaProperty.Register<AvLoading, double>(nameof(Size), 32);

    /// <summary>
    /// 圆环线宽的样式属性，默认 <c>3</c>。
    /// </summary>
    public static readonly StyledProperty<double> StrokeWidthProperty =
        AvaloniaProperty.Register<AvLoading, double>(nameof(StrokeWidth), 3);

    /// <summary>
    /// 圆环画刷的样式属性；为 <c>null</c> 时使用主题默认色。
    /// </summary>
    public static readonly StyledProperty<IBrush?> StrokeBrushProperty =
        AvaloniaProperty.Register<AvLoading, IBrush?>(nameof(StrokeBrush));

    /// <summary>
    /// 是否旋转的样式属性，默认 <c>true</c>。
    /// </summary>
    public static readonly StyledProperty<bool> IsSpinningProperty =
        AvaloniaProperty.Register<AvLoading, bool>(nameof(IsSpinning), true);

    #endregion

    private const string PartArc = "PART_Arc";

    private Arc? _arc;
    private RotateTransform? _rotateTransform;
    private double _angle;
    private bool _isAnimating;

    static AvLoading()
    {
        SizeProperty.Changed.AddClassHandler<AvLoading>((o, _) => o.UpdatePseudoClasses());
        StrokeWidthProperty.Changed.AddClassHandler<AvLoading>((o, _) => o.UpdatePseudoClasses());
        IsSpinningProperty.Changed.AddClassHandler<AvLoading>(OnIsSpinningChanged);

        // G3.1 通用 Loading Overlay 附加属性：目标 Control 变化 → 挂/卸 Adorner 叠加层（见 AvLoading.Attached.cs）
        IsLoadingProperty.Changed.AddClassHandler<Control>((o, e) => OnIsLoadingPropertyChanged(o, e));
        TipProperty.Changed.AddClassHandler<Control>((o, e) => OnTipPropertyChanged(o, e));
    }

    /// <summary>
    /// 初始化 <see cref="AvLoading"/> 实例，刷新伪类并在需要时启动旋转动画。
    /// </summary>
    public AvLoading()
    {
        UpdatePseudoClasses();
        if (IsSpinning)
            StartAnimation();
    }

    /// <summary>转圈直径（像素）。默认 32。同时决定尺寸伪类档位（≤24 <c>:size-sm</c>、≤32 <c>:size-md</c>、&gt;32 <c>:size-lg</c>）。</summary>
    public double Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>圆环线宽。默认 3。</summary>
    public double StrokeWidth
    {
        get => GetValue(StrokeWidthProperty);
        set => SetValue(StrokeWidthProperty, value);
    }

    /// <summary>圆环画刷。为 <c>null</c> 时使用主题默认色。</summary>
    public IBrush? StrokeBrush
    {
        get => GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
    }

    /// <summary>是否旋转。默认 <c>true</c>；置 <c>false</c> 停止动画并保留当前角度。</summary>
    public bool IsSpinning
    {
        get => GetValue(IsSpinningProperty);
        set => SetValue(IsSpinningProperty, value);
    }

    /// <summary>
    /// 应用控件模板：定位旋转圆弧部件并应用旋转变换。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _arc = e.NameScope.Find<Arc>(PartArc);
        _rotateTransform = null;
        if (_arc != null)
        {
            // 旋转中心为圆心：模板内 PART_Arc 为 Size × Size 正方形，相对原点 (0.5, 0.5) 即圆心
            _arc.RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
            _rotateTransform = new RotateTransform { Angle = _angle };
            _arc.RenderTransform = _rotateTransform;
        }
    }

    /// <summary>
    /// 按 Size 分档维护 :size-sm/:size-md/:size-lg 伪类，并按 IsSpinning 维护 :active。
    /// </summary>
    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":size-sm", Size <= 24);
        PseudoClasses.Set(":size-md", Size > 24 && Size <= 32);
        PseudoClasses.Set(":size-lg", Size > 32);
        PseudoClasses.Set(":active", IsSpinning);
        SyncAutomationLabels();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private void SyncAutomationLabels()
    {
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.ProgressBar);
        }
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);

        var currentName = AutomationProperties.GetName(this);
        var nextName = !string.IsNullOrWhiteSpace(Name)
            ? Name!.Trim()
            : (IsSpinning ? "加载中" : "加载已停止");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var nextStatus = IsSpinning ? "加载中" : "已停止";
        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }

    private static void OnIsSpinningChanged(AvLoading loading, AvaloniaPropertyChangedEventArgs e)
    {
        loading.UpdatePseudoClasses();
        var isSpinning = e.NewValue is bool b && b;
        if (isSpinning)
            loading.StartAnimation();
        else
            loading.StopAnimation();
    }

    private void StartAnimation()
    {
        if (_isAnimating) return;
        _isAnimating = true;

        Dispatcher.UIThread.Post(() =>
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            timer.Tick += (s, e) =>
            {
                if (!_isAnimating || !IsSpinning)
                {
                    timer.Stop();
                    return;
                }
                _angle = (_angle + 6) % 360;
                if (_rotateTransform != null)
                    _rotateTransform.Angle = _angle;
            };
            timer.Start();
        }, DispatcherPriority.Background);
    }

    private void StopAnimation()
    {
        _isAnimating = false;
    }
}
