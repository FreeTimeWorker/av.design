# Av.Select 组件文档

## 1. 概述

`Select` 是 Av 组件库提供的一个功能丰富的下拉选择控件，继承自 `TemplatedControl`。该组件支持**单选**与**多选**两种模式，内置筛选搜索、键盘导航、标签展示、清除按钮等功能，并且拥有完善的自定义模板和主题系统支持。

### 核心特性

- **双模式切换**：支持单选与多选模式，可在运行时动态切换，自动同步数据
- **筛选搜索**：不区分大小写的子串匹配，支持启用/禁用
- **标签展示**：多选模式下以 Tag 标签形式展示已选项，支持单独删除
- **键盘导航**：完整的键盘操作支持，包括方向键、Home/End、字符快速跳转等
- **字符快速跳转**：输入字母快速定位到匹配的选项
- **键盘高亮系统**：键盘导航时高亮当前焦点项，自动滚动到可视区域
- **清除按钮**：一键清除所有已选项
- **自定义模板**：支持 `ItemTemplate` 自定义下拉项渲染
- **高性能**：下拉列表使用 `VirtualizingStackPanel` 虚拟化，支持 50000+ 数据量
- **值绑定**：支持 `SelectedValue` / `SelectedValues` 绑定数据对象的指定属性值
- **命令支���**：通过 `SelectionChangedCommand` 响应选择变更
- **主题适配**：完整的主题资源令牌系统，支持深度定制外观

---

## 2. 属性列表

### 2.1 数据绑定属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `ItemsSource` | `IEnumerable?` | `null` | TwoWay | 数据源集合 |
| `DisplayMember` | `string?` | `null` | OneWay | 指定数据对象中用于显示文本的属性名 |
| `DisplayFormatter` | `Func<object?, string?>?` | `null` | OneWay | **自定义显示文本函数**（v0.8）：非空时优先于 `DisplayMember` 与 `ToString()`；返回 `null`/空串视为"未处理"回退到 `DisplayMember`/`ToString()`；抛异常同样回退（不中断回显）。单选回显、多选 Tag、下拉项文本、本地过滤文本、让位面板提交参数的 `DisplayText` 全部同口径。适合"名称（编码）"这类拼出来的显示值 |
| `ValueMember` | `string?` | `null` | OneWay | 指定数据对象中用于绑定 `SelectedValue` 的属性名 |
| `ItemTemplate` | `IDataTemplate?` | `null` | OneWay | 下拉项的自定义数据模板 |
| `Placeholder` | `string?` | `"请选择..."` | OneWay | 占位提示文本 |

### 2.2 选择相关属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `IsMultiSelect` | `bool` | `false` | OneWay | 是否启用多选模式 |
| `SelectedItem` | `object?` | `null` | TwoWay | 单选模式下当前选中的项 |
| `SelectedItems` | `ObservableCollection<object>?` | 空集合 | TwoWay | 多选模式下所有已选中的项 |
| `SelectedValue` | `object?` | `null` | TwoWay | 单选模式下选中项的 `ValueMember` 属性值 |
| `SelectedValues` | `ObservableCollection<object>?` | 空集合 | TwoWay | 多选模式下所有选中项的 `ValueMember` 属性值 |

### 2.3 下拉框属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsDropDownOpen` | `bool` | `false` | 下拉面板是否展开 |
| `DropDownWidth` | `double` | `NaN` | 下拉面板宽度，`NaN` 表示与控件等宽 |
| `MaxDropDownHeight` | `double` | `300` | 下拉面板最大高度 |
| `DropDownHorizontalAlignment` | `HorizontalAlignment` | `Left` | 下拉面板水平对齐方式 |
| `DropDownContentAlignment` | `HorizontalAlignment` | `Left` | 下拉项内容对齐方式 |
| `DropDownHorizontalOffset` | `double` | `0` | 下拉面板水平偏移量 |
| `DropDownVerticalOffset` | `double` | `0` | 下拉面板垂直偏移量 |

### 2.4 项样式属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `ItemHeight` | `double` | `32` | 下拉项高度 |
| `ItemFontSize` | `double` | `14` | 下拉项字体大小 |
| `ItemFontFamily` | `FontFamily?` | `Default` | 下拉项字体族 |
| `ItemFontWeight` | `FontWeight` | `Normal` | 下拉项字重 |
| `ItemPadding` | `Thickness` | `12,6` | 下拉项内边距 |
| `ItemMargin` | `Thickness` | `0,1` | 下拉项外边距 |
| `ItemBackground` | `IBrush?` | `Transparent` | 下拉项默认背景色 |
| `ItemHoverBackground` | `IBrush?` | `Color(30, 0, 120, 215)` | 下拉项悬停背景色 |
| `ItemSelectedBackground` | `IBrush?` | `Color(50, 0, 120, 215)` | 下拉项选中状态背景色 |
| `ItemForeground` | `IBrush?` | `Black` | 下拉项前景色 |
| `ItemSeparatorBrush` | `IBrush?` | `#EEEEEE` | 下拉项分隔线颜色 |
| `ItemSeparatorThickness` | `double` | `0` | 下拉项分隔线厚度，`0` 表示不显示 |
| `KeyboardHighlightBackground` | `IBrush?` | `Color(80, 0, 120, 215)` | 键盘导航高亮背景色 |

### 2.5 筛选相关属性

| 属性名 | 类型 | 默认值 | 绑定模式 | 说明 |
|--------|------|--------|----------|------|
| `IsFilterEnabled` | `bool` | `true` | OneWay | 是否启用筛选功能 |
| `FilterText` | `string?` | `null` | TwoWay | 当前筛选文本 |

### 2.6 清除按钮属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsClearEnabled` | `bool` | `true` | 是否显示清除按钮 |
| `ClearIconBrush` | `IBrush?` | `Gray` | 清除按钮图标颜色 |

### 2.7 标签样式属性（多选模式）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `TagBorderBrush` | `IBrush?` | `#CCCCCC` | 标签边框颜色 |
| `TagBackgroundBrush` | `IBrush?` | `#F5F5F5` | 标签背景颜色 |
| `TagForegroundBrush` | `IBrush?` | `#333333` | 标签文字颜色 |
| `TagCloseButtonForegroundBrush` | `IBrush?` | `#888888` | 标签关闭按钮文字颜色 |
| `TagCloseButtonPointerOverBackgroundBrush` | `IBrush?` | `#22000000` | 标签关闭按钮悬停背景色 |

### 2.8 命令属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `SelectionChangedCommand` | `ICommand?` | `null` | 选择变更时执行的命令 |
| `SelectionChangedCommandParameter` | `object?` | `null` | 命令参数 |

### 2.9 事件

| 事件名 | 事件类型 | 路由策略 | 说明 |
|--------|----------|----------|------|
| `SelectionChanged` | `SelectionChangedEventArgs` | Bubble | 选择项发生变化时触发 |

---

## 3. SelectItem 组件

`SelectItem` 是下拉列表中的项组件，继承自 `TemplatedControl`。当使用自定义 `ItemTemplate` 时，可使用此组件作为下拉项的根元素。

### 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsSelected` | `bool` | `false` | 该项是否被选中 |
| `Text` | `string?` | `null` | 显示的文本内容 |
| `ShowCheckBox` | `bool` | `false` | 是否显示复选框（多选模��下使用） |
| `HoverBackground` | `IBrush?` | `null` | 悬停状态背景色 |
| `PressedBackground` | `IBrush?` | `null` | 按下状态背景色 |
| `ContentAlignment` | `HorizontalAlignment` | `Left` | 内容水平对齐方式 |
| `CornerRadius` | `CornerRadius` | `4` | 圆角半径 |

### 模板结构

| 模板部件 | 类型 | 说明 |
|----------|------|------|
| `PART_CheckBox` | `CheckBox` | 多选模式下的复选框 |
| `PART_RootBorder` | `Border` | 根容器边框 |

---

## 4. 选择模式

### 4.1 单选模式

默认模式（`IsMultiSelect="False"`）。用户从下拉列表中选择一个选项后，选中项的显示文本会展示在输入框中，下拉面板自动关闭。

- 使用 `SelectedItem` 绑定当前选中项对象
- 使用 `SelectedValue` 绑定选中项的指定属性值（需配合 `ValueMember`）
- 输入框在展开时为可编辑状态（用于筛选），收起时为只读状态
- 选中后下拉面板自动关闭

### 4.2 多选模式

设置 `IsMultiSelect="True"` 启用。已选项以 Tag 标签形式展示在输入区域内，每个标签带有可点击的删除按钮。下拉列表中的每个选项前带有复选框。

- 使用 `SelectedItems` 获取所有已选中项集合
- 使用 `SelectedValues` 获取所有选中项的 `ValueMember` 属性值
- 下拉面板在选项变更后不会自动关闭
- 标签区域支持横向滚动

### 4.3 运行时模式切换

组件支持在运行时动态切换 `IsMultiSelect` 属性值。切换时组件会自动：
- 同步单选与多选之间的选中数据
- 更新 UI 可见性（切换输入框与标签容器）
- 重新初始化筛选控件状态

### 4.4 下拉关闭规则（含让位面板 `DropDownContent`）

会关闭：`Escape`、`Tab` 离开、点击弹层外的区域、窗口失去激活，以及单选 `SelectSingleItem` 选中（`IsMultiSelect=false` 时选中即收起）。

**不关闭**：任何发生在**弹层内容内部**的操作——包括弹层里**再挂出来的嵌套弹层**（如让位面板顶部插槽里的下拉 `ComboBox`、下拉表格、日期选择器）。判定口径 = 该元素的可视归属是否落在本弹层内容（或其嵌套弹层）之内，不看屏幕坐标。

> 2026-09-19 修复：此前判定只沿可视父链走到本弹层的 `Popup.Child`，而嵌套弹层的内容挂在它自己的 `PopupRoot`（另一个 `TopLevel`），父链永远走不到 → 在面板里选一下筛选下拉会被判成"外部失焦"，整个弹层被关。现按可视归属递归判定（`Select.Helpers.IsInDropDownContent`），焦点判定与指针判定共用同一口径。

---

## 5. 筛选功能

### 5.1 启用与禁用

通过 `IsFilterEnabled` 属性控制筛选功能的开关，默认值为 `true`。

- **启用时**：单选模式下输入框在展开时变为可编辑状态，用户输入文本进行筛选；多选模式下提供独立的筛选输入框
- **禁用时**：单选模式下输入框始终为只读状态；多选模式下筛选输入框隐藏，标签区域占据全部宽度

### 5.2 筛选机制

- 基于 `DisplayMember` 指定的属性值进行匹配（未设置时调用对象的 `ToString()`）
- **不区分大小写**的子串匹配
- 筛选结果实时更新下拉列表的显示内容
- 筛选文本通过 `FilterText` 属性双向绑定
- 清空筛选文本后自动恢复完整列表

---

## 6. 键盘导航

Select 组件提供完整的键盘导航支持：

| 按键 | 行为 |
|------|------|
| `Enter` / `Space` | 确认选择当前高亮项（单选模式下关闭下拉面板） |
| `Escape` | 关闭下拉面板 |
| `Up` / `Down` | 在高亮项之间上下移动 |
| `Home` | 跳转到列表第一项 |
| `End` | 跳转到列表最后一项 |
| `Tab` | 离开控件，关闭下拉面板 |
| 字母/数字键 | 字符快速跳转——累积输入匹配项的开头字符 |

### 键盘高亮系统

- 键盘导航时，当前焦点项显示 `KeyboardHighlightBackground` 指定的背景色
- 高亮项超出可视区域时自动滚动到可视范围内
- 字符快速跳转支持连续输入，自动累积匹配

---

## 7. 转换器

### 7.1 SelectDisplayTextConverter

- **类型**：`IMultiValueConverter`
- **用途**：将数据对象转换为显示文本
- **输入**：`[dataObject, displayMember]`
- **逻辑**：当 `displayMember` 不为空时，通过反射读取对象的对应属性值；否则调用 `ToString()`

### 7.2 SelectItemIsSelectedConverter

- **类型**：`IMultiValueConverter`
- **用途**：判断当前项是否在多选集合中（旧模板专用）
- **输入**：`[selectedItems, currentItem]`
- **逻辑**：检查 `currentItem` 是否存在于 `selectedItems` 集合中

### 7.3 SelectItemIsSelectedAdvancedConverter

- **类型**：`IMultiValueConverter`
- **用途**：同时支持单选与多选的选中状态判断
- **输入**：`[isMultiSelect, selectedItems, selectedItem, currentItem]`
- **逻辑**：多选模式下检查集合包含，单选模式下比较对象相等性

---

## 8. 模板结构

### 8.1 Select 模板部件

| 部件名称 | 类型 | 必需 | 说明 |
|----------|------|------|------|
| `PART_MainBorder` | `Border` | 是 | 控件外层边框容器 |
| `PART_SingleModeTextBox` | `TextBox` | 是 | 单选模式的显示文本框 |
| `PART_MultiSelectContainer` | `Grid` | 是 | 多选模式的标签+筛选容器 |
| `PART_TagPanel` | `WrapPanel` | 是 | 标签面板容器 |
| `PART_TagScrollViewer` | `ScrollViewer` | 是 | 标签滚动容器 |
| `PART_MultiSelectPlaceholder` | `TextBlock` | 是 | 多选模式占位文本 |
| `PART_FilterTextBox` | `TextBox` | 是 | 多选模式筛选输入框 |
| `PART_ToggleButton` | `Button` | 是 | 展开/收起下拉面板按钮 |
| `PART_ClearButton` | `Button` | 是 | 清除所有选中项按钮 |
| `PART_BottomAccentBorder` | `Border` | 否 | 底部强调色边框 |
| `PART_Popup` | `Popup` | 是 | 下拉弹出面板 |
| `PART_PopupBorder` | `Border` | 是 | 下拉面板边框容器 |
| `PART_ScrollViewer` | `ScrollViewer` | 是 | 下拉列表滚���容器 |
| `PART_ItemsControl` | `ItemsControl` | 是 | 下拉项列表容器 |

### 8.2 SelectItem 模板部件

| 部件名称 | 类型 | 必需 | 说明 |
|----------|------|------|------|
| `PART_CheckBox` | `CheckBox` | 否 | 多选模式复选框 |
| `PART_RootBorder` | `Border` | 是 | 根容器边框 |

---

## 9. 使用示例

### 9.1 基本单选

```xml
<av:Select ItemsSource="{Binding Items}"
           SelectedItem="{Binding SelectedItem}"
           DisplayMember="Name"
           Placeholder="请选择一个选项" />
```

### 9.2 多选模式

```xml
<av:Select ItemsSource="{Binding Items}"
           IsMultiSelect="True"
           SelectedItems="{Binding SelectedItems}"
           DisplayMember="Name"
           Placeholder="请选择多个选项" />
```

### 9.3 带筛选功能

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           IsFilterEnabled="True"
           FilterText="{Binding SearchText}"
           Placeholder="搜索或选择..." />
```

### 9.4 自定义样式

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           ItemFontSize="16"
           ItemHeight="40"
           ItemPadding="16,8"
           ItemHoverBackground="#E8F0FE"
           ItemSelectedBackground="#D2E3FC"
           ItemSeparatorThickness="1"
           KeyboardHighlightBackground="#BBDEFB"
           TagBackgroundBrush="#E3F2FD"
           TagBorderBrush="#90CAF9"
           TagForegroundBrush="#1565C0"
           ClearIconBrush="#757575" />
```

### 9.5 自定义下拉项模板

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           SelectedItem="{Binding Selected}">
    <av:Select.ItemTemplate>
        <DataTemplate>
            <StackPanel Orientation="Horizontal"
                        Spacing="8"
                        Margin="12,6">
                <Avatar Source="{Binding AvatarUrl}"
                        Size="32" />
                <StackPanel>
                    <TextBlock Text="{Binding Name}"
                               FontWeight="SemiBold" />
                    <TextBlock Text="{Binding Description}"
                               Foreground="Gray"
                               FontSize="12" />
                </StackPanel>
            </StackPanel>
        </DataTemplate>
    </av:Select.ItemTemplate>
</av:Select>
```

> **注意**：多选模式下，如果自定义模板中未包含 `CheckBox`，组件会自动为每项添加复选框包装器。

### 9.6 SelectedValue 绑定

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           ValueMember="Id"
           SelectedValue="{Binding SelectedId}" />
```

数据模型示例：

```csharp
public class Option
{
    public int Id { get; set; }
    public string Name { get; set; }
}
```

此时 `SelectedValue` 绑定的是选中项的 `Id` 属性值（`int` 类型），而非整个对象。

### 9.7 命令绑定

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           SelectionChangedCommand="{Binding OnSelectionChanged}"
           SelectionChangedCommandParameter="{Binding SelectedItem, RelativeSource={RelativeSource Self}}" />
```

### 9.8 禁用筛选

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           IsFilterEnabled="False" />
```

### 9.9 自定义下拉面板尺寸

```xml
<av:Select ItemsSource="{Binding Items}"
           DisplayMember="Name"
           DropDownWidth="400"
           MaxDropDownHeight="500"
           DropDownHorizontalAlignment="Left"
           DropDownHorizontalOffset="0"
           DropDownVerticalOffset="4" />
```

---

## 10. 资源令牌

Select 组件使用的主题资源令牌列表：

### 背景与边框

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.Select.Background` | 控件背景色 |
| `Av.Brush.Select.Background.Disabled` | 禁用态控件背景色（实色灰面） |
| `Av.Brush.Select.Border` | 控件边框色 |
| `Av.Brush.Select.Border.Disabled` | 禁用态控件边框色 |
| `Av.Brush.Select.Accent` | 聚焦状态强调色边框 |
| `Av.Brush.Select.DropDown.Background` | 下拉面板背景色 |
| `Av.Brush.Select.DropDown.Border` | 下拉面板边框色 |

### 文字与占位符

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.Select.Foreground` | 控件文字颜色 |
| `Av.Brush.Select.Foreground.Disabled` | 禁用态控件文字颜色（实色，对禁用底色约 3.5:1） |
| `Av.Brush.Select.Watermark` | 占位符文字颜色 |

### 下拉选项

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.Select.Option` | 下拉项默认背景色 |
| `Av.Brush.Select.Option.Hover` | 下拉项悬停背景色 |
| `Av.Brush.Select.Option.Selected` | 下拉项选中背景色 |
| `Av.Brush.Select.Separator` | 下拉项分隔线颜色 |

### 清除按钮

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.Select.Clear` | 清除按钮��标颜色 |

### 标签（多选模式）

| 资源键 | 说明 |
|--------|------|
| `Av.Brush.Select.Tag.Background` | 标签背景色 |
| `Av.Brush.Select.Tag.Border` | 标签边框色 |
| `Av.Brush.Select.Tag.Foreground` | 标签文字颜色 |
| `Av.Brush.Select.Tag.CloseButton.Foreground` | 标签关闭按钮颜色 |
| `Av.Brush.Select.Tag.CloseButton.PointerOver.Background` | 标签关闭按钮悬停背景色 |

### 字体与尺寸

| 资源键 | 说明 |
|--------|------|
| `Av.Font.Select` | 控件字体族 |
| `Av.Font.Select.Size` | 控件字体大小 |
| `Av.Font.Select.Weight` | 控件字重 |
| `Av.Size.Select.Height` | 控件高度 |
| `Av.CornerRadius.Select` | 控件圆角半径 |
| `Av.Size.Select.ItemHeight` | 下拉项高度 |

### 主题规则

主题通过 `SelectRule`（位于 `Av.Theme.Semantic.Rules`）应用上述资源令牌到 `Select` 控件。
