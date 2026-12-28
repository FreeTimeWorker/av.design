using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Av.Columns;
using System.Collections;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
        /// <summary>
        /// 圆角属性
        /// </summary>
        public static new readonly StyledProperty<CornerRadius> CornerRadiusProperty =
            AvaloniaProperty.Register<DataGrid, CornerRadius>(nameof(CornerRadius), new CornerRadius(4));

        /// <summary>
        /// 控件圆角，默认 <c>4</c>。
        /// </summary>
        public new CornerRadius CornerRadius
        {
            get => GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        /// <summary>
        /// 数据源
        /// </summary>
        public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
            Avalonia.AvaloniaProperty.Register<DataGrid, IEnumerable?>(nameof(ItemsSource));

        /// <summary>
        /// 数据源集合。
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
    AvaloniaProperty.Register<DataGrid, ObservableCollection<BaseColumn>?>(nameof(Columns));

        /// <summary>
        /// 列集合，定义表格各列的绑定与显示方式。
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
            Avalonia.AvaloniaProperty.Register<DataGrid, bool>(nameof(Editable), true);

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
        /// 只读单元格文本是否可选中复制（默认 true）。开启时默认只读单元格改用 <c>SelectableTextBlock</c>：
        /// 可拖选、可 Ctrl+C 复制；带 <c>ReadOnlyTemplate</c> 的列，模板里的纯文本 <c>TextBlock</c> 也会被
        /// 自动升级为 <c>SelectableTextBlock</c>（见 <c>UpgradeReadOnlyTextSelection</c>）。
        /// 关闭后只读文本一律退回普通 <c>TextBlock</c>（无可选能力）。
        /// </summary>
        public static readonly StyledProperty<bool> IsTextSelectableProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(IsTextSelectable), true);

        /// <summary>
        /// 只读单元格文本是否可选中复制，默认 <c>true</c>。
        /// </summary>
        public bool IsTextSelectable
        {
            get => GetValue(IsTextSelectableProperty);
            set => SetValue(IsTextSelectableProperty, value);
        }

        /// <summary>
        /// 行点击命令
        /// </summary>
        public static readonly StyledProperty<ICommand?> RowClickCommandProperty =
            AvaloniaProperty.Register<DataGrid, ICommand?>(nameof(RowClickCommand));

        /// <summary>
        /// 行点击命令。
        /// </summary>
        public ICommand? RowClickCommand
        {
            get => GetValue(RowClickCommandProperty);
            set => SetValue(RowClickCommandProperty, value);
        }

        #region 表头样式
        /// <summary>
        /// 表头文字字号的样式属性。
        /// </summary>
        public static readonly StyledProperty<double?> HeaderFontSizeProperty =
            AvaloniaProperty.Register<DataGrid, double?>(nameof(HeaderFontSize));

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

            // 3. 如果都没有，返回主题系统默认值
            // 这个值会被DataGrid.Base.axaml中的样式覆盖
            return 14.0;
        }

        /// <summary>
        /// 表头文字字体的样式属性。
        /// </summary>
        public static readonly StyledProperty<FontFamily?> HeaderFontFamilyProperty =
            AvaloniaProperty.Register<DataGrid, FontFamily?>(nameof(HeaderFontFamily));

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
            AvaloniaProperty.Register<DataGrid, FontWeight?>(nameof(HeaderFontWeight));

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
            AvaloniaProperty.Register<DataGrid, FontStyle?>(nameof(HeaderFontStyle));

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
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(HeaderForeground));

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
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(HeaderBackground));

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
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(HeaderBorderBrush));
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
            AvaloniaProperty.Register<DataGrid, HorizontalAlignment>(nameof(HeaderHorizontalAlignment), HorizontalAlignment.Center);

        /// <summary>表头单元格内容的水平对齐方式。默认 <c>Center</c>（表头文字居中，区别于表体）。</summary>
        public HorizontalAlignment HeaderHorizontalAlignment
        {
            get => GetValue(HeaderHorizontalAlignmentProperty);
            set => SetValue(HeaderHorizontalAlignmentProperty, value);
        }

        /// <summary>
        /// 表头内容垂直对齐方式的样式属性。
        /// </summary>
        public static readonly StyledProperty<VerticalAlignment> HeaderVerticalAlignmentProperty =
            AvaloniaProperty.Register<DataGrid, VerticalAlignment>(nameof(HeaderVerticalAlignment), VerticalAlignment.Center);

        /// <summary>表头单元格内容的垂直对齐方式。默认 <c>Center</c>。</summary>
        public VerticalAlignment HeaderVerticalAlignment
        {
            get => GetValue(HeaderVerticalAlignmentProperty);
            set => SetValue(HeaderVerticalAlignmentProperty, value);
        }
        /// <summary>
        /// 表头行高的样式属性，默认 <c>40</c> 像素。
        /// </summary>
        public static readonly StyledProperty<GridLength> HeaderRowHeightProperty =
            AvaloniaProperty.Register<DataGrid, GridLength>(nameof(HeaderRowHeight), new GridLength(40, GridUnitType.Pixel));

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
            AvaloniaProperty.Register<DataGrid, double?>(nameof(BodyFontSize));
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
            AvaloniaProperty.Register<DataGrid, FontFamily?>(nameof(BodyFontFamily));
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
            AvaloniaProperty.Register<DataGrid, FontWeight?>(nameof(BodyFontWeight));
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
            AvaloniaProperty.Register<DataGrid, FontStyle?>(nameof(BodyFontStyle));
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
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(BodyForeground));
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
        /// 表体区背景画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> BodyBackgroundProperty =
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(BodyBackground));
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
        /// 表体单元格边框画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> CellBorderBrushProperty =
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(CellBorderBrush));

        /// <summary>表体单元格边框画刷。默认 <c>null</c>（未显式设置），此时回退控件自身的 <c>BorderBrush</c>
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
            AvaloniaProperty.Register<DataGrid, GridLength>(nameof(BodyRowHeight), new GridLength(36, GridUnitType.Pixel));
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
        /// 选中行背景画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> SelectedRowBackgroundProperty =
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(SelectedRowBackground));
        /// <summary>
        /// 选中行的背景颜色
        /// </summary>
        public IBrush? SelectedRowBackground
        {
            get => GetValue(SelectedRowBackgroundProperty);
            set => SetValue(SelectedRowBackgroundProperty, value);
        }

        /// <summary>
        /// 当前编辑行索引的样式属性，默认 <c>-1</c>。
        /// </summary>
        public static readonly StyledProperty<int> CurrentEditingRowProperty =
           AvaloniaProperty.Register<DataGrid, int>(nameof(CurrentEditingRow), -1);
        /// <summary>
        /// 不管单选还是多选，当前编辑的行只会有一个。
        /// 当前编辑的行索引
        /// </summary>
        public int CurrentEditingRow
        {
            get => GetValue(CurrentEditingRowProperty);
            set => SetValue(CurrentEditingRowProperty, value);
        }

        /// <summary>
        /// 是否多选的样式属性，默认 <c>false</c>（单选）。
        /// </summary>
        public static readonly StyledProperty<bool> IsMultipleProperty =
            AvaloniaProperty.Register<DataGrid, bool>(nameof(IsMultiple), false);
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
            AvaloniaProperty.Register<DataGrid, ObservableCollection<object>?>(nameof(SelectedItems));
        /// <summary>
        /// 选中的行集合，单选时只有一条，多选时多条
        /// </summary>
        public ObservableCollection<object>? SelectedItems
        {
            get => GetValue(SelectedItemsProperty);
            set => SetValue(SelectedItemsProperty, value);
        }

        /// <summary>
        /// 单行勾选状态变化命令的样式属性。
        /// </summary>
        public static readonly StyledProperty<ICommand?> ItemCheckStatusChangedCommandProperty =
            AvaloniaProperty.Register<DataGrid, ICommand?>(nameof(ItemCheckStatusChangedCommand));
        /// <summary>
        /// 行选中状态变化命令
        /// </summary>
        public ICommand? ItemCheckStatusChangedCommand
        {
            get => GetValue(ItemCheckStatusChangedCommandProperty);
            set => SetValue(ItemCheckStatusChangedCommandProperty, value);
        }

        /// <summary>单行勾选状态变化事件（普通 CLR 事件，非路由事件）。触发时机：用户点击多选列勾选框、
        /// 单选模式下点击任意单元格选中行（此时只以 <c>true</c> 触发）。程序化批量刷新勾选框
        /// （全选/取消全选、脏行镜像同步）期间被抑制，不会逐行回弹；<see cref="SelectedItems"/> 与数据项
        /// <c>IsSelected</c> 属性已同步完成后再触发。MVVM 中可用 <see cref="ItemCheckStatusChangedCommand"/> 代替。</summary>
        public event EventHandler<ItemCheckStatusChangedEventArgs>? ItemCheckStatusChanged;
        /// <summary>
        /// 触发 <see cref="ItemCheckStatusChanged"/> 事件。
        /// </summary>
        /// <param name="rowData">勾选状态变化的行对应的原始数据对象。</param>
        /// <param name="isChecked">本次变化后的勾选状态。</param>
        protected virtual void OnItemCheckStatusChanged(object rowData, bool isChecked)
        {
            ItemCheckStatusChanged?.Invoke(this, new ItemCheckStatusChangedEventArgs(rowData, isChecked));
        }

        /// <summary>
        /// 多选列宽度的样式属性，默认 <c>40</c> 像素。
        /// </summary>
        public static readonly StyledProperty<GridLength> SelectionColumnWidthProperty =
            AvaloniaProperty.Register<DataGrid, GridLength>(nameof(SelectionColumnWidth), new GridLength(40, GridUnitType.Pixel));
        /// <summary>
        /// 多选列宽，默认40像素
        /// </summary>
        public GridLength SelectionColumnWidth
        {
            get => GetValue(SelectionColumnWidthProperty);
            set => SetValue(SelectionColumnWidthProperty, value);
        }

        /// <summary>
        /// 全选/取消全选命令的样式属性。
        /// </summary>
        public static readonly StyledProperty<ICommand?> AllItemCheckStatusChangedCommandProperty =
            AvaloniaProperty.Register<DataGrid, ICommand?>(nameof(AllItemCheckStatusChangedCommand));
        /// <summary>
        /// 全选/取消全选命令
        /// </summary>
        public ICommand? AllItemCheckStatusChangedCommand
        {
            get => GetValue(AllItemCheckStatusChangedCommandProperty);
            set => SetValue(AllItemCheckStatusChangedCommandProperty, value);
        }

        /// <summary>全选/取消全选事件（普通 CLR 事件）。触发时机：表头全选勾选框切换、或程序化调用
        /// <c>SetAllChecked(bool)</c>；<c>IsChecked</c> 为 <c>true</c> 表示已全选、<c>false</c> 表示已全部取消。
        /// MVVM 中可用 <see cref="AllItemCheckStatusChangedCommand"/> 代替。</summary>
        public event EventHandler<AllItemCheckStatusChangedEventArgs>? AllItemCheckStatusChanged;

        /// <summary>滚动中继事件参数（绝对量：OffsetY/ViewportHeight/ExtentHeight）。
        /// Avalonia ScrollChangedEventArgs 只携带增量，触底检测需要绝对量，故由 DataGrid 从内部 ScrollViewer 现取。</summary>
        public sealed class DataGridScrollChangedEventArgs : EventArgs
        {
            /// <summary>
            /// 初始化 <see cref="DataGridScrollChangedEventArgs"/> 实例。
            /// </summary>
            /// <param name="offsetY">垂直滚动偏移（像素）。</param>
            /// <param name="viewportHeight">可视区高度（像素）。</param>
            /// <param name="extentHeight">内容总高度（像素）。</param>
            public DataGridScrollChangedEventArgs(double offsetY, double viewportHeight, double extentHeight)
            {
                OffsetY = offsetY;
                ViewportHeight = viewportHeight;
                ExtentHeight = extentHeight;
            }

            /// <summary>内部 ScrollViewer 当前的垂直滚动偏移（像素）。</summary>
            public double OffsetY { get; }

            /// <summary>内部 ScrollViewer 的可视区高度（像素）。与 <see cref="OffsetY"/>、<see cref="ExtentHeight"/>
            /// 配合即可判断触底：<c>OffsetY + ViewportHeight &gt;= ExtentHeight</c>。布局尚未完成时可能为 0。</summary>
            public double ViewportHeight { get; }

            /// <summary>内部 ScrollViewer 的内容总高度（像素，含全部行）。</summary>
            public double ExtentHeight { get; }
        }

        /// <summary>滚动中继（内部 ScrollViewer 滚动转发，供 SelectTable 服务端滚动触底加载等外部消费）。</summary>
        public event EventHandler<DataGridScrollChangedEventArgs>? ScrollChanged;
        /// <summary>
        /// 触发 <see cref="AllItemCheckStatusChanged"/> 事件。
        /// </summary>
        /// <param name="isChecked"><c>true</c> 表示已全选，<c>false</c> 表示已全部取消。</param>
        protected virtual void OnAllItemCheckStatusChanged(bool isChecked)
        {
            AllItemCheckStatusChanged?.Invoke(this, new AllItemCheckStatusChangedEventArgs(isChecked));
        }

        #region 排序图标样式

        /// <summary>
        /// 未激活状态排序图标画刷的样式属性。
        /// </summary>
        public static readonly StyledProperty<IBrush?> SortIconBrushProperty =
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(SortIconBrush));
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
            AvaloniaProperty.Register<DataGrid, IBrush?>(nameof(ActiveSortIconBrush));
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
            AvaloniaProperty.Register<DataGrid, double>(nameof(SortIconSize), 12.0);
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
            AvaloniaProperty.Register<DataGrid, bool>(nameof(CanUserReorderColumns), false);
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
    /// 行选中状态变化事件参数
    /// </summary>
    public class ItemCheckStatusChangedEventArgs : EventArgs
    {
        /// <summary>触发勾选变化的那一行对应的原始数据对象（<c>ItemsSource</c> 中的元素本身，
        /// 不是行控件或包装类型）。</summary>
        public object RowData { get; }

        /// <summary>该行在本次变化后的勾选状态：<c>true</c> = 已选中（已加入 <c>SelectedItems</c>）、
        /// <c>false</c> = 已取消选中。</summary>
        public bool IsChecked { get; }
        /// <summary>
        /// 初始化 <see cref="ItemCheckStatusChangedEventArgs"/> 实例。
        /// </summary>
        /// <param name="rowData">触发勾选变化的行对应的原始数据对象。</param>
        /// <param name="isChecked">该行在本次变化后的勾选状态。</param>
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
        /// <summary>本次全选操作后的整体状态：<c>true</c> = 已全选、<c>false</c> = 已全部取消。
        /// 该事件只表达"全选/取消全选"这一次操作，不携带具体行数据。</summary>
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
