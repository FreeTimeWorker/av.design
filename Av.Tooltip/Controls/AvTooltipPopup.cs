using System;
using System.Linq;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Av.Tooltip.Enums;
using Av.Tooltip.Events;

namespace Av.Tooltip.Controls;

/// <summary>
/// AvTooltipPopup：Tooltip 弹出层控件，继承自 <see cref="ContentControl"/>。
/// <para>承载实际渲染（背景 + 箭头 + 内容），由 <see cref="AvTooltip"/> 附加属性服务自动创建和管理。</para>
/// <para>也可独立使用（设置 <see cref="Target"/> + <see cref="IsOpen"/>）。</para>
/// </summary>
public partial class AvTooltipPopup : ContentControl
{
    #region Constants

    private const double ArrowWidth = 12.0;
    private const double ArrowHeight = 8.0;
    private const double BubbleCornerRadius = 6.0;

    #endregion

    #region Styled Properties

    /// <summary>弹出方位。默认 <see cref="TooltipPlacement.Top"/>。</summary>
    public static readonly StyledProperty<TooltipPlacement> PlacementProperty =
        AvaloniaProperty.Register<AvTooltipPopup, TooltipPlacement>(nameof(Placement), TooltipPlacement.Top);

    /// <summary>是否显示箭头指示器。默认 <c>true</c>。</summary>
    public static readonly StyledProperty<bool> ShowArrowProperty =
        AvaloniaProperty.Register<AvTooltipPopup, bool>(nameof(ShowArrow), true);

    /// <summary>水平偏移量（像素），正值向右偏移。默认 0。</summary>
    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.Register<AvTooltipPopup, double>(nameof(HorizontalOffset));

    /// <summary>垂直偏移量（像素），正值向下偏移。默认 0。</summary>
    public static readonly StyledProperty<double> VerticalOffsetProperty =
        AvaloniaProperty.Register<AvTooltipPopup, double>(nameof(VerticalOffset));

    /// <summary>尺寸变体。默认 <see cref="TooltipSize.MD"/>。</summary>
    public static readonly StyledProperty<TooltipSize> SizeProperty =
        AvaloniaProperty.Register<AvTooltipPopup, TooltipSize>(nameof(Size), TooltipSize.MD);

    /// <summary>提示框最大宽度。默认 300。复用基类 <see cref="Avalonia.Layout.Layoutable.MaxWidth"/>。</summary>
    public static readonly new StyledProperty<double> MaxWidthProperty =
        AvaloniaProperty.Register<AvTooltipPopup, double>(nameof(MaxWidth), 300);

    /// <summary>是否可见。默认 <c>false</c>。</summary>
    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<AvTooltipPopup, bool>(nameof(IsOpen));

    /// <summary>定位参考的宿主控件；独立使用时必须设置。</summary>
    public static readonly StyledProperty<Control?> TargetProperty =
        AvaloniaProperty.Register<AvTooltipPopup, Control?>(nameof(Target));

    #endregion

    #region Direct (Read-only) Properties

    private TooltipPlacement _actualPlacement = TooltipPlacement.Top;

    /// <summary>实际弹出方位（当首选方位空间不足时自动翻转到对侧）。</summary>
    public static readonly DirectProperty<AvTooltipPopup, TooltipPlacement> ActualPlacementProperty =
        AvaloniaProperty.RegisterDirect<AvTooltipPopup, TooltipPlacement>(
            nameof(ActualPlacement),
            o => o._actualPlacement);

    #endregion

    #region Routed Events

    /// <summary>Tooltip 弹出显示后触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> OpenedEvent =
        RoutedEvent.Register<AvTooltipPopup, RoutedEventArgs>(nameof(Opened), RoutingStrategies.Bubble);

    /// <summary>Tooltip 隐藏后触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClosedEvent =
        RoutedEvent.Register<AvTooltipPopup, RoutedEventArgs>(nameof(Closed), RoutingStrategies.Bubble);

    /// <summary>实际弹出方位变化时触发（自动翻转场景）。</summary>
    public static readonly RoutedEvent<TooltipPlacementChangedEventArgs> PlacementChangedEvent =
        RoutedEvent.Register<AvTooltipPopup, TooltipPlacementChangedEventArgs>(
            nameof(PlacementChanged), RoutingStrategies.Bubble);

    /// <inheritdoc cref="OpenedEvent"/>
    public event EventHandler<RoutedEventArgs>? Opened
    {
        add => AddHandler(OpenedEvent, value);
        remove => RemoveHandler(OpenedEvent, value);
    }

    /// <inheritdoc cref="ClosedEvent"/>
    public event EventHandler<RoutedEventArgs>? Closed
    {
        add => AddHandler(ClosedEvent, value);
        remove => RemoveHandler(ClosedEvent, value);
    }

    /// <inheritdoc cref="PlacementChangedEvent"/>
    public event EventHandler<TooltipPlacementChangedEventArgs>? PlacementChanged
    {
        add => AddHandler(PlacementChangedEvent, value);
        remove => RemoveHandler(PlacementChangedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动

    static AvTooltipPopup()
    {
        PlacementProperty.Changed.AddClassHandler<AvTooltipPopup>((o, _) => o.OnPlacementChanged());
        ShowArrowProperty.Changed.AddClassHandler<AvTooltipPopup>((o, _) => o.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvTooltipPopup>((o, _) => o.UpdatePseudoClasses());
        IsOpenProperty.Changed.AddClassHandler<AvTooltipPopup>(OnIsOpenChanged);
        ContentProperty.Changed.AddClassHandler<AvTooltipPopup>((o, _) => o.SyncAutomationLabels());
    }

    #endregion

    #region Ctor

    /// <summary>创建 <see cref="AvTooltipPopup"/> 实例。</summary>
    public AvTooltipPopup()
    {
        Focusable = false;
        IsTabStop = false;
        UpdatePseudoClasses();
        SyncAutomationLabels();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private void SyncAutomationLabels()
    {
        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.ToolTip);
        }

        var contentText = Content switch
        {
            string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
            TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
            _ => null
        };
        var nextName = contentText ?? (!string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "提示");
        var currentName = AutomationProperties.GetName(this);
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var nextStatus = IsOpen ? "已显示" : "已隐藏";
        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="PlacementProperty"/>
    public TooltipPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <inheritdoc cref="ShowArrowProperty"/>
    public bool ShowArrow
    {
        get => GetValue(ShowArrowProperty);
        set => SetValue(ShowArrowProperty, value);
    }

    /// <inheritdoc cref="HorizontalOffsetProperty"/>
    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    /// <inheritdoc cref="VerticalOffsetProperty"/>
    public double VerticalOffset
    {
        get => GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    /// <inheritdoc cref="SizeProperty"/>
    public TooltipSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="MaxWidthProperty"/>
    public new double MaxWidth
    {
        get => GetValue(MaxWidthProperty);
        set => SetValue(MaxWidthProperty, value);
    }

    /// <inheritdoc cref="IsOpenProperty"/>
    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    /// <inheritdoc cref="TargetProperty"/>
    public Control? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    /// <inheritdoc cref="ActualPlacementProperty"/>
    public TooltipPlacement ActualPlacement => _actualPlacement;

    #endregion

    #region 属性联动

    private static void OnIsOpenChanged(AvTooltipPopup popup, AvaloniaPropertyChangedEventArgs e)
    {
        var isOpen = e.NewValue is bool b && b;
        popup.UpdatePseudoClasses();

        if (isOpen)
        {
            popup.RaiseEvent(new RoutedEventArgs(OpenedEvent, popup));
        }
        else
        {
            popup.RaiseEvent(new RoutedEventArgs(ClosedEvent, popup));
        }
        popup.SyncAutomationLabels();
    }

    #endregion

    #region OnApplyTemplate

    private Border? _partRoot;
    private Avalonia.Controls.Shapes.Path? _partBubble;
    private ContentPresenter? _partContent;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 使用 VisualTree 遍历查找，避免 NameScope.Find 可能返回错误元素的问题
        _partRoot = this.GetVisualDescendants()
            .OfType<Border>()
            .FirstOrDefault(b => b.Name == "PART_Root");
        _partBubble = this.GetVisualDescendants()
            .OfType<Avalonia.Controls.Shapes.Path>()
            .FirstOrDefault(p => p.Name == "PART_Bubble");
        _partContent = this.GetVisualDescendants()
            .OfType<ContentPresenter>()
            .FirstOrDefault(p => p.Name == "PART_Content");
    }

    #endregion

    #region 布局测量

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var result = base.MeasureOverride(availableSize);

        if (!ShowArrow || _partRoot is null)
        {
            System.Diagnostics.Debug.WriteLine($"[Tooltip] MeasureOverride: no arrow, result={result}");
            return result;
        }

        var contentHeight = _partRoot.DesiredSize.Height;
        var contentWidth = _partRoot.DesiredSize.Width;

        if (contentHeight <= 0 && contentWidth <= 0)
        {
            System.Diagnostics.Debug.WriteLine($"[Tooltip] MeasureOverride: content size zero, result={result}");
            return result;
        }

        // 仅在基类测量结果等于内容尺寸时添加箭头空间
        // 如果 Path 已被 UpdateBubbleGeometry 设置了尺寸，基类结果会更大
        var placement = _actualPlacement;
        bool isVertical = placement is TooltipPlacement.Top or TooltipPlacement.TopLeft or TooltipPlacement.TopRight
            or TooltipPlacement.Bottom or TooltipPlacement.BottomLeft or TooltipPlacement.BottomRight;
        bool isHorizontal = placement is TooltipPlacement.Left or TooltipPlacement.LeftTop or TooltipPlacement.LeftBottom
            or TooltipPlacement.Right or TooltipPlacement.RightTop or TooltipPlacement.RightBottom;

        var added = false;
        if (isVertical && Math.Abs(result.Height - contentHeight) < 0.1)
        {
            result = result.WithHeight(result.Height + ArrowHeight);
            added = true;
        }
        else if (isHorizontal && Math.Abs(result.Width - contentWidth) < 0.1)
        {
            result = result.WithWidth(result.Width + ArrowWidth);
            added = true;
        }

        System.Diagnostics.Debug.WriteLine($"[Tooltip] MeasureOverride: result={result}, contentHeight={contentHeight}, added={added}, placement={placement}");
        return result;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var result = base.ArrangeOverride(finalSize);
        UpdateBubbleGeometry();
        return result;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == PlacementProperty ||
            change.Property == ShowArrowProperty ||
            change.Property == BoundsProperty)
        {
            UpdateBubbleGeometry();
        }
    }

    #endregion

    #region 气泡几何生成

    private void UpdateBubbleGeometry()
    {
        if (_partBubble == null || _partRoot == null)
        {
            System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: _partBubble={_partBubble}, _partRoot={_partRoot}");
            return;
        }

        var contentBounds = _partRoot.Bounds;
        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: contentBounds={contentBounds}, Placement={Placement}, ShowArrow={ShowArrow}");

        if (contentBounds.Width <= 0 || contentBounds.Height <= 0)
        {
            System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: Skip - invalid content bounds");
            return;
        }

        // 箭头几何按"实际方位"绘制（自动翻转后箭头方向随之改变）
        var placement = _actualPlacement;
        var showArrow = ShowArrow;

        // 使用 DesiredSize 而非 Bounds，避免布局循环导致的尺寸累加
        var contentWidth = _partRoot.DesiredSize.Width;
        var contentHeight = _partRoot.DesiredSize.Height;

        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: contentWidth={contentWidth}, contentHeight={contentHeight}");

        // 根据方向和对齐计算箭头位置
        double arrowCenterX, arrowCenterY;

        switch (placement)
        {
            case TooltipPlacement.Top:
            case TooltipPlacement.Bottom:
                // 水平居中
                arrowCenterX = contentWidth / 2 + HorizontalOffset;
                arrowCenterY = contentHeight / 2;
                break;
            case TooltipPlacement.TopLeft:
            case TooltipPlacement.BottomLeft:
                // 左对齐：箭头在左侧
                arrowCenterX = Math.Max(ArrowWidth / 2 + BubbleCornerRadius, ArrowWidth / 2 + HorizontalOffset);
                arrowCenterY = contentHeight / 2;
                break;
            case TooltipPlacement.TopRight:
            case TooltipPlacement.BottomRight:
                // 右对齐：箭头在右侧
                arrowCenterX = contentWidth - Math.Max(ArrowWidth / 2 + BubbleCornerRadius, ArrowWidth / 2 - HorizontalOffset);
                arrowCenterY = contentHeight / 2;
                break;
            case TooltipPlacement.Left:
            case TooltipPlacement.Right:
                // 垂直居中
                arrowCenterX = contentWidth / 2;
                arrowCenterY = contentHeight / 2 + VerticalOffset;
                break;
            case TooltipPlacement.LeftTop:
            case TooltipPlacement.RightTop:
                // 顶部对齐：箭头在顶部
                arrowCenterX = contentWidth / 2;
                arrowCenterY = Math.Max(ArrowHeight / 2 + BubbleCornerRadius, ArrowHeight / 2 + VerticalOffset);
                break;
            case TooltipPlacement.LeftBottom:
            case TooltipPlacement.RightBottom:
                // 底部对齐：箭头在底部
                arrowCenterX = contentWidth / 2;
                arrowCenterY = contentHeight - Math.Max(ArrowHeight / 2 + BubbleCornerRadius, ArrowHeight / 2 - VerticalOffset);
                break;
            default:
                arrowCenterX = contentWidth / 2 + HorizontalOffset;
                arrowCenterY = contentHeight / 2 + VerticalOffset;
                break;
        }

        // 气泡大小 = 内容区域大小（不包含箭头空间，箭头向外凸出）
        double bubbleWidth = contentWidth;
        double bubbleHeight = contentHeight;

        // 内容偏移：用于 Right/Bottom 方向，内容需要向内偏移以让箭头凸出
        double contentOffsetX = 0, contentOffsetY = 0;

        if (showArrow)
        {
            switch (placement)
            {
                case TooltipPlacement.Top:
                case TooltipPlacement.TopLeft:
                case TooltipPlacement.TopRight:
                    // 箭头在底部向下凸出（正值），内容区域不变
                    bubbleHeight = contentHeight;
                    break;
                case TooltipPlacement.Bottom:
                case TooltipPlacement.BottomLeft:
                case TooltipPlacement.BottomRight:
                    // 箭头在顶部向上凸出，内容区域向下偏移 ArrowHeight
                    // RenderTransform 向上偏移 ArrowHeight 让箭头显示在 PopupRoot 上方
                    contentOffsetY = ArrowHeight;
                    bubbleHeight = contentHeight;
                    break;
                case TooltipPlacement.Left:
                case TooltipPlacement.LeftTop:
                case TooltipPlacement.LeftBottom:
                    // 箭头在右侧向右凸出（正值），内容区域不变
                    bubbleWidth = contentWidth;
                    break;
                case TooltipPlacement.Right:
                case TooltipPlacement.RightTop:
                case TooltipPlacement.RightBottom:
                    // 箭头在左侧向左凸出，内容区域向右偏移 ArrowWidth
                    // RenderTransform 向左偏移 ArrowWidth 让箭头显示在 PopupRoot 左侧
                    contentOffsetX = ArrowWidth;
                    bubbleWidth = contentWidth;
                    break;
            }
        }

        // 气泡 Path 的总大小（包含箭头凸出部分）
        double pathWidth = bubbleWidth;
        double pathHeight = bubbleHeight;
        if (showArrow)
        {
            switch (placement)
            {
                case TooltipPlacement.Top:
                case TooltipPlacement.TopLeft:
                case TooltipPlacement.TopRight:
                case TooltipPlacement.Bottom:
                case TooltipPlacement.BottomLeft:
                case TooltipPlacement.BottomRight:
                    pathHeight += ArrowHeight;
                    break;
                case TooltipPlacement.Left:
                case TooltipPlacement.LeftTop:
                case TooltipPlacement.LeftBottom:
                case TooltipPlacement.Right:
                case TooltipPlacement.RightTop:
                case TooltipPlacement.RightBottom:
                    pathWidth += ArrowWidth;
                    break;
            }
        }

        // 设置 Path 的尺寸，确保 PopupRoot 包含箭头部分
        _partBubble.Width = pathWidth;
        _partBubble.Height = pathHeight;

        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: pathWidth={pathWidth}, pathHeight={pathHeight}");
        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: contentOffsetX={contentOffsetX}, contentOffsetY={contentOffsetY}");
        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: arrowCenterX={arrowCenterX}, arrowCenterY={arrowCenterY}");

        // 不再使用 RenderTransform，让 Path 直接在 Grid 中渲染
        // Grid 会根据 Path 的 Width/Height 自动扩展
        _partBubble.RenderTransform = null;

        // 对于 Bottom/Right 方向，Border 需要偏移以与气泡主体对齐
        // Bottom：气泡主体从 y=ArrowHeight 开始，Border 需要 Margin.Top=ArrowHeight
        // Right：气泡主体从 x=ArrowWidth 开始，Border 需要 Margin.Left=ArrowWidth
        _partRoot.Margin = new Thickness(contentOffsetX, contentOffsetY, 0, 0);

        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: Path.Width={_partBubble.Width}, Path.Height={_partBubble.Height}");
        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: Border.Margin={_partRoot.Margin}");

        // 检查父级容器
        var parent = _partBubble.Parent as Control;
        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: Parent={parent?.GetType().Name}, Parent.Bounds={parent?.Bounds}");

        // 创建几何：箭头中心点
        var geometry = CreateBubbleGeometry(
            pathWidth, pathHeight,
            contentOffsetX, contentOffsetY,
            arrowCenterX,
            arrowCenterY,
            placement, showArrow,
            contentWidth, contentHeight);
        _partBubble.Data = geometry;

        System.Diagnostics.Debug.WriteLine($"[Tooltip] UpdateBubbleGeometry: Geometry created, Bounds={geometry.Bounds}");
    }

    private StreamGeometry CreateBubbleGeometry(
        double pathWidth, double pathHeight,
        double contentOffsetX, double contentOffsetY,
        double arrowCenterX, double arrowCenterY,
        TooltipPlacement placement, bool showArrow,
        double contentWidth, double contentHeight)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();

        switch (placement)
        {
            case TooltipPlacement.Top:
            case TooltipPlacement.TopLeft:
            case TooltipPlacement.TopRight:
                DrawTopBubble(context, contentWidth, contentHeight, arrowCenterX, showArrow);
                break;
            case TooltipPlacement.Bottom:
            case TooltipPlacement.BottomLeft:
            case TooltipPlacement.BottomRight:
                DrawBottomBubble(context, contentWidth, contentHeight, arrowCenterX, showArrow);
                break;
            case TooltipPlacement.Left:
            case TooltipPlacement.LeftTop:
            case TooltipPlacement.LeftBottom:
                DrawLeftBubble(context, contentWidth, contentHeight, arrowCenterY, showArrow);
                break;
            case TooltipPlacement.Right:
            case TooltipPlacement.RightTop:
            case TooltipPlacement.RightBottom:
                DrawRightBubble(context, contentWidth, contentHeight, arrowCenterY, showArrow);
                break;
            default:
                DrawTopBubble(context, contentWidth, contentHeight, arrowCenterX, showArrow);
                break;
        }

        return geometry;
    }

    private void DrawTopBubble(StreamGeometryContext context, double contentWidth, double contentHeight, double arrowCenterX, bool showArrow)
    {
        var r = BubbleCornerRadius;
        var aw = ArrowWidth;
        var ah = ArrowHeight;

        // 内容区域边界（气泡主体）
        var left = 0.0;
        var top = 0.0;
        var right = contentWidth;
        var bottom = contentHeight;

        // 箭头开口位置（在底边，需要避免圆角）
        var leftOpen = Math.Max(left + r, Math.Min(right - r - aw, arrowCenterX - aw / 2));
        var rightOpen = leftOpen + aw;

        if (!showArrow)
        {
            DrawRoundedRect(context, left, top, contentWidth, contentHeight, r);
            return;
        }

        // 顺时针绘制：左下角箭头开口 → 箭头尖端 → 右下角箭头开口 → 右下角 → 右上角 → 左上角 → 左下角
        context.BeginFigure(new Point(leftOpen, bottom), true);
        
        // 箭头：向下到尖端
        context.LineTo(new Point(arrowCenterX, bottom + ah));
        context.LineTo(new Point(rightOpen, bottom));

        // 右下角圆角
        context.LineTo(new Point(right - r, bottom));
        context.ArcTo(new Point(right, bottom - r), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        // 右边 → 右上角
        context.LineTo(new Point(right, top + r));
        context.ArcTo(new Point(right - r, top), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        // 上边 → 左上角
        context.LineTo(new Point(left + r, top));
        context.ArcTo(new Point(left, top + r), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        // 左边 → 左下角
        context.LineTo(new Point(left, bottom - r));
        context.ArcTo(new Point(left + r, bottom), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        context.EndFigure(true);
    }

    private void DrawBottomBubble(StreamGeometryContext context, double contentWidth, double contentHeight, double arrowCenterX, bool showArrow)
    {
        var r = BubbleCornerRadius;
        var aw = ArrowWidth;
        var ah = ArrowHeight;

        // 气泡主体从 y=ArrowHeight 开始，箭头尖端在 y=0
        // 配合 RenderTransform TranslateTransform(0, -ArrowHeight) 使用
        var left = 0.0;
        var top = ah;  // 气泡主体从 ArrowHeight 开始
        var right = contentWidth;
        var bottom = contentHeight + ah;

        // 箭头开口位置（在顶边，需要避免圆角）
        var leftOpen = Math.Max(left + r, Math.Min(right - r - aw, arrowCenterX - aw / 2));
        var rightOpen = leftOpen + aw;

        System.Diagnostics.Debug.WriteLine($"[Tooltip] DrawBottomBubble: left={left}, top={top}, right={right}, bottom={bottom}");
        System.Diagnostics.Debug.WriteLine($"[Tooltip] DrawBottomBubble: arrowCenterX={arrowCenterX}, leftOpen={leftOpen}, rightOpen={rightOpen}, showArrow={showArrow}");

        if (!showArrow)
        {
            DrawRoundedRect(context, left, top, contentWidth, contentHeight, r);
            return;
        }

        // 从左上角开始，顺时针绘制
        context.BeginFigure(new Point(left, top + r), true);

        // 左上角圆角
        context.ArcTo(new Point(left + r, top), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 上边到箭头左开口
        context.LineTo(new Point(leftOpen, top));

        // 箭头：向上到尖端（y=0）
        context.LineTo(new Point(arrowCenterX, 0));
        context.LineTo(new Point(rightOpen, top));

        // 上边剩余 → 右上角
        context.LineTo(new Point(right - r, top));
        context.ArcTo(new Point(right, top + r), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 右边 → 右下角
        context.LineTo(new Point(right, bottom - r));
        context.ArcTo(new Point(right - r, bottom), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 下边 → 左下角
        context.LineTo(new Point(left + r, bottom));
        context.ArcTo(new Point(left, bottom - r), new Size(r, r), 0, false, SweepDirection.Clockwise);

        context.EndFigure(true);
    }

    private void DrawLeftBubble(StreamGeometryContext context, double contentWidth, double contentHeight, double arrowCenterY, bool showArrow)
    {
        var r = BubbleCornerRadius;
        var aw = ArrowWidth;   // 箭头宽度（水平方向）
        var ah = ArrowHeight;  // 箭头高度（垂直方向）

        // 内容区域边界（气泡主体）
        var left = 0.0;
        var top = 0.0;
        var right = contentWidth;
        var bottom = contentHeight;

        // 箭头开口位置（在右边，需要避免圆角）
        var topOpen = Math.Max(top + r, Math.Min(bottom - r - ah, arrowCenterY - ah / 2));
        var bottomOpen = topOpen + ah;

        if (!showArrow)
        {
            DrawRoundedRect(context, left, top, contentWidth, contentHeight, r);
            return;
        }

        // 从右下角开始，逆时针绘制
        context.BeginFigure(new Point(right, bottom - r), true);

        // 右下角圆角
        context.ArcTo(new Point(right - r, bottom), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 下边 → 左下角
        context.LineTo(new Point(left + r, bottom));
        context.ArcTo(new Point(left, bottom - r), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 左边 → 左上角
        context.LineTo(new Point(left, top + r));
        context.ArcTo(new Point(left + r, top), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 上边 → 右上角
        context.LineTo(new Point(right - r, top));
        context.ArcTo(new Point(right, top + r), new Size(r, r), 0, false, SweepDirection.Clockwise);

        // 右边到箭头顶部开口
        context.LineTo(new Point(right, topOpen));

        // 箭头：向右到尖端
        context.LineTo(new Point(right + aw, arrowCenterY));
        context.LineTo(new Point(right, bottomOpen));

        context.EndFigure(true);
    }

    private void DrawRightBubble(StreamGeometryContext context, double contentWidth, double contentHeight, double arrowCenterY, bool showArrow)
    {
        var r = BubbleCornerRadius;
        var aw = ArrowWidth;   // 箭头宽度（水平方向）
        var ah = ArrowHeight;  // 箭头高度（垂直方向）

        // 气泡主体从 x=ArrowWidth 开始，箭头尖端在 x=0
        // 配合 RenderTransform TranslateTransform(-ArrowWidth, 0) 使用
        var left = aw;  // 气泡主体从 ArrowWidth 开始
        var top = 0.0;
        var right = contentWidth + aw;
        var bottom = contentHeight;

        // 箭头开口位置（在左边，需要避免圆角）
        var topOpen = Math.Max(top + r, Math.Min(bottom - r - ah, arrowCenterY - ah / 2));
        var bottomOpen = topOpen + ah;

        System.Diagnostics.Debug.WriteLine($"[Tooltip] DrawRightBubble: left={left}, top={top}, right={right}, bottom={bottom}");
        System.Diagnostics.Debug.WriteLine($"[Tooltip] DrawRightBubble: arrowCenterY={arrowCenterY}, topOpen={topOpen}, bottomOpen={bottomOpen}, showArrow={showArrow}");

        if (!showArrow)
        {
            DrawRoundedRect(context, left, top, contentWidth, contentHeight, r);
            return;
        }

        // 从箭头顶部开口开始，顺时针绘制
        context.BeginFigure(new Point(left, topOpen), true);

        // 箭头：向左到尖端（x=0）
        context.LineTo(new Point(0, arrowCenterY));
        context.LineTo(new Point(left, bottomOpen));

        // 左边 → 左下角
        context.LineTo(new Point(left, bottom - r));
        context.ArcTo(new Point(left + r, bottom), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        // 下边 → 右下角
        context.LineTo(new Point(right - r, bottom));
        context.ArcTo(new Point(right, bottom - r), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        // 右边 → 右上角
        context.LineTo(new Point(right, top + r));
        context.ArcTo(new Point(right - r, top), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        // 上边 → 左上角
        context.LineTo(new Point(left + r, top));
        context.ArcTo(new Point(left, top + r), new Size(r, r), 0, false, SweepDirection.CounterClockwise);

        context.EndFigure(true);
    }

    private void DrawRoundedRect(StreamGeometryContext context, double x, double y, double width, double height, double r)
    {
        context.BeginFigure(new Point(x + r, y), true);
        context.LineTo(new Point(x + width - r, y));
        context.ArcTo(new Point(x + width, y + r), new Size(r, r), 0, false, SweepDirection.Clockwise);
        context.LineTo(new Point(x + width, y + height - r));
        context.ArcTo(new Point(x + width - r, y + height), new Size(r, r), 0, false, SweepDirection.Clockwise);
        context.LineTo(new Point(x + r, y + height));
        context.ArcTo(new Point(x, y + height - r), new Size(r, r), 0, false, SweepDirection.Clockwise);
        context.LineTo(new Point(x, y + r));
        context.ArcTo(new Point(x + r, y), new Size(r, r), 0, false, SweepDirection.Clockwise);
        context.EndFigure(true);
    }

    #endregion

    #region 自动翻转

    /// <summary>与目标之间的间距（像素），与宿主管理器的箭头间距一致；只在显示箭头时计入空间判断。</summary>
    private const double PlacementGap = 2.0;

    /// <summary>首选方位空间不足时的翻转目标（对齐方式保持不变，如 <c>TopLeft</c> → <c>BottomLeft</c>）。</summary>
    internal static TooltipPlacement Flip(TooltipPlacement placement) => placement switch
    {
        TooltipPlacement.Top => TooltipPlacement.Bottom,
        TooltipPlacement.TopLeft => TooltipPlacement.BottomLeft,
        TooltipPlacement.TopRight => TooltipPlacement.BottomRight,
        TooltipPlacement.Bottom => TooltipPlacement.Top,
        TooltipPlacement.BottomLeft => TooltipPlacement.TopLeft,
        TooltipPlacement.BottomRight => TooltipPlacement.TopRight,
        TooltipPlacement.Left => TooltipPlacement.Right,
        TooltipPlacement.LeftTop => TooltipPlacement.RightTop,
        TooltipPlacement.LeftBottom => TooltipPlacement.RightBottom,
        TooltipPlacement.Right => TooltipPlacement.Left,
        TooltipPlacement.RightTop => TooltipPlacement.LeftTop,
        TooltipPlacement.RightBottom => TooltipPlacement.LeftBottom,
        _ => TooltipPlacement.Top
    };

    /// <summary>
    /// 检查首选 <see cref="Placement"/> 在窗口内是否放得下：放不下而<b>对侧放得下</b>时翻转到对侧，
    /// 更新 <see cref="ActualPlacement"/>（驱动方位伪类与箭头几何）并触发 <see cref="PlacementChangedEvent"/>。
    /// </summary>
    /// <remarks>由 <c>AvTooltip</c> 的宿主管理器在弹出后（布局稳定时）调用；测量条件不满足时
    /// （未指定 <see cref="Target"/>、目标未挂到窗口、自身尚未测量出尺寸）<b>不翻转</b>，实际方位与首选方位保持一致。</remarks>
    internal void CheckAutoFlip()
    {
        SetActualPlacement(ResolveActualPlacement() ?? Placement);
    }

    /// <summary>解算实际方位：首选放得下 → 首选；放不下但对侧放得下 → 对侧；两侧都放不下 → 首选（边界微调交给弹层自身）。
    /// 测量条件不满足时返回 <c>null</c>（调用方退回首选方位）。</summary>
    private TooltipPlacement? ResolveActualPlacement()
    {
        var target = Target;
        if (target is null || !target.IsAttachedToVisualTree()) return null;
        var top = TopLevel.GetTopLevel(target);
        if (top is null) return null;
        var origin = target.TranslatePoint(new Point(0, 0), top);
        if (origin is null) return null;

        var selfSize = DesiredSize;
        if (selfSize.Width <= 0 || selfSize.Height <= 0) return null;

        var preferred = Placement;
        if (Fits(preferred, origin.Value, target.Bounds.Size, selfSize, top.Bounds.Size)) return preferred;
        var flipped = Flip(preferred);
        return Fits(flipped, origin.Value, target.Bounds.Size, selfSize, top.Bounds.Size) ? flipped : preferred;
    }

    /// <summary>该方位在窗口内是否放得下（<paramref name="origin"/> 为目标左上角的窗口坐标，<paramref name="viewport"/> 为窗口尺寸）。</summary>
    private bool Fits(TooltipPlacement placement, Point origin, Size targetSize, Size selfSize, Size viewport)
    {
        var gap = ShowArrow ? PlacementGap : 0d;
        return placement switch
        {
            TooltipPlacement.Top or TooltipPlacement.TopLeft or TooltipPlacement.TopRight
                => origin.Y - gap - selfSize.Height >= 0,
            TooltipPlacement.Bottom or TooltipPlacement.BottomLeft or TooltipPlacement.BottomRight
                => origin.Y + targetSize.Height + gap + selfSize.Height <= viewport.Height,
            TooltipPlacement.Left or TooltipPlacement.LeftTop or TooltipPlacement.LeftBottom
                => origin.X - gap - selfSize.Width >= 0,
            _ => origin.X + targetSize.Width + gap + selfSize.Width <= viewport.Width
        };
    }

    /// <summary>写入实际方位（同值则什么都不做），并同步方位伪类、箭头几何与测量缓存，最后上抛 <see cref="PlacementChangedEvent"/>。</summary>
    private void SetActualPlacement(TooltipPlacement placement)
    {
        if (placement == _actualPlacement) return;

        var old = _actualPlacement;
        _actualPlacement = placement;
        RaisePropertyChanged(ActualPlacementProperty, old, _actualPlacement);
        UpdatePseudoClasses();
        UpdateBubbleGeometry();
        InvalidateMeasure();
        RaiseEvent(new TooltipPlacementChangedEventArgs(PlacementChangedEvent, this, old, _actualPlacement));
    }

    /// <summary>首选方位变化：实际方位先跟随首选（保持"未测量即首选"的一致性），箭头几何与伪类随即刷新；
    /// 真正的空间判断在下一次 <see cref="CheckAutoFlip"/> 里完成。</summary>
    private void OnPlacementChanged()
    {
        SetActualPlacement(Placement);
        UpdatePseudoClasses();
        UpdateBubbleGeometry();
        InvalidateMeasure();
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] PlacementClasses =
    {
        ":placement-top", ":placement-bottom", ":placement-left", ":placement-right"
    };

    private void UpdatePseudoClasses()
    {
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        foreach (var c in PlacementClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":size-sm", Size == TooltipSize.SM);
        PseudoClasses.Set(":size-md", Size == TooltipSize.MD);
        PseudoClasses.Set(":size-lg", Size == TooltipSize.LG);

        // 方位伪类反映"实际方位"（自动翻转后箭头方向随之改变）
        var placement = _actualPlacement;
        PseudoClasses.Set(":placement-top",
            placement == TooltipPlacement.Top || placement == TooltipPlacement.TopLeft || placement == TooltipPlacement.TopRight);
        PseudoClasses.Set(":placement-bottom",
            placement == TooltipPlacement.Bottom || placement == TooltipPlacement.BottomLeft || placement == TooltipPlacement.BottomRight);
        PseudoClasses.Set(":placement-left",
            placement == TooltipPlacement.Left || placement == TooltipPlacement.LeftTop || placement == TooltipPlacement.LeftBottom);
        PseudoClasses.Set(":placement-right",
            placement == TooltipPlacement.Right || placement == TooltipPlacement.RightTop || placement == TooltipPlacement.RightBottom);

        PseudoClasses.Set(":no-arrow", !ShowArrow);
        PseudoClasses.Set(":visible", IsOpen);
        PseudoClasses.Set(":hidden", !IsOpen);
    }

    #endregion
}