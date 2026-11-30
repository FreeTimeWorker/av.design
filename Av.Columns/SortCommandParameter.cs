using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Av.Columns
{
    /// <summary>
    /// 排序命令的参数：点击列头触发 <see cref="BaseColumn.SortCommand"/> 时传入，
    /// 携带被点击的列与请求的排序方向，由使用方的命令实现真正的排序。
    /// </summary>
    public class SortCommandParameter
    {
        /// <summary>被点击的列。</summary>
        public BaseColumn Column { get; set; } = default!;

        /// <summary>本次点击请求的排序方向（组件已按点击次数在升/降序间切换）。</summary>
        public SortDirection Direction { get; set; }
    }
}
