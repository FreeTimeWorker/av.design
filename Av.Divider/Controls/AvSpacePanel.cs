using Avalonia;
using Avalonia.Controls;
using Av.Space.Enums;

namespace Av.Space.Controls;

/// <summary>
/// AvSpacePanel：AvSpace 的条目面板（文档 §6.3），继承 <see cref="Panel"/>。
/// <para>支持 <see cref="Direction"/>（排列方向）、<see cref="Spacing"/>（元素间距，由 :size-* 样式 Setter 绑定令牌驱动）、
/// <see cref="Wrap"/>（是否换行）。Wrap = false 时等价于带 Spacing 的 StackPanel；
/// Wrap = true 时仿 WrapPanel 换行，行间距 = 行内间距 = Spacing。交叉轴对齐取子元素自身默认对齐
/// （Horizontal → VerticalAlignment=Center；Vertical → HorizontalAlignment=Left）。</para>
/// </summary>
public class AvSpacePanel : Panel
{
    /// <summary>排列方向（Horizontal/Vertical），变化时重排。</summary>
    public static readonly StyledProperty<SpaceDirection> DirectionProperty =
        AvaloniaProperty.Register<AvSpacePanel, SpaceDirection>(nameof(Direction), SpaceDirection.Horizontal);

    /// <summary>元素间距（行内），由 AvSpace 的 :size-* 选择器 Setter 绑定令牌（文档 §6.3，不经代码注入）。</summary>
    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<AvSpacePanel, double>(nameof(Spacing), 0);

    /// <summary>是否换行：true → 主轴超宽/超高自动换行，行间距与行内间距同值。</summary>
    public static readonly StyledProperty<bool> WrapProperty =
        AvaloniaProperty.Register<AvSpacePanel, bool>(nameof(Wrap), false);

    static AvSpacePanel()
    {
        DirectionProperty.Changed.AddClassHandler<AvSpacePanel>((o, _) => o.InvalidateMeasure());
        SpacingProperty.Changed.AddClassHandler<AvSpacePanel>((o, _) => o.InvalidateMeasure());
        WrapProperty.Changed.AddClassHandler<AvSpacePanel>((o, _) => o.InvalidateMeasure());
    }

    /// <summary>
    /// 排列方向：水平或垂直。
    /// </summary>
    public SpaceDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>
    /// 元素间距（行内及换行后的行间距）。
    /// </summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>
    /// 是否换行：为 <c>true</c> 时主轴空间不足自动换行，行间距与行内间距相同。
    /// </summary>
    public bool Wrap
    {
        get => GetValue(WrapProperty);
        set => SetValue(WrapProperty, value);
    }

    /// <summary>主轴方向是否可用空间有限（换行判断用）：Horizontal → 宽度；Vertical → 高度。</summary>
    private double MainLimit(Size availableSize)
        => Direction == SpaceDirection.Vertical ? availableSize.Height : availableSize.Width;

    /// <summary>
    /// 测量子元素并按排列方向与换行设置计算面板期望尺寸。
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        bool vertical = Direction == SpaceDirection.Vertical;
        double spacing = Spacing;

        // 子元素沿主轴自由测量（仿 StackPanel），交叉轴受容器约束
        foreach (var child in Children)
        {
            child.Measure(vertical
                ? new Size(availableSize.Width, double.PositiveInfinity)
                : new Size(double.PositiveInfinity, availableSize.Height));
        }

        double totalMain = 0;   // 已用主轴长度（各行的最大值）
        double totalCross = 0;  // 已用交叉轴长度（各行累加 + 行间距）
        double lineMain = 0;    // 当前行主轴占位
        double lineCross = 0;   // 当前行交叉轴最大值
        double limit = MainLimit(availableSize);

        foreach (var child in Children)
        {
            double cMain = vertical ? child.DesiredSize.Height : child.DesiredSize.Width;
            double cCross = vertical ? child.DesiredSize.Width : child.DesiredSize.Height;

            // 换行：当前行非空且放入下一个元素将超出可用主轴空间
            if (Wrap && lineMain > 0 && lineMain + spacing + cMain > limit)
            {
                totalMain = Math.Max(totalMain, lineMain);
                totalCross += lineCross + spacing;
                lineMain = 0;
                lineCross = 0;
            }

            lineMain += (lineMain > 0 ? spacing : 0) + cMain;
            lineCross = Math.Max(lineCross, cCross);
        }
        totalMain = Math.Max(totalMain, lineMain);
        totalCross += lineCross;

        return vertical ? new Size(totalCross, totalMain) : new Size(totalMain, totalCross);
    }

    /// <summary>
    /// 按排列方向与换行结果，以 <see cref="Spacing"/> 为间距定位各子元素。
    /// </summary>
    protected override Size ArrangeOverride(Size finalSize)
    {
        bool vertical = Direction == SpaceDirection.Vertical;
        double spacing = Spacing;
        double limit = MainLimit(finalSize);

        // 先行切行：收集每行的子元素与行交叉轴占位
        var lines = new List<List<(Control child, double main, double cross)>>();
        var current = new List<(Control, double, double)>();
        double lineMain = 0;
        double lineCross = 0;

        foreach (var child in Children)
        {
            double cMain = vertical ? child.DesiredSize.Height : child.DesiredSize.Width;
            double cCross = vertical ? child.DesiredSize.Width : child.DesiredSize.Height;

            if (Wrap && current.Count > 0 && lineMain + spacing + cMain > limit)
            {
                lines.Add(current);
                current = new List<(Control, double, double)>();
                lineMain = 0;
                lineCross = 0;
            }

            // 位置在推进 lineMain 之前记录：先补前导间距，再记录当前位置，最后累加本元素主轴尺寸
            if (current.Count > 0) lineMain += spacing;
            current.Add((child, lineMain, cCross));
            lineMain += cMain;
            lineCross = Math.Max(lineCross, cCross);
        }
        if (current.Count > 0)
        {
            lines.Add(current);
        }

        // 逐行排布：行内元素沿主轴顺排，交叉轴占满行高/行宽（子元素自身对齐在其中生效）
        double crossPos = 0;
        foreach (var line in lines)
        {
            double lineCrossExtent = 0;
            foreach (var (_, _, cross) in line)
            {
                lineCrossExtent = Math.Max(lineCrossExtent, cross);
            }

            foreach (var (child, main, _) in line)
            {
                double cx, cy, cw, ch;
                if (vertical)
                {
                    cx = crossPos;
                    cw = lineCrossExtent;
                    cy = main;
                    ch = child.DesiredSize.Height;
                }
                else
                {
                    cx = main;
                    cw = child.DesiredSize.Width;
                    cy = crossPos;
                    ch = lineCrossExtent;
                }
                child.Arrange(new Rect(cx, cy, cw, ch));
            }
            crossPos += lineCrossExtent + spacing;
        }

        return finalSize;
    }
}
