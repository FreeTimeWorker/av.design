# Av.TopMenu

## `Av.TopMenu.Controls.AvTopMenu`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvTopMenu：顶部水平导航菜单控件（继承 TemplatedControl）。 一级项水平排列，带子级的一级项通过 Popup 弹出面板展示子菜单（Trigger=Hover 悬停 / Trigger=Click 点击）， 子菜单支持多级级联。数据模型（IHierarchicalMenuItem）与扁平化服务（MenuFlattener） 全部复用 Av.NavMenu 程序集。样式走 DynamicResource 支持主题热切换。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable<IHierarchicalMenuItem>` | get; set |  |
| `SelectedKey` | `string` | get; set |  |
| `OpenKeys` | `IEnumerable<string>` | get; set |  |
| `ThemeMode` | `NavigationThemeMode` | get; set |  |
| `Trigger` | `TopMenuTrigger` | get; set |  |
| `AutoExpandParent` | `bool` | get; set |  |
| `HasItems` | `bool` | get |  |
| `SelectedItem` | `IHierarchicalMenuItem` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionChanged` | `EventHandler<NavMenuSelectionChangedEventArgs>` |  |
| `OpenKeysChanged` | `EventHandler<NavMenuOpenKeysChangedEventArgs>` |  |
| `SubMenuOpened` | `EventHandler<NavMenuSubMenuEventArgs>` |  |
| `SubMenuClosed` | `EventHandler<NavMenuSubMenuEventArgs>` |  |

**依赖属性字段**（8 个，均与同名属性一一对应）：`ItemsSourceProperty`、`SelectedKeyProperty`、`OpenKeysProperty`、`ThemeModeProperty`、`TriggerProperty`、`AutoExpandParentProperty`、`HasItemsProperty`、`SelectedItemProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectionChangedEvent` | `RoutedEvent<NavMenuSelectionChangedEventArgs>` | 选中项变化后触发（含初始化为 null 的场景）。事件参数复用 Av.NavMenu.Events。 |
| `OpenKeysChangedEvent` | `RoutedEvent<NavMenuOpenKeysChangedEventArgs>` | 弹出链集合变化后触发。携带新增/移除的 Key 列表（程序化整集合替换时按 diff 计算）。 |
| `SubMenuOpenedEvent` | `RoutedEvent<NavMenuSubMenuEventArgs>` | 某父项子菜单弹出打开后触发（含程序化打开）。 |
| `SubMenuClosedEvent` | `RoutedEvent<NavMenuSubMenuEventArgs>` | 某父项子菜单弹出关闭后触发。 |


## `Av.TopMenu.Controls.AvTopMenuItem`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvTopMenuItem：菜单项容器控件（呈现层），由 AvTopMenu 创建， 负责渲染图标/标题/展开箭头并驱动伪类。一级项（IsRoot=true）与弹出面板内子级项（IsRoot=false）复用同一控件。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Item` | `IHierarchicalMenuItem` | get; set |  |
| `Depth` | `int` | get; set |  |
| `IsRoot` | `bool` | get; set |  |
| `IsOpen` | `bool` | get; set |  |
| `IsSelected` | `bool` | get; set |  |
| `RowHeight` | `double?` | get; set |  |
| `IconSize` | `double?` | get; set |  |

**依赖属性字段**（7 个，均与同名属性一一对应）：`ItemProperty`、`DepthProperty`、`IsRootProperty`、`IsOpenProperty`、`IsSelectedProperty`、`RowHeightProperty`、`IconSizeProperty`


## `Av.TopMenu.Controls.TopMenuItemParts`

> 类 · 静态类

AvTopMenuItem 模板 PART 常量。

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemRoot` | `string` | 项行容器部件名，模板中必须是 `Border`：承载整行背景/边框/圆角/内边距，并由 `Height="{TemplateBinding RowHeight}"` 决定行高。 悬停/按下/选中/焦点态由样式按 `:pointerover`/`:pressed`/`:selected`/`:focus` 着色， 一级项与弹出子级项共用同一模板（由 `:root`/`:sub` 伪类区分内边距与圆角）。 `AvTopMenuItem` 模板必须包含它：`OnApplyTemplate` 用 `e.NameScope.Get<Border>` 解析，缺失或类型不符即解析失败。 注意代码解析后未再读取该字段，着色全部由主题样式完成——但"必须存在"这一契约不变。 |
| `ItemIcon` | `string` | 图标承载部件名，模板中必须是 `ContentPresenter`（默认模板固定 `Width`/`Height` = `IconSize`，并带 `IconMargin`、`IsHitTestVisible=False`）。 代码按 `Icon` 运行时类型分派内容：`Geometry`→`Path`、`string`→字体图标 `TextBlock`、`IImage`→`Image`，其余不渲染； 无图标（或不可识别类型）时置 `IsVisible=false`——留空会把标题推到右侧。颜色一律走主题类样式，随主题热切换。 必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ItemTitle` | `string` | 标题承载部件名，模板中必须是 `ContentPresenter`（默认 `HorizontalAlignment=Stretch` + 文本尾部省略号，`IsHitTestVisible=False`）。 默认内容为 `Title` 文本；设置 `ItemTemplate` 后改为「模板 + DataContext = 该 IHierarchicalMenuItem」，并同时打上 `no-icon`/`no-arrow` 类隐藏图标与箭头。 禁用态（`:disabled`）与选中态（`:selected`）的文字色由样式决定。必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ItemArrow` | `string` | 展开箭头部件名，模板中必须是 `Path`：展开/折叠与"有无子级"都不旋转控件，而是切换几何 `Data` （数据级旋转，绕几何中心，切换零偏移——避免控件级 RenderTransform 的轴心问题）。 `:leaf`（无子级）时由样式隐藏；一级项与弹出子级项用不同朝向的几何。必须存在，否则 `OnApplyTemplate` 解析失败。 |


## `Av.TopMenu.Controls.TopMenuParts`

> 类 · 静态类

AvTopMenu 模板 PART 常量。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 菜单栏外壳部件名，模板中必须是 `Border`：承载整条菜单栏的背景/边框/圆角/内边距，默认模板设 `ClipToBounds=True` （一级项悬停/选中时溢出的内容不会画出菜单栏之外）。 `AvTopMenu` 模板必须包含它：`OnApplyTemplate` 用 `e.NameScope.Get<Border>` 解析，缺失或类型不符即解析失败。 注意代码解析后未再读取该字段，着色全部由主题样式按模板选择器完成——但"必须存在"这一契约不变。 |
| `ItemsHost` | `string` | 一级项宿主部件名，模板中必须是 `StackPanel`（默认模板为 `Orientation=Horizontal`、`VerticalAlignment=Stretch`、`Focusable=False`）。 代码按 `ItemsSource` 递归构建 `AvTopMenuItem`（`IsRoot=true`，`Depth=0`）挂到此处，重建时先 `Children.Clear()`； 子级项不在其中（改由飞出 Popup 承载）。`:has-items` 假时由样式隐藏整个宿主。必须存在，否则 `OnApplyTemplate` 解析失败。 |


## `Av.TopMenu.Enums.TopMenuTrigger`

> 枚举

TopMenu 一级菜单展开触发方式。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Hover` | 0 | 悬停触发：指针悬停父项（延迟）展开子菜单，移出「项 + 面板」区域延迟关闭（默认） |
| `Click` | 1 | 点击触发：点击父项展开/收起，点击外部（Light Dismiss）或再次点击收起 |


