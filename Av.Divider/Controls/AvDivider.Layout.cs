using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Av.Divider.Enums;

namespace Av.Divider.Controls;

/// <summary>
/// AvDivider 布局维护（partial）：模板部件引用、行列定义重建（文档 §6.2）、线段坐标维护（§6.3）。
/// </summary>
public partial class AvDivider
{
    #region 模板部件（§6.4）

    private Grid? _partRoot;
    private Line? _lineStart;
    private Line? _lineEnd;
    private ContentPresenter? _partContent;

    #endregion

    #region OnApplyTemplate

    /// <summary>
    /// 应用控件模板：定位根网格、两条线段与内容承载部件，应用线厚并重建布局结构与线段坐标。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partRoot = e.NameScope.Find<Grid>(DividerParts.Root);
        _lineStart = e.NameScope.Find<Line>(DividerParts.LineStart);
        _lineEnd = e.NameScope.Find<Line>(DividerParts.LineEnd);
        _partContent = e.NameScope.Find<ContentPresenter>(DividerParts.Content);

        // 线段不随容器自动拉伸，尺寸变化时需重算坐标（文档 §6.3）
        SizeChanged += OnDividerSizeChanged;

        // 线厚由代码维护（见 ApplyLineThickness 注释）
        ApplyLineThickness();

        UpdateLayoutStructure();
        UpdateLineCoordinates();
    }

    private void OnDividerSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateLineCoordinates();
    }

    #endregion

    #region 行列定义维护（文档 §6.2）

    /// <summary>
    /// 重建 PART_Root 的行列定义（Horizontal → 3 列；Vertical → 3 行），
    /// 并按方向设置三段部件（短侧 / 内容 / 长侧）所在的行列。
    /// Content == null 时短侧段与内容段宽/高置 0、长侧段取 *，视觉上为单条贯穿线。
    /// </summary>
    private void UpdateLayoutStructure()
    {
        if (_partRoot is null || _lineStart is null || _lineEnd is null || _partContent is null) return;

        bool vertical = Orientation == DividerOrientation.Vertical;
        bool hasContent = Content != null;
        bool center = ContentPosition == DividerContentPosition.Center;

        // 短侧段尺寸：有内容且位置非 Center 时取 ShortLength，否则 0
        double shortLength = hasContent && !center ? ShortLengthValue : 0;
        var contentLength = hasContent ? GridLength.Auto : new GridLength(0);

        // 三段长度（短侧 / 内容 / 长侧）：
        // 无内容模式（文档 §6.2 与测试用例 #2）→ [0][0][*]，PART_LineStart 所在列/行宽高为 0，
        // PART_LineEnd 星号占满，视觉上为单条贯穿线（与位置无关）；
        // 有内容模式按位置表（文档 §8.3）分布。
        GridLength[] sizes;
        if (!hasContent)
        {
            sizes = new[] { new GridLength(0), contentLength, new GridLength(1, GridUnitType.Star) };
        }
        else
        {
            sizes = ContentPosition switch
            {
                DividerContentPosition.Left => new[] { new GridLength(shortLength), contentLength, new GridLength(1, GridUnitType.Star) },
                DividerContentPosition.Right => new[] { new GridLength(1, GridUnitType.Star), contentLength, new GridLength(shortLength) },
                _ => new[] { new GridLength(1, GridUnitType.Star), contentLength, new GridLength(1, GridUnitType.Star) },
            };
        }

        if (vertical)
        {
            // 先清空两个方向的集合：只清新方向会残留另一方向的旧定义（Horizontal→Vertical 后 Grid 同时存在 3 列 + 3 行）
            _partRoot.RowDefinitions.Clear();
            _partRoot.ColumnDefinitions.Clear();
            foreach (var size in sizes)
            {
                _partRoot.RowDefinitions.Add(new RowDefinition(size));
            }
            // 短侧（上）/ 内容 / 长侧（下），均占满唯一列
            Grid.SetRow(_lineStart, 0);
            Grid.SetRow(_partContent, 1);
            Grid.SetRow(_lineEnd, 2);
            Grid.SetColumn(_lineStart, 0);
            Grid.SetColumn(_partContent, 0);
            Grid.SetColumn(_lineEnd, 0);
        }
        else
        {
            // 先清空两个方向的集合：只清新方向会残留另一方向的旧定义（Vertical→Horizontal 后 Grid 同时存在 3 列 + 3 行）
            _partRoot.RowDefinitions.Clear();
            _partRoot.ColumnDefinitions.Clear();
            foreach (var size in sizes)
            {
                _partRoot.ColumnDefinitions.Add(new ColumnDefinition(size));
            }
            // 短侧（左）/ 内容 / 长侧（右），均占满唯一行
            Grid.SetColumn(_lineStart, 0);
            Grid.SetColumn(_partContent, 1);
            Grid.SetColumn(_lineEnd, 2);
            Grid.SetRow(_lineStart, 0);
            Grid.SetRow(_partContent, 0);
            Grid.SetRow(_lineEnd, 0);
        }
    }

    #endregion

    #region 线段坐标维护（文档 §6.3）

    /// <summary>
    /// 维护两条线段的端点坐标。Horizontal 时 Y 取厚度一半（像素对齐、条带垂直居中），
    /// X2 取线段自身 Bounds 宽度；Vertical 时 X/Y 交换。
    /// </summary>
    private void UpdateLineCoordinates()
    {
        if (_lineStart is null || _lineEnd is null) return;

        double t = ThicknessValue;
        if (Orientation == DividerOrientation.Horizontal)
        {
            SetLine(_lineStart, 0, t / 2, _lineStart.Bounds.Width, t / 2);
            SetLine(_lineEnd, 0, t / 2, _lineEnd.Bounds.Width, t / 2);
        }
        else
        {
            SetLine(_lineStart, t / 2, 0, t / 2, _lineStart.Bounds.Height);
            SetLine(_lineEnd, t / 2, 0, t / 2, _lineEnd.Bounds.Height);
        }
    }

    private static void SetLine(Line l, double x1, double y1, double x2, double y2)
        => (l.StartPoint, l.EndPoint) = (new Point(x1, y1), new Point(x2, y2));

    #endregion

    #region 线厚维护（文档 §5.3 / §6.1 适配说明）

    /// <summary>
    /// 线厚令牌 <c>Av.Thickness.Divider.Line</c> 为 thickness 类型（默认 1）。
    /// Avalonia 12 实测：Thickness 资源经 DynamicResource 绑定到 double 属性（StrokeThickness）会抛
    /// <see cref="InvalidCastException"/>（Thickness 无隐式转换到 double，且无 TypeConverter）。
    /// 因此线厚与坐标一样由代码读取令牌后维护（文档 §6.3 本就要求代码读取 ThicknessValue），
    /// 模板中 StrokeThickness 仅保留与令牌一致的默认字面量。令牌值、类型、默认值均与文档 §12.1 一致。
    /// </summary>
    private void ApplyLineThickness()
    {
        if (_lineStart is null || _lineEnd is null) return;

        double t = ThicknessValue;
        _lineStart.StrokeThickness = t;
        _lineEnd.StrokeThickness = t;
        // 让线段元素自身宽/高 = 线厚，配合 Center 对齐使 1px 线段落在条带垂直/水平中心
        if (Orientation == DividerOrientation.Horizontal)
        {
            _lineStart.Height = t;
            _lineEnd.Height = t;
        }
        else
        {
            _lineStart.Width = t;
            _lineEnd.Width = t;
        }
    }

    /// <summary>线厚（Av.Thickness.Divider.Line 的均匀值，解析失败回退 1）。</summary>
    private double ThicknessValue
    {
        get
        {
            if (ResourceNodeExtensions.TryFindResource(this, LineThicknessKey, out var value)
                && value is Thickness t && t.Top > 0)
            {
                return t.Top;
            }
            return 1;
        }
    }

    /// <summary>短侧线段长度（Av.Double.Divider.Content.ShortLength，解析失败回退 24）。</summary>
    private double ShortLengthValue
    {
        get
        {
            if (ResourceNodeExtensions.TryFindResource(this, ShortLengthKey, out var value)
                && value is double d && d > 0)
            {
                return d;
            }
            return 24;
        }
    }

    #endregion
}
