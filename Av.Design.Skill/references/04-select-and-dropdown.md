# 数据选择类控件（下拉选择 / 下拉表格 / 下拉树 / 下拉菜单）

> 何时看这份：要写"从一批候选里选值"的界面（下拉列表、下拉表格、下拉树、动作菜单）时。
> 涉及组件：`Select`、`SelectItem`、`SelectItemContainer`、`AvSelectTable`、`AvSelectTree`、`AvDropdown`、`AvMenuItem`、`AvSubMenu`、`AvMenuSeparator`

**命名空间与元素名**（统一 `xmlns:av="https://av.design/ui"`）：

| C# 类型 | XAML 元素 | C# 命名空间 |
|---|---|---|
| `Av.Select.Select` | **`Select`**（无 Av 前缀） | `Av.Select` |
| `Av.Select.SelectItem` / `SelectItemContainer` | `SelectItem` / `SelectItemContainer` | `Av.Select` |
| `Av.SelectTable.AvSelectTable` | `AvSelectTable` | `Av.SelectTable` |
| `Av.SelectTree.AvSelectTree` | `AvSelectTree` | `Av.SelectTree` |
| `Av.Dropdown.Controls.AvDropdown` / `AvMenuItem` / `AvSubMenu` / `AvMenuSeparator` | 同名 | `Av.Dropdown.Controls` |

> ⚠️ 包 README 里的 `<av:AvSelect .../>` 是**文档 bug**：`Av.Select` 里没有 `AvSelect` 类型，正确写法 `<av:Select .../>`。
> `Av.Select`、`Av.SelectTable`、`Av.SelectTree` 三个程序集把**整层命名空间**登记进了 `av:`，所以它们的枚举/事件参数/模型（如 `SelectTableFilterMode`、`AvSelectTableQuery`）XAML 里可直接写 `av:` 前缀。
> 但 `Av.Dropdown` **只注册了控件命名空间 `Av.Dropdown.Controls`**：`Av.Dropdown.Enums.*`（`DropdownTrigger`/`DropdownPlacement`）、`Av.Dropdown.Events.ItemClickedEventArgs`、`Av.Dropdown.Models.IMenuItem`、`Av.SelectTree.Search.IAvSelectTreeSearchProvider` 都不在 `av:` 里，只能 C# 用（XAML 要引用就得自己写 `clr-namespace:...;assembly=...`）。
> 影响：`Trigger="Hover"`、`Placement="BottomRight"` 这类**字符串枚举值写法不受影响**（走 XAML 值转换），但 `{x:Static av:DropdownTrigger.Hover}`、样式选择器里的 `av:DropdownPlacement`、以及 `DataType="av:ItemClickedEventArgs"` 这类写法**会解析失败**。

## 一、怎么选（选型）

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 少量固定选项，单选或多选，带搜索/清除 | `Select` | 只给 `ItemsSource` + `DisplayMember`/`ValueMember` 就能用；多选自动出 Tag |
| 选项是**表格行/多列**，要跨列搜索 | `Select` + `AvSelectTable`（放进 `Select.DropDownContent`） | 外壳管选中状态机/回显，面板管展示 + 过滤 |
| 选项量大、要**服务端分页/筛选/总数** | 同上 + `FilterMode="Server"` + `ItemsLoader` | 关键字防抖下发 + 滚动触底累积 + 条件（Conditions）下发 |
| 选项是**层级树**，要拼音/编码检索 | `Select` + `AvSelectTree` | 扁平 `Id`/`ParentId` 建树 + 命中保树 + 全拼/简拼 |
| **动作菜单**（执行命令，不是选值） | `AvDropdown` | 触发框 + `AvMenuItem`/`IMenuItem` 菜单，支持多级 |
| 给任意按钮挂菜单（"更多操作"） | `AvDropdown` 附加属性 `AvDropdown.Menu` | 宿主无需被包裹 |

一句话边界：**`Select` 是"选值"，`AvDropdown` 是"执行动作"**；把菜单项当选项用会丢掉值映射/回显/Tag 这一整套。

---

## 二、`Select`（+ `SelectItem` / `SelectItemContainer`）

**要点**：`Select` 本体同时是单选/多选控件（`IsMultiSelect` 切换），显示文本取自 `DisplayMember`（未设时回退 `ToString()`），选中值取自 `ValueMember`（未设时选中值即源对象本身）；多选以 Tag 呈现，选中项写入 `SelectedItems`/`SelectedValues`。`SelectItem` 是下拉项**内容**控件，`SelectItemContainer` 是下拉项**容器**（承载内容并暴露 `:selected`/`:highlighted`）。

### 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | null | 下拉数据源（双向绑定）。 |
| `DisplayMember` | `string` | null | 显示文本取源对象的哪个属性名；不设回退 `ToString()`。 |
| `ValueMember` | `string` | null | 选中值取哪个属性名；配合 `SelectedValue`/`SelectedValues`。 |
| `IsMultiSelect` | `bool` | `false` | 多选；选中项进 `SelectedItems`/`SelectedValues` 并以 Tag 呈现。 |
| `SelectedItem` | `object` | null | 单选当前项。双向绑定。 |
| `SelectedItems` | `ObservableCollection<object>` | 空集合（构造时创建） | 多选选中项。双向绑定。 |
| `SelectedValue` | `object` | null | 单选当前值（由 `ValueMember` 解析）。双向绑定。 |
| `SelectedValues` | `ObservableCollection<object>` | 空集合 | 多选选中值的**派生**集合。双向绑定。 |
| `Placeholder` | `string` | `"请选择..."` | 未选中时的占位提示。 |
| `IsFilterEnabled` | `bool` | `true` | 是否启用筛选输入（单选=直接在触发框输入；多选=独立筛选框）。 |
| `FilterText` | `string` | null | 筛选关键字（双向绑定）；配合 `DisplayMember`（未设按 `ToString()`）过滤。 |
| `IsClearEnabled` | `bool` | `true` | 显示一键清除按钮；`ClearIconBrush` 改图标色。 |
| `IsDropDownOpen` | `bool` | `false` | 下拉面板是否展开（双向）。 |
| `DropDownWidth` | `double` | `NaN` = 跟随控件宽 | 下拉面板宽度。 |
| `MaxDropDownHeight` | `double` | `300` | 面板最大高度，超出后列表内滚动。 |
| `DropDownHorizontalAlignment` / `DropDownContentAlignment` | `HorizontalAlignment` | 均 `Left` | 面板相对控件的水平对齐 / 面板内部内容对齐。 |
| `DropDownHorizontalOffset` / `DropDownVerticalOffset` | `double` | `0` | 面板像素偏移。 |
| `ItemHeight` / `ItemFontSize` | `double` | `32` / `14` | 下拉项行高 / 字号；`ItemFontFamily`、`ItemFontWeight` 同理。 |
| `ItemPadding` / `ItemMargin` | `Thickness` | `(12,6)` / `(0,1)` | 下拉项内边距 / 外边距。 |
| `ItemBackground` / `ItemHoverBackground` / `ItemForeground` / `ItemSelectedBackground` | `IBrush` | 透明 / 半透明蓝 / 黑 / 半透明蓝 | 下拉项常态、悬停、文字、选中底色。 |
| `ItemSeparatorThickness` / `ItemSeparatorBrush` | `double` / `IBrush` | `0` / 浅灰 | 分隔线粗细（0=不显示）/ 颜色。 |
| `TagBorderBrush` / `TagBackgroundBrush` / `TagForegroundBrush` / `TagCloseButtonForegroundBrush` / `TagCloseButtonPointerOverBackgroundBrush` | `IBrush` | 浅灰 `#FFCCCCCC` / 淡灰 `#FFF5F5F5` / 深灰 `#FF333333` / 中灰 `#FF888888` / `#22000000` | 多选 Tag 的五种画刷。 |
| `KeyboardHighlightBackground` | `IBrush` | 半透明蓝 | 键盘导航高亮项底色。 |
| `ItemTemplate` | `IDataTemplate` | null | 自定义下拉项模板（null = 默认 `SelectItem` 内容）。 |
| `DropDownContent` | `object` | null | **让位扩展点**：非 null 时弹层列表区让位给该内容（`AvSelectTable`/`AvSelectTree`/自定义 `IAvSelectDropDownPanel`）。 |
| `DropDownContentTemplate` | `IDataTemplate` | null | 可选包装模板：把 `DropDownContent` 套面板容器/宽度后再放进弹层。 |
| `SelectionChangedCommand` / `SelectionChangedCommandParameter` | `ICommand` / `object` | null | MVVM 版 `SelectionChanged`；未设参数时命令收到 `SelectionChangedEventArgs`。 |
| `DisplayFormatter` | `Func<object?, string?>` | null | **自定义显示文本函数**（v0.8 新增）：入参是选中项数据对象，非空时优先于 `DisplayMember` 与 `ToString()`；返回 `null`/空串视为"未处理"回退。单选回显、多选 Tag、下拉项文本、本地过滤文本都走它。适合"名称（编码）"这类拼出来的显示值（在下拉表格里最常用）。 |

**事件**：`SelectionChanged`（冒泡路由事件，参数 `SelectionChangedEventArgs`，含 `AddedItems`/`RemovedItems`）。

**方法**：`Focus()`、`ResetKeyboardNavigation()`、`ValidateSelectionConsistency()`（调试用）；`GetItemDisplayText(object?)`（按 `DisplayFormatter` → `DisplayMember` → `ToString()` 解析某数据项的显示文本）；面板侧另有 `SelectSingleItem(object)`（仅单选生效）、`ToggleItemSelection(object)`（仅多选生效）、`GetHost/SetHost(AvaloniaObject, Select)`（面板注入/取外壳引用）。

### `SelectItem`（下拉项内容）与 `SelectItemContainer`（下拉项容器）

| 成员 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `SelectItem.Text` | `string` | null | 显示文本。 |
| `SelectItem.IsSelected` | `bool` | `false` | 选中态：驱动"主题色文字 + 右端勾"。 |
| `SelectItem.ShowCheckBox` | `bool` | `false` | **兼容保留**：默认模板已不渲染复选框（选中视觉统一为文字变色+勾），自定义模板可继续读。 |
| `SelectItem.HoverBackground` / `PressedBackground` | `IBrush` | — | 悬停 / 按下背景。 |
| `SelectItem.ContentAlignment` / `CornerRadius` | `HorizontalAlignment` / `CornerRadius` | `Left` / `4` | 内容对齐 / 圆角。 |
| `SelectItemContainer.IsSelected` / `IsHighlighted` | `bool` | `false` | 同步为 `:selected` / `:highlighted` 伪类。 |

### 显示文本与选中态转换器

| 转换器 | 用途 | 输入契约 |
|---|---|---|
| `SelectDisplayTextConverter.Instance` | 把源对象转成显示文本（默认模板用它做 `MultiBinding`） | `values[0]`=源对象，`values[1]`（或 `parameter`）=显示成员名；取属性失败回退 `ToString()` |
| `SelectItemIsSelectedAdvancedConverter.Instance` | 判断项是否选中，**单选/多选通用** | `values[0]`=IsMultiSelect、`[1]`=SelectedItems、`[2]`=SelectedItem、`[3]`=当前项；参数不足返回 `false` |
| `SelectItemIsSelectedConverter.Instance` | 判断项是否选中，**仅旧模板/多选** | `values[0]`=选中项集合，`values[1]`=当前项 |

`SelectHelper`（静态类）提供成套项样式快捷调用：`ApplyDefaultItemStyle` / `ApplyCompactItemStyle` / `ApplySpacedItemStyle` / `ApplyLargeItemStyle` / `ApplyCustomColorTheme(select, hoverBrush, foregroundBrush)` / `ResetToDefaultStyle`——效果与直接设 `Item*` 属性等价，XAML 里设属性即可，一般不必调。

### 伪类

`Select` 外壳**没有**自定义伪类（api 文档未列、源码也未注册）；外观定制走上面那批 `Item*`/`Tag*`/`ClearIconBrush` 属性。
真正可用于样式的状态钩子在容器与项上（**契约见下，api 文档只在 `SelectItemContainer` 说明里点出，其余取自组件样式源码**）：

| 元素 | 可用伪类 | 说明 |
|---|---|---|
| `SelectItemContainer` | `:selected`、`:highlighted`、`:pointerover`（系统自动） | 选中 / 键盘导航高亮 / 悬停；带 `custom` 类的容器由组件兜底绘制 hover 中性底与选中淡主题底 |
| `SelectItem` | `:pointerover`（系统自动） | 默认项内容；选中视觉由样式按 `IsSelected=true` 属性选择器（而非伪类）驱动。样式里另有 `SelectItem:pressed` 选择器（组件未显式注册该伪类，是否命中未实测） |

```xml
<!-- App.axaml（该文件需声明 xmlns:av="https://av.design/ui"）：覆盖"自带模板项"的选中底色 -->
<Style Selector="av|SelectItemContainer.custom:selected">
  <Setter Property="Background" Value="#1A3B82F6"/>
</Style>
```

### 示例

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="using:MyApp.ViewModels">

  <!-- 单选：DisplayMember 决定显示文本，ValueMember 决定 SelectedValue 取值 -->
  <av:Select ItemsSource="{Binding Materials}"
             DisplayMember="Name"
             ValueMember="Code"
             SelectedValue="{Binding SelectedCode, Mode=TwoWay}"
             Placeholder="请选择物料"
             Width="240"/>

  <!-- 多选：SelectedItems 必须与 VM 的 ObservableCollection<object> 双向绑定 -->
  <av:Select ItemsSource="{Binding Materials}"
             DisplayMember="Name"
             ValueMember="Code"
             IsMultiSelect="True"
             SelectedItems="{Binding SelectedItems, Mode=TwoWay}"
             SelectionChangedCommand="{Binding SelectionChangedCommand}"
             IsFilterEnabled="True"
             Width="320"
             MaxDropDownHeight="400"/>

  <!-- 自定义项模板：模板根放 SelectItem，外壳会同步它的 IsSelected（自动出"变色+勾"） -->
  <av:Select ItemsSource="{Binding Materials}" DisplayMember="Name" Width="320">
    <av:Select.ItemTemplate>
      <DataTemplate x:DataType="vm:Material">
        <av:SelectItem Text="{Binding Name}" ContentAlignment="Left"/>
      </DataTemplate>
    </av:Select.ItemTemplate>
  </av:Select>
</UserControl>
```

```csharp
// VM：单选值 / 多选集合（集合类型必须兼容 ObservableCollection<object>）
public ObservableCollection<Material> Materials { get; } = new();
public ObservableCollection<object> SelectedItems { get; } = new();
public string? SelectedCode { get; set; }

// 命令没设 SelectionChangedCommandParameter 时，参数就是 SelectionChangedEventArgs
[RelayCommand]
private void SelectionChanged(SelectionChangedEventArgs e)
{
    var added = string.Join("、", e.AddedItems.OfType<Material>().Select(m => m.Name));
}
```

### 坑（`Select`）

- **元素名是 `Select`**：写成 `<av:AvSelect/>`（README 的错例）直接编译不过。
- **多选的"值"由 `SelectedItems`（对象集合）承载**，且 VM 侧集合类型必须能赋给 `ObservableCollection<object>`：写成 `ObservableCollection<Material>` 的绑定不成立（类型转换失败）→ 控件内部照常用自己的集合（Tag 正常显示），但 **VM 永远收不到勾选结果**。`SelectedValues` 是外壳按 `ValueMember` 从 `SelectedItems` **派生**出来的结果集合（只在模板首次应用时反向回填一次）；所以要回显/取结果就写 `SelectedItems`，或者干脆在 `SelectionChanged` 里读 `Select.SelectedItems`（示例工程就是这种写法）。
- **值回显有顺序要求**：`SelectedValue`→`SelectedItem` 的解析发生在**模板应用时**与 **`SelectedValue` 变化时**，且要求 `ItemsSource` 已包含该值。异步加载数据的场景如果先赋了 `SelectedValue`、之后才到位 `ItemsSource`，触发框可能不回显（源码行为，未实测）。规避：数据到位后重新赋一次 `SelectedValue`，或改绑 `SelectedItem`/`SelectedItems`。
- **单选 + `IsFilterEnabled=true` 时，筛选输入框就是触发框本身**：打开面板时外壳会清空 `FilterText` 并恢复全量，关闭时把输入框切回只读并显示已选项。因此单选下 `FilterText` 双向绑定只在"面板打开期间"有意义（多选才是常驻的独立筛选框）。
- `IsFilterEnabled=false` + 多选：筛选输入框被直接隐藏，没有输入通道。
- **清除按钮与展开箭头互斥**：有选中且 `IsClearEnabled=true` 时，箭头位置被清除按钮替换。
- **让位模式（`DropDownContent` 非空）后，外壳不再做本地过滤**：`ItemsSource` 归面板所有，外壳只把过滤输入转发给面板；此时给外壳设 `ItemsSource` 没有意义。
- `DisplayMember` 未设时，显示、过滤、Tag 文本全走 `ToString()`——数据类不写 `ToString()` 就会显示类型名。
- 自定义 `ItemTemplate` 的状态由外壳兜底，不要自己用 XAML `MultiBinding` + `SelectItemIsSelectedConverter` 绑 `SelectItem.IsSelected`：`SelectedItems` 是同一集合实例，集合内容增删不触发 `MultiBinding` 重算，多选勾选后选中视觉**不会更新**（源码注释明确说明）。要自绘就把 `SelectItem` 当模板根，或直接命中 `SelectItemContainer` 的 `:selected`。
- `ItemTemplate` 内自带 `CheckBox` 时组件完全让位（不补复选框、不兜底选中底色）；否则多选会自动在行首补复选框，单选则由容器 `custom` 类兜底画 hover/选中底。

---

## 三、`AvSelectTable`（下拉表格）

**要点**：`AvSelectTable` 是**让位面板**（自己也是 `TemplatedControl`），但用法上必须放进 `Select.DropDownContent`（裸面板无外壳时 `Host` 为空，选中不桥接）。它由 `Select`（外壳）+ `Av.DataGrid`（虚拟化）复合而成：**面板只做"展示 + 上报"**，选中状态机/值映射/回显/弹层开关全部归外壳。能力：数据/列直通、`AutoGenerateColumns`、客户端跨列过滤、服务端分页查询（防抖 + 触底累积 + 总数）、L2 条件筛选表单区、加载/错误/空态三态层。

**⚠ 提交语义（v0.8 起）**：两种模式不同，别按"一刀切"猜——
- **单选 = 单击行即选中**（与 `Select` 同语义）：单击写回外壳选中值 + 收起弹层 + 走提交出口；不存在"点了没反应/点了没选中"。想"边筛边选、最后统一确认"就改用**多选**。
- **多选**：勾选即时写回外壳（Tag/`SelectedValues` 实时更新）；需要自己放一个「确定」按钮调 `CommitSelection()` 提交并**收起弹层**（这样筛选中的弹层不会被第一次勾选打断）。
- **提交出口**：提交时抛 `SelectionSubmitted` 事件 / 执行 `SelectionSubmittedCommand`，参数携带**整行对象**（含表格里没显示的隐藏列）、`ValueMember` 提取的值、显示文本——FormItem 里"选了物料要同时回写名称/规格等其它字段"就靠它（见 §示例）。单选单击与多选「确定」都会抛。
- **顶部插槽**：面板**不内置任何按钮**。`FilterFormContent` 是面板顶部常驻插槽，筛选字段和「查询 / 确定」这类按钮都放这里（`Query()` = 主动查询入口），查询类按钮**固定贴弹层右上角**（插槽根用 `Grid ColumnDefinitions="*,Auto"`，右列放按钮）。
- **回车 = 提交筛选表单**：面板内按回车抛 `FilterFormSubmitted`（处理器里复用「查询」按钮的逻辑；**没订阅时面板自己调一次 `Query()`**）。插槽里的下拉正展开时不触发（那时回车是"选中该项"）。
- **面板里的操作不会关弹层**：插槽里放开什么控件都行（下拉/日期/按钮），操作都不关面板——包括"插槽里的下拉选完一项"（2026-09 修根因：嵌套弹层的焦点曾被判成"外部失焦"）。想让用户"边筛边选最后确认"就用多选。
- **版本判据**：没有 `CommitSelection()` = **旧包 ≤0.3.0**（只有 `SelectedValue` 一条出口、拿不到隐藏列，且插槽里放下拉会关面板）；有 `CommitSelection()` 但**没有 `FilterFormSubmitted`** = v0.8 第一轮（提交出口齐了，但回车不查询、面板里的下拉会把弹层关掉）；**有 `FilterFormSubmitted` = v0.8 完整语义**（本文档描述）。

诚实边界：面板键盘导航未做（DataGrid 无键盘语义）。

### 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | null | 表格数据源（客户端模式全量；服务端模式 = 当前已加载结果集，由 loader 回填）。 |
| `Columns` | `ObservableCollection<BaseColumn>` | null | 列集合（`av:Column` / `av:SelectionColumn`）；多选时 DataGrid 会**原位增删**勾选列。 |
| `AutoGenerateColumns` | `bool` | `false` | `true` 且未显式提供 `Columns` 时，按数据项公共可读标量属性自动生成只读文本列（排除 `SelectionBindingPath` 同名属性、集合、索引器）。 |
| `IsMultiple` | `bool` | `false` | 面板声明多选；**最终以外壳 `IsMultiSelect` 为准**（不一致时以外壳为准并告警）。 |
| `SelectionBindingPath` | `string` | `"IsSelected"` | 勾选写回数据对象的属性名（对齐 `SelectionColumn.BindingPath`）。 |
| `SelectedRowVisual` | `bool` | `true` | 打开面板时定位并高亮"当前值所在行"（仅单选）。 |
| `FilterColumns` | `ObservableCollection<string>` | null | 客户端过滤参与列白名单（绑定路径）；null/空 = 所有非勾选列参与。 |
| `FilterMode` | `SelectTableFilterMode` | `Client` | `Client`=本地跨列 Contains；`Server`=Loader 执行。 |
| `CaseSensitive` | `bool` | `false` | 仅作用于客户端过滤。 |
| `DebounceMilliseconds` | `int` | `250` | 服务端模式关键字防抖毫秒数。 |
| `ItemsLoader` | `Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>>` | null | 服务端查询委托；`FilterMode=Server` 且为空 → 操作时报错态（`LoadError`）。 |
| `FilterFormContent` | `object` | null | 面板**顶部插槽**内容（常驻面板顶部，Row0）；null = 不占位。筛选字段与「查询/确定」按钮都放这里，表单所有权归使用方（面板不内置表单渲染器，也不内置按钮）。 |
| `Conditions` | `IReadOnlyList<AvSelectTableCondition>` | null | L2 生效条件组（AND 语义，与关键字合并下发）；**引用替换即触发**重查页 0。 |
| `HeaderRowHeight` / `BodyRowHeight` | `GridLength` | `40px` / `36px` | 透传 DataGrid 行高。 |
| `EmptyText` | `string` | `"无匹配数据"` | 空态文本（无数据 / 过滤无结果共用）。 |
| `RowClickCommand` | `ICommand` | null | 透传 DataGrid 行点击命令（参数 = `{ RowData, Column }`）。 |
| `ItemCheckStatusChangedCommand` | `ICommand` | null | 透传 DataGrid 勾选变化命令（参数 = 行数据对象）。 |
| `SelectionSubmittedCommand` | `ICommand` | null | **提交命令**（参数 = `SelectTableSelectionSubmittedEventArgs`）；与 `SelectionSubmitted` 事件同源，二选一。 |
| `Host`（只读） | `Select` | — | 宿主外壳（随 `DropDownContent` 注入）；裸面板时为空。 |
| `SelectedRows`（只读） | `IReadOnlyList<object>` | 空 | 已选行快照（单选 0/1 项、多选 N 项）：打开面板按外壳当前值对齐、勾选/提交后同步；元素是**原始行对象**，隐藏列可读。 |
| `SelectedRow`（只读） | `object` | null | 单选便捷读（`SelectedRows` 恰好 1 项时返回该行，否则 null）。 |
| `IsLoading`（只读可绑） | `bool` | `false` | 服务端查询在途。 |
| `LoadError`（只读可绑） | `string` | null | 最近一次加载错误；非空时错误覆盖层显示 `"加载失败：{Message}"`。 |
| `TotalCount`（只读可绑） | `int` | `-1` | 服务端总数；`-1` = 尚未成功加载过。 |

**事件**：`LoadCompleted`（`SelectTableLoadCompletedEventArgs`：`TotalCount`、`IsAppend`）、`LoadFailed`（`SelectTableLoadFailedEventArgs`：`Message`、`Exception`）、`SelectionSubmitted`（`SelectTableSelectionSubmittedEventArgs`：`Rows`（整行对象集合，多选清空时为空）、`Row`、`IsMultiSelect`、`Values`（`ValueMember` 提取，未设则行对象本身）、`Value`、`DisplayText`（`DisplayFormatter` → `DisplayMember` → `ToString()` 同口径；多选以「、」连接））、`FilterFormSubmitted`（面板内回车提交筛选表单，无参）。
**方法**：`Query()`（主动查询：Server = 立即用当前关键字 + `Conditions` 重查页 0，不受防抖影响；Client = 按当前关键字重新过滤）、`CommitSelection()`（多选「确定」用：提交并收起，返回 `false` 只在单选且没有高亮行时出现）。面板契约方法（一般不需手调）：`ApplyFilter(string)`、`OnDropDownOpening()`、`OnDropDownClosed()`。

### 枚举与模型

`SelectTableFilterMode`：`Client`(0) 本地跨列 Contains / `Server`(1) 服务端 Loader。

`AvSelectTableFilterOperator`（12 个，**面板只下发模型，服务端负责求值**；客户端模式不使用）：

| 值 | 数值 | 配套 `Value` 形态 |
|---|---|---|
| `Contains` / `StartsWith` | 0 / 1 | 子串 / 前缀文本；`OrdinalIgnoreCase`，左值非字符串不匹配 |
| `Equals` / `NotEquals` | 2 / 3 | 目标单值；**字符串按序数比较（大小写敏感）** |
| `GreaterThan` / `GreaterOrEqual` / `LessThan` / `LessOrEqual` | 4~7 | 边界值；左值需实现 `IComparable` |
| `Between` | 8 | 必须是 `AvSelectTableRangeValue`；两端含，null 端 = 开区间 |
| `In` | 9 | 集合（`IEnumerable`）；命中 = `Equals` 或 `ToString()` 相等 |
| `IsNull` / `IsNotNull` | 10 / 11 | 忽略 `Value`（可为 null，且不会被空值清理丢弃） |

- `AvSelectTableQuery`：`FilterText`（L1 关键字）、`Conditions`（L2 条件组）、`PageIndex`（0 基）、`PageSize`（默认 50）、`SortMember`、`SortAscending`（默认 `false`；面板自身不填排序字段）。
- `AvSelectTableResult`：`Items`（本页数据；页 0 先清空再写入，翻页追加尾部）、`TotalCount`。
- `AvSelectTableCondition`：`Member`（字段路径，必填，支持一层成员如 `"Org.Name"`）、`Operator`、`Value`。
- `AvSelectTableRangeValue`（record）：`Lower` / `Upper`，null 端 = 开区间。

### 异步加载与回显（写错这里最费时间）

数据是**异步拉回来的**，回填分三条独立通道，别混：

1. **触发时机**（面板自管，不需要你调）：
   - 打开面板 → `Loader(PageIndex=0)`；关闭面板 → 取消在途/待发加载、清关键字、清行高亮（下次打开重新定位）。
   - 输入关键字 → 防抖 `DebounceMilliseconds` 后重查页 0（关键字来自**外壳**的过滤输入，外壳 `IsFilterEnabled=false` 就没有该通道）。
   - 滚动触底且 `已加载数 < TotalCount` → 追加下一页，`LoadCompleted` 的 `IsAppend=true`。
   - `Conditions` **引用替换** → 取消在途/待发并按新条件重查页 0（打开面板/关键字重查/翻页都携带该组）。
   - `Loader` 抛错 → `LoadFailed` + `LoadError`（错误覆盖层），恢复后重新输入关键字即可重查。
2. **"值回显"在外壳，与加载无关**：触发框显示的选中值来自 `Select.SelectedValue`/`SelectedItem`（多选 `SelectedItems` → Tag），**Loader 没返回该行也照样显示**。面板打开时只会把"外壳 `SelectedItem` 所在行"设成当前行高亮（`SelectedRowVisual`）——**服务端模式只对已加载结果集定位，不会翻页去找已选值**（源码注释：不翻页寻找已选值）。所以要"打开就能看到当前值/已选值"，得让 Loader 把当前值/已选行放进首屏（例如置顶或按已选排序）。
3. **表内勾选回填（多选）**：勾选真相写在**行数据对象**上，路径 = `SelectionBindingPath`（默认 `IsSelected`）。因此"翻页拉回来的行显示为已勾选"必须由 **Loader 在返回对象上把该属性按已选集合置位**（或把已选对象本身一并返回）；数据对象最好实现 `INotifyPropertyChanged`，勾选态变化才能即时反映。

**上报选中（v0.8 语义，别按老用法猜）**：
- **单选**：行点击 → 面板调 `Host.SelectSingleItem(行数据)`（写外壳选中值 + 回显 + **收起弹层**）+ 抛 `SelectionSubmitted`（整行对象）。也就是说单选"点一行就选中"，没有延迟提交一说。
- **多选**：勾选列切换 → 面板调 `Host.ToggleItemSelection(行数据)`（即时写回外壳，Tag 同步），`SelectedRows` 同步；提交/收起走 `CommitSelection()`（挂在顶部插槽的「确定」按钮上）。
- **要拿整行数据**（含隐藏列）就订阅 `SelectionSubmitted`，不要试图从 `Select.SelectedValue` 反推——`SelectedValue` 只是 `ValueMember` 那一个字段。
- 行点击（非勾选列）在多选下只移动当前行高亮、**不改选择**；勾选列是唯一选择入口。

### 伪类

无。`AvSelectTable` 既没有自定义伪类（api 文档与源码均无），状态通过 `IsLoading` / `LoadError` / `EmptyText` 三个覆盖层与 DataGrid 既有视觉表达；表格配色沿用 Av.DataGrid 的既有令牌。

### 示例

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui">

  <!-- 1) 单选下拉表格：自动列 + 自定义显示文本 + 外壳负责回显；单击行即选中 -->
  <av:Select Width="360" HorizontalAlignment="Left"
             Placeholder="下拉选择物料（单击选中）…"
             DisplayMember="Name"
             DisplayFormatter="{Binding FormatMaterialRow}"
             ValueMember="Code"
             SelectedValue="{Binding SelectedCode, Mode=TwoWay}"
             DropDownWidth="520">
    <av:Select.DropDownContent>
      <av:AvSelectTable ItemsSource="{Binding Materials}" AutoGenerateColumns="True"/>
    </av:Select.DropDownContent>
  </av:Select>

  <!-- 2) 多选 + 显式列 + 顶部插槽「确定」（每个面板用独立的 Columns 实例） -->
  <av:Select Width="420" HorizontalAlignment="Left"
             IsMultiSelect="True" Placeholder="多选物料…"
             DisplayMember="Name" ValueMember="Code"
             DropDownWidth="460">
    <av:Select.DropDownContent>
      <av:AvSelectTable x:Name="MultiPanel" ItemsSource="{Binding Materials}" IsMultiple="True">
        <av:AvSelectTable.Columns>
          <av:Column Header="编码" Binding="Code" Width="120" IsReadOnly="True"/>
          <av:Column Header="名称" Binding="Name" IsReadOnly="True"/>
          <av:Column Header="分类" Binding="Category" Width="120" IsReadOnly="True"/>
        </av:AvSelectTable.Columns>
        <!-- 顶部插槽：面板不内置按钮，勾选后点这里提交并收起；按钮固定贴弹层右上角 -->
        <av:AvSelectTable.FilterFormContent>
          <Grid ColumnDefinitions="*,Auto" Margin="8,4">
            <TextBlock Grid.Column="0" Text="勾选后点「确定」提交" VerticalAlignment="Center" FontSize="12"/>
            <av:AvButton Grid.Column="1" Content="确定" Click="OnMultiCommitClick"/>
          </Grid>
        </av:AvSelectTable.FilterFormContent>
      </av:AvSelectTable>
    </av:Select.DropDownContent>
  </av:Select>

  <!-- 3) 服务端模式 + 顶部插槽筛选表单（「查询」调面板主动查询入口） -->
  <av:Select Width="400" HorizontalAlignment="Left"
             Placeholder="服务端检索…"
             DisplayMember="Name" ValueMember="Code"
             DropDownWidth="460">
    <av:Select.DropDownContent>
      <av:AvSelectTable x:Name="ServerPanel"
                        FilterMode="Server"
                        DebounceMilliseconds="150"
                        ItemsLoader="{Binding ServerLoader}">
        <av:AvSelectTable.FilterFormContent>
          <Grid ColumnDefinitions="*,Auto" Margin="8,4">
            <StackPanel Grid.Column="0" Orientation="Horizontal" Spacing="8">
              <av:AvTextBox x:Name="FilterCategoryBox" Width="120" Placeholder="分类"/>
            </StackPanel>
            <!-- 查询类按钮固定贴弹层右上角；面板不内置按钮 -->
            <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="8" VerticalAlignment="Top">
              <av:AvButton Content="查询" Click="OnQueryClick"/>
              <av:AvButton Content="重置" Click="OnResetConditions"/>
            </StackPanel>
          </Grid>
        </av:AvSelectTable.FilterFormContent>
      </av:AvSelectTable>
    </av:Select.DropDownContent>
  </av:Select>
</UserControl>
```

```csharp
// 显示文本 formatter（放外壳 Select 上；优先级 高于 DisplayMember，返回 null 则回退）
public Func<object?, string?> FormatMaterialRow =>
    item => item is MaterialOption m ? $"{m.Name}（{m.Code}·{m.Category}）" : null;

// Loader：接收查询（关键字 + 条件 + 分页），返回本页 + 总数
public Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>> ServerLoader => async (q, ct) =>
{
    var page = await _service.QueryAsync(q.FilterText, q.Conditions, q.PageIndex, q.PageSize, ct);
    return new AvSelectTableResult { Items = page.Rows, TotalCount = page.Total };
};

// 页面构造里挂一次：面板内回车 = 提交筛选表单（与「查询」按钮走同一条路径）
ServerPanel.FilterFormSubmitted += (_, _) => RunQuery();

// 顶部插槽「查询」：两种触发方式选一种即可（都保证"点一下 = 查一次"）
//  · 条件变了 → 赋 Conditions（引用替换即触发重查页 0）
//  · 条件没变 → Query()（主动重查，不受防抖影响；也可用来"刷新当前结果"）
private void OnQueryClick(object? sender, RoutedEventArgs e) => RunQuery();

private void RunQuery()
{
    ServerPanel.Conditions = new[]
    {
        new AvSelectTableCondition { Member = "Category", Operator = AvSelectTableFilterOperator.Equals, Value = "氮肥" },
        new AvSelectTableCondition
        {
            Member = "Stock", Operator = AvSelectTableFilterOperator.Between,
            Value = new AvSelectTableRangeValue(Lower: 100, Upper: 500)
        },
    };
}

// 「重置」：清条件回全量；条件本来就是空时用 Query() 也能刷新
private void OnResetConditions(object? sender, RoutedEventArgs e) => ServerPanel.Conditions = null;

// 顶部插槽「确定」（多选提交）
private void OnMultiCommitClick(object? sender, RoutedEventArgs e)
{
    if (!MultiPanel.CommitSelection())
    {
        // false = 只会在单选模式下出现（没有高亮行、外壳也没有当前值）
    }
}

// 提交出口：整行数据（含隐藏列）→ 回写表单值 / 显示值 / 其它表单项
private void OnPanelSelectionSubmitted(object? sender, SelectTableSelectionSubmittedEventArgs e)
{
    if (e.Row is MaterialOption row)     // Row = 本行原始对象，表格没显示的列也在
    {
        FormModel.MaterialCode = row.Code;              // 表单值（也可由 FormItem 绑 SelectedValue 自动写）
        FormModel.MaterialDisplay = e.DisplayText;      // 显示值
        FormModel.Spec = $"{row.Unit} / {row.Stock}";   // 给其它表单项赋值
    }
}
```
```csharp
// 挂事件（页面构造里）
MaterialPanel.SelectionSubmitted += OnPanelSelectionSubmitted;
```

### 坑（`AvSelectTable`）

- **必须待在 `Select.DropDownContent` 里**；裸面板只展示、不桥接选中（`Host` 为空）。
- **"点了没反应"先看是不是裸面板**：面板必须待在 `Select.DropDownContent` 里，否则 `Host` 为空、选中不桥接。单选是**单击行即选中**（写外壳 + 收起）；多选勾选即时写 Tag，但收起弹层要靠自己放的「确定」按钮（`CommitSelection()`）。
- **要在提交时拿整行数据（含隐藏列）就订阅 `SelectionSubmitted`**；只依赖 `SelectedValue` 只能拿到 `ValueMember` 一个字段。提交后 `SelectedRows` / `SelectedRow` 也是整行对象。
- `IsMultiple` 与外壳 `IsMultiSelect` 不一致时**以外壳为准并告警**——建议只设外壳，或两边同时设。
- **`Columns` 实例不要跨面板共享**：多选时 DataGrid 会原位增删勾选列（`SelectionColumn`），共用实例会互相污染；每个面板给独立实例。多选 + 自动列也可用（`IsMultiple="True"` + `AutoGenerateColumns="True"`）。
- **L2 条件只对 `FilterMode=Server` 生效**：客户端模式没有本地条件求值器，`Conditions` 被忽略。要"关闭过滤"用外壳 `IsFilterEnabled=false`，而不是把 `FilterColumns` 设空——`FilterColumns` 空/null 表示**所有非勾选列都参与**。
- 操作符语义不一致：`Contains`/`StartsWith` 大小写不敏感（`OrdinalIgnoreCase`），`Equals`/`NotEquals` 对字符串**大小写敏感**；面板 `CaseSensitive` 只作用于客户端本地过滤。
- 条件为空会被静默丢弃：`Member` 空、或（非 `IsNull`/`IsNotNull` 且值 null/空白）的条件在下发前被清理。
- **弹层尺寸两层控制**：宽度看外壳 `DropDownWidth`（NaN=跟随控件），高度受外壳 `MaxDropDownHeight`（默认 300）封顶；面板自身还有尺寸约束（Gallery 说明：默认 Min 240 / Max 560 / MinH 96 / MaxH 300，可用 `MaxWidth`/`MaxHeight` 覆盖）。要宽表就**同时**设面板 `MaxWidth` 与外壳 `DropDownWidth`，否则面板被压窄或弹层留白。
- 大表靠 DataGrid 行虚拟化（≥80 行 + 像素行高自动启用），不用手写分页来"提速"；服务端分页是为了网络与总量，不是为了渲染。
- **"在面板里选一下筛选下拉，整个弹层就关了"**：旧包缺陷（让位面板里再挂弹层时，焦点被误判成"面板外失焦"），2026-09 在外壳 `Select` 侧修根因——**含 `FilterFormSubmitted` 的包已修**。升级即可，不必再把筛选表单挪出弹层。
- **"回车不查询"**：回车只有订阅了 `FilterFormSubmitted`（或没订阅时面板自己 `Query()`）才有反应；如果你的表单值需要组装成 `Conditions`，务必订阅它并复用「查询」按钮的逻辑，否则面板只会按**当前**条件重查一次。注意回车只在**面板内部**生效，外壳那个关键字输入框不在管辖内。
- 多选勾选框/首行联动类视觉问题属 DataGrid 侧（2026-09-19 修过两处：命中解析取到勾选框模板 Border 导致"勾任意行都连带切首行"、勾选框被按下与释放各切一次"点不动"）——升级包版本即可，不用在业务层绕。
- "确定/查询"按钮**别放弹层左下或左下角横排**：用户口径是**贴弹层右上角**（插槽根 `Grid ColumnDefinitions="*,Auto"`，右列放按钮）；面板不会替你摆位置（它不内置按钮）。

---

## 四、`AvSelectTree`（下拉树）

**要点**：与 `AvSelectTable` 同契约的下拉树面板：`Select`（外壳）+ `Av.Tree`（虚拟化）+ 中文检索。数据必须是**扁平**行（`Id`/`ParentId` 字段建树，无匹配父的节点按根处理），不是嵌套 children。默认检索规则 = 参与列"原文 / 全拼 / 简拼"（TinyPinyin）+ 附带列，命中即**保树**（命中行 ∪ 祖先闭包 = 可见树）。

### 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | null | 扁平树数据（`Id`/`ParentId` 建树）。 |
| `IdField` / `ParentIdField` | `string` | `"Id"` / `"ParentId"` | 节点主键 / 父键字段名。 |
| `Columns` | `ObservableCollection<BaseColumn>` | null | 列集合（直通 Av.Tree；多选时原位插入勾选列）。 |
| `TreeCellBinding` | `string` | null | 树形缩进列（内容列）的列 `Binding`；null = 首个非勾选列。 |
| `ExpandAll` | `bool` | `true` | 初始/还原展开语义（清空关键字时按此还原）。 |
| `IsMultiple` | `bool` | `false` | 多选（行点击与勾选同效）；最终以外壳 `IsMultiSelect` 为准并告警。 |
| `SelectionMode` | `TreeSelectionMode` | `Independent` | `Independent`/`Cascading`/`Constrained`；**只有 `Cascading` 与单选外壳冲突**（强制 `Independent` 并告警），`Constrained` 单选照常生效。 |
| `ConstrainedSelectionType` | `ConstrainedSelectionType` | `MaxCount` | 仅 `SelectionMode=Constrained` 生效：`LeafNodesOnly` = **禁用非叶节点**（只能选末级）、`SpecificLevel` = 只能选指定层级、`MaxCount` = 数量上限。 |
| `MaxSelectionCount` | `int` | `int.MaxValue` | 仅 `Constrained`+`MaxCount` 生效。 |
| `SelectableSpecificLevel` | `int` | `0` | 仅 `Constrained`+`SpecificLevel` 生效（0 = 根层）。 |
| `IsSelectableMember` | `string` | null | **禁用特定节点**（数据字段形态）：数据对象上的布尔属性名（支持一层路径 `"Org.CanSelect"`）；`false` = 禁用该节点。成员缺失/非布尔值不做判定。 |
| `SelectablePredicate` | `Func<object, bool>` | null | **禁用特定节点**（规则形态）：返回 `false` = 禁用；与 `IsSelectableMember` 同时配置时为 AND。XAML 绑 VM 上的 `Func<object,bool>` 属性即可。 |
| `SelectionBindingPath` | `string` | `"IsSelected"` | 契约对齐保留项（Tree 选择态真相在内部节点，勾选镜像 = 外壳 `SelectedItems`）。 |
| `SearchColumns` | `ObservableCollection<string>` | null | 参与检索列白名单；空 = 内容列 + 附带列。 |
| `AttachedSearchMembers` | `ObservableCollection<string>` | null | 附带检索列（参与匹配但不显示），默认检索集恒追加。 |
| `SearchProvider` | `IAvSelectTreeSearchProvider` | null | 个性化检索服务；null = `AvDefaultSelectTreeSearchProvider`。 |
| `AutoExpandOnFilter` | `bool` | `true` | 筛选时强制展开命中路径。 |
| `ShowHeader` | `bool?` | `null`（自动） | 自动：可见列数 ≥2 显示表头（多选含勾选列时保留表头全选入口），单内容列隐藏（传统下拉树形态）；显式 true/false 覆盖。 |
| `HeaderRowHeight` / `BodyRowHeight` | `GridLength` | `40px` / `36px` | 表头 / 表体行高。 |
| `EmptyText` | `string` | `"无匹配数据"`（基样式注入） | 空态 / 检索无命中。 |
| `RowClickCommand` | `ICommand` | null | 行点击命令（面板内部占用 Tree 的同一通道实现"行点击同勾选"，使用方命令在组合链上追加执行；参数 = `{ RowData, Column, TreeNode }`）。 |
| `ItemCheckStatusChangedCommand` | `ICommand` | null | 行选中状态变化命令（参数 = 行数据对象）。 |
| `AllItemCheckStatusChangedCommand` | `ICommand` | null | 全选/取消全选命令（参数 = `bool`）。 |
| `Host`（只读） | `Select` | — | 宿主外壳；裸面板时为空。 |

**方法**：`ApplyFilter(string)`、`OnDropDownOpening()`、`OnDropDownClosed()`（面板契约，一般不需手调）。

### 选择约束与节点禁用（常问：能不能禁用非叶 / 禁用某些节点）

| 诉求 | 怎么配 |
|---|---|
| **只允许选末级**（点上级只展开/折叠，不选中） | `SelectionMode="Constrained"` + `ConstrainedSelectionType="LeafNodesOnly"`（单选多选都行） |
| 只允许选某一层 | 上式 + `SelectableSpecificLevel="N"`（0 = 根层） |
| 多选数量上限 | 上式 + `MaxSelectionCount="N"`（配 `MaxCount`） |
| **禁用特定节点**（数据里有可用性字段） | `IsSelectableMember="CanSelect"`（数据对象上的 `bool` 属性；支持 `"Org.CanSelect"` 一层路径） |
| **禁用特定节点**（按运行时规则算，如停用机构/无权限） | `SelectablePredicate="{Binding IsOrgSelectable}"`（VM 暴露 `Func<object,bool>`） |

```xml
<!-- 单选：只能选末级 -->
<av:Select DisplayMember="Name" ValueMember="Id" SelectedValue="{Binding OrgId, Mode=TwoWay}">
  <av:Select.DropDownContent>
    <av:AvSelectTree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name"
                     SelectionMode="Constrained" ConstrainedSelectionType="LeafNodesOnly"/>
  </av:Select.DropDownContent>
</av:Select>

<!-- 多选：按规则禁用部分节点（禁用行置灰、勾选框不可用、点不动） -->
<av:Select IsMultiSelect="True" DisplayMember="Name" ValueMember="Id">
  <av:Select.DropDownContent>
    <av:AvSelectTree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name"
                     SelectablePredicate="{Binding IsOrgSelectable}"/>
  </av:Select.DropDownContent>
</av:Select>
```

统一语义（禁用节点不进入"选择域"）：点击不改变选中、多选勾选框置灰禁用、行文字按 `Av.Brush.Tree.Node.Disabled.Foreground` 置灰、全选与级联跳过；点被禁用的**非叶**节点退化为展开/折叠（避免"点了没反应"）；**已选中的禁用节点仍可取消**；禁用**不牵连子树**（父被禁用，子级照样可选，除非子级自己也被禁用）。

### 检索 provider 怎么替换

| 类型 | 说明 |
|---|---|
| `Av.SelectTree.Search.IAvSelectTreeSearchProvider` | 接口，两个方法：`IReadOnlyList<string> Derive(object data)`（派生单对象的检索串集合）、`bool IsMatch(object data, string keyword)`（判断命中）。**派生与匹配都由面板默认实现**，注入即可整体替换默认规则（如"编码精确 或 名称包含"）。 |
| `Av.SelectTree.Search.AvDefaultSelectTreeSearchProvider` | 默认实现：参与列原文 / 全拼串 / 简拼串，命中 = 任一检索串 `Contains(关键字)`（`OrdinalIgnoreCase`）。拼音逐字走 TinyPinyin（默认读音、**无多音字消歧**），非中文不派生拼音；派生结果按数据对象缓存，实例生命周期 = 一次数据快照。 |

```csharp
using Av.SelectTree.Search;

public sealed class CodeOrNameProvider : IAvSelectTreeSearchProvider
{
    public IReadOnlyList<string> Derive(object data) => new[] { ((OrgUnit)data).Code };

    public bool IsMatch(object data, string keyword)
    {
        var org = (OrgUnit)data;
        return org.Code.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || org.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }
}
// 赋给面板：SearchProvider="{Binding CustomProvider}"（VM 暴露 IAvSelectTreeSearchProvider 实例）
```

### 伪类

无（api 文档与源码均未注册）。检索命中没有专用高亮令牌，命中即内容（命中路径强制展开），行/表头/展开图标全部沿用 Av.Tree 既有令牌。

### 示例

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui">

  <!-- 多列形态：ShowHeader 默认 null → 自动显示表头；Code 附带参与检索但不显示 -->
  <av:Select Width="400" HorizontalAlignment="Left"
             Placeholder="输入：NCP / 检测 / 监管"
             DisplayMember="Name" ValueMember="Id"
             SelectedValue="{Binding SelectedOrgId, Mode=TwoWay}"
             DropDownWidth="460">
    <av:Select.DropDownContent>
      <av:AvSelectTree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name">
        <av:AvSelectTree.AttachedSearchMembers>
          <x:String>Code</x:String>
        </av:AvSelectTree.AttachedSearchMembers>
        <av:AvSelectTree.Columns>
          <av:Column Header="名称" Binding="Name" IsReadOnly="True"/>
          <av:Column Header="编码" Binding="Code" Width="120" IsReadOnly="True"/>
        </av:AvSelectTree.Columns>
      </av:AvSelectTree>
    </av:Select.DropDownContent>
  </av:Select>

  <!-- 级联多选 + Tag -->
  <av:Select Width="400" HorizontalAlignment="Left"
             IsMultiSelect="True" Placeholder="多选机构（级联）"
             DisplayMember="Name" ValueMember="Id"
             SelectedItems="{Binding SelectedItems, Mode=TwoWay}"
             DropDownWidth="460">
    <av:Select.DropDownContent>
      <av:AvSelectTree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name"
                       SelectionMode="Cascading" IsMultiple="True"/>
    </av:Select.DropDownContent>
  </av:Select>

  <!-- 初始全折叠 + 检索时强制展开命中路径；多列形态保留表头全选入口 -->
  <av:AvSelectTree ItemsSource="{Binding OrgTree}" TreeCellBinding="Name"
                   ExpandAll="False" AutoExpandOnFilter="True" ShowHeader="True"/>
</UserControl>
```

### 坑（`AvSelectTree`）

- **数据源必须是扁平行**（`Id`/`ParentId`）；给嵌套 children 结构不会建树。
- **多选回显按对象引用复勾**：打开面板时用外壳 `SelectedItems` 里的对象去复勾新建的树节点，所以已选值必须是**同一批对象引用**——每次重新查询 new 出来的等价对象无法复勾。
- **级联多选的半选父不上报**：Av.Tree 没有半选三态，子节点部分勾选时父节点既不勾选、也不会成为外壳 Tag（文档记录的诚实边界）。
- 单选外壳下**只有 `Cascading` 会被强制 `Independent`** 并告警；`Constrained`（禁用非叶/层级/数量上限）与单选不冲突、照常生效（"单选 + 只能选末级"就是这么配）。级联只在多选下有意义。
- 禁用节点（`IsSelectableMember` / `SelectablePredicate`）：① 若外壳当前值正好是被禁用的节点，开面板**不会**显示它的勾选态（复勾与点击走同一条选择闸门）；② 点击禁用行**不会**触发 `RowClickCommand`，想感知"用户点了禁用节点"目前没有通道。
- 检索的诚实边界：拼音默认读音、多音字不消歧；**懒加载树检索不是目标**（需要一次性给全量扁平树）。
- 清空关键字会还原全量并按 `ExpandAll` 还原展开态；`ExpandAll=false` + `AutoExpandOnFilter=true` 时检索会把命中路径强展开成可见树骨架。
- **单选打开不定位高亮当前值行**（Tree 的平铺序/展开态外部不可见），面板键盘导航/滚动定位也未做。
- `Columns` 每面板独立实例（多选会原位插勾选列，共用会互相污染）；单内容列自动隐藏表头，多选时想保留表头全选入口就把 `ShowHeader` 显式设 `True`。
- 行点击在多选下**同勾选**（面板占用了 Tree 的行点击通道实现），自己再传 `RowClickCommand` 会追加执行而非替换。

---

## 五、`AvDropdown`（下拉菜单：`AvMenuItem` / `AvSubMenu` / `AvMenuSeparator`）

**要点**：动作菜单。两种用法——① 实例：`Content` 作触发器 + `ItemsSource` 给菜单数据；② **附加属性**：把 `AvDropdown.Menu` 贴到任意已挂入视觉树的控件上（宿主无需被包裹）。菜单数据可以是 `AvMenuItem`/`AvMenuSeparator` 控件实例、实现 `IMenuItem` 的 VM 对象，或任意对象（走 `ItemTemplate`，否则 `ToString()` 兜底显示为纯文本项）。

### `AvDropdown` 关键属性

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Content` | `object` | null | 触发器内容（实例模式）。 |
| `ItemsSource` | `IEnumerable` | null | 菜单项数据。 |
| `ItemTemplate` | `IDataTemplate` | null | 自定义项模板（非 `IMenuItem` 数据用它呈现）。 |
| `IsDropDownOpen` | `bool` | `false` | 面板是否展开（双向）。 |
| `Trigger` | `DropdownTrigger` | `Click` | `Click` 点击切换 / `Hover` 悬停展开（指针离开触发器与面板后关闭，TopMenu 场景）。 |
| `Placement` | `DropdownPlacement` | `Bottom` | 12 方位；`ActualPlacement`（只读）反映实际落位。 |
| `CloseOnSelect` | `bool` | `true` | 项激活后是否收起面板。 |
| `CloseOnEscape` | `bool` | `true` | Esc 是否关闭（子菜单层 Esc 先收最内层）。 |
| `IsLightDismissEnabled` | `bool` | `true` | 点击面板外是否关闭。 |
| `HorizontalOffset` / `VerticalOffset` | `double` | `0` | 弹层偏移。 |
| `HasItems`（只读） | `bool` | — | 是否有可渲染项。 |

**附加属性**：`AvDropdown.Menu`（`IEnumerable<IMenuItem>`）、`AvDropdown.IsOpen`、`AvDropdown.MenuTrigger`、`AvDropdown.MenuPlacement`（对应静态 `GetMenu/SetMenu/GetIsOpen/SetIsOpen/GetMenuTrigger/SetMenuTrigger/GetMenuPlacement/SetMenuPlacement`）。
附加模式**不暴露** `CloseOnSelect`/`CloseOnEscape`/`IsLightDismissEnabled`/偏移，这些沿用实例默认值；宿主控件必须已挂入视觉树。

**事件**：`DropDownOpened`、`DropDownClosed`（`RoutedEventArgs`，Bubble）；`ItemClicked`（`ItemClickedEventArgs.Item` = `IMenuItem?`，任意可交互项被激活时冒泡）。

### `AvMenuItem` / `AvSubMenu` / `AvMenuSeparator`

| 成员 | 类型 | 说明 |
|---|---|---|
| `AvMenuItem.Header` | `object` | 标题（string 直显，object 走 HeaderTemplate/ToString）。 |
| `AvMenuItem.Icon` | `object` | 图标（任意对象，常用 `Path`/`Geometry`）。 |
| `AvMenuItem.Command` / `CommandParameter` | `ICommand` / `object` | 激活时执行（`CanExecute=false` ⇒ 该项禁用）。 |
| `AvMenuItem.IsChecked` | `bool?` | 三态：`null`/`false`/`true`；配 `GroupName` 可做单选联动。 |
| `AvMenuItem.IsSeparator` | `bool` | 作分隔线用（等价 `AvMenuSeparator`）。 |
| `AvMenuItem.InputGestureText` | `string` | 快捷键提示文本（**仅展示**，不注册快捷键）。 |
| `AvMenuItem.GroupName` | `string` | 分组名：相邻同组自动渲染分组头 + 组间分隔线；同组可勾选项单选联动。 |
| `AvMenuItem.ItemsSource` / `ItemTemplate` | `IEnumerable` / `IDataTemplate` | 子菜单数据。 |
| `AvMenuItem.IsHighlighted` / `HasItems` / `IsSubMenu`（只读） | `bool` | 键盘高亮 / 有子项 / 是子菜单项。 |
| `AvMenuItem.Click` | 路由事件（Bubble） | 被激活时触发（**先执行 Command，再触发事件**）。 |
| `AvSubMenu.IsOpen` | `bool` | 子菜单展开（可由 `AvMenuItem` 作为直接子控件挂载，也可独立使用：`Header` + `ItemsSource` + `IsOpen`）。 |
| `AvSubMenu.Opened` / `Closed`、`IsHighlighted` / `HasItems` | 路由事件 / 只读属性 | 子面板展开收起 / 高亮 / 有子项。 |
| `AvMenuSeparator` | 无自定义属性 | `IsEnabled` 恒为 `false`，不参与交互与导航；实现 `IMenuItem` 时 `IsSeparator` 恒 `true`。 |

### `IMenuItem`（数据驱动契约，`Av.Dropdown.Models`）

`Header` / `Icon` / `Command` / `CommandParameter` / `IsEnabled` / `IsSeparator` / `IsChecked`(`bool?`) / `InputGestureText` / `GroupName` / `Children`。
建议同时实现 `INotifyPropertyChanged`（`IsEnabled`/`IsChecked`/`Header` 变更即时反映）；**勾选模式（三态切换、同组单选联动）要求 `IsChecked` 提供可写实现**。
`GroupHeaderItem` 是呈现层内部用的分组头标记项（按 `GroupName` 自动插入），**不参与导航与激活**。

### 枚举

| `DropdownTrigger` | 数值 | 说明 |
|---|---|---|
| `Click` | 0 | 点击切换（默认） |
| `Hover` | 1 | 悬停展开（指针离开触发器与面板区域后关闭） |

`DropdownPlacement`（12 种，命名 = 方向 + 对齐）：`Top`(0)、`TopLeft`(1)、`TopRight`(2)、`Bottom`(3，默认)、`BottomLeft`(4)、`BottomRight`(5)、`Right`(6)、`RightTop`(7)、`RightBottom`(8)、`Left`(9)、`LeftTop`(10)、`LeftBottom`(11)。

### 伪类

`AvDropdown`、`AvMenuItem`、`AvSubMenu` 的伪类 api 文档未列出，以下取自组件样式/状态源码（消费方可直接用于样式选择器）：

| 元素 | 伪类 |
|---|---|
| `AvDropdown` | `:open`、`:closed`、`:trigger-click`、`:trigger-hover`、`:has-items`、`:no-items`、`:disabled`、`:placement-top`、`:placement-bottom`、`:placement-left`、`:placement-right`（后四个按**实际落位** `ActualPlacement` 判定并归并四向——窗口边缘空间不足自动翻转后跟随翻转结果，**不是** `Placement` 属性值） |
| `AvMenuItem` | `:submenu`、`:separator`、`:highlighted`、`:open`、`:checked`、`:unchecked`、`:indeterminate`、`:checkable`、`:has-icon`（另有系统 `:pointerover`/`:pressed`） |
| `AvSubMenu` | `:open`、`:closed`、`:highlighted`、`:embedded` |
| `AvMenuSeparator` | 无（`IsEnabled` 恒 false） |

### 示例

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="using:MyApp.ViewModels"
             x:DataType="vm:MyVm">

  <!-- 基础：Content 触发器 + 数据菜单 -->
  <av:AvDropdown Content="操作菜单 ▼" ItemsSource="{Binding DataMenu}"
                 ItemClicked="OnMenuClicked" HorizontalAlignment="Left"/>

  <!-- 悬停触发 + 方位 -->
  <av:AvDropdown Content="更多 ▼" Trigger="Hover" Placement="BottomRight"
                 ItemsSource="{Binding DataMenu}"/>

  <!-- 复杂菜单（图标 / 快捷键文本 / 禁用 / 分隔线 / 分组勾选）：数据由 VM 提供，见下面 C# -->
  <av:AvDropdown Content="视图菜单 ▼" ItemsSource="{Binding ComplexMenu}"
                 HorizontalAlignment="Left"/>

  <!-- 附加属性模式：外部按钮直接挂菜单 -->
  <Button Content="更多操作 ▼"
          av:AvDropdown.Menu="{Binding MoreMenu}"
          av:AvDropdown.IsOpen="{Binding IsMoreOpen, Mode=TwoWay}"/>

  <!-- 自定义项模板（数据不实现 IMenuItem，只做呈现） -->
  <av:AvDropdown Content="主题样式 ▼" ItemsSource="{Binding ColorMenu}" HorizontalAlignment="Left">
    <av:AvDropdown.ItemTemplate>
      <DataTemplate x:DataType="vm:ColorItem">
        <StackPanel Orientation="Horizontal" Spacing="8">
          <Ellipse Width="10" Height="10" Fill="{Binding Brush}" VerticalAlignment="Center"/>
          <TextBlock Text="{Binding Name}" VerticalAlignment="Center"/>
        </StackPanel>
      </DataTemplate>
    </av:AvDropdown.ItemTemplate>
  </av:AvDropdown>
</UserControl>
```

```csharp
// 复杂菜单：直接用 AvMenuItem 控件实例拼（图标 / 快捷键文本 / 禁用 / 分隔线 / 分组勾选）
public IReadOnlyList<AvMenuItem> ComplexMenu { get; } = new List<AvMenuItem>
{
    new() { Header = "新建", InputGestureText = "Ctrl+N", Icon = BuildIcon("M 3 3 H 13 V 13 H 3 Z") },
    new() { Header = "打开", InputGestureText = "Ctrl+O" },
    new() { IsSeparator = true },                        // 分隔线
    new() { Header = "撤销", IsEnabled = false, InputGestureText = "Ctrl+Z" },
    new() { IsSeparator = true },
    new() { Header = "显示状态栏", IsChecked = true, GroupName = "视图" },   // 同组 = 单选联动 + 分组头
    new() { Header = "全屏显示", IsChecked = false, GroupName = "视图" },
};

private static Avalonia.Controls.Shapes.Path BuildIcon(string data) => new()
{
    Data = StreamGeometry.Parse(data), Stretch = Stretch.Uniform, StrokeThickness = 1.5,
};

// 数据驱动菜单项：实现 IMenuItem + INPC（IsChecked 可写 → 勾选/单选联动）
public partial class MenuItemVm : ObservableObject, IMenuItem
{
    [ObservableProperty] private object? _header;
    [ObservableProperty] private object? _icon;
    [ObservableProperty] private ICommand? _command;
    [ObservableProperty] private object? _commandParameter;
    [ObservableProperty] private bool _isEnabled = true;
    [ObservableProperty] private bool _isSeparator;
    [ObservableProperty] private bool? _isChecked;
    [ObservableProperty] private string? _inputGestureText;
    [ObservableProperty] private string? _groupName;
    [ObservableProperty] private IEnumerable<IMenuItem>? _children;   // 非空 = 该项渲染为子菜单项（多级）
}

// 事件处理：ItemClicked 的 Item 是 IMenuItem（非 IMenuItem 数据 → null）
private void OnMenuClicked(object? sender, ItemClickedEventArgs e)
{
    if (e.Item is MenuItemVm vm) { /* ... */ }
}
```

### 坑（`AvDropdown`）

- **`AvMenuItem` 是 `Control` 数据项**：同一实例不能同时挂在两个 `AvDropdown` 上（同时打开会抛 "already has a visual parent"）。要跨菜单共享数据，用**实现 `IMenuItem` 的数据对象**（容器由默认模板新建，实例本身不挂视觉树）或用 `ItemTemplate`。
- **`ItemClicked.Item` 来自 `data as IMenuItem`**：`ItemsSource` 放纯字符串或未实现 `IMenuItem` 的自定义模板数据时，`Item` 为 `null`——想拿到"被点的数据"就让模型实现 `IMenuItem`。
- **附加属性模式**不暴露 `CloseOnSelect`/`CloseOnEscape`/`IsLightDismissEnabled`/偏移（沿用实例默认值），且宿主必须先挂入视觉树；需要这些配置就用实例模式。
- `InputGestureText` 只是**展示文本**，不会注册快捷键。
- 勾选三态与同组单选联动要求 `IsChecked` **可写**且对象可通知变更（实现 `IMenuItem` 时别只写 get）。
- 分隔线用 `AvMenuSeparator` 或 `AvMenuItem.IsSeparator="True"`，不要用"空标题项"凑。
- 数据里相邻同 `GroupName` 的项会自动出分组头和组间分隔线（不用手插分隔线）；分组头不可高亮/激活。
- 菜单项激活管线固定顺序：子菜单项 → 展开；叶子项 → 勾选切换 → 执行 `Command` → `Click` / `ItemClicked` → 按 `CloseOnSelect` 收起。键盘：↑↓ 移动（跳过禁用与分隔线、不循环）、→ 进子菜单、← 回退、Enter 执行、Esc 关闭、Home/End 跳转。

---

## 六、组合套路

- **`Select` + 面板（表/树）**：选中值永远由外壳持有——表单绑定 `SelectedValue`（单选）或 `SelectedItems`（多选）；面板只需配数据源与过滤，不要在面板上找选中值。
- **弹层尺寸**：宽表/宽树要同时设外壳 `DropDownWidth` 与面板 `MaxWidth`（面板默认 MaxWidth 560），弹层高度受外壳 `MaxDropDownHeight`（默认 300）封顶，要更高就调大它。
- **`Select` + `FormItem`**：`FormItem` 对 `SelectTable`/`SelectTree` 透明（绑定点就是外壳 `Select`，单选绑 `SelectedValue`）。注意 `IsRequired` 的必选标星与校验文本生效，但**错误描边样式不作用于 `Select` 外壳**（Gallery 记录的诚实边界）——需要红框得自行用伪类/类加。
- **表头全选（多选）**：表格/树的勾选列自带表头全选入口；`AvSelectTree` 还暴露 `AllItemCheckStatusChangedCommand`（参数 `bool`）可挂钩。
- **面板与主题**：表格视觉沿用 Av.DataGrid 令牌、树视觉沿用 Av.Tree 令牌，面板自身只影响空态/信息条/错误层文字色——定制优先用既有令牌，别改模板。
- **自定义下拉面板**：实现 `Av.Select.IAvSelectDropDownPanel`（`ApplyFilter`/`OnDropDownOpening`/`OnDropDownClosed`），用 `Select.GetHost(this)` 拿外壳，再调 `SelectSingleItem`/`ToggleItemSelection` 上报选中；不要自己维护选中集合。

## 七、来源

- `Av.Design/documentation/api/Av.Select.md`、`Av.SelectTable.md`、`Av.SelectTree.md`、`Av.Dropdown.md`、`Av.Columns.md`、`Av.DataGrid.md`
- `Gallery/Views/SelectDemo/`、`SelectTableDemo/`、`SelectTreeDemo/`、`DropdownDemo/`（列为抄改用例；其 `clr-namespace:` 声明与硬编码颜色已按规范改写为 `xmlns:av="https://av.design/ui"`）
- 兜底核实（仅用于 api 文档未列的默认值/状态契约）：`Av.Select/Select*.cs`、`Av.Select/Themes/*.axaml`、`Av.SelectTable/AvSelectTable*.cs`、`Av.SelectTree/AvSelectTree*.cs`、`Av.Dropdown/Controls/*.cs`
- 类型归属：`.qwen/tmp/av-design-skill/references/00-type-inventory.md`
