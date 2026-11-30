using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Metadata;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Av.Columns
{
    /// <summary>
    /// 数据列：按 <see cref="Binding"/> 绑定行对象的某个属性。
    /// </summary>
    /// <example>
    /// <code>
    /// &lt;av:Column Header="姓名" Binding="Name" Width="160" /&gt;
    /// &lt;av:Column Header="状态" Binding="Status" IsSortable="True" SortCommand="{Binding SortCommand}"&gt;
    ///     &lt;av:ColumnHeaderExtend Position="Right"&gt;&lt;av:AvButton Content="筛选" Size="XS" /&gt;&lt;/av:ColumnHeaderExtend&gt;
    /// &lt;/av:Column&gt;
    /// </code>
    /// </example>
    public class Column : BaseColumn
    {
        /// <summary>行对象上的绑定路径（如 <c>Name</c>、<c>Detail.City</c>）。</summary>
        public string? Binding{ get; set; }
    }
}
