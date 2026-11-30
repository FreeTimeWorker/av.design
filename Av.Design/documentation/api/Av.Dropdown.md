# Av.Dropdown

## `Av.Dropdown.Controls.AvDropdown`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvDropdown 附加属性模式（见 Av.Dropdown.md §2.3）。 

将下拉菜单"贴"到任意控件上（

`AvDropdown.Menu`

 等），宿主无需被包裹，由内部动态创建弹出层（与 AvTooltip 附加属性服务同构）。

宿主控件必须已挂入视觉树。附加模式未单独暴露的配置（CloseOnSelect / CloseOnEscape / IsLightDismissEnabled / 偏移）沿用实例默认值。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Content` | `object` | get; set |  |
| `ItemsSource` | `IEnumerable` | get; set |  |
| `ItemTemplate` | `IDataTemplate` | get; set |  |
| `IsDropDownOpen` | `bool` | get; set |  |
| `Trigger` | `DropdownTrigger` | get; set |  |
| `Placement` | `DropdownPlacement` | get; set |  |
| `CloseOnSelect` | `bool` | get; set |  |
| `CloseOnEscape` | `bool` | get; set |  |
| `IsLightDismissEnabled` | `bool` | get; set |  |
| `HorizontalOffset` | `double` | get; set |  |
| `VerticalOffset` | `double` | get; set |  |
| `ActualPlacement` | `DropdownPlacement` | get |  |
| `HasItems` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `DropDownOpened` | `EventHandler<RoutedEventArgs>` |  |
| `DropDownClosed` | `EventHandler<RoutedEventArgs>` |  |
| `ItemClicked` | `EventHandler<ItemClickedEventArgs>` |  |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetMenu(Control obj)` | `IEnumerable<IMenuItem>` | 获取 AvDropdown.MenuProperty。 |
| `SetMenu(Control obj, IEnumerable<IMenuItem> value)` | `void` | 设置 AvDropdown.MenuProperty。 |
| `GetIsOpen(Control obj)` | `bool` | 获取 AvDropdown.IsOpenProperty。 |
| `SetIsOpen(Control obj, bool value)` | `void` | 设置 AvDropdown.IsOpenProperty。 |
| `GetMenuTrigger(Control obj)` | `DropdownTrigger` | 获取 AvDropdown.MenuTriggerProperty。 |
| `SetMenuTrigger(Control obj, DropdownTrigger value)` | `void` | 设置 AvDropdown.MenuTriggerProperty。 |
| `GetMenuPlacement(Control obj)` | `DropdownPlacement` | 获取 AvDropdown.MenuPlacementProperty。 |
| `SetMenuPlacement(Control obj, DropdownPlacement value)` | `void` | 设置 AvDropdown.MenuPlacementProperty。 |

**依赖属性字段**（17 个，均与同名属性一一对应）：`MenuProperty`、`IsOpenProperty`、`MenuTriggerProperty`、`MenuPlacementProperty`、`ContentProperty`、`ItemsSourceProperty`、`ItemTemplateProperty`、`IsDropDownOpenProperty`、`TriggerProperty`、`PlacementProperty`、`CloseOnSelectProperty`、`CloseOnEscapeProperty`、`IsLightDismissEnabledProperty`、`HorizontalOffsetProperty`、`VerticalOffsetProperty`、`ActualPlacementProperty`、`HasItemsProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `DropDownOpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 菜单面板展开动画开始后触发。Bubble。 |
| `DropDownClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 菜单面板收起后触发。Bubble。 |
| `ItemClickedEvent` | `RoutedEvent<ItemClickedEventArgs>` | 任意可交互菜单项被激活（鼠标点击 / 键盘 Enter / Space）时触发，沿视觉树冒泡。Bubble。 |


## `Av.Dropdown.Controls.AvMenuItem`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvMenuItem：菜单项控件，实现 IMenuItem（见 Av.Dropdown.md §2.4 / §7.2 / §12）。 

标题 / 图标 / 命令 / 可勾选 / 快捷键文本 / 子菜单嵌套 / 分组名。

数据驱动模式下由 

AvMenuItemsControl

 的内置模板自动包装 

IMenuItem

 数据；

也可直接使用本控件实例作为 

Avalonia.Controls.ItemsControl.ItemsSource

 元素。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Header` | `object` | get; set |  |
| `Icon` | `object` | get; set |  |
| `Command` | `ICommand` | get; set |  |
| `CommandParameter` | `object` | get; set |  |
| `IsChecked` | `bool?` | get; set |  |
| `IsSeparator` | `bool` | get; set |  |
| `InputGestureText` | `string` | get; set |  |
| `ItemsSource` | `IEnumerable` | get; set |  |
| `ItemTemplate` | `IDataTemplate` | get; set |  |
| `GroupName` | `string` | get; set |  |
| `IsHighlighted` | `bool` | get |  |
| `HasItems` | `bool` | get |  |
| `IsSubMenu` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Click` | `EventHandler<RoutedEventArgs>` |  |

**依赖属性字段**（13 个，均与同名属性一一对应）：`HeaderProperty`、`IconProperty`、`CommandProperty`、`CommandParameterProperty`、`IsCheckedProperty`、`IsSeparatorProperty`、`InputGestureTextProperty`、`ItemsSourceProperty`、`ItemTemplateProperty`、`GroupNameProperty`、`IsHighlightedProperty`、`HasItemsProperty`、`IsSubMenuProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ClickEvent` | `RoutedEvent<RoutedEventArgs>` | 该项被激活时触发（激活 = 点击 / 键盘 Enter / Space；先执行 AvMenuItem.Command，再触发事件）。Bubble。 |


## `Av.Dropdown.Controls.AvMenuItemsControl`

> 类 · 继承自 `Avalonia.Controls.ItemsControl`

AvMenuItemsControl：菜单递归 ItemsControl（见 Av.Dropdown.md §12）。 

职责：

① 呈现预处理：按 

IMenuItem.GroupName

 相邻分组自动插入分组头与组间分隔线（§12.2）；

② 内置默认 ItemTemplate：

IMenuItem

 → 

AvMenuItem

 包装、

GroupHeaderItem

 → 分组头、其他对象 → ToString 兜底（§12.2.3）；

③ 键盘导航高亮上下文：↑↓/Home/End 在可交互项之间移动（跳过禁用与分隔线，不循环）；

④ 高亮项滚动跟随（超出 MaxHeight 时自动滚动可见）。


## `Av.Dropdown.Controls.AvMenuSeparator`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvMenuSeparator：菜单分隔线（见 Av.Dropdown.md §2.6 / §6.4）。 

继承 

Avalonia.Controls.Primitives.TemplatedControl

（

Avalonia.Controls.Control

 系），无自定义属性；

Avalonia.Input.InputElement.IsEnabled

 恒为 false（不参与交互与导航）；

实现 

IMenuItem

 时 

IMenuItem.IsSeparator

 恒为 true。


## `Av.Dropdown.Controls.AvSubMenu`

> 类 · 继承自 `Avalonia.Controls.Primitives.HeaderedItemsControl`

AvSubMenu：子菜单容器，继承 Avalonia.Controls.Primitives.HeaderedItemsControl（自带 Header / ItemsSource / ItemTemplate）（见 Av.Dropdown.md §2.7 / §6.3）。 

由 

AvMenuItem

 作为直接子控件挂载（Opacity=0 + IsHitTestVisible=False）；标题行（PART_Root）作为子面板弹出层（PART_Popup）的定位锚点。

也可独立使用：设置 

Avalonia.Controls.Primitives.HeaderedItemsControl.Header

 + 

Avalonia.Controls.ItemsControl.ItemsSource

 + 

AvSubMenu.IsOpen

。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsOpen` | `bool` | get; set |  |
| `IsHighlighted` | `bool` | get |  |
| `HasItems` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Opened` | `EventHandler<RoutedEventArgs>` |  |
| `Closed` | `EventHandler<RoutedEventArgs>` |  |

**依赖属性字段**（3 个，均与同名属性一一对应）：`IsOpenProperty`、`IsHighlightedProperty`、`HasItemsProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `OpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 子菜单弹出层展开后触发。Bubble。 |
| `ClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 子菜单弹出层收起后触发。Bubble。 |


## `Av.Dropdown.Controls.DropdownParts`

> 类 · 静态类

AvDropdown 模板 PART 常量（见 Av.Dropdown.md §6.5）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 模板部件：根容器 Border（触发器区域，接收点击/悬停）。 |
| `ContentPresenter` | `string` | 模板部件：触发器内容 ContentPresenter。 |
| `Popup` | `string` | 模板部件：弹出层 Popup。 |
| `MenuPanel` | `string` | 模板部件：菜单面板 Border。 |
| `ScrollViewer` | `string` | 模板部件：滚动容器 ScrollViewer。 |
| `ItemsControl` | `string` | 模板部件：根菜单项列表 ItemsControl。 |


## `Av.Dropdown.Controls.MenuItemParts`

> 类 · 静态类

AvMenuItem 模板 PART 常量（见 Av.Dropdown.md §6.5）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 模板部件：项容器 Border。 |
| `CheckIcon` | `string` | 模板部件：勾选标记 Path（:checked 时可见）。 |
| `CheckSlot` | `string` | 模板部件：勾选槽位 Border（仅可勾选项占位，见 §7.2）。 |
| `GapSlot` | `string` | 模板部件：勾选/图标间距槽位 Border（有图标或可勾选时占位）。 |
| `IconPresenter` | `string` | 模板部件：图标 ContentPresenter。 |
| `HeaderPresenter` | `string` | 模板部件：标题 ContentPresenter。 |
| `GestureText` | `string` | 模板部件：快捷键文本 TextBlock。 |
| `Arrow` | `string` | 模板部件：子菜单箭头 Path。 |
| `SubMenu` | `string` | 模板部件：子菜单容器 AvSubMenu（AvMenuItem 直接子控件，IsVisible=False；由 AvSubMenu 自身的 PART_Popup 弹出）。 |


## `Av.Dropdown.Controls.MenuSeparatorParts`

> 类 · 静态类

AvMenuSeparator 模板 PART 常量（见 Av.Dropdown.md §6.5）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Line` | `string` | 模板部件：分隔线 Border。 |


## `Av.Dropdown.Controls.SubMenuParts`

> 类 · 静态类

AvSubMenu 模板 PART 常量（见 Av.Dropdown.md §6.5）。

| 字段 | 类型 | 说明 |
|---|---|---|
| `Root` | `string` | 模板部件：根 Border（标题行，悬停/高亮背景）。 |
| `HeaderPresenter` | `string` | 模板部件：标题 ContentPresenter。 |
| `Arrow` | `string` | 模板部件：展开箭头 Path。 |
| `Popup` | `string` | 模板部件：子菜单弹出层 Popup。 |
| `MenuPanel` | `string` | 模板部件：子面板 Border（同菜单面板外观）。 |
| `ScrollViewer` | `string` | 模板部件：滚动容器 ScrollViewer。 |
| `ItemsControl` | `string` | 模板部件：递归子项列表 ItemsControl。 |


## `Av.Dropdown.Enums.DropdownPlacement`

> 枚举

Dropdown 弹出方位，12 种选择。 命名规则：方向 + 对齐（Bottom = 下方居中对齐，BottomLeft = 下方左对齐，BottomRight = 下方右对齐）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Top` | 0 | 上方居中 |
| `TopLeft` | 1 | 上方左对齐 |
| `TopRight` | 2 | 上方右对齐 |
| `Bottom` | 3 | 下方居中（默认） |
| `BottomLeft` | 4 | 下方左对齐 |
| `BottomRight` | 5 | 下方右对齐 |
| `Right` | 6 | 右侧居中 |
| `RightTop` | 7 | 右侧顶部对齐 |
| `RightBottom` | 8 | 右侧底部对齐 |
| `Left` | 9 | 左侧居中 |
| `LeftTop` | 10 | 左侧顶部对齐 |
| `LeftBottom` | 11 | 左侧底部对齐 |


## `Av.Dropdown.Enums.DropdownTrigger`

> 枚举

Dropdown 触发模式。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Click` | 0 | 点击触发器切换展开/收起（默认） |
| `Hover` | 1 | 悬停触发器展开，指针离开触发器与面板区域后关闭（TopMenu 场景） |


## `Av.Dropdown.Events.ItemClickedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

菜单项激活事件参数（命名空间 Av.Dropdown.Events）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Item` | `IMenuItem` | get | 被激活的菜单项数据（可能为 null：如分组头/分隔线不可激活，不会触发本事件） |


## `Av.Dropdown.Models.GroupHeaderItem`

> 类

分组头标记项（呈现层内部使用）。 

由 

AvMenuItemsControl

 在生成容器时按 

IMenuItem.GroupName

 相邻分组自动插入，

使用 

`Av.Brush.Dropdown.GroupHeader.Label`

 色 + 

`Av.Double.Dropdown.GroupHeader.FontSize`

 呈现，不参与导航与激活。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Header` | `object` | get |  |
| `Icon` | `object` | get |  |
| `Command` | `ICommand` | get |  |
| `CommandParameter` | `object` | get |  |
| `IsEnabled` | `bool` | get |  |
| `IsSeparator` | `bool` | get |  |
| `IsChecked` | `bool?` | get |  |
| `InputGestureText` | `string` | get |  |
| `GroupName` | `string` | get |  |
| `Children` | `IEnumerable<IMenuItem>` | get |  |


## `Av.Dropdown.Models.IMenuItem`

> 接口

菜单项数据契约。数据驱动模式下由 ViewModel 实现，或直接使用 AvMenuItem / AvMenuSeparator。 

建议实现类同时实现 

System.ComponentModel.INotifyPropertyChanged

（IsEnabled / IsChecked / Header 变更即时反映）；

勾选模式（IsChecked 三态切换 / 同组单选联动）要求 IsChecked 提供可写实现。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Header` | `object` | get | 标题：string 直接显示；object 走 HeaderTemplate / ToString 兜底 |
| `Icon` | `object` | get | 图标（可选） |
| `Command` | `ICommand` | get | 激活时执行的命令；CanExecute=false 时该项禁用 |
| `CommandParameter` | `object` | get | 命令参数 |
| `IsEnabled` | `bool` | get | 是否可用（false 时不可高亮/激活，键盘导航跳过） |
| `IsSeparator` | `bool` | get | 是否为分隔线（true 时忽略其他呈现属性） |
| `IsChecked` | `bool?` | get | 选中态三态：null / false / true |
| `InputGestureText` | `string` | get | 快捷键提示文本（仅展示） |
| `GroupName` | `string` | get | 分组名：同组渲染分组头；同组可勾选项单选联动 |
| `Children` | `IEnumerable<IMenuItem>` | get | 子菜单项（null/空 = 叶子项；非空 = 子菜单项） |


