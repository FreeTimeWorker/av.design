using Avalonia.Controls;
using Avalonia.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Av.Columns
{
    /// <summary>列头扩展内容的放置位置（四边 + 四角，共 8 个槽位）。</summary>
    public enum ColumnHeaderExtendPosition
    {
        /// <summary>左侧。</summary>
        Left,

        /// <summary>右侧（默认，常用于筛选/菜单按钮）。</summary>
        Right,

        /// <summary>上方。</summary>
        Top,

        /// <summary>下方。</summary>
        Bottom,

        /// <summary>左上角。</summary>
        LeftTop,

        /// <summary>右上角。</summary>
        RightTop,

        /// <summary>左下角。</summary>
        LeftBottom,

        /// <summary>右下角。</summary>
        RightBottom
    }

    /// <summary>
    /// 列头扩展内容：在列头的指定槽位放任意控件（筛选入口、菜单按钮、排序自定义图标等）。
    /// 通过 <see cref="BaseColumn.Extends"/> 集合挂到列上。
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;av:Column Header="金额" Binding="Amount"&gt;
    ///     &lt;av:ColumnHeaderExtend Position="Right"&gt;
    ///         &lt;av:AvButton Content="筛选" Size="XS" Variant="Text" /&gt;
    ///     &lt;/av:ColumnHeaderExtend&gt;
    /// &lt;/av:Column&gt;
    /// </code>
    /// </example>
    public class ColumnHeaderExtend
    {
        /// <summary>放置的内容控件（标 <see cref="ContentAttribute"/>，XAML 中可直接作为子元素书写）。</summary>
        [Content]
        public Control? Content { get; set; }

        /// <summary>放置槽位。默认 <see cref="ColumnHeaderExtendPosition.Right"/>。</summary>
        public ColumnHeaderExtendPosition Position { get; set; } = ColumnHeaderExtendPosition.Right;
    }
}
