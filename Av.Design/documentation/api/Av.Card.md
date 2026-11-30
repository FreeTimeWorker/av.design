# Av.Card

## `Av.Card.Controls.AvCard`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvCard 折叠动画（文档 §8.3）：PART_Content 的 Height + Padding 双属性过渡。 

终态管理：Avalonia 12.0.5 的 AnimationInstance.ApplyFinalFill 在动画完成后以 

本地值

 （SetValue）写入末帧值，会遮蔽样式——因此折叠方向保留该本地值（Height=0 / Padding=0 持久化折叠态）， 展开方向在动画完成后 ClearValue 清除本地值，交还 :size-* 样式驱动（Auto / 令牌内边距）。 折叠动画起点（折叠前的高度/内边距）在伪类更新前采样（CaptureCollapseOrigin）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Header` | `object` | get; set | 卡片头部内容。可为任意对象（字符串/控件/数据对象），非空时由 PART_HeaderPresenter 呈现。默认 null。影响 :has-header / :has-chrome 伪类。 |
| `HeaderTemplate` | `IDataTemplate` | get; set | 头部数据模板。Header 为数据对象时用于呈现；null 时按默认规则呈现 Header。默认 null。 |
| `Footer` | `object` | get; set | 卡片底部内容，位于上分隔线之下，可放操作按钮/说明文字。默认 null。影响 :has-footer 伪类。 |
| `FooterTemplate` | `IDataTemplate` | get; set | 底部数据模板。默认 null。 |
| `Extra` | `object` | get; set | 右上角操作区内容（如「编辑/更多」按钮组）。位于头部行最右侧，不属于折叠点击区（§8.1）。默认 null。影响 :has-extra / :has-chrome 伪类。 |
| `ExtraTemplate` | `IDataTemplate` | get; set | 操作区数据模板。默认 null。 |
| `IsCollapsible` | `bool` | get; set | 头部是否可折叠。true 时显示折叠箭头、头部可点击/可聚焦（键盘 Enter/Space 切换）；false 时头部不聚焦、点击无效。默认 false。影响 :collapsible / :has-chrome 伪类与头部焦点链（§9）。 |
| `IsCollapsed` | `bool` | get; set | 受控折叠状态（TwoWay 可绑定）。仅在 IsCollapsible = true 时生效（§8.2 边界）；值变化（任何来源）同步触发 Collapsed / Expanded 事件与 :collapsed 伪类。默认 false。 |
| `IsBordered` | `bool` | get; set | 是否显示 1px 描边（Av.Brush.Card.Border + Av.Thickness.Card.Border）。仅影响描边，不影响背景与阴影。默认 true。影响 :bordered / :borderless 伪类。 |
| `Hoverable` | `bool` | get; set | 是否开启悬停阴影抬升。true 时 :pointerover 状态下切换 Av.BoxShadows.Card.Hover（更高层级阴影）。默认 false。影响 :hoverable 伪类。 |
| `Size` | `CardSize` | get; set | 尺寸档位：XS / SM / MD / LG，联动内边距、头部字号与圆角（文档 §11 规格表）。默认 CardSize.MD。影响 :size-* 四档伪类。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Collapsed` | `EventHandler<RoutedEventArgs>` | 卡片进入折叠态后触发（IsCollapsed 由 false → true，且 IsCollapsible = true）。Bubble。 |
| `Expanded` | `EventHandler<RoutedEventArgs>` | 卡片进入展开态后触发（IsCollapsed 由 true → false）。Bubble。 |

**依赖属性字段**（11 个，均与同名属性一一对应）：`HeaderProperty`、`HeaderTemplateProperty`、`FooterProperty`、`FooterTemplateProperty`、`ExtraProperty`、`ExtraTemplateProperty`、`IsCollapsibleProperty`、`IsCollapsedProperty`、`IsBorderedProperty`、`HoverableProperty`、`SizeProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `CollapsedEvent` | `RoutedEvent<RoutedEventArgs>` | 卡片进入折叠态后触发（IsCollapsed 由 false → true，且 IsCollapsible = true）。Bubble。 |
| `ExpandedEvent` | `RoutedEvent<RoutedEventArgs>` | 卡片进入展开态后触发（IsCollapsed 由 true → false）。Bubble。 |


## `Av.Card.Controls.CardParts`

> 类 · 静态类

AvCard 模板部件常量（文档 §6.3，10 个 PART）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 模板根（Border）：圆角 / 背景 / 描边 / 阴影 / 裁切。 |
| `Header` | `string` | 头部行容器（Border）：下分隔线、可聚焦/点击。 |
| `CollapseIcon` | `string` | 折叠箭头（Path）：:collapsible 显示；展开/折叠切换 Data（▾/▴，NavMenu 同款零偏移方案）。 |
| `HeaderPresenter` | `string` | 头部内容（ContentPresenter）：Header / HeaderTemplate。 |
| `Extra` | `string` | 右上角操作区（ContentPresenter）：Extra / ExtraTemplate。 |
| `FocusRing` | `string` | 头部键盘焦点环（Border）：:collapsible:focus-visible 显示。 |
| `Content` | `string` | 主体容器（Border）：折叠高度动画目标。 |
| `ContentPresenter` | `string` | 主体内容（ContentPresenter）：Content / ContentTemplate。 |
| `Footer` | `string` | 底部容器（Border）：上分隔线。 |
| `FooterPresenter` | `string` | 底部内容（ContentPresenter）：Footer / FooterTemplate。 |
| `HeaderClickArea` | `string` | 折叠点击区（Border，透明命中层，覆盖头部行 Col 0 + Col 1）。 注：为 §8.1「点击处理器挂载在包裹 Col 0 + Col 1 的组合容器上」的实现需要而补充的内部部件， 不在文档 §6.3 的 10 个 PART 清单内（参照 Av.Steps 对内部部件的先例处理）。 |


## `Av.Card.Enums.CardSize`

> 枚举

卡片尺寸档位（文档 §3.1 / §11）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 极小：内边距 8，头部字号 12，圆角 4 |
| `SM` | 1 | 小：内边距 12，头部字号 14，圆角 6 |
| `MD` | 2 | 中（默认）：内边距 16，头部字号 16，圆角 8 |
| `LG` | 3 | 大：内边距 20，头部字号 18，圆角 12 |


