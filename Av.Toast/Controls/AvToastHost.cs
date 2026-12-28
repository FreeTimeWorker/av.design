using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Av.Toast.Enums;

namespace Av.Toast.Controls;

/// <summary>
/// AvToastHost：Toast 容器控件，继承自 <see cref="Panel"/>。
/// <para>挂载到 Window 的 Overlay 层，负责定位、堆叠、入出场动画调度。</para>
/// <para>通常由 <see cref="Av.Toast.Services.ToastService"/> 自动注入，也可手动放置在 XAML 中。</para>
/// </summary>
public class AvToastHost : Panel
{
    #region Styled Properties

    /// <summary>容器位置，决定 Toast 堆叠方向与入场动画方向。默认 <see cref="ToastPosition.Top"/>。</summary>
    public static readonly StyledProperty<ToastPosition> PositionProperty =
        AvaloniaProperty.Register<AvToastHost, ToastPosition>(nameof(Position), ToastPosition.Top);

    /// <summary>同位置最大堆叠数量；超出时最早消息自动退出。默认 5。</summary>
    public static readonly StyledProperty<int> MaxCountProperty =
        AvaloniaProperty.Register<AvToastHost, int>(nameof(MaxCount), 5);

    /// <summary>Toast 之间的间距；-1 使用令牌默认值。默认 -1。</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<AvToastHost, double>(nameof(Spacing), -1);

    /// <summary>容器距窗口边缘的水平偏移。默认 24。</summary>
    public static readonly StyledProperty<double> OffsetXProperty =
        AvaloniaProperty.Register<AvToastHost, double>(nameof(OffsetX), 24);

    /// <summary>容器距窗口边缘的垂直偏移。默认 24。</summary>
    public static readonly StyledProperty<double> OffsetYProperty =
        AvaloniaProperty.Register<AvToastHost, double>(nameof(OffsetY), 24);

    #endregion

    #region Direct Properties

    private AvaloniaList<AvToastItem> _items = new();

    /// <summary>当前显示的 Toast 列表（只读）。</summary>
    public static readonly DirectProperty<AvToastHost, AvaloniaList<AvToastItem>> ItemsProperty =
        AvaloniaProperty.RegisterDirect<AvToastHost, AvaloniaList<AvToastItem>>(
            nameof(Items), o => o._items);

    #endregion

    #region Static Ctor

    static AvToastHost()
    {
        PositionProperty.Changed.AddClassHandler<AvToastHost>((o, _) => o.UpdateLayout());
        MaxCountProperty.Changed.AddClassHandler<AvToastHost>((o, _) => o.EnforceMaxCount());
        SpacingProperty.Changed.AddClassHandler<AvToastHost>((o, _) => o.UpdateLayout());
        OffsetXProperty.Changed.AddClassHandler<AvToastHost>((o, _) => o.UpdateLayout());
        OffsetYProperty.Changed.AddClassHandler<AvToastHost>((o, _) => o.UpdateLayout());
    }

    #endregion

    #region 事件

    /// <summary>当 Toast 列表变化时触发（添加或移除）。</summary>
    public event EventHandler? ItemsChanged;

    #endregion

    #region Ctor

    /// <summary>创建 <see cref="AvToastHost"/> 实例。</summary>
    public AvToastHost()
    {
        _items.CollectionChanged += OnItemsCollectionChanged;
        Focusable = false;
        IsHitTestVisible = true;
        IsTabStop = false;
        ClipToBounds = false;
        HorizontalAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalAlignment.Stretch;
        // 初始空态：OnItemsCollectionChanged 只在增删后触发，构造时需显式设置
        PseudoClasses.Set(":empty", true);
        AutomationProperties.SetName(this, "提示消息");
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="PositionProperty"/>
    public ToastPosition Position
    {
        get => GetValue(PositionProperty);
        set => SetValue(PositionProperty, value);
    }

    /// <inheritdoc cref="MaxCountProperty"/>
    public int MaxCount
    {
        get => GetValue(MaxCountProperty);
        set => SetValue(MaxCountProperty, value);
    }

    /// <inheritdoc cref="SpacingProperty"/>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <inheritdoc cref="OffsetXProperty"/>
    public double OffsetX
    {
        get => GetValue(OffsetXProperty);
        set => SetValue(OffsetXProperty, value);
    }

    /// <inheritdoc cref="OffsetYProperty"/>
    public double OffsetY
    {
        get => GetValue(OffsetYProperty);
        set => SetValue(OffsetYProperty, value);
    }

    /// <inheritdoc cref="ItemsProperty"/>
    public AvaloniaList<AvToastItem> Items => _items;

    #endregion

    #region Toast 管理

    /// <summary>添加一条 Toast 到容器。</summary>
    internal void AddToast(AvToastItem item)
    {
        item.Closed += OnToastClosed;
        _items.Add(item);
        Children.Add(item);
        EnforceMaxCount();
        UpdateLayout();

        // 启动倒计时
        item.StartTimer();
    }

    /// <summary>移除一条 Toast。</summary>
    internal void RemoveToast(AvToastItem item, ToastCloseReason reason)
    {
        if (!_items.Contains(item)) return;

        item.Close(reason);
        item.Closed -= OnToastClosed;

        _items.Remove(item);
        Children.Remove(item);
        UpdateLayout();
    }

    /// <summary>清空所有 Toast。</summary>
    internal void ClearAll()
    {
        // 先解除订阅再逐个关闭：Close 同步触发 Closed 事件，若仍订阅 OnToastClosed 会在枚举期间修改 _items 导致异常
        foreach (var item in _items)
        {
            item.Closed -= OnToastClosed;
        }
        foreach (var item in _items)
        {
            item.Close(ToastCloseReason.Clear);
        }
        _items.Clear();
        Children.Clear();
        UpdateLayout();
    }

    #endregion

    #region 事件处理

    private void OnToastClosed(object? sender, Events.ToastClosedEventArgs e)
    {
        if (sender is not AvToastItem item) return;

        item.Closed -= OnToastClosed;
        _items.Remove(item);
        Children.Remove(item);
        UpdateLayout();
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        PseudoClasses.Set(":empty", _items.Count == 0);
        ItemsChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion

    #region 布局

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        // 测量所有 Toast 项，使用无穷大约束确保它们正确测量
        var infinityConstraint = new Size(double.PositiveInfinity, double.PositiveInfinity);
        foreach (var item in _items)
        {
            item.Measure(infinityConstraint);
        }

        // 返回当前尺寸（由 ToastService 通过绑定设置）
        return new Size(Width, Height);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var spacing = Spacing >= 0 ? Spacing : 12.0;
        var offsetX = OffsetX;
        var offsetY = OffsetY;
        var position = Position;

        double currentY = offsetY;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var itemSize = item.DesiredSize;
            var itemWidth = itemSize.Width > 0 ? itemSize.Width : 300;
            var itemHeight = itemSize.Height > 0 ? itemSize.Height : 40;

            double x;
            double y;
            var width = itemWidth;
            var height = itemHeight;

            // 水平定位
            switch (position)
            {
                case ToastPosition.TopLeft:
                case ToastPosition.BottomLeft:
                    x = offsetX;
                    break;
                case ToastPosition.TopRight:
                case ToastPosition.BottomRight:
                    x = finalSize.Width - itemWidth - offsetX;
                    break;
                case ToastPosition.Top:
                case ToastPosition.Bottom:
                default:
                    x = (finalSize.Width - itemWidth) / 2;
                    break;
            }

            // 垂直定位
            if (position is ToastPosition.Top or ToastPosition.TopLeft or ToastPosition.TopRight)
            {
                y = currentY;
                currentY += itemHeight + spacing;
            }
            else
            {
                // Bottom 位置：从底部向上堆叠
                y = finalSize.Height - offsetY - itemHeight - i * (itemHeight + spacing);
            }

            item.Arrange(new Rect(x, y, width, height));
        }

        return finalSize;
    }

    #endregion

    #region MaxCount 限制

    private void EnforceMaxCount()
    {
        while (_items.Count > MaxCount && _items.Count > 0)
        {
            var oldest = _items[0];
            RemoveToast(oldest, ToastCloseReason.Overflow);
        }
    }

    #endregion
}
