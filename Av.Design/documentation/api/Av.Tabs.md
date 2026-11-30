# Av.Tabs

## `Av.Tabs.Controls.AvTabItem`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvTabItem：标签项容器，继承自 Avalonia.Controls.ContentControl，命名空间 Av.Tabs.Controls。 

承载单个标签的 

AvTabItem.Header

（标签头）、

Avalonia.Controls.ContentControl.Content

（标签内容，由 AvTabs 的 

`PART_Content`

 呈现）、可选 

AvTabItem.Icon

，以及 

AvTabItem.IsClosable

 / 

AvTabItem.IsDisabled

 / 

AvTabItem.IsSelected

 状态。可被 

AvTabs

 自动生成，也可在 XAML 中直接声明。

未定义独立路由事件；交互事件（选中、关闭）统一由 

AvTabs

 抛出（Av.Tabs.md §4）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Header` | `object` | get; set |  |
| `Icon` | `object` | get; set |  |
| `IsClosable` | `bool` | get; set |  |
| `IsDisabled` | `bool` | get; set |  |
| `IsSelected` | `bool` | get |  |

**依赖属性字段**（5 个，均与同名属性一一对应）：`HeaderProperty`、`IconProperty`、`IsClosableProperty`、`IsDisabledProperty`、`IsSelectedProperty`


## `Av.Tabs.Controls.AvTabs`

> 类 · 继承自 `Avalonia.Controls.ItemsControl`

AvTabs 项容器生成与 ItemsSource 映射（Av.Tabs.md §13.1）。 注：Avalonia 12 将容器生成 API 重构为 NeedsContainerOverride / CreateContainerForItemOverride / PrepareContainerForItemOverride(Control, object, int) / ClearContainerForItemOverride(Control)。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `HeaderPath` | `string` | get; set |  |
| `SelectedIndex` | `int` | get; set |  |
| `SelectedItem` | `object` | get; set |  |
| `Position` | `TabsPosition` | get; set |  |
| `Variant` | `TabsVariant` | get; set |  |
| `Closable` | `bool` | get; set |  |
| `AddButton` | `bool` | get; set |  |
| `LazyLoad` | `bool` | get; set |  |
| `IsScrollable` | `bool` | get; set |  |
| `Size` | `TabsSize` | get; set |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionChanged` | `EventHandler<SelectionChangedEventArgs>` | 选中项变化事件。 |
| `TabClosed` | `EventHandler<TabClosedEventArgs>` | 标签关闭事件（可取消）。 |
| `AddRequested` | `EventHandler<RoutedEventArgs>` | 添加按钮点击事件。 |

**依赖属性字段**（10 个，均与同名属性一一对应）：`HeaderPathProperty`、`SelectedIndexProperty`、`PositionProperty`、`VariantProperty`、`ClosableProperty`、`AddButtonProperty`、`LazyLoadProperty`、`IsScrollableProperty`、`SizeProperty`、`SelectedItemProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectionChangedEvent` | `RoutedEvent<SelectionChangedEventArgs>` | 选中项变化时触发（Bubble，含 AddedItems / RemovedItems）。 |
| `TabClosedEvent` | `RoutedEvent<TabClosedEventArgs>` | 标签即将关闭时触发（Bubble，可取消：e.Cancel = true 保留标签）。 |
| `AddRequestedEvent` | `RoutedEvent<RoutedEventArgs>` | 点击添加按钮（+）时触发（Bubble）；组件不自动添加标签，由业务侧处理。 |


## `Av.Tabs.Enums.TabsPosition`

> 枚举

标签位置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Top` | 0 | 顶部（默认）：指示条在标签下方，横向排列 |
| `Right` | 1 | 右侧：指示条在标签左侧，纵向排列 |
| `Bottom` | 2 | 底部：指示条在标签上方，横向排列 |
| `Left` | 3 | 左侧：指示条在标签右侧，纵向排列 |


## `Av.Tabs.Enums.TabsSize`

> 枚举

标签尺寸档位。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小 |
| `MD` | 1 | 中（默认） |
| `LG` | 2 | 大 |


## `Av.Tabs.Enums.TabsVariant`

> 枚举

标签视觉变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Line` | 0 | 线条式（默认）：底部主色指示条 + 滑动动画 |
| `Card` | 1 | 卡片式：独立卡片选中态，无滑动指示条 |
| `Segment` | 2 | 分段式：灰色轨道 + 白色胶囊背景滑动，选中文字主色 |


## `Av.Tabs.Events.TabClosedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

标签关闭事件参数（可取消）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Tab` | `AvTabItem` | get | 即将关闭的标签容器 |
| `Index` | `int` | get | 即将关闭的标签索引 |
| `Cancel` | `bool` | get; set | 设为 true 取消关闭（标签保留） |


## `Av.Tabs.Models.TabItemParts`

> 类 · 静态类

AvTabItem 模板 PART 常量（与 Tabs.Template.axaml 一一对应）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 项根 Border。 |
| `Icon` | `string` | 图标槽（ContentControl，Icon 为 null 时隐藏）。 |
| `HeaderHost` | `string` | 标签头（ContentPresenter，呈现 Header）。 |
| `CloseButton` | `string` | 关闭按钮（×）。 |


## `Av.Tabs.Models.TabsParts`

> 类 · 静态类

AvTabs 模板 PART 常量（与 Tabs.Template.axaml 一一对应）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 根 Grid（2 行 × 2 列），位置布局由 :position-* 伪类 setter 决定。 |
| `TabArea` | `string` | 标签容器 Border（背景 / 边框）。 |
| `ScrollViewer` | `string` | ScrollViewer（IsScrollable 时横向滚动）。 |
| `TabList` | `string` | TabList（Border，承载项层与添加按钮；Segment 变体作为轨道）。 |
| `ItemsPresenter` | `string` | 项呈现器（ItemsPresenter，ZIndex=1，位于指示条之上）。 |
| `InkBar` | `string` | 指示条 / Segment 胶囊（Border，ZIndex=0）。 |
| `AddButton` | `string` | 添加按钮（+）。 |
| `Content` | `string` | 内容区（ContentPresenter，呈现选中项 Content）。 |


