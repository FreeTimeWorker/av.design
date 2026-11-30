using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Av.Columns
{
    /// <summary>
    /// 可选择列：在行首放一个复选框，多选场景使用（通常配合 <c>AvDataGrid</c> 的多选）。
    /// </summary>
    /// <remarks>默认居中呈现，且 <see cref="CanUserReorder"/> 固定为 <c>false</c>（选择列不参与拖拽重排）。</remarks>
    public class SelectionColumn : BaseColumn
    {
        /// <summary>行对象上表示选中状态的绑定路径。默认 <c>"IsSelected"</c>。</summary>
        public string? BindingPath { get; set; } = "IsSelected";

        /// <summary>单元格内容的水平对齐。固定默认居中对齐。</summary>
        public new Avalonia.Layout.HorizontalAlignment HorizontalAlignment { get; set; } = Avalonia.Layout.HorizontalAlignment.Center;

        /// <summary>是否允许用户拖拽重排此列。选择列固定为 <c>false</c>。</summary>
        public override bool CanUserReorder { get; set; } = false;
    }
}
