# Av.Pagination

## `Av.Pagination.Controls.AvPagination`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvPagination：分页控件（文档 Document/Av.Pagination.md）。 

纯展示型：只持 

AvPagination.TotalCount

 / 

AvPagination.PageSize

 / 

AvPagination.PageIndex

， 不持有数据、不理解查询——数据怎么来由使用方决定（本地切片见 §12.1，服务端查询见 §12.2）。

与 DataGrid 解耦（§13）：分页可复用于 Tree / Card 列表 / SelectTable 服务端分页。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `TotalCount` | `int` | get; set |  |
| `PageSize` | `int` | get; set |  |
| `PageIndex` | `int` | get; set |  |
| `MaxVisiblePages` | `int` | get; set |  |
| `PageSizeOptions` | `IList<int>` | get; set |  |
| `ShowTotal` | `bool` | get; set |  |
| `ShowSizeChanger` | `bool` | get; set |  |
| `ShowQuickJumper` | `bool` | get; set |  |
| `IsDisabled` | `bool` | get; set |  |
| `Size` | `PaginationSize` | get; set |  |
| `PageChangedCommand` | `ICommand` | get; set |  |
| `PageCount` | `int` | get; set | 总页数（AvPagination.TotalCount = 0 时为 0）。 |
| `HasPrevPage` | `bool` | get; set | 是否还有上一页（AvPagination.PageIndex > 1）。 |
| `HasNextPage` | `bool` | get; set | 是否还有下一页（AvPagination.PageIndex < AvPagination.PageCount）。 |
| `VisiblePages` | `IReadOnlyList<PaginationEntry>` | get; set | 当前页号窗口（文档 §4.2 算法结果）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `PageChanged` | `EventHandler<PaginationChangedEventArgs>` | 分页变化（便捷事件，等价订阅 AvPagination.PageChangedEvent）。 |

**依赖属性字段**（11 个，均与同名属性一一对应）：`TotalCountProperty`、`PageSizeProperty`、`PageIndexProperty`、`MaxVisiblePagesProperty`、`PageSizeOptionsProperty`、`ShowTotalProperty`、`ShowSizeChangerProperty`、`ShowQuickJumperProperty`、`IsDisabledProperty`、`SizeProperty`、`PageChangedCommandProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `PageChangedEvent` | `RoutedEvent<PaginationChangedEventArgs>` | 分页变化路由事件（冒泡）。只在页码/每页条数真实变化时触发。 |


## `Av.Pagination.Controls.PaginationParts`

> 类 · 静态类

AvPagination 模板 PART 常量（文档 §7.4）。 页号与省略号**不**逐个声明 PART：由代码生成到 PaginationParts.Pages 宿主（复用池 + 宿主委托点击）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 根容器（StackPanel，水平居中排布）。 |
| `Total` | `string` | "共 N 条"文本（ShowTotal）。 |
| `SizeChanger` | `string` | 每页条数区容器（ShowSizeChanger）。 |
| `PageSizeBox` | `string` | 每页条数下拉（Av.Select）。 |
| `Prev` | `string` | 上一页按钮。 |
| `Next` | `string` | 下一页按钮。 |
| `Pages` | `string` | 页号宿主（代码生成页号按钮 / 省略号）。 |
| `QuickJumper` | `string` | 快速跳页区容器（ShowQuickJumper）。 |
| `JumpBox` | `string` | 跳页输入框（AvTextBox）。 |


## `Av.Pagination.Enums.PaginationChangeReason`

> 枚举

分页变化来源（文档 §3.2）：消费者可据此区分"翻页"与"改每页条数"， 减少事件分支（对照 Ant 的 onChange / onShowSizeChange 双事件）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Page` | 0 | 点击页号按钮。 |
| `Prev` | 1 | 点击上一页。 |
| `Next` | 2 | 点击下一页。 |
| `Jump` | 3 | 快速跳页输入提交。 |
| `PageSize` | 4 | 切换每页条数（可能同时改变页码）。 |


## `Av.Pagination.Enums.PaginationEntryKind`

> 枚举

页号窗口条目类型（文档 §3.3）：页号按钮 或 省略号。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Page` | 0 | 可点击页号（PaginationEntry.PageIndex 有效）。 |
| `Ellipsis` | 1 | 省略号（不可点击，仅视觉折叠）。 |


## `Av.Pagination.Enums.PaginationSize`

> 枚举

分页尺寸档位（文档 §3.1）：联动页号按钮边长与字号令牌 （`Av.Double.Pagination.Item.Size(SM|LG)` / `Av.Double.Pagination.Item.FontSize(SM|LG)`）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 紧凑（工具栏/嵌入式，24px）。 |
| `MD` | 1 | 默认（32px）。 |
| `LG` | 2 | 宽松（触屏/移动，40px）。 |


## `Av.Pagination.Events.PaginationChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

分页变化事件参数（文档 §5.2）：一次变化只发一个事件， PaginationChangedEventArgs.Reason 区分来源（翻页 / 改每页条数 / 跳页）。 

派生自 

Avalonia.Interactivity.RoutedEventArgs

 以承载 

`RoutedEvent<T>`

；同时可直接作命令参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldPageIndex` | `int` | get | 变化前页码（1 基）。 |
| `NewPageIndex` | `int` | get | 变化后页码（1 基，已钳制在有效范围内）。 |
| `OldPageSize` | `int` | get | 变化前每页条数。 |
| `NewPageSize` | `int` | get | 变化后每页条数。 |
| `Reason` | `PaginationChangeReason` | get | 触发来源。 |
| `PageIndexChanged` | `bool` | get | 页码是否发生变化。 |
| `PageSizeChanged` | `bool` | get | 每页条数是否发生变化。 |


## `Av.Pagination.Models.PaginationEntry`

> 结构

页号窗口条目（文档 §4.2）：PaginationEntry.Kind = Page 时 PaginationEntry.PageIndex 有效。 由 `AvPagination.VisiblePages` 暴露，模板/代码按此生成页号按钮与省略号。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Kind` | `PaginationEntryKind` | get; set | 条目类型（页号 / 省略号）。 |
| `PageIndex` | `int` | get; set | 页码（1 基）；省略号条目为 0。 |
| `Ellipsis` | `PaginationEntry` | get | 省略号条目。 |
| `IsEllipsis` | `bool` | get | 是否为省略号。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Page(int pageIndex)` | `PaginationEntry` | 可点击页号条目。 |


