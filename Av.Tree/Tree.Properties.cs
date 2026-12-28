using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Av.Columns;
using System;
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Av.Tree
{
    public partial class Tree
    {


        /// <summary>
        /// 数据源
        /// </summary>
        public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
            Avalonia.AvaloniaProperty.Register<Tree, IEnumerable?>(nameof(ItemsSource));

        /// <summary>
        /// 树形数据源，元素通常为带主键/父键字段的扁平数据对象。
        /// </summary>
        public IEnumerable? ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }
        /// <summary>
        /// 列集合
        /// </summary>
        public static readonly StyledProperty<ObservableCollection<BaseColumn>?> ColumnsProperty =
    AvaloniaProperty.Register<Tree, ObservableCollection<BaseColumn>?>(nameof(Columns));

        /// <summary>
        /// 列集合，定义树形表格的列及其绑定、宽度等配置。
        /// </summary>
        public ObservableCollection<BaseColumn>? Columns
        {
            get => GetValue(ColumnsProperty);
            set => SetValue(ColumnsProperty, value);
        }


        /// <summary>
        /// 是否可编辑，默认 <c>true</c>。为 <c>false</c> 时不再进入行编辑态：全部单元格按只读呈现
        /// （与列自身的 <c>IsReadOnly</c> 叠加生效）。
        /// </summary>
        public static readonly StyledProperty<bool> EditableProperty =
            Avalonia.AvaloniaProperty.Register<Tree, bool>(nameof(Editable), true);

        /// <summary>
        /// 是否可编辑，默认 <c>true</c>。为 <c>false</c> 时不再进入行编辑态：全部单元格按只读呈现
        /// （与列自身的 <c>IsReadOnly</c> 叠加生效）。
        /// </summary>
        public bool Editable
        {
            get => GetValue(EditableProperty);
            set => SetValue(EditableProperty, value);
        }

        /// <summary>
        /// 行点击命令
        /// </summary>
        public static readonly StyledProperty<ICommand?> RowClickCommandProperty =
            AvaloniaProperty.Register<Tree, ICommand?>(nameof(RowClickCommand));

        /// <summary>
        /// 行点击命令，参数为被点击行对应的原始数据对象。
        /// </summary>
        public ICommand? RowClickCommand
        {
            get => GetValue(RowClickCommandProperty);
            set => SetValue(RowClickCommandProperty, value);
        }

        #region 树形结构属性

        /// <summary>
        /// 主键字段名，用于标识节点的唯一ID
        /// </summary>
        public static readonly StyledProperty<string> IdFieldProperty =
            AvaloniaProperty.Register<Tree, string>(nameof(IdField), "Id");

        /// <summary>
        /// 主键字段名，默认 <c>Id</c>。
        /// </summary>
        public string IdField
        {
            get => GetValue(IdFieldProperty);
            set => SetValue(IdFieldProperty, value);
        }

        /// <summary>
        /// 父节点ID字段名，用于建立父子关系
        /// </summary>
        public static readonly StyledProperty<string> ParentIdFieldProperty =
            AvaloniaProperty.Register<Tree, string>(nameof(ParentIdField), "ParentId");

        /// <summary>
        /// 父节点 ID 字段名，默认 <c>ParentId</c>。
        /// </summary>
        public string ParentIdField
        {
            get => GetValue(ParentIdFieldProperty);
            set => SetValue(ParentIdFieldProperty, value);
        }

        /// <summary>
        /// 是否默认展开全部节点
        /// </summary>
        public static readonly StyledProperty<bool> ExpandAllProperty =
            AvaloniaProperty.Register<Tree, bool>(nameof(ExpandAll), true);

        /// <summary>
        /// 是否默认展开全部节点，默认 <c>true</c>。
        /// </summary>
        public bool ExpandAll
        {
            get => GetValue(ExpandAllProperty);
            set => SetValue(ExpandAllProperty, value);
        }

        /// <summary>
        /// 树形缩进宽度，每一层级的缩进像素
        /// </summary>
        public static readonly StyledProperty<double> IndentWidthProperty =
            AvaloniaProperty.Register<Tree, double>(nameof(IndentWidth), 10);

        /// <summary>
        /// 每一层级的缩进像素宽度，默认 <c>10</c>。
        /// </summary>
        public double IndentWidth
        {
            get => GetValue(IndentWidthProperty);
            set => SetValue(IndentWidthProperty, value);
        }

        /// <summary>
        /// 树形单元格绑定字段，用于指定哪一列显示树形结构，应该是列的Binding属性名，为空时自动选择第一个非SelectionColumn列
        /// </summary>
        public static readonly StyledProperty<string?> TreeCellBindingProperty =
            AvaloniaProperty.Register<Tree, string?>(nameof(TreeCellBinding), null);

        /// <summary>
        /// 显示树形结构的列绑定字段名；为空时自动选择第一个非选择列。
        /// </summary>
        public string? TreeCellBinding
        {
            get => GetValue(TreeCellBindingProperty);
            set => SetValue(TreeCellBindingProperty, value);
        }

        /// <summary>
        /// 树形展开/折叠图标大小
        /// </summary>
        public static readonly StyledProperty<double> TreeIconSizeProperty =
            AvaloniaProperty.Register<Tree, double>(nameof(TreeIconSize), 16.0);

        /// <summary>
        /// 树形展开/折叠图标大小，默认 <c>16</c>。
        /// </summary>
        public double TreeIconSize
        {
            get => GetValue(TreeIconSizeProperty);
            set => SetValue(TreeIconSizeProperty, value);
        }

        /// <summary>
        /// 展开/折叠图标左间距（缩进与图标之间的最小间距）
        /// </summary>
        public static readonly StyledProperty<double> TreeIconSpacingLeftProperty =
            AvaloniaProperty.Register<Tree, double>(nameof(TreeIconSpacingLeft), 4.0);

        /// <summary>
        /// 展开/折叠图标左间距，默认 <c>4</c>。
        /// </summary>
        public double TreeIconSpacingLeft
        {
            get => GetValue(TreeIconSpacingLeftProperty);
            set => SetValue(TreeIconSpacingLeftProperty, value);
        }

        /// <summary>
        /// 展开/折叠图标右间距（图标与文字之间的最小间距）
        /// </summary>
        public static readonly StyledProperty<double> TreeIconSpacingRightProperty =
            AvaloniaProperty.Register<Tree, double>(nameof(TreeIconSpacingRight), 8.0);

        /// <summary>
        /// 展开/折叠图标右间距，默认 <c>8</c>。
        /// </summary>
        public double TreeIconSpacingRight
        {
            get => GetValue(TreeIconSpacingRightProperty);
            set => SetValue(TreeIconSpacingRightProperty, value);
        }

        /// <summary>
        /// 树形展开/折叠图标颜色
        /// </summary>
        public static readonly StyledProperty<IBrush?> TreeIconBrushProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(TreeIconBrush));

        /// <summary>
        /// 树形展开/折叠图标颜色。
        /// </summary>
        public IBrush? TreeIconBrush
        {
            get => GetValue(TreeIconBrushProperty);
            set => SetValue(TreeIconBrushProperty, value);
        }

        /// <summary>
        /// 树形展开/折叠图标悬停颜色
        /// </summary>
        public static readonly StyledProperty<IBrush?> TreeIconHoverBrushProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(TreeIconHoverBrush));

        /// <summary>
        /// 树形展开/折叠图标悬停颜色。
        /// </summary>
        public IBrush? TreeIconHoverBrush
        {
            get => GetValue(TreeIconHoverBrushProperty);
            set => SetValue(TreeIconHoverBrushProperty, value);
        }

        #endregion

        #region 显示控制属性

        /// <summary>
        /// 是否渲染表头，默认为True
        /// </summary>
        public static readonly StyledProperty<bool> RenderHeaderProperty =
            AvaloniaProperty.Register<Tree, bool>(nameof(RenderHeader), true);

        /// <summary>
        /// 是否渲染表头，默认 <c>true</c>。
        /// </summary>
        public bool RenderHeader
        {
            get => GetValue(RenderHeaderProperty);
            set => SetValue(RenderHeaderProperty, value);
        }

        #endregion

        #region 表头样式
        /// <summary>
        /// 表头文字字号的样式属性。
        /// </summary>
        public static readonly StyledProperty<double?> HeaderFontSizeProperty =
            AvaloniaProperty.Register<Tree, double?>(nameof(HeaderFontSize));

        /// <summary>表头文字字号。默认 <c>null</c>（未显式设置），此时依次回退控件自身的 <c>FontSize</c>、再回退 14。
        /// 注意 getter 返回的是"生效值"而非 <c>SetValue</c> 写入的原始值。</summary>
        public double HeaderFontSize
        {
            get => GetEffectiveHeaderFontSize();
            set => SetValue(HeaderFontSizeProperty, value);
        }

        private double GetEffectiveHeaderFontSize()
        {
            // 1. 如果显式设置了 HeaderFontSize，优先使用
            var headerFontSize = GetValue(HeaderFontSizeProperty);
            if (headerFontSize.HasValue)
                return headerFontSize.Value;

            // 2. 使用控件的 FontSize（可能来自样式系统或主题）
            if (!double.IsNaN(FontSize) && FontSize > 0)
                return FontSize;

            // 3. 返回默认值，样式系统会处理
            return 14.0;
        }

        /// <summary>
        /// 表头文字字体的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontFamily?> HeaderFontFamilyProperty =
            AvaloniaProperty.Register<Tree, FontFamily?>(nameof(HeaderFontFamily));

        /// <summary>表头文字字体。默认 <c>null</c>（未显式设置），此时回退控件自身的 <c>FontFamily</c>
        /// （非 <c>FontFamily.Default</c> 时），再回退 <c>FontFamily.Default</c>。</summary>
        public FontFamily HeaderFontFamily
        {
            get => GetEffectiveHeaderFontFamily();
            set => SetValue(HeaderFontFamilyProperty, value);
        }

        private FontFamily GetEffectiveHeaderFontFamily()
        {
            // 1. 如果显式设置了 HeaderFontFamily，优先使用
            var headerFontFamily = GetValue(HeaderFontFamilyProperty);
            if (headerFontFamily != null)
                return headerFontFamily;

            // 2. 使用控件的 FontFamily（可能来自样式系统或主题）
            if (FontFamily != null && FontFamily != FontFamily.Default)
                return FontFamily;

            // 3. 返回系统默认字体，样式系统会自动处理
            return FontFamily.Default;
        }

        /// <summary>
        /// 表头文字字重的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontWeight?> HeaderFontWeightProperty =
            AvaloniaProperty.Register<Tree, FontWeight?>(nameof(HeaderFontWeight));

        /// <summary>表头文字字重。默认 <c>null</c>（未显式设置），此时回退控件自身的 <c>FontWeight</c>
        /// （非 <c>Normal</c> 时），再回退 <c>SemiBold</c>——表头默认比表体更粗。</summary>
        public FontWeight HeaderFontWeight
        {
            get => GetEffectiveHeaderFontWeight();
            set => SetValue(HeaderFontWeightProperty, value);
        }

        private FontWeight GetEffectiveHeaderFontWeight()
        {
            // 1. 如果显式设置了 HeaderFontWeight，优先使用
            var headerFontWeight = GetValue(HeaderFontWeightProperty);
            if (headerFontWeight.HasValue)
                return headerFontWeight.Value;

            // 2. 使用控件的 FontWeight（可能来自样式系统或主题）
            if (FontWeight != FontWeight.Normal)
                return FontWeight;

            // 3. 表头默认使用半粗体，样式系统会处理
            return FontWeight.SemiBold;
        }

        /// <summary>
        /// 表头文字字形的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontStyle?> HeaderFontStyleProperty =
            AvaloniaProperty.Register<Tree, FontStyle?>(nameof(HeaderFontStyle));

        /// <summary>表头文字字形（正常/斜体）。默认 <c>null</c>（未显式设置），此时回退控件自身的
        /// <c>FontStyle</c>（非 <c>Normal</c> 时），再回退 <c>Normal</c>。</summary>
        public FontStyle HeaderFontStyle
        {
            get => GetEffectiveHeaderFontStyle();
            set => SetValue(HeaderFontStyleProperty, value);
        }

        private FontStyle GetEffectiveHeaderFontStyle()
        {
            // 1. 如果显式设置了 HeaderFontStyle，优先使用
            var headerFontStyle = GetValue(HeaderFontStyleProperty);
            if (headerFontStyle.HasValue)
                return headerFontStyle.Value;

            // 2. 使用控件的 FontStyle（可能来自样式系统或主题）
            if (FontStyle != FontStyle.Normal)
                return FontStyle;

            // 3. 默认正常样式
            return FontStyle.Normal;
        }

        /// <summary>
        /// 表头文字画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> HeaderForegroundProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(HeaderForeground));

        /// <summary>表头文字画刷。默认 <c>null</c>（未显式设置），此时回退控件自身的 <c>Foreground</c>
        /// （非 null 且非 <c>Transparent</c> 时）；仍为 null 则交由主题样式决定最终配色。</summary>
        public IBrush? HeaderForeground
        {
            get => GetEffectiveHeaderForeground();
            set => SetValue(HeaderForegroundProperty, value);
        }

        private IBrush? GetEffectiveHeaderForeground()
        {
            // 1. 如果显式设置了 HeaderForeground，优先使用
            var headerForeground = GetValue(HeaderForegroundProperty);
            if (headerForeground != null)
                return headerForeground;

            // 2. 使用控件的 Foreground（可能来自样式系统或主题）
            if (Foreground != null && Foreground != Brushes.Transparent)
                return Foreground;

            // 3. 返回null，让样式系统处理
            // 这样可以确保主题的动态资源能够正确应用
            return null;
        }

        /// <summary>
        /// 表头背景画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> HeaderBackgroundProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(HeaderBackground));

        /// <summary>表头背景画刷。默认 <c>null</c>（未显式设置），不做任何回退，直接由主题样式（亮/暗主题键）
        /// 决定实际底色；显式赋非 null 值即覆盖主题。</summary>
        public IBrush? HeaderBackground
        {
            get => GetEffectiveHeaderBackground();
            set => SetValue(HeaderBackgroundProperty, value);
        }

        private IBrush? GetEffectiveHeaderBackground()
        {
            // 1. 如果显式设置了 HeaderBackground，优先使用
            var headerBackground = GetValue(HeaderBackgroundProperty);
            if (headerBackground != null)
                return headerBackground;

            // 2. 返回null，让样式系统处理
            // 这样可以确保主题的动态资源能够正确应用
            return null;
        }

        /// <summary>
        /// 表头边框画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> HeaderBorderBrushProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(HeaderBorderBrush));
        /// <summary>
        /// 表头边框颜色
        /// </summary>
        public IBrush? HeaderBorderBrush
        {
            get => GetEffectiveHeaderBorderBrush();
            set => SetValue(HeaderBorderBrushProperty, value);
        }

        private IBrush? GetEffectiveHeaderBorderBrush()
        {
            // 1. 如果显式设置了 HeaderBorderBrush，优先使用
            var headerBorderBrush = GetValue(HeaderBorderBrushProperty);
            if (headerBorderBrush != null)
                return headerBorderBrush;

            // 2. 使用控件的 BorderBrush（可能来自样式系统或主题）
            if (BorderBrush != null && BorderBrush != Brushes.Transparent)
                return BorderBrush;

            // 3. 返回null，让样式系统处理
            return null;
        }

        /// <summary>
        /// 表头内容水平对齐方式的样式属性。
        /// </summary>
        public static readonly StyledProperty<HorizontalAlignment> HeaderHorizontalAlignmentProperty =
            AvaloniaProperty.Register<Tree, HorizontalAlignment>(nameof(HeaderHorizontalAlignment), HorizontalAlignment.Center);

        /// <summary>表头单元格内容的水平对齐方式。默认 <c>Center</c>（表头文字居中，区别于树体）。</summary>
        public HorizontalAlignment HeaderHorizontalAlignment
        {
            get => GetValue(HeaderHorizontalAlignmentProperty);
            set => SetValue(HeaderHorizontalAlignmentProperty, value);
        }

        /// <summary>
        /// 表头内容垂直对齐方式的样式属性。
        /// </summary>
        public static readonly StyledProperty<VerticalAlignment> HeaderVerticalAlignmentProperty =
            AvaloniaProperty.Register<Tree, VerticalAlignment>(nameof(HeaderVerticalAlignment), VerticalAlignment.Center);

        /// <summary>表头单元格内容的垂直对齐方式。默认 <c>Center</c>。</summary>
        public VerticalAlignment HeaderVerticalAlignment
        {
            get => GetValue(HeaderVerticalAlignmentProperty);
            set => SetValue(HeaderVerticalAlignmentProperty, value);
        }
        /// <summary>
        /// 表头行高的样式属性。
        /// </summary>
        public static readonly StyledProperty<GridLength> HeaderRowHeightProperty =
            AvaloniaProperty.Register<Tree, GridLength>(nameof(HeaderRowHeight), new GridLength(40, GridUnitType.Pixel));

        /// <summary>表头行高。默认 <c>40</c> 像素（<c>GridLength</c> 语义，可传 <c>Auto</c>/星号）。运行时改值
        /// 直接改写表头行的 <c>RowDefinition.Height</c> 并实时生效，不重建表头。</summary>
        public GridLength HeaderRowHeight
        {
            get => GetValue(HeaderRowHeightProperty);
            set => SetValue(HeaderRowHeightProperty, value);
        }

        #endregion

        #region 内容区样式

        /// <summary>
        /// 表体区文字字号的样式属性。
        /// </summary>
        public static readonly StyledProperty<double?> BodyFontSizeProperty =
            AvaloniaProperty.Register<Tree, double?>(nameof(BodyFontSize));
        /// <summary>
        /// 表体区字体大小
        /// </summary>
        public double BodyFontSize
        {
            get => GetEffectiveBodyFontSize();
            set => SetValue(BodyFontSizeProperty, value);
        }

        private double GetEffectiveBodyFontSize()
        {
            // 1. 如果显式设置了 BodyFontSize，优先使用
            var bodyFontSize = GetValue(BodyFontSizeProperty);
            if (bodyFontSize.HasValue)
                return bodyFontSize.Value;

            // 2. 使用控件的 FontSize（可能来自样式系统或主题）
            if (!double.IsNaN(FontSize) && FontSize > 0)
                return FontSize;

            // 3. 返回默认值，样式系统会处理
            return 14.0;
        }

        /// <summary>
        /// 表体区文字字体的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontFamily?> BodyFontFamilyProperty =
            AvaloniaProperty.Register<Tree, FontFamily?>(nameof(BodyFontFamily));
        /// <summary>
        /// 表体区字体
        /// </summary>
        public FontFamily BodyFontFamily
        {
            get => GetEffectiveBodyFontFamily();
            set => SetValue(BodyFontFamilyProperty, value);
        }

        private FontFamily GetEffectiveBodyFontFamily()
        {
            // 1. 如果显式设置了 BodyFontFamily，优先使用
            var bodyFontFamily = GetValue(BodyFontFamilyProperty);
            if (bodyFontFamily != null)
                return bodyFontFamily;

            // 2. 使用控件的 FontFamily（可能来自样式系统或主题）
            if (FontFamily != null && FontFamily != FontFamily.Default)
                return FontFamily;

            // 3. 返回默认字体
            return FontFamily.Default;
        }

        /// <summary>
        /// 表体区文字字重的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontWeight?> BodyFontWeightProperty =
            AvaloniaProperty.Register<Tree, FontWeight?>(nameof(BodyFontWeight));
        /// <summary>
        /// 表体区字体粗细
        /// </summary>
        public FontWeight BodyFontWeight
        {
            get => GetEffectiveBodyFontWeight();
            set => SetValue(BodyFontWeightProperty, value);
        }

        private FontWeight GetEffectiveBodyFontWeight()
        {
            // 1. 如果显式设置了 BodyFontWeight，优先使用
            var bodyFontWeight = GetValue(BodyFontWeightProperty);
            if (bodyFontWeight.HasValue)
                return bodyFontWeight.Value;

            // 2. 使用控件的 FontWeight（可能来自样式系统或主题）
            if (FontWeight != FontWeight.Normal)
                return FontWeight;

            // 3. 默认正常粗细
            return FontWeight.Normal;
        }

        /// <summary>
        /// 表体区文字字形的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontStyle?> BodyFontStyleProperty =
            AvaloniaProperty.Register<Tree, FontStyle?>(nameof(BodyFontStyle));
        /// <summary>
        /// 表体区字体样式
        /// </summary>
        public FontStyle BodyFontStyle
        {
            get => GetEffectiveBodyFontStyle();
            set => SetValue(BodyFontStyleProperty, value);
        }

        private FontStyle GetEffectiveBodyFontStyle()
        {
            // 1. 如果显式设置了 BodyFontStyle，优先使用
            var bodyFontStyle = GetValue(BodyFontStyleProperty);
            if (bodyFontStyle.HasValue)
                return bodyFontStyle.Value;

            // 2. 使用控件的 FontStyle（可能来自样式系统或主题）
            if (FontStyle != FontStyle.Normal)
                return FontStyle;

            // 3. 默认正常样式
            return FontStyle.Normal;
        }

        /// <summary>
        /// 表体区文字画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> BodyForegroundProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(BodyForeground));
        /// <summary>
        /// 表体区字体颜色
        /// </summary>
        public IBrush? BodyForeground
        {
            get => GetEffectiveBodyForeground();
            set => SetValue(BodyForegroundProperty, value);
        }

        private IBrush? GetEffectiveBodyForeground()
        {
            // 1. 如果显式设置了 BodyForeground，优先使用
            var bodyForeground = GetValue(BodyForegroundProperty);
            if (bodyForeground != null)
                return bodyForeground;

            // 2. 使用控件的 Foreground（可能来自样式系统或主题）
            if (Foreground != null && Foreground != Brushes.Transparent)
                return Foreground;

            // 3. 返回null，让样式系统处理
            return null;
        }

        /// <summary>
        /// 禁用节点（结构级不可选：Constrained 的 LeafNodesOnly/SpecificLevel；数据级不可选：IsSelectableMember/SelectablePredicate）
        /// 的行文字画刷。默认 <c>null</c>，回退 <see cref="BodyForeground"/>；主题侧由
        /// Tree.Base.axaml 绑定 <c>Av.Brush.Tree.Node.Disabled.Foreground</c> 提供置灰色。
        /// </summary>
        public static readonly StyledProperty<IBrush?> NodeDisabledForegroundProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(NodeDisabledForeground));

        /// <summary>
        /// 禁用节点的行文字画刷（默认 null = 回退 BodyForeground）。见 <see cref="NodeDisabledForegroundProperty"/>。
        /// </summary>
        public IBrush? NodeDisabledForeground
        {
            get => GetValue(NodeDisabledForegroundProperty);
            set => SetValue(NodeDisabledForegroundProperty, value);
        }

        /// <summary>
        /// 表体区背景画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> BodyBackgroundProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(BodyBackground));
        /// <summary>
        /// 表体区背景色
        /// </summary>
        public IBrush? BodyBackground
        {
            get => GetEffectiveBodyBackground();
            set => SetValue(BodyBackgroundProperty, value);
        }

        private IBrush? GetEffectiveBodyBackground()
        {
            // 1. 如果显式设置了 BodyBackground，优先使用
            var bodyBackground = GetValue(BodyBackgroundProperty);
            if (bodyBackground != null)
                return bodyBackground;

            // 2. 返回null，让样式系统处理
            return null;
        }

        /// <summary>
        /// 树体单元格边框画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> CellBorderBrushProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(CellBorderBrush));

        /// <summary>树体单元格边框画刷。默认 <c>null</c>（未显式设置），此时回退控件自身的 <c>BorderBrush</c>
        /// （非 null 且非 <c>Transparent</c> 时）；仍为 null 则交由主题样式决定。</summary>
        public IBrush? CellBorderBrush
        {
            get => GetEffectiveCellBorderBrush();
            set => SetValue(CellBorderBrushProperty, value);
        }

        private IBrush? GetEffectiveCellBorderBrush()
        {
            // 1. 如果显式设置了 CellBorderBrush，优先使用
            var cellBorderBrush = GetValue(CellBorderBrushProperty);
            if (cellBorderBrush != null)
                return cellBorderBrush;

            // 2. 使用控件的 BorderBrush（可能来自样式系统或主题）
            if (BorderBrush != null && BorderBrush != Brushes.Transparent)
                return BorderBrush;

            // 3. 返回null，让样式系统处理
            return null;
        }

        /// <summary>
        /// 表体区行高的样式属性，默认 <c>36</c> 像素。
        /// </summary>
        public static readonly StyledProperty<GridLength> BodyRowHeightProperty =
            AvaloniaProperty.Register<Tree, GridLength>(nameof(BodyRowHeight), new GridLength(36, GridUnitType.Pixel));
        /// <summary>
        /// 表体区行高
        /// </summary>
        public GridLength BodyRowHeight
        {
            get => GetValue(BodyRowHeightProperty);
            set => SetValue(BodyRowHeightProperty, value);
        }


        #endregion




        /// <summary>
        /// 树形选择模式
        /// </summary>
        public static readonly StyledProperty<TreeSelectionMode> SelectionModeProperty =
            AvaloniaProperty.Register<Tree, TreeSelectionMode>(nameof(SelectionMode), TreeSelectionMode.Independent);
        
        /// <summary>
        /// 树形选择模式
        /// </summary>
        public TreeSelectionMode SelectionMode
        {
            get => GetValue(SelectionModeProperty);
            set => SetValue(SelectionModeProperty, value);
        }

        /// <summary>
        /// 限制选择类型（仅在Constrained模式下生效）
        /// </summary>
        public static readonly StyledProperty<ConstrainedSelectionType> ConstrainedSelectionTypeProperty =
            AvaloniaProperty.Register<Tree, ConstrainedSelectionType>(nameof(ConstrainedSelectionType), ConstrainedSelectionType.MaxCount);
        
        /// <summary>
        /// 限制选择类型（仅在Constrained模式下生效）
        /// </summary>
        public ConstrainedSelectionType ConstrainedSelectionType
        {
            get => GetValue(ConstrainedSelectionTypeProperty);
            set => SetValue(ConstrainedSelectionTypeProperty, value);
        }

        /// <summary>
        /// 最大选择数量（仅在Constrained模式下的MaxCount类型生效）
        /// </summary>
        public static readonly StyledProperty<int> MaxSelectionCountProperty =
            AvaloniaProperty.Register<Tree, int>(nameof(MaxSelectionCount), int.MaxValue);
        
        /// <summary>
        /// 最大选择数量（仅在Constrained模式下的MaxCount类型生效）
        /// </summary>
        public int MaxSelectionCount
        {
            get => GetValue(MaxSelectionCountProperty);
            set => SetValue(MaxSelectionCountProperty, value);
        }

        /// <summary>
        /// 指定层级（仅在Constrained模式下的SpecificLevel类型生效）
        /// </summary>
        public static readonly StyledProperty<int> SelectableSpecificLevelProperty =
            AvaloniaProperty.Register<Tree, int>(nameof(SelectableSpecificLevel), 0);
        
        /// <summary>
        /// 指定层级（仅在Constrained模式下的SpecificLevel类型生效）
        /// </summary>
        public int SelectableSpecificLevel
        {
            get => GetValue(SelectableSpecificLevelProperty);
            set => SetValue(SelectableSpecificLevelProperty, value);
        }

        /// <summary>
        /// 节点可选性的数据成员名：数据对象上的布尔属性名（支持一层路径，如 "Org.CanSelect"）。
        /// 取值为 <c>false</c> 即该节点被**禁用**——行文字置灰、勾选框禁用、点击不改变选中
        /// （非叶节点点击退化为展开/折叠）。缺省 <c>null</c> / 成员缺失 / 非布尔值 = 不做数据级判定。
        /// </summary>
        public static readonly StyledProperty<string?> IsSelectableMemberProperty =
            AvaloniaProperty.Register<Tree, string?>(nameof(IsSelectableMember));

        /// <summary>
        /// 节点可选性的数据成员名（数据对象上的布尔属性；<c>false</c> = 节点禁用）。见 <see cref="IsSelectableMemberProperty"/>。
        /// </summary>
        public string? IsSelectableMember
        {
            get => GetValue(IsSelectableMemberProperty);
            set => SetValue(IsSelectableMemberProperty, value);
        }

        /// <summary>
        /// 节点可选性谓词：返回 <c>false</c> 即该节点被**禁用**（语义同 <see cref="IsSelectableMember"/>）。
        /// 与 <see cref="IsSelectableMember"/> 同时配置时两者都需通过（AND）。缺省 <c>null</c> = 不做谓词判定。
        /// </summary>
        public static readonly StyledProperty<Func<object, bool>?> SelectablePredicateProperty =
            AvaloniaProperty.Register<Tree, Func<object, bool>?>(nameof(SelectablePredicate));

        /// <summary>
        /// 节点可选性谓词（返回 <c>false</c> = 节点禁用）。见 <see cref="SelectablePredicateProperty"/>。
        /// </summary>
        public Func<object, bool>? SelectablePredicate
        {
            get => GetValue(SelectablePredicateProperty);
            set => SetValue(SelectablePredicateProperty, value);
        }


        /// <summary>
        /// 选中行背景画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> SelectedRowBackgroundProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(SelectedRowBackground));
        /// <summary>
        /// 选中行的背景颜色
        /// </summary>
        public IBrush? SelectedRowBackground
        {
            get => GetValue(SelectedRowBackgroundProperty);
            set => SetValue(SelectedRowBackgroundProperty, value);
        }

        /// <summary>
        /// 当前编辑行索引的样式属性，默认 <c>-1</c>（无编辑行）。
        /// </summary>
        public static readonly StyledProperty<int> CurrentEditingRowProperty =
           AvaloniaProperty.Register<Tree, int>(nameof(CurrentEditingRow), -1);
        /// <summary>
        /// 不管单选还是多选，当前编辑的行只会有一个。
        /// 当前编辑的行索引
        /// </summary>
        public int CurrentEditingRow
        {
            get => GetValue(CurrentEditingRowProperty);
            set => SetValue(CurrentEditingRowProperty, value);
        }

        // 多选支持
        /// <summary>
        /// 是否多选的样式属性，默认 <c>false</c>（单选）。
        /// </summary>
        public static readonly StyledProperty<bool> IsMultipleProperty =
            AvaloniaProperty.Register<Tree, bool>(nameof(IsMultiple), false);
        /// <summary>
        /// 是否多选，默认单选
        /// </summary>
        public bool IsMultiple
        {
            get => GetValue(IsMultipleProperty);
            set => SetValue(IsMultipleProperty, value);
        }

        /// <summary>
        /// 选中项集合的样式属性。
        /// </summary>
        public static readonly StyledProperty<ObservableCollection<object>?> SelectedItemsProperty =
            AvaloniaProperty.Register<Tree, ObservableCollection<object>?>(nameof(SelectedItems));
        /// <summary>
        /// 选中的行集合，单选时只有一条，多选时多条
        /// </summary>
        public ObservableCollection<object>? SelectedItems
        {
            get => GetValue(SelectedItemsProperty);
            set => SetValue(SelectedItemsProperty, value);
        }

        // 命令和事件
        /// <summary>
        /// 单个节点勾选状态变化命令的样式属性。
        /// </summary>
        public static readonly StyledProperty<ICommand?> ItemCheckStatusChangedCommandProperty =
            AvaloniaProperty.Register<Tree, ICommand?>(nameof(ItemCheckStatusChangedCommand));
        /// <summary>
        /// 行选中状态变化命令
        /// </summary>
        public ICommand? ItemCheckStatusChangedCommand
        {
            get => GetValue(ItemCheckStatusChangedCommandProperty);
            set => SetValue(ItemCheckStatusChangedCommandProperty, value);
        }

        /// <summary>单个节点勾选状态变化事件（普通 CLR 事件，非路由事件）。触发时机：用户点击多选列勾选框、
        /// 单选模式下点击行（此时只以 <c>true</c> 触发）、以及程序化调用 <c>SelectNode</c>/<c>SelectDataItem</c>。
        /// 被选择约束（<see cref="SelectionMode"/> / <see cref="ConstrainedSelectionType"/>）拦截的勾选不会触发本事件
        /// （勾选框路径会把勾选状态回滚为原值，不产生级联）。MVVM 中可用 <see cref="ItemCheckStatusChangedCommand"/> 代替。</summary>
        public event EventHandler<ItemCheckStatusChangedEventArgs>? ItemCheckStatusChanged;
        /// <summary>
        /// 触发 <see cref="ItemCheckStatusChanged"/> 事件。
        /// </summary>
        /// <param name="rowData">勾选状态变化的节点对应的原始数据对象。</param>
        /// <param name="isChecked">本次变化后的勾选状态。</param>
        protected virtual void OnItemCheckStatusChanged(object rowData, bool isChecked)
        {
            ItemCheckStatusChanged?.Invoke(this, new ItemCheckStatusChangedEventArgs(rowData, isChecked));
        }

        // 多选列宽配置
        /// <summary>
        /// 多选列宽度的样式属性，默认 <c>32</c> 像素。
        /// </summary>
        public static readonly StyledProperty<GridLength> SelectionColumnWidthProperty =
            AvaloniaProperty.Register<Tree, GridLength>(nameof(SelectionColumnWidth), new GridLength(32, GridUnitType.Pixel));
        /// <summary>
        /// 多选列宽，默认32像素
        /// </summary>
        public GridLength SelectionColumnWidth
        {
            get => GetValue(SelectionColumnWidthProperty);
            set => SetValue(SelectionColumnWidthProperty, value);
        }

        // 全选命令和事件
        /// <summary>
        /// 全选/取消全选命令的样式属性。
        /// </summary>
        public static readonly StyledProperty<ICommand?> AllItemCheckStatusChangedCommandProperty =
            AvaloniaProperty.Register<Tree, ICommand?>(nameof(AllItemCheckStatusChangedCommand));
        /// <summary>
        /// 全选/取消全选命令
        /// </summary>
        public ICommand? AllItemCheckStatusChangedCommand
        {
            get => GetValue(AllItemCheckStatusChangedCommandProperty);
            set => SetValue(AllItemCheckStatusChangedCommandProperty, value);
        }

        /// <summary>全选/取消全选事件（普通 CLR 事件）。仅在表头全选勾选框切换时触发：<c>IsChecked</c>
        /// 为 <c>true</c> 表示已全选（<c>InternalSelectAll</c>），<c>false</c> 表示已清空全部选择
        /// （<c>ClearAllSelection</c>）；程序化改选择集合不会触发本事件。
        /// MVVM 中可用 <see cref="AllItemCheckStatusChangedCommand"/> 代替。</summary>
        public event EventHandler<AllItemCheckStatusChangedEventArgs>? AllItemCheckStatusChanged;
        /// <summary>
        /// 触发 <see cref="AllItemCheckStatusChanged"/> 事件。
        /// </summary>
        /// <param name="isChecked"><c>true</c> 表示已全选，<c>false</c> 表示已清空全部选择。</param>
        protected virtual void OnAllItemCheckStatusChanged(bool isChecked)
        {
            AllItemCheckStatusChanged?.Invoke(this, new AllItemCheckStatusChangedEventArgs(isChecked));
        }

        #region 排序图标样式

        /// <summary>
        /// 未激活状态排序图标画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> SortIconBrushProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(SortIconBrush));
        /// <summary>
        /// 排序图标颜色（未激活状态）
        /// </summary>
        public IBrush? SortIconBrush
        {
            get => GetValue(SortIconBrushProperty);
            set => SetValue(SortIconBrushProperty, value);
        }

        /// <summary>
        /// 激活状态排序图标画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> ActiveSortIconBrushProperty =
            AvaloniaProperty.Register<Tree, IBrush?>(nameof(ActiveSortIconBrush));
        /// <summary>
        /// 激活状态排序图标颜色，为null时使用HeaderForeground
        /// </summary>
        public IBrush? ActiveSortIconBrush
        {
            get => GetValue(ActiveSortIconBrushProperty);
            set => SetValue(ActiveSortIconBrushProperty, value);
        }

        /// <summary>
        /// 排序图标大小的样式属性，默认 <c>12</c>。
        /// </summary>
        public static readonly StyledProperty<double> SortIconSizeProperty =
            AvaloniaProperty.Register<Tree, double>(nameof(SortIconSize), 12.0);
        /// <summary>
        /// 排序图标大小
        /// </summary>
        public double SortIconSize
        {
            get => GetValue(SortIconSizeProperty);
            set => SetValue(SortIconSizeProperty, value);
        }

        #endregion

        /// <summary>
        /// 是否允许用户拖拽重排列顺序，默认False
        /// </summary>
        public static readonly StyledProperty<bool> CanUserReorderColumnsProperty =
            AvaloniaProperty.Register<Tree, bool>(nameof(CanUserReorderColumns), false);
        /// <summary>
        /// 是否允许用户拖拽重排列顺序，默认 <c>false</c>。
        /// </summary>
        public bool CanUserReorderColumns
        {
            get => GetValue(CanUserReorderColumnsProperty);
            set => SetValue(CanUserReorderColumnsProperty, value);
        }

    }

    /// <summary>
    /// 树形选择模式
    /// </summary>
    public enum TreeSelectionMode
    {
        /// <summary>
        /// 独立选择模式 - 每个节点的选择状态完全独立
        /// </summary>
        Independent,
        
        /// <summary>
        /// 级联选择模式 - 父子节点选择状态相互关联
        /// </summary>
        Cascading,
        
        /// <summary>
        /// 限制选择模式 - 对选择数量或范围有限制
        /// </summary>
        Constrained
    }

    /// <summary>
    /// 限制选择类型（仅在Constrained模式下生效）
    /// </summary>
    public enum ConstrainedSelectionType
    {
        /// <summary>
        /// 限制最大选择数量
        /// </summary>
        MaxCount,
        
        /// <summary>
        /// 只能选择叶子节点
        /// </summary>
        LeafNodesOnly,
        
        /// <summary>
        /// 只能选择特定层级的节点
        /// </summary>
        SpecificLevel
    }

    /// <summary>
    /// 行选中状态变化事件参数
    /// </summary>
    public class ItemCheckStatusChangedEventArgs : EventArgs
    {
        /// <summary>触发勾选变化的那一节点对应的原始数据对象（<c>ItemsSource</c> 中的元素本身，
        /// 不是 <see cref="TreeNode"/> 包装对象）。</summary>
        public object RowData { get; }

        /// <summary>该节点在本次变化后的勾选状态：<c>true</c> = 已选中、<c>false</c> = 已取消选中。
        /// 级联模式下该值为用户操作的目标状态（父/子节点会被同步联动，联动本身不再逐个发事件）。</summary>
        public bool IsChecked { get; }
        /// <summary>
        /// 初始化 <see cref="ItemCheckStatusChangedEventArgs"/> 实例。
        /// </summary>
        /// <param name="rowData">触发勾选变化的节点对应的原始数据对象。</param>
        /// <param name="isChecked">该节点在本次变化后的勾选状态。</param>
        public ItemCheckStatusChangedEventArgs(object rowData, bool isChecked)
        {
            RowData = rowData;
            IsChecked = isChecked;
        }
    }

    /// <summary>
    /// 全选/取消全选事件参数
    /// </summary>
    public class AllItemCheckStatusChangedEventArgs : EventArgs
    {
        /// <summary>本次全选操作后的整体状态：<c>true</c> = 已全选、<c>false</c> = 已清空全部选择。
        /// 该事件只表达"全选/取消全选"这一次操作，不携带具体节点数据。</summary>
        public bool IsChecked { get; }
        /// <summary>
        /// 初始化 <see cref="AllItemCheckStatusChangedEventArgs"/> 实例。
        /// </summary>
        /// <param name="isChecked">本次全选操作后的整体状态。</param>
        public AllItemCheckStatusChangedEventArgs(bool isChecked)
        {
            IsChecked = isChecked;
        }
    }
}
