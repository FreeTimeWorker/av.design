using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Av.Columns
{
    /// <summary>
    /// 列系统基类：<c>Av.DataGrid</c> 与 <c>Av.Tree</c> 的列定义都派生自它。
    /// 具体列类型为 <see cref="Column"/>（数据列）与 <see cref="SelectionColumn"/>（复选框选择列）。
    /// </summary>
    /// <remarks>
    /// 排序是"组件只提供 UI"的设计：<see cref="IsSortable"/> / <see cref="SortDirection"/> / <see cref="SortCommand"/>
    /// 由列自身承载状态与命令，**实际排序逻辑由使用方在命令里完成**（组件不会自动排序数据源）。
    /// </remarks>
    public abstract class BaseColumn
    {
        /// <summary>列头文本。</summary>
        public string? Header { get; set; }

        /// <summary>该列是否只读（编辑态下仍用 <see cref="ReadOnlyTemplate"/> 呈现）。</summary>
        public bool IsReadOnly { get; set; }

        /// <summary>非编辑态单元格模板。为 <c>null</c> 时由宿主按列类型给出默认呈现。</summary>
        public IDataTemplate? ReadOnlyTemplate { get; set; }

        /// <summary>编辑态单元格模板。为 <c>null</c> 时由宿主按列类型给出默认编辑器。</summary>
        public IDataTemplate? EditTemplate { get; set; }

        /// <summary>列宽。默认 <c>1*</c>（等分剩余宽度）；拖动调整后以 <see cref="ActualWidth"/> 为准。</summary>
        public GridLength? Width { get; set; } = new GridLength(1,GridUnitType.Star);

        /// <summary>
        /// 最小宽度，用于拖动限制
        /// </summary>
        public double? MinWidth { get; set; }

        /// <summary>单元格内容的水平对齐。默认左对齐。</summary>
        public Avalonia.Layout.HorizontalAlignment HorizontalAlignment { get; set; } = Avalonia.Layout.HorizontalAlignment.Left;

        /// <summary>单元格内容的垂直对齐。默认垂直居中。</summary>
        public Avalonia.Layout.VerticalAlignment VerticalAlignment { get; set; } = Avalonia.Layout.VerticalAlignment.Center;

        /// <summary>取当前生效的编辑态模板（虚方法，子类可覆盖以按数据/状态动态给出模板）。</summary>
        public virtual IDataTemplate? GetEditTemplate() => EditTemplate;

        /// <summary>取当前生效的非编辑态模板（虚方法，子类可覆盖）。</summary>
        public virtual IDataTemplate? GetReadOnlyTemplate() => ReadOnlyTemplate;


        /// <summary>
        /// 是否支持排序
        /// </summary>
        public bool IsSortable { get; set; } = false;

        /// <summary>
        /// 当前排序方向
        /// </summary>
        public SortDirection? SortDirection { get; set; } = null;

        /// <summary>
        /// 排序命令（可选，外部可绑定）
        /// </summary>
        public ICommand? SortCommand { get; set; }

        /// <summary>列头扩展内容集合（8 个位置各可放内容，见 <see cref="ColumnHeaderExtendPosition"/>）。
        /// 标了 <see cref="ContentAttribute"/>，故在 XAML 中可直接作为该列的子元素书写。</summary>
        [Content]
        public ObservableCollection<ColumnHeaderExtend> Extends { get; } = new();

        /// <summary>拖动后的实际宽度，优先于 <see cref="Width"/>。</summary>
        public double? ActualWidth { get; set; }

        /// <summary>
        /// 列显示索引，用于排序。默认 -1 表示按 Columns 集合顺序。
        /// </summary>
        public int DisplayIndex { get; set; } = -1;

        /// <summary>
        /// 是否允许用户拖拽重排此列。默认 true，子类可覆盖。
        /// </summary>
        public virtual bool CanUserReorder { get; set; } = true;
    }

    /// <summary>排序方向。</summary>
    public enum SortDirection
    {
        /// <summary>升序。</summary>
        Ascending,

        /// <summary>降序。</summary>
        Descending
    }
}
