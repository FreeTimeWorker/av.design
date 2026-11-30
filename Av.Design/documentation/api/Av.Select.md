# Av.Select

## `Av.Select.IAvSelectDropDownPanel`

> 接口

下拉面板契约：实现此接口的控件可作为 Select.DropDownContent 挂载（AvSelectTable / AvSelectTree 等）。 面板不拥有选中状态机——「用户选了哪个数据对象」通过调用外壳公共 API （SelectSingleItem / ToggleItemSelection）上报；选中集合/值映射/回显/弹层开关均由外壳负责。

| 方法 | 返回 | 说明 |
|---|---|---|
| `ApplyFilter(string filterText)` | `void` | 外壳过滤输入变化时调用（IsFilterEnabled 时）。null/空串 = 清除过滤。 |
| `OnDropDownOpening()` | `void` | 外壳即将打开弹层（可做首屏加载/定位/刷新）。 |
| `OnDropDownClosed()` | `void` | 外壳弹层关闭后调用（清理选中高亮/过滤状态等）。 |


## `Av.Select.Select`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

Select 控件的无障碍和键盘导航支持

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DisplayFormatter` | `Func<object, string>` | get; set | 自定义显示文本函数（可选）。非空时优先于 Av.Select.Select.DisplayMember 与 `ToString()`： 入参为选中项数据对象（单选回显、多选 Tag、本地过滤文本统一走此函数），返回 null 则回退到 Av.Select.Select.DisplayMember／`ToString()`。用于"下拉表格里选中一行，但显示文本不由单个属性决定" 的场景（如"名称（编码）"、隐藏列参与拼接）。 |
| `IsClearEnabled` | `bool` | get; set | 是否显示一键清除按钮。默认 `true`。 |
| `ClearIconBrush` | `IBrush` | get; set | 清除按钮的图标画刷。默认 `Gray`；可被主题覆盖。 |
| `ItemsSource` | `IEnumerable` | get; set | 下拉数据源。双向绑定。 |
| `DisplayMember` | `string` | get; set | 显示文本取源对象的哪个属性名（如 `"Name"`）；不设时回退 `ToString()`。 |
| `ValueMember` | `string` | get; set | 选中值取源对象的哪个属性名；不设时选中值即源对象本身。配合 Av.Select.Select.SelectedValue / Av.Select.Select.SelectedValues 使用。 |
| `IsMultiSelect` | `bool` | get; set | 是否多选。默认 `false`。多选时选中项进入 Av.Select.Select.SelectedItems / Av.Select.Select.SelectedValues，并以标签（Tag）形式呈现。 |
| `Placeholder` | `string` | get; set | 未选中时的占位提示文字。默认 `"请选择..."`。 |
| `ItemTemplate` | `IDataTemplate` | get; set | 自定义项目模板 |
| `DropDownContent` | `object` | get; set | 外部内容宿主（让位模式）：null = 既有 ItemsControl 列表路径（逐字节不变）； 非 null = Popup 列表区让位给该内容（通常为实现 IAvSelectDropDownPanel 的面板控件，如 AvSelectTable）。 |
| `DropDownContentTemplate` | `IDataTemplate` | get; set | 可选包装模板：把 DropDownContent 套上面板容器/宽度后再放入 Popup 列表区。 |
| `SelectedItem` | `object` | get; set | 单选时的当前选中项。双向绑定。 |
| `SelectedItems` | `ObservableCollection<object>` | get; set | 多选时的选中项集合。双向绑定；传入可观察集合可在控件内增删选中时同步回视图模型。 |
| `SelectedValue` | `object` | get; set | 单选时的当前选中值（由 Av.Select.Select.ValueMember 从选中项解析得出）。双向绑定。 |
| `SelectedValues` | `ObservableCollection<object>` | get; set | 多选时的选中值集合（由 Av.Select.Select.ValueMember 逐项解析得出）。双向绑定。 |
| `IsDropDownOpen` | `bool` | get; set | 下拉面板是否展开。默认 `false`。 |
| `DropDownWidth` | `double` | get; set | 下拉面板宽度。默认 `NaN`，即跟随控件自身宽度。 |
| `MaxDropDownHeight` | `double` | get; set | 下拉面板最大高度。默认 300，超出后列表本身滚动。 |
| `DropDownHorizontalAlignment` | `HorizontalAlignment` | get; set | 下拉面板相对控件的水平对齐方式。默认 `Left`。 |
| `DropDownContentAlignment` | `HorizontalAlignment` | get; set | 下拉面板内部内容的水平对齐方式。默认 `Left`。 |
| `DropDownHorizontalOffset` | `double` | get; set | 下拉面板的水平偏移（像素）。默认 0。 |
| `DropDownVerticalOffset` | `double` | get; set | 下拉面板的垂直偏移（像素）。默认 0。 |
| `ItemHeight` | `double` | get; set | 下拉项高度（像素）。默认 32。 |
| `ItemFontSize` | `double` | get; set | 下拉项字号。默认 14。 |
| `ItemFontFamily` | `FontFamily` | get; set | 下拉项字体。默认 `FontFamily.Default`。 |
| `ItemFontWeight` | `FontWeight` | get; set | 下拉项字重。默认 `Normal`。 |
| `ItemPadding` | `Thickness` | get; set | 下拉项内边距。默认 (12, 6)。 |
| `ItemMargin` | `Thickness` | get; set | 下拉项外边距。默认 (0, 1)。 |
| `ItemBackground` | `IBrush` | get; set | 下拉项背景。默认透明。 |
| `ItemHoverBackground` | `IBrush` | get; set | 下拉项悬停背景。默认半透明蓝。 |
| `ItemForeground` | `IBrush` | get; set | 下拉项文字颜色。默认黑。 |
| `ItemSeparatorBrush` | `IBrush` | get; set | 下拉项之间分隔线的画刷。默认浅灰；需 Av.Select.Select.ItemSeparatorThickness 大于 0 才可见。 |
| `ItemSeparatorThickness` | `double` | get; set | 下拉项之间分隔线的粗细（像素）。默认 0，即不显示分隔线。 |
| `FilterText` | `string` | get; set | 筛选关键字（双向绑定）。设置后按 Av.Select.Select.DisplayMember 指定的属性（未设时按 `ToString()`）过滤候选列表。 |
| `IsFilterEnabled` | `bool` | get; set | 是否启用筛选功能。默认 `true`。 |
| `SelectionChangedCommand` | `ICommand` | get; set | 选择变化时执行的命令（等价于订阅 Av.Select.Select.SelectionChanged，便于 MVVM 绑定）。 |
| `SelectionChangedCommandParameter` | `object` | get; set | 传给 Av.Select.Select.SelectionChangedCommand 的参数。 |
| `TagBorderBrush` | `IBrush` | get; set | 多选标签的边框画刷。默认浅灰 `#FFCCCCCC`。 |
| `TagBackgroundBrush` | `IBrush` | get; set | 多选标签的背景画刷。默认淡灰 `#FFF5F5F5`。 |
| `TagForegroundBrush` | `IBrush` | get; set | 多选标签的文字画刷。默认深灰 `#FF333333`。 |
| `TagCloseButtonForegroundBrush` | `IBrush` | get; set | 标签关闭按钮的图标画刷。默认中灰 `#FF888888`。 |
| `TagCloseButtonPointerOverBackgroundBrush` | `IBrush` | get; set | 标签关闭按钮的悬停背景画刷。默认轻微黑透明 `#22000000`。 |
| `ItemSelectedBackground` | `IBrush` | get; set | 下拉项选中态的背景画刷。默认半透明蓝。 |
| `KeyboardHighlightBackground` | `IBrush` | get; set | 键盘导航高亮项的背景画刷（方向键移动时）。默认半透明蓝。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectionChanged` | `EventHandler<SelectionChangedEventArgs>` | 选择发生变化时触发（冒泡路由事件）。事件参数含 `AddedItems` / `RemovedItems`。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Focus()` | `bool` | 程序化设置焦点到控件 |
| `ResetKeyboardNavigation()` | `void` | 重置键盘导航状态 |
| `GetItemDisplayText(object item)` | `string` | 按 Av.Select.Select.DisplayFormatter → Av.Select.Select.DisplayMember → `ToString()` 解析某个数据项的 显示文本（单选回显、多选 Tag、本地过滤、以及让位面板的提交参数共用同一口径）。 |
| `ValidateSelectionConsistency()` | `void` | 验证选择状态一致性 - 用于调试 |
| `GetHost(AvaloniaObject element)` | `Select` | 读取注入在内容控件上的 Select 外壳引用。让位面板（`AvSelectTable` 等）用它回调外壳的 Av.Select.Select.SelectSingleItem(System.Object) / Av.Select.Select.ToggleItemSelection(System.Object) 来上报选中动作。 |
| `SetHost(AvaloniaObject element, Select value)` | `void` | 由 Select 外壳在把 `DropDownContent` 挂入 Popup 时调用，注入自身引用； 内容卸载或切走时应置 `null`，避免面板持有悬空引用。 |
| `SelectSingleItem(object item)` | `void` | 单选模式下选中指定项：更新显示文本、收起下拉，并触发 Av.Select.Select.SelectionChanged 与 Av.Select.Select.SelectionChangedCommand。多选模式下不做任何事（直接返回）。 |
| `ToggleItemSelection(object item)` | `void` | 多选模式下切换指定项的选中态（已选则取消、未选则选中）；单选模式下不做任何事。 内部走与 CheckBox 相同的选择入口，因此行点击与勾选的行为、事件时机一致。 |

**依赖属性字段**（45 个，均与同名属性一一对应）：`HostProperty`、`ItemSelectedBackgroundProperty`、`IsClearEnabledProperty`、`ClearIconBrushProperty`、`ItemsSourceProperty`、`DisplayMemberProperty`、`DisplayFormatterProperty`、`ValueMemberProperty`、`IsMultiSelectProperty`、`PlaceholderProperty`、`ItemTemplateProperty`、`DropDownContentProperty`、`DropDownContentTemplateProperty`、`SelectedItemProperty`、`SelectedItemsProperty`、`SelectedValueProperty`、`SelectedValuesProperty`、`IsDropDownOpenProperty`、`DropDownWidthProperty`、`MaxDropDownHeightProperty`、`DropDownHorizontalAlignmentProperty`、`DropDownContentAlignmentProperty`、`DropDownHorizontalOffsetProperty`、`DropDownVerticalOffsetProperty`、`ItemHeightProperty`、`ItemFontSizeProperty`、`ItemFontFamilyProperty`、`ItemFontWeightProperty`、`ItemPaddingProperty`、`ItemMarginProperty`、`ItemBackgroundProperty`、`ItemHoverBackgroundProperty`、`ItemForegroundProperty`、`ItemSeparatorBrushProperty`、`ItemSeparatorThicknessProperty`、`FilterTextProperty`、`IsFilterEnabledProperty`、`SelectionChangedCommandProperty`、`SelectionChangedCommandParameterProperty`、`TagBorderBrushProperty`、`TagBackgroundBrushProperty`、`TagForegroundBrushProperty`、`TagCloseButtonForegroundBrushProperty`、`TagCloseButtonPointerOverBackgroundBrushProperty`、`KeyboardHighlightBackgroundProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectionChangedEvent` | `RoutedEvent<SelectionChangedEventArgs>` | 选择发生变化时触发（冒泡路由事件）。事件参数含 `AddedItems` / `RemovedItems`。 |


## `Av.Select.SelectDisplayTextConverter`

> 类

Select显示文本转换器 - 支持MultiBinding

| 方法 | 返回 | 说明 |
|---|---|---|
| `Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture)` | `object` | 把值转成显示文本。  `values[0]`   = 源对象；  `values[1]`  （或   `parameter`  ）= 显示成员名；   `values[2]`   = 自定义显示函数（可选，  `Func<object?, string?>`  ，优先于成员名）。 都未指定、或取属性失败时，回退为   `ToString()`  。 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `Instance` | `SelectDisplayTextConverter` | 共享实例（单例）：模板绑定复用同一个转换器，避免每次绑定新建对象。 |


## `Av.Select.SelectHelper`

> 类 · 静态类

Select 控件的样式辅助类

| 方法 | 返回 | 说明 |
|---|---|---|
| `ApplyDefaultItemStyle(Select select)` | `void` | 应用默认项样式 |
| `ApplyCompactItemStyle(Select select)` | `void` | 应用紧凑项样式 |
| `ApplySpacedItemStyle(Select select)` | `void` | 应用宽松项样式 |
| `ApplyLargeItemStyle(Select select)` | `void` | 应用大字体样式 |
| `ApplyCustomColorTheme(Select select, IBrush hoverBrush, IBrush foregroundBrush)` | `void` | 应用自定义颜色主题 |
| `ResetToDefaultStyle(Select select)` | `void` | 重置样式到默认值 |


## `Av.Select.SelectItem`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

Select 下拉项控件 - 纯展示组件

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsSelected` | `bool` | get; set | 是否被选中 |
| `Text` | `string` | get; set | 显示文本 |
| `ShowCheckBox` | `bool` | get; set | 是否显示复选框（多选模式）。 兼容保留：多选/单选下拉项视觉已统一为"选中=主题色文字+右端勾"（SelectItemContainer 容器 负责 :selected/:highlighted 状态伪类），默认模板不再渲染复选框，外部自定义模板可继续读取该属性。 |
| `HoverBackground` | `IBrush` | get; set | 悬停背景色 |
| `PressedBackground` | `IBrush` | get; set | 按下背景色 |
| `ContentAlignment` | `HorizontalAlignment` | get; set | 内容对齐方式 |
| `CornerRadius` | `CornerRadius` | get; set | 圆角 |

**依赖属性字段**（7 个，均与同名属性一一对应）：`IsSelectedProperty`、`TextProperty`、`ShowCheckBoxProperty`、`HoverBackgroundProperty`、`PressedBackgroundProperty`、`ContentAlignmentProperty`、`CornerRadiusProperty`


## `Av.Select.SelectItemContainer`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

Select 下拉项容器——承载下拉项内容（默认 SelectItem / 用户 ItemTemplate / 多选补复选框组合）， 以伪类统一暴露选中与键盘高亮状态，视觉全部由样式驱动，取代早期"裸 Border + 代码刷背景"方案。 

 伪类契约：:pointerover（系统自动）/ :selected（选中）/ :highlighted（键盘导航焦点项）。 组件内置样式仅对 

`custom`

 类容器兜底绘制 hover 中性底与选中淡主题底；默认 SelectItem 内容 （选中自绘 accent 文字 + 勾）与模板内自含状态表达（CheckBox/SelectItem）的项不加该类，由内容自绘。 应用/页面级样式可直接命中 SelectItemContainer 的 :selected / :highlighted / :pointerover 覆盖选中视觉。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsSelected` | `bool` | get; set | 是否选中（与 Select 选中状态同步）→ :selected 伪类。 |
| `IsHighlighted` | `bool` | get; set | 是否键盘导航高亮（焦点项）→ :highlighted 伪类（视觉由 Select 键盘导航代码托管）。 |

**依赖属性字段**（2 个，均与同名属性一一对应）：`IsSelectedProperty`、`IsHighlightedProperty`


## `Av.Select.SelectItemIsSelectedAdvancedConverter`

> 类

新版：同时支持单选与多选的 IsSelected 计算 values: [ IsMultiSelect(bool), SelectedItems(IEnumerable), SelectedItem(object), CurrentItem(object) ]

| 方法 | 返回 | 说明 |
|---|---|---|
| `Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture)` | `object` | 判断下拉项是否处于选中态（当前模板，单选/多选通用）。   `values[0]`   = IsMultiSelect、  `values[1]`   = SelectedItems、  `values[2]`   = SelectedItem、  `values[3]`   = 当前项。 多选按集合包含判断，单选按相等判断；参数不足或当前项为空时返回   `false`  。 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `Instance` | `SelectItemIsSelectedAdvancedConverter` | 共享实例（单例）：模板绑定复用同一个转换器。 |


## `Av.Select.SelectItemIsSelectedConverter`

> 类

Select项目选中状态转换器 - 仅用于旧模板（多选）

| 方法 | 返回 | 说明 |
|---|---|---|
| `Convert(IList<object> values, Type targetType, object parameter, CultureInfo culture)` | `object` | 判断下拉项是否处于选中态（旧模板，仅多选）。   `values[0]`   = 选中项集合，  `values[1]`   = 当前项；集合为空或项为空时返回   `false`  。 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `Instance` | `SelectItemIsSelectedConverter` | 共享实例（单例）：模板绑定复用同一个转换器。 |


