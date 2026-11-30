# Av.Breadcrumb

## `Av.Breadcrumb.Controls.AvBreadcrumb`

> 类 · 继承自 `Avalonia.Controls.ItemsControl`

AvBreadcrumb：面包屑导航主控件，继承自 Avalonia.Controls.ItemsControl。 

接收 

`ItemsSource`

 数据源（

`string`

 / 

BreadcrumbItem

 / 任意对象 + 路径映射）， 自动渲染「项 + 分隔符」序列；支持中间项折叠（省略号点击展开全部）、点击导航与命令绑定； 主题画刷由 GenericComponentBrushRule 按命名约定自动推导（零 Rule 开发）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Separator` | `object` | get; set | 项间分隔符内容。为 `string` 时直接显示文本；为对象时需配 AvBreadcrumb.SeparatorTemplate。默认 `"/"`。 |
| `SeparatorTemplate` | `IDataTemplate` | get; set | 分隔符内容模板。`null` 且 AvBreadcrumb.Separator 为 `string` 时按纯文本渲染。 |
| `MaxVisible` | `int` | get; set | 最多可见项数。`0` = 不折叠；`< 3` 且触发折叠时按 3 钳制（折叠至少需要「首 + 省略号 + 尾」3 个槽位）。 |
| `IsClickable` | `bool` | get; set | 全局开关：`false` 时所有项不可点击（纯展示），不接收焦点。 |
| `LastItemIsLink` | `bool` | get; set | 最后一项是否可点击。`false`（遵循习惯）时最后一项视为当前页，即使有 `Command` 也不触发。 |
| `TextPath` | `string` | get; set | 对象数据源显示文本的反射路径（如 `"Name"`），不区分大小写。 |
| `IconPath` | `string` | get; set | 对象数据源图标的反射路径。 |
| `CommandPath` | `string` | get; set | 对象数据源命令的反射路径（属性类型 System.Windows.Input.ICommand）。已设置但读取结果非 `ICommand` 时该项不可点击。 |
| `CommandParameterPath` | `string` | get; set | 对象数据源命令参数的反射路径。 |
| `IsCurrentPath` | `string` | get; set | 对象数据源「当前页」标记的反射路径（属性类型 `bool`）。 |
| `IsDisabledPath` | `string` | get; set | 对象数据源「禁用」标记的反射路径（属性类型 `bool`）。 |
| `EllipsisText` | `string` | get; set | 折叠省略号显示文本。默认 `"…"`。 |
| `CollapseBehavior` | `BreadcrumbCollapseBehavior` | get; set | 折叠展开方式：BreadcrumbCollapseBehavior.ExpandAll（MVP）/ BreadcrumbCollapseBehavior.Dropdown（预留，当前退化为 ExpandAll）。 |
| `IsExpanded` | `bool` | get | 折叠是否已展开（只读）。 |
| `HasMore` | `bool` | get | 数据源是否存在被折叠的项（只读）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ItemClicked` | `EventHandler<BreadcrumbItemClickedEventArgs>` | 可点击项被触发（Bubble）。不触发场景：最后一项（`LastItemIsLink=false` 或 `IsCurrent=true`）、`IsDisabled=true` 项、`IsClickable=false`。 |
| `EllipsisClicked` | `EventHandler<RoutedEventArgs>` | 点击折叠省略号（Bubble）。随后按 AvBreadcrumb.CollapseBehavior 处理（MVP：`IsExpanded = true`）。 |

**依赖属性字段**（15 个，均与同名属性一一对应）：`SeparatorProperty`、`SeparatorTemplateProperty`、`MaxVisibleProperty`、`IsClickableProperty`、`LastItemIsLinkProperty`、`TextPathProperty`、`IconPathProperty`、`CommandPathProperty`、`CommandParameterPathProperty`、`IsCurrentPathProperty`、`IsDisabledPathProperty`、`EllipsisTextProperty`、`CollapseBehaviorProperty`、`IsExpandedProperty`、`HasMoreProperty`


## `Av.Breadcrumb.Controls.AvBreadcrumbItem`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

AvBreadcrumbItem：面包屑单项容器控件，继承自 Avalonia.Controls.ContentControl。 

由 

AvBreadcrumb

 自动生成，承载文本/图标/命令/当前页/禁用等状态； 每个可点击项可独立获得焦点，鼠标点击 / Enter / Space 触发 

AvBreadcrumbItem.ItemClicked

（省略号项触发 

AvBreadcrumbItem.EllipsisClicked

）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Text` | `string` | get; set | 便捷文本属性。显示优先级：`Content`（继承，显式设置时优先）→ `Text`。 |
| `Icon` | `object` | get; set | 图标内容（Geometry / 图标资源键 / 任意对象 + 模板）。为 `null` 时隐藏图标区。 |
| `Command` | `ICommand` | get; set | 点击时执行的命令。绑定失败静默（不抛异常）。 |
| `CommandParameter` | `object` | get; set | 命令参数。 |
| `IsCurrent` | `bool` | get; set | 当前页标记，渲染为 Active 色且不可点击（即使 `LastItemIsLink = true` 也优先遵循）。 |
| `IsDisabled` | `bool` | get; set | 禁用该项：不可点击、不可聚焦、`:disabled` 样式。 |
| `IsLast` | `bool` | get; set | 是否为最后一项（内部维护，由 `AvBreadcrumb` 在容器准备阶段注入）。为 `true` 时隐藏分隔符、按当前页规则处理点击。 |
| `IsEllipsis` | `bool` | get; set | 是否为折叠省略号项（内部维护，`AvBreadcrumb` 生成省略号容器时置 `true`）。省略号项不渲染分隔符、可聚焦、点击触发 AvBreadcrumbItem.EllipsisClicked。 |
| `Separator` | `object` | get; set | 项间分隔符内容（内部维护，由 `AvBreadcrumb` 在容器准备阶段注入）。 |
| `SeparatorTemplate` | `IDataTemplate` | get; set | 分隔符内容模板（内部维护，由 `AvBreadcrumb` 在容器准备阶段注入）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ItemClicked` | `EventHandler<BreadcrumbItemClickedEventArgs>` | 可点击项被触发事件。 |
| `EllipsisClicked` | `EventHandler<RoutedEventArgs>` | 省略号点击事件。 |

**依赖属性字段**（10 个，均与同名属性一一对应）：`TextProperty`、`IconProperty`、`CommandProperty`、`CommandParameterProperty`、`IsCurrentProperty`、`IsDisabledProperty`、`IsLastProperty`、`IsEllipsisProperty`、`SeparatorProperty`、`SeparatorTemplateProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemClickedEvent` | `RoutedEvent<BreadcrumbItemClickedEventArgs>` | 可点击项被触发（鼠标点击 / Enter / Space），Bubble 策略。 |
| `EllipsisClickedEvent` | `RoutedEvent<RoutedEventArgs>` | 点击折叠省略号，Bubble 策略。 |


## `Av.Breadcrumb.Controls.BreadcrumbItemParts`

> 类 · 静态类

AvBreadcrumbItem 模板 PART 常量（§8.3）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 点击热区容器。 |
| `Icon` | `string` | 图标区。 |
| `IconPath` | `string` | 几何图标区（Icon 为 Geometry 时承载渲染的 Path）。 |
| `ContentPresenter` | `string` | 文本内容承载。 |
| `Separator` | `string` | 分隔符。 |


## `Av.Breadcrumb.Controls.BreadcrumbParts`

> 类 · 静态类

AvBreadcrumb 模板 PART 常量（§8.3）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemsHost` | `string` | 项容器（ItemsPresenter）。 |


## `Av.Breadcrumb.Enums.BreadcrumbCollapseBehavior`

> 枚举

面包屑中间项折叠后的展开方式。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `ExpandAll` | 0 | 点击省略号后展开显示全部项（MVP 默认，无外部依赖）。 |
| `Dropdown` | 1 | 点击省略号后弹出 Dropdown 列表展示被折叠项（可选增强，依赖 E1 Dropdown 组件，规划中）。   当前版本设为该值时行为与   BreadcrumbCollapseBehavior.ExpandAll   一致（不报错、不警告）。 |


## `Av.Breadcrumb.Events.BreadcrumbItemClickedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

面包屑项点击事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Item` | `object` | get; set | 被点击的数据项（原始数据源对象，非容器控件）。 |
| `Index` | `int` | get; set | 被点击项在数据源中的索引（展开后全量索引，非可见索引）。 |


## `Av.Breadcrumb.Models.BreadcrumbItem`

> 类

AvBreadcrumb 内置数据模型。 

用户也可直接用 string，或自定义类型 + TextPath/IconPath/CommandPath/CommandParameterPath/IsCurrentPath/IsDisabledPath 路径映射替代。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Text` | `string` | get; set | 显示文本。 |
| `Icon` | `object` | get; set | 图标内容（Geometry / 图标资源键 / 任意对象 + 模板）。 |
| `Command` | `ICommand` | get; set | 点击时执行的命令。 |
| `CommandParameter` | `object` | get; set | 命令参数。 |
| `IsCurrent` | `bool` | get; set | 当前页标记（渲染 Active 色且不可点击）。 |
| `IsDisabled` | `bool` | get; set | 禁用该项。 |


