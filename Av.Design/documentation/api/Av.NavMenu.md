# Av.NavMenu

## `Av.NavMenu.Controls.AvNavMenu`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvNavMenu：侧边栏多级导航菜单控件（继承 TemplatedControl）。 接收层级数据源（IHierarchicalMenuItem），提供选中态、展开态、 折叠（图标条）、Inline/Vertical 两种子菜单交互模式，全部样式走 DynamicResource 支持主题热切换。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable<IHierarchicalMenuItem>` | get; set |  |
| `SelectedKey` | `string` | get; set |  |
| `OpenKeys` | `IEnumerable<string>` | get; set |  |
| `IsCollapsed` | `bool` | get; set |  |
| `Mode` | `NavMenuMode` | get; set |  |
| `ThemeMode` | `NavigationThemeMode` | get; set |  |
| `CollapsedWidth` | `double` | get; set |  |
| `ItemHeight` | `double?` | get; set |  |
| `IconSize` | `double?` | get; set |  |
| `IndentWidth` | `double` | get; set |  |
| `AutoExpandParent` | `bool` | get; set |  |
| `Header` | `object` | get; set |  |
| `ShowCollapseToggle` | `bool` | get; set |  |
| `ItemTemplate` | `IDataTemplate` | get; set |  |
| `IconTemplate` | `IDataTemplate` | get; set |  |
| `FallbackToTextIcon` | `bool` | get; set |  |
| `HasItems` | `bool` | get |  |
| `SelectedItem` | `IHierarchicalMenuItem` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionChanged` | `EventHandler<NavMenuSelectionChangedEventArgs>` |  |
| `MenuCollapsedChanged` | `EventHandler<RoutedEventArgs>` |  |
| `OpenKeysChanged` | `EventHandler<NavMenuOpenKeysChangedEventArgs>` |  |
| `SubMenuExpanded` | `EventHandler<NavMenuSubMenuEventArgs>` |  |
| `SubMenuCollapsed` | `EventHandler<NavMenuSubMenuEventArgs>` |  |

**依赖属性字段**（18 个，均与同名属性一一对应）：`ItemsSourceProperty`、`SelectedKeyProperty`、`OpenKeysProperty`、`IsCollapsedProperty`、`ModeProperty`、`ThemeModeProperty`、`CollapsedWidthProperty`、`ItemHeightProperty`、`IconSizeProperty`、`IndentWidthProperty`、`AutoExpandParentProperty`、`HeaderProperty`、`ShowCollapseToggleProperty`、`ItemTemplateProperty`、`IconTemplateProperty`、`FallbackToTextIconProperty`、`HasItemsProperty`、`SelectedItemProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectionChangedEvent` | `RoutedEvent<NavMenuSelectionChangedEventArgs>` | 选中项变化后触发（含初始化为 null 的场景）。 |
| `MenuCollapsedChangedEvent` | `RoutedEvent<RoutedEventArgs>` | IsCollapsed 切换后触发。 |
| `OpenKeysChangedEvent` | `RoutedEvent<NavMenuOpenKeysChangedEventArgs>` | 展开集合变化后触发。携带新增/移除的 Key 列表（程序化整集合替换时按 diff 计算）。 |
| `SubMenuExpandedEvent` | `RoutedEvent<NavMenuSubMenuEventArgs>` | 某父项子菜单展开后触发（Inline 展开动画开始 / Vertical 飞出打开）。 |
| `SubMenuCollapsedEvent` | `RoutedEvent<NavMenuSubMenuEventArgs>` | 某父项子菜单折叠后触发。 |


## `Av.NavMenu.Controls.AvNavMenuItem`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvNavMenuItem：菜单项容器控件（呈现层），由 AvNavMenu 递归创建， 负责渲染图标/标题/展开箭头并驱动伪类。模板内使用，可被主题选择器定位。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Item` | `IHierarchicalMenuItem` | get; set |  |
| `Depth` | `int` | get; set |  |
| `IsOpen` | `bool` | get; set |  |
| `IsSelected` | `bool` | get; set |  |
| `Mode` | `NavMenuMode` | get; set |  |
| `IsContainerCollapsed` | `bool` | get; set |  |
| `IconTemplate` | `IDataTemplate` | get; set |  |
| `ItemTemplate` | `IDataTemplate` | get; set |  |
| `RowHeight` | `double?` | get; set |  |
| `IconSize` | `double?` | get; set |  |
| `IndentWidth` | `double?` | get; set |  |
| `FallbackToTextIcon` | `bool` | get; set |  |

**依赖属性字段**（12 个，均与同名属性一一对应）：`ItemProperty`、`DepthProperty`、`IsOpenProperty`、`IsSelectedProperty`、`ModeProperty`、`IsContainerCollapsedProperty`、`IconTemplateProperty`、`ItemTemplateProperty`、`RowHeightProperty`、`IconSizeProperty`、`IndentWidthProperty`、`FallbackToTextIconProperty`


## `Av.NavMenu.Controls.NavMenuItemParts`

> 类 · 静态类

AvNavMenuItem 模板 PART 常量。

| 字段 | 类型 | 说明 |
|---|---|---|
| `ItemRoot` | `string` | 行容器部件名，模板中必须是 `Border`：承载整行背景/边框（悬停、按下、选中、焦点态由样式按 :pointerover/:pressed/:selected/:focus 着色） 与左侧缩进（`UpdateIndent` 写入 `Margin.Left = IndentWidth × Depth`）。 AvNavMenuItem 模板必须包含它：`OnApplyTemplate` 用 `e.NameScope.Get<Border>` 解析，缺失或类型不符即解析失败。 |
| `ItemIcon` | `string` | 图标承载部件名，模板中必须是 `ContentPresenter`（模板固定其宽高 = `IconSize`，默认 16）。 代码按 `Icon` 运行时类型放入内容：`Geometry`→`Path`、`string`→字体图标 `TextBlock`、`IImage`→`Image`； 无图标时把它 `IsVisible=false`（留空会把标题推到右侧），折叠态且 `FallbackToTextIcon=true` 时回退为标题首字符图标。 必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ItemTitle` | `string` | 标题承载部件名，模板中必须是 `ContentPresenter`：默认内容为 `Title` 文本； 设置 `AvNavMenu.ItemTemplate` 后改为「模板 + DataContext = 该 IHierarchicalMenuItem」，并同时打上 `no-icon`/`no-arrow` 类隐藏图标与箭头。 折叠态（`:collapsed`）下由样式整体隐藏（只剩图标条）。必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ItemArrow` | `string` | 展开箭头部件名，模板中必须是 `Path`：展开/折叠不旋转控件，而是切换几何数据 （`NavMenuArrowGeometry` / `NavMenuArrowCollapsedGeometry`，数据级 90° 预烘焙旋转）。 `:leaf`（无子级）、`:collapsed`（图标条）与 `no-arrow`（自定义 ItemTemplate）时由样式隐藏。 必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ItemChildrenHost` | `string` | 子级宿主部件名，模板中必须是 `Panel`（默认模板为 `ClipToBounds=true` 的 `StackPanel`）。 Inline 模式代码把子 `AvNavMenuItem` 挂到此处并按 `DesiredSize.Height` 做 `Height` 0→h 展开动画； Vertical 模式与折叠态下由样式隐藏（子级改由飞出 Popup 承载）。 模板重应用会换成新宿主，代码按「宿主与子级失配」恢复重新挂载，因此必须存在（否则 `OnApplyTemplate` 解析失败）。 |


## `Av.NavMenu.Controls.NavMenuParts`

> 类 · 静态类

AvNavMenu 模板 PART 常量。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 控件根部件名，模板中必须是 `Border`（默认模板 `ClipToBounds=true`）：承载 Background/BorderBrush/BorderThickness/CornerRadius 模板绑定；它不决定宽度，宽度由控件 Width 属性给出（折叠态样式切到 `Av.Double.NavMenu.CollapsedWidth`）。 AvNavMenu 模板必须包含它，否则 `OnApplyTemplate` 用 `e.NameScope.Get<Border>` 解析失败。 |
| `HeaderPresenter` | `string` | 头部内容槽部件名，模板中必须是 `ContentPresenter`（Row 0，内容 = `Header`，高度 = `Av.Double.NavMenu.Header.Height`）。 `Header` 为 null 时控件 `:has-header` 伪类为假 → 样式把整行隐藏（即"无头部"靠伪类而非代码控制可见性）。 必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ScrollViewer` | `string` | 菜单项滚动容器部件名，模板中必须是 `ScrollViewer`（Row 1，横向 `Auto`、纵向 `Auto`）。 横向 Auto 是宽度自适应的兜底：宽度不足时保留行内容自然宽并给出横向滚动条（而不是裁掉文字/图标）， 宽度足够时行被拉伸到视口宽，折叠态居中基准因此与条宽无关（§13.3）。 无可渲染项时控件 `:has-items` 伪类为假 → 样式把滚动区隐藏。必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `ItemsHost` | `string` | 顶层菜单项宿主部件名，模板中必须是 `StackPanel`：它不是 ItemsControl，顶层 `AvNavMenuItem` 由代码 递归构建后逐个 `Children.Add`（重建时先 `Clear()`）。必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `CollapseToggle` | `string` | 底部折叠/展开开关部件名，模板中必须是 `Button`：`OnApplyTemplate` 每次挂载都会重新接线 `Click → 切换 IsCollapsed`（旧按钮先解绑，避免模板重应用后一次点击触发两次切换）。 `ShowCollapseToggle=false` 时控件 `:show-collapse-toggle` 为假 → 样式隐藏该按钮（按钮仍存在于模板中）。 必须存在，否则 `OnApplyTemplate` 解析失败。 |
| `CollapseIcon` | `string` | 折叠开关图标部件名，模板中必须是 `Path`。**必须声明在 AvNavMenu 的模板作用域**（默认模板把它作为 Button 的 Content）： 若放进 Button 自己的嵌套模板，名字会注册到 Button 的 NameScope，外层 `e.NameScope.Get` 解析会失败。 图标不旋转控件，而是按 `IsCollapsed` 切换几何数据（`NavMenuCollapseIconGeometry` / `NavMenuExpandIconGeometry`，几何级 180° 预烘焙）。 |


## `Av.NavMenu.Enums.NavMenuMode`

> 枚举

NavMenu 子菜单交互模式。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Inline` | 0 | 内联模式：点击父项展开/折叠，子级在容器内联占位（Height 动画） |
| `Vertical` | 1 | 垂直模式：悬停父项弹出子菜单（Popup 飞出面板） |


## `Av.NavMenu.Enums.NavMenuSelectionSource`

> 枚举

选中变化来源。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `User` | 0 | 用户鼠标点击 |
| `Keyboard` | 1 | 键盘导航（Enter/Space 确认） |
| `Programmatic` | 2 | 程序化赋值 SelectedKey / OpenKeys 联动 |


## `Av.NavMenu.Enums.NavigationThemeMode`

> 枚举

菜单自身主题模式。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Auto` | 0 | 跟随全局主题（ThemeManager.Current 的 PaletteMode） |
| `Light` | 1 | 强制亮色（仅影响菜单自身表面） |
| `Dark` | 2 | 强制暗色（仅影响菜单自身表面） |


## `Av.NavMenu.Events.NavMenuOpenKeysChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

展开集合变化事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `AddedKeys` | `IReadOnlyList<string>` | get | 本次新增的 Key 列表 |
| `RemovedKeys` | `IReadOnlyList<string>` | get | 本次移除的 Key 列表 |


## `Av.NavMenu.Events.NavMenuSelectionChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

选中变化事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldKey` | `string` | get | 旧选中 Key（首次选中为 null） |
| `NewKey` | `string` | get | 新选中 Key（取消选中为 null） |
| `SelectedItem` | `IHierarchicalMenuItem` | get | 新选中项原始模型（NewKey 为 null 时为 null） |
| `Source` | `NavMenuSelectionSource` | get | 变化来源（User / Keyboard / Programmatic） |


## `Av.NavMenu.Events.NavMenuSubMenuEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

子菜单展开/折叠事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Key` | `string` | get | 父项 Key |
| `Item` | `IHierarchicalMenuItem` | get | 父项原始模型 |


## `Av.NavMenu.Models.FlatMenuItem`

> 类

扁平化后的菜单项视图（只读，由 MenuFlattener 生成）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Item` | `IHierarchicalMenuItem` | get | 原始层级数据项。 |
| `Parent` | `IHierarchicalMenuItem` | get | 父项；根节点为 null。 |
| `Depth` | `int` | get | 层级深度（根为 0）。 |
| `HasChildren` | `bool` | get | 是否有子级。 |
| `IsOpen` | `bool` | get | 是否展开（仅 HasChildren 时有意义，= openKeys.Contains(Key)）。 |
| `Key` | `string` | get | 项的唯一标识（等价于 FlatMenuItem.Item 的 Key，每次读取都转发到数据项）： 扁平列表的展开判定（`openKeys.Contains(Key)`）、Key→项控件 映射与选中反查都用它。 同一菜单内 Key 必须唯一，重复 Key 会被 MenuFlattener 视为重复/环而丢弃（以首个为准）。 |


## `Av.NavMenu.Models.IHierarchicalMenuItem`

> 接口

层级菜单数据模型接口。实现类建议同时实现 System.ComponentModel.INotifyPropertyChanged （属性变化实时刷新 UI）与 System.Collections.Specialized.INotifyCollectionChanged （Children 集合运行时增删实时刷新），参考 NavMenuItem。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Key` | `string` | get | 唯一标识，菜单内不可重复（重复 Key 视为非法，见 §12 边界规则）。 |
| `Title` | `string` | get | 显示标题。为 null/空时不渲染标题文本。 |
| `Icon` | `object` | get | 图标数据（Geometry / string 字体图标 / IImage / 任意）。默认由 §6.3 规则分派渲染， 也可用 AvNavMenu.IconTemplate 完全自定义。 |
| `Children` | `IReadOnlyList<IHierarchicalMenuItem>` | get | 子级集合；null 或空集合视为叶子节点。 |
| `IsDisabled` | `bool` | get | 是否禁用。禁用项不可选中、不可聚焦、不可执行命令（视觉见 §15）。 |
| `IsVisible` | `bool` | get | 是否可见。false 时该项及其整棵子树都不渲染、不进入扁平列表。 |
| `Command` | `ICommand` | get | 点击/键盘确认时执行的命令；null 时静默跳过（不抛异常）。 |
| `CommandParameter` | `object` | get | 命令参数；null 时以项自身（IHierarchicalMenuItem）作为参数执行。 |
| `Tag` | `object` | get | 任意附加数据（如路由字符串 / ViewModel 引用），组件不解释、原样透传。 |


## `Av.NavMenu.Models.IHierarchicalMenuItemExtensions`

> 类 · 静态类

IHierarchicalMenuItem 扩展方法。

| 方法 | 返回 | 说明 |
|---|---|---|
| `HasChildren(IHierarchicalMenuItem item)` | `bool` | 是否有子级（Children 非空）。 |
| `IsLeaf(IHierarchicalMenuItem item)` | `bool` | 是否为叶子节点。 |


## `Av.NavMenu.Models.NavMenuItem`

> 类

IHierarchicalMenuItem 的可绑定默认实现（手写 INotifyPropertyChanged， 组件库本体不依赖 CommunityToolkit.Mvvm，见计划 §2.4）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Key` | `string` | get; set | 唯一标识（构造时必填，见 NavMenuItem.#ctor(System.String)）：菜单内不可重复，参与"展开集合 OpenKeys"与"选中 SelectedKey"的匹配、 Key→项控件映射以及扁平化的去重。运行时改动它会让既有 OpenKeys/SelectedKey 失去对应关系（不会自动迁移）。 |
| `Title` | `string` | get; set | 显示标题。null 或空串时不渲染标题文本（折叠态下标题恒不显示，只留图标）。 |
| `Icon` | `object` | get; set | 图标数据，取值形态决定默认渲染方式：Avalonia.Media.Geometry → Path；string → 字体图标字形文本（不是图标名/IconKey）； Avalonia.Media.IImage → Image；其他类型不渲染图标。也可改用 `AvNavMenu.IconTemplate` 完全接管渲染。 |
| `IsDisabled` | `bool` | get; set | 是否禁用。默认 false；为 true 时用户点击/键盘确认都不生效（指针按下直接返回、键盘导航跳过该项、不执行命令），视觉上按 `:disabled` 置灰。注意它不拦程序化选中：把 `AvNavMenu.SelectedKey` 指向禁用项的 Key 仍会选中。 |
| `IsVisible` | `bool` | get; set | 是否可见。默认 true；为 false 时该项及其整棵子树都不进入扁平列表、不渲染（MenuFlattener 遍历时直接跳过该节点）。 |
| `Command` | `ICommand` | get; set | 激活时执行的命令（点击或键盘确认）。null 时静默跳过（不抛异常）。执行前会用 `CanExecute` 校验，为 false 则不执行。 注意与父子菜单的交互：Inline 模式下点击"有子级的父项"只切换展开/折叠、**不执行命令**；Vertical 模式或折叠态下父项若带命令， 则在打开飞出面板的同时选中该项并执行命令（随即收起飞出链）。 |
| `CommandParameter` | `object` | get; set | 命令参数；为 null 时以本项自身（IHierarchicalMenuItem）作为参数传给 NavMenuItem.Command。 |
| `Tag` | `object` | get; set | 任意附加数据（如路由字符串、ViewModel 引用）。组件不解释、不参与渲染/选中/命令逻辑，原样透传供调用方自取。 |
| `Children` | `ObservableCollection<IHierarchicalMenuItem>` | get; set | 子级集合（可写，运行时增删触发 UI 刷新）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `PropertyChanged` | `PropertyChangedEventHandler` | 属性变化通知：NavMenuItem.Key、NavMenuItem.Title、NavMenuItem.Icon、NavMenuItem.IsDisabled、NavMenuItem.IsVisible、 NavMenuItem.Command、NavMenuItem.CommandParameter、NavMenuItem.Tag、NavMenuItem.Children 任一实际变化时触发（属性名由调用方成员名推导）。 值未变化（`EqualityComparer<T>.Default` 判定相等）时不触发；集合内部增删另由 NavMenuItem.Children 自身的 ObservableCollection 通知向外传播，不会走本事件。 |


## `Av.NavMenu.Services.MenuFlattener`

> 类 · 静态类

菜单层级扁平化服务：把层级数据按"展开路径"展平为可见项列表， 供渲染 / 选中反查 / 键盘导航 / OpenKeys 同步共用。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Flatten(IEnumerable<IHierarchicalMenuItem> items, IReadOnlySet<string> openKeys)` | `IReadOnlyList<FlatMenuItem>` | 按当前展开集合展平为"可见项"列表（前序遍历）。 仅当 openKeys 包含节点 Key 时下钻其 Children； IsVisible=false 的节点及其整棵子树跳过。 重复 Key 视为环：以首个为准，其余跳过并输出 Debug 警告。 |
| `FlattenAll(IEnumerable<IHierarchicalMenuItem> items)` | `IReadOnlyList<FlatMenuItem>` | 全量展平（忽略 openKeys，所有层级全部展开）。 用于：初始全展开、AutoExpandParent 的祖先计算、隐藏项全量反查。 |
| `FindByKey(IReadOnlyList<FlatMenuItem> flat, string key)` | `FlatMenuItem` | 在可见扁平列表中按 Key 查找；未找到（含被折叠/隐藏而不可见）返回 null。 |
| `ResolveAncestorKeys(IEnumerable<IHierarchicalMenuItem> items, string selectedKey)` | `IReadOnlySet<string>` | 计算"选中项需要展开的祖先 Key 集合"（AutoExpandParent 用）： 从选中节点沿 Parent 链向根收集；选中项自身不含在内。 目标不可见/不存在时返回空集合。 |
| `FindNode(IEnumerable<IHierarchicalMenuItem> items, string key)` | `IHierarchicalMenuItem` | 从层级数据中定位到指定 Key 的原始节点（含不可见节点，全量搜索）。 重复 Key 时返回首个命中；引用级环保护防止死循环。 |


