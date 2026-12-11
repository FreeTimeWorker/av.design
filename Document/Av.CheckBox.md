# Av.CheckBox 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-02
> **状态**: 规划中（Task B2.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B2 · Task B2.1 ~ B2.4
> **参考蓝本**: [Av.TextBox.md](./Av.TextBox.md) / [Av.Button.md](./Av.Button.md)

---

## 1. 概述

`Av.CheckBox` 程序集提供两个控件：

- **`AvCheckBox`**：单个复选框，继承自 Avalonia 的 `ToggleButton`（`ThreeState` 允许 `IsChecked` 为 `null` 半选），命名空间 `Av.CheckBox.Controls`。
- **`AvCheckBoxGroup`**：复选框组容器，继承自 `ItemsControl`，命名空间 `Av.CheckBox.Controls`。通过 `ItemsSource` 生成 `AvCheckBox` 子项，并把子项选中态汇总同步到 `SelectedValues`。

两者提供 3 种尺寸（SM、MD、LG）、三态选择（`Checked` / `Unchecked` / `Indeterminate`）、勾选与半选态 SVG 图标、hover / pressed / disabled / error 等视觉状态、勾入 `Scale` 微动画。组件与 `AvFormItem` 集成，支持表单校验错误态传导。所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

---

## 2. AvCheckBox 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsChecked` | `bool?` | `false` | 三态：`true` 选中 / `false` 未选中 / `null` 半选。支持双向绑定 |
| `IsThreeState` | `bool` | `false` | 是否启用三态；`true` 时用户点击可循环 `false → null → true`；`false` 时仅 `false ↔ true` |
| `Label` | `string?` | `null` | 复选框右侧文字标签（等价于 `Content`，为语义清晰单独暴露） |
| `Content` | `object?` (继承) | `null` | 复选框右侧内容槽，可放置任意控件；若 `Label` 与 `Content` 同时存在，以 `Content` 为准 |
| `Size` | `CheckBoxSize` | `MD` | 尺寸变体（SM / MD / LG） |
| `IsIndeterminate` | `bool` | `false` | 语义快捷通道：`true` 等价于 `IsChecked=null`；双向联动 |
| `HasError` | `bool` | `false` | 是否处于错误态，触发 `:error` 伪类，供 FormItem 联动 |
| `ErrorMessage` | `string?` | `null` | 错误提示信息（不在自身内展示，由外层 FormItem/Tooltip 消费） |
| `Value` | `object?` | `null` | 组模式下的值键。`AvCheckBoxGroup` 会将该属性与 `SelectedValues` 匹配 |
| `LabelPlacement` | `CheckBoxLabelPlacement` | `Right` | 标签位置：`Left` / `Right` |
| `LabelSpacing` | `double` | `-1` | 图标与标签之间的间距；`-1` 表示使用尺寸令牌默认值 |
| `IsEnabled` | `bool` (继承) | `true` | 是否可交互；`false` 触发 `:disabled` 伪类 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.CheckBox.Foreground` | 标签文本颜色 |
| `Background` | `IBrush?` (继承) | `Av.Brush.CheckBox.Background` | 勾选框背景色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.CheckBox.Border` | 勾选框边框色 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `CheckState` | `CheckState` | 当前三态枚举形式（`Checked` / `Unchecked` / `Indeterminate`） |
| `HasFocus` | `bool` | 是否拥有键盘焦点 |

---

## 3. AvCheckBoxGroup 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `ItemsSource` | `IEnumerable?` (继承) | `null` | 数据源，元素可为字符串 / 值对象 / `CheckBoxOption` |
| `SelectedValues` | `IList?` | `new AvaloniaList<object?>()` | 当前选中值集合，双向绑定；元素与子 `AvCheckBox.Value` 匹配 |
| `Orientation` | `Orientation` | `Horizontal` | 排列方向 |
| `Columns` | `int` | `0` | 列数：`0` 表示自动流式布局；`>0` 时启用 `UniformGrid` 固定列数 |
| `ItemSpacing` | `double` | `12` | 子项水平间距 |
| `RowSpacing` | `double` | `8` | 子项行间距（`Columns > 0` 或换行时生效） |
| `Size` | `CheckBoxSize` | `MD` | 统一子项尺寸；若子项显式设置 `Size` 则以子项为准 |
| `IsEnabled` | `bool` (继承) | `true` | 组级禁用；`false` 时所有子 `AvCheckBox.IsEnabled` 强制为 `false` |
| `HasError` | `bool` | `false` | 组级错误态，触发 `:error` 伪类；由 FormItem 校验状态传入 |
| `ErrorMessage` | `string?` | `null` | 组级错误提示信息 |
| `LabelPath` | `string?` | `null` | 当 `ItemsSource` 为对象集合时，取该属性作为子项 `Label` 文本 |
| `ValuePath` | `string?` | `null` | 当 `ItemsSource` 为对象集合时，取该属性作为子项 `Value` 键 |
| `DisabledPath` | `string?` | `null` | 当 `ItemsSource` 为对象集合时，取该属性判定是否禁用某子项 |
| `SelectAll` | `bool?` | `null` (可读写) | 反映"是否全选"三态：`true` 全选 / `false` 全不选 / `null` 部分选中；写入 `true`/`false` 可批量切换 |

### 只读派生属性

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `CheckedCount` | `int` | 当前选中子项数量 |
| `TotalCount` | `int` | 子项总数量 |

---

## 4. 枚举类型

### CheckBoxSize — 尺寸

| 值 | 图标大小 | 字号 | 图标—标签间距 | 说明 |
|----|----------|------|---------------|------|
| `SM` | 14 × 14 | 12 | 6 | 密集场景（工具栏、单元格） |
| `MD` | 16 × 16 | 14 | 8 | 默认尺寸，常规表单 |
| `LG` | 20 × 20 | 15 | 10 | 醒目场景（登录页、引导页） |

### CheckState — 选中态

| 值 | 说明 |
|----|------|
| `Unchecked` | 未选中，等价于 `IsChecked=false` |
| `Checked` | 已选中，等价于 `IsChecked=true` |
| `Indeterminate` | 半选，等价于 `IsChecked=null`（仅 `IsThreeState=true` 有效） |

### CheckBoxLabelPlacement — 标签位置

| 值 | 说明 |
|----|------|
| `Right` | 标签在勾选框右侧（默认，中文/英文左对齐场景） |
| `Left` | 标签在勾选框左侧（右对齐表单、数据表格勾选列） |

---

## 5. 事件

### AvCheckBox 事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Checked` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `true` 时触发 |
| `Unchecked` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `false` 时触发 |
| `Indeterminate` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `null` 时触发 |
| `IsCheckedChanged` | Direct | `CheckStateChangedEventArgs` | 任意态变更后触发，附带旧值/新值 |
| `Click` | Bubble | `RoutedEventArgs` | 用户点击后触发（Space/Enter 键激活也触发） |

### AvCheckBoxGroup 事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectionChanged` | Bubble | `CheckBoxGroupSelectionChangedEventArgs` | `SelectedValues` 变更后触发，附加/移除的值集 |
| `SelectAllChanged` | Bubble | `RoutedEventArgs` | `SelectAll` 三态发生变化时触发 |

### CheckStateChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldValue` | `bool?` | 旧的三态值 |
| `NewValue` | `bool?` | 新的三态值 |

### CheckBoxGroupSelectionChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `AddedItems` | `IReadOnlyList<object?>` | 新增选中的值 |
| `RemovedItems` | `IReadOnlyList<object?>` | 取消选中的值 |
| `CurrentValues` | `IReadOnlyList<object?>` | 变更后的完整选中值集合 |

---

## 6. 视觉状态与三态图示

### 三态可视化

| 态 | 视觉 | 图标 |
|----|------|------|
| Unchecked | 空心矩形 + 主题边框 | 无 |
| Checked | 主题主色填充 + 白色勾 | `M 3 8 L 6.5 11.5 L 13 4.5`（勾） |
| Indeterminate | 主题主色填充 + 白色短横 | `M 3 8 L 13 8`（横线） |

### 状态过渡

- `Unchecked → Checked`：背景色淡入 + 勾图 `Scale 0→1` 弹性 `Av.Easing.Standard` 140ms
- `Checked → Unchecked`：背景色淡出 + 勾图 `Scale 1→0`
- `Indeterminate` 状态与 `Checked` 使用相同背景，仅图标差异（横线代替勾）
- `Hover`：边框色过渡到 `Av.Brush.CheckBox.Border.Hover`（100ms）
- `Pressed`：图标 `Scale 0.9`（10ms 内），松开后回弹到 `1.0`
- `Disabled`：勾选框底/边/勾与标签前景全部换成实色禁用画刷（不叠整体透明度，禁用文字对底色约 3.5:1）
- `Error`：边框色改为 `Av.Brush.CheckBox.Border.Error`，Hover/Focus 派生色相应变更

---

## 7. 尺寸变体

### SM（小，14 × 14 图标）

用于工具栏筛选面板、数据表格勾选列。字号 12。

```xml
<avcb:AvCheckBox Size="SM" Label="仅显示未读" IsChecked="{Binding OnlyUnread}" />
```

### MD（中，16 × 16 图标）

默认尺寸。适用于大多数表单场景。字号 14。

### LG（大，20 × 20 图标）

醒目场景。字号 15。

---

## 8. 三态使用

### 单选框二态（默认）

```xml
<avcb:AvCheckBox Label="同意用户协议" IsChecked="{Binding Agreed}" />
```

### 单选框三态

```xml
<avcb:AvCheckBox
    IsThreeState="True"
    Label="接受全部条款"
    IsChecked="{Binding TermsState}" />
```

- `IsThreeState=True` 时用户点击循环：`Unchecked → Checked → Indeterminate → Unchecked`
- 若外部希望限制用户循环顺序，可以监听 `IsCheckedChanged` 事件并覆盖

### 半选 API 快捷通道

```xml
<avcb:AvCheckBox
    Label="全选"
    IsIndeterminate="{Binding IsPartial}"
    IsChecked="{Binding IsAll}" />
```

`IsIndeterminate` 与 `IsChecked=null` 保持同步；两者任一变化都会传播。

---

## 9. 复选框组（AvCheckBoxGroup）

### 字符串数据源

```xml
<avcb:AvCheckBoxGroup
    ItemsSource="{Binding Hobbies}"
    SelectedValues="{Binding SelectedHobbies}"
    Orientation="Horizontal" />
```

### 对象数据源 + 路径映射

```xml
<avcb:AvCheckBoxGroup
    ItemsSource="{Binding Cities}"
    SelectedValues="{Binding SelectedCityIds}"
    LabelPath="Name"
    ValuePath="Id"
    DisabledPath="IsBanned"
    Columns="4"
    RowSpacing="8"
    ItemSpacing="12" />
```

### 多列布局

- `Columns=0`（默认）：`WrapPanel` 流式布局，自动换行
- `Columns>0`：`UniformGrid` 固定列数，行高由子项对齐

### 全选联动

```xml
<StackPanel Spacing="8">
  <avcb:AvCheckBox
      Label="全选"
      IsThreeState="True"
      IsChecked="{Binding ElementName=Group, Path=SelectAll, Mode=TwoWay}" />
  <avcb:AvCheckBoxGroup
      x:Name="Group"
      ItemsSource="{Binding Options}"
      SelectedValues="{Binding Selected}" />
</StackPanel>
```

- 组内子项全部选中：`SelectAll=true`
- 组内子项全部未选：`SelectAll=false`
- 组内子项部分选中：`SelectAll=null`（半选）
- 外部写入 `SelectAll=true/false` 会批量勾选/清空所有非禁用子项

### CheckBoxOption 数据模型

组件库内置 `CheckBoxOption` 类型（可选，用户可用自定义类型 + Path 映射代替）：

```csharp
public sealed class CheckBoxOption
{
    public object? Value { get; set; }
    public string? Label { get; set; }
    public bool IsDisabled { get; set; }
}
```

---

## 10. 动画集成

`AvCheckBox` 通过 `Av.Animation.Behaviors.TransitionBehavior` 附加属性集成动画系统。

| 附加属性 | 值 | 触发时机 |
|----------|------|----------|
| `TransitionBehavior.IsEnabled` | `True` | 启用动画行为 |
| `TransitionBehavior.Scope` | `CheckBox` | 动画作用域标识 |
| `TransitionBehavior.HoverEnterName` | `CheckBox.Hover` | 鼠标进入时边框/背景色过渡 |
| `TransitionBehavior.HoverLeaveName` | `CheckBox.HoverLeave` | 鼠标离开时恢复 |
| `TransitionBehavior.CheckedName` | `CheckBox.Check` | 勾选态转换时图标 `Scale` 动画 |
| `TransitionBehavior.PressedName` | `CheckBox.Press` | 按下时图标短暂缩放 |

**减弱动效**：`ThemeManager.MotionScale == 0` 时禁用所有过渡与缩放动画，勾图直接显隐。

---

## 11. 使用示例

### 基础

```xml
<avcb:AvCheckBox Label="记住我" IsChecked="{Binding RememberMe}" />
```

### 禁用与只读

```xml
<avcb:AvCheckBox Label="已确认" IsChecked="True" IsEnabled="False" />
```

### 三态

```xml
<avcb:AvCheckBox
    Label="全选"
    IsThreeState="True"
    IsChecked="{Binding SelectAll, Mode=TwoWay}" />
```

### 组多选

```xml
<avcb:AvCheckBoxGroup
    ItemsSource="{Binding Fruits}"
    SelectedValues="{Binding Selected}"
    Orientation="Horizontal"
    ItemSpacing="16" />
```

### 组 + 全选联动

```xml
<StackPanel Spacing="8">
  <avcb:AvCheckBox
      Label="全选"
      IsThreeState="True"
      IsChecked="{Binding ElementName=GroupA, Path=SelectAll}" />
  <avcb:AvCheckBoxGroup
      x:Name="GroupA"
      Columns="3"
      RowSpacing="8"
      ItemsSource="{Binding Options}"
      SelectedValues="{Binding SelectedValues}" />
</StackPanel>
```

### 尺寸

```xml
<StackPanel Spacing="8">
  <avcb:AvCheckBox Size="SM" Label="Small" IsChecked="True" />
  <avcb:AvCheckBox Size="MD" Label="Medium" IsChecked="True" />
  <avcb:AvCheckBox Size="LG" Label="Large" IsChecked="True" />
</StackPanel>
```

### 与 FormItem 集成

```xml
<avform:AvFormItem Label="服务条款" IsRequired="True" ValidationErrors="{Binding TermsErrors}">
  <avcb:AvCheckBox Label="我已阅读并同意服务条款" IsChecked="{Binding TermsAccepted}" />
</avform:AvFormItem>

<avform:AvFormItem Label="选择爱好" ValidationErrors="{Binding HobbyErrors}">
  <avcb:AvCheckBoxGroup
      ItemsSource="{Binding Hobbies}"
      SelectedValues="{Binding SelectedHobbies}" />
</avform:AvFormItem>
```

### 错误态展示

```xml
<avcb:AvCheckBox
    Label="同意条款"
    IsChecked="{Binding Agreed}"
    HasError="{Binding AgreedInvalid}"
    ErrorMessage="必须同意方可继续" />
```

### 自定义标签内容

```xml
<avcb:AvCheckBox IsChecked="{Binding Agreed}">
  <TextBlock>
    <Run Text="我已阅读并同意 " />
    <Hyperlink>
      <Run Text="用户协议" />
    </Hyperlink>
  </TextBlock>
</avcb:AvCheckBox>
```

---

## 12. 资源令牌

以下为组件使用的全部资源令牌，均可在主题资源字典中覆盖。

### 尺寸令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.CheckBoxIcon.SM` | `14` | SM 尺寸勾选框边长 |
| `Av.Double.CheckBoxIcon.MD` | `16` | MD 尺寸勾选框边长 |
| `Av.Double.CheckBoxIcon.LG` | `20` | LG 尺寸勾选框边长 |
| `Av.Double.CheckBoxFontSize.SM` | `12` | SM 尺寸标签字号 |
| `Av.Double.CheckBoxFontSize.MD` | `14` | MD 尺寸标签字号 |
| `Av.Double.CheckBoxFontSize.LG` | `15` | LG 尺寸标签字号 |
| `Av.Double.CheckBoxLabelGap.SM` | `6` | SM 尺寸图标与标签间距 |
| `Av.Double.CheckBoxLabelGap.MD` | `8` | MD 尺寸图标与标签间距 |
| `Av.Double.CheckBoxLabelGap.LG` | `10` | LG 尺寸图标与标签间距 |

### 外观令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.CheckBox` | `3` | 勾选框圆角半径 |
| `Av.Thickness.CheckBox.Border` | `1` | 勾选框边框粗细 |
| `Av.Double.CheckBox.CheckStroke` | `1.6` | 勾图路径笔画粗细 |
| `Av.Double.CheckBox.IndeterminateStroke` | `2` | 半选态横线粗细 |

### 组容器令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.CheckBoxGroup.ItemSpacing` | `12` | 组内子项水平间距 |
| `Av.Double.CheckBoxGroup.RowSpacing` | `8` | 组内子项行间距 |

### 不透明度令牌

> 禁用态不设整体不透明度：由 `Background.Disabled` / `Background.Checked.Disabled` / `Border.Disabled` /
> `Check.Disabled` / `Foreground.Disabled` 五个实色画刷表达（取值口径见 `DisabledTone`）。
> 早期 `Opacity.CheckBox.Disabled=0.45` + `Label.Disabled=0.55` 与画刷 alpha 相乘后，禁用文字几乎与底色同色。

### 动画时长令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.CheckBox.Hover` | `0:0:0.100` (100ms) | 悬停边框/背景过渡时长 |
| `Av.Duration.CheckBox.Check` | `0:0:0.140` (140ms) | 勾选图标 Scale 动画时长 |
| `Av.Duration.CheckBox.Press` | `0:0:0.060` (60ms) | 按下缩放时长 |

### 主题画刷令牌

以下画刷通过 `DynamicResource` 引用，由主题系统（ThemeManager + CheckBoxRule）注入：

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.CheckBox.Background` | 未选中态背景色 |
| `Av.Brush.CheckBox.Background.Hover` | 未选中态悬停背景色 |
| `Av.Brush.CheckBox.Background.Disabled` | 禁用背景色 |
| `Av.Brush.CheckBox.Background.Checked` | 选中/半选态背景色（通常为主题主色） |
| `Av.Brush.CheckBox.Background.Checked.Hover` | 选中态悬停背景色 |
| `Av.Brush.CheckBox.Background.Checked.Disabled` | 选中态禁用背景色 |
| `Av.Brush.CheckBox.Border` | 默认边框色 |
| `Av.Brush.CheckBox.Border.Hover` | 悬停边框色 |
| `Av.Brush.CheckBox.Border.Checked` | 选中态边框色 |
| `Av.Brush.CheckBox.Border.Error` | 错误态边框色 |
| `Av.Brush.CheckBox.Border.Disabled` | 禁用边框色 |
| `Av.Brush.CheckBox.Check` | 勾图/半选横线笔画颜色（通常白色/反色） |
| `Av.Brush.CheckBox.Check.Disabled` | 禁用态勾图颜色 |
| `Av.Brush.CheckBox.Foreground` | 标签文本颜色 |
| `Av.Brush.CheckBox.Foreground.Disabled` | 禁用标签文本颜色 |
| `Av.Brush.CheckBox.Foreground.Error` | 错误态标签文本颜色 |
| `Av.Brush.CheckBox.Focus` | 焦点环颜色 |

---

## 13. 模板结构

### AvCheckBox 模板

模板定义在 `CheckBox.Template.axaml`：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Grid` | `PART_Root` | 承载图标与标签，`LabelPlacement` 决定列顺序 |
| 图标容器 | `Border` | `PART_Box` | 勾选框边框 + 背景 + 圆角，承载状态动画 |
| 勾图路径 | `Path` | `PART_CheckIcon` | `IsChecked=true` 时可见，`Scale` 动画驱动 |
| 半选横线 | `Path` | `PART_IndeterminateIcon` | `IsChecked=null` 时可见 |
| 标签容器 | `ContentPresenter` | `PART_Label` | 标签内容，绑定 `Label` 或 `Content` |
| 焦点环 | `Border` | `PART_FocusRing` | `:focus` 伪类下显示 |

### AvCheckBoxGroup 模板

模板定义在 `CheckBox.Group.Template.axaml`：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_Root` | 承载错误态边框（可选） |
| 面板 | `WrapPanel` / `UniformGrid` | `PART_ItemsPanel` | 由 `Columns` 决定：`0` 使用 `WrapPanel`，`>0` 使用 `UniformGrid` |
| 子项呈现 | `AvCheckBox` | — | 由 `ItemContainerStyle` 生成 |

### 伪类映射

#### AvCheckBox

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:size-sm` / `:size-md` / `:size-lg` | 尺寸变体 | `Size` 属性 |
| `:label-left` / `:label-right` | 标签位置 | `LabelPlacement` 属性 |
| `:checked` | 已选中 | `IsChecked=true`（Avalonia 内置） |
| `:unchecked` | 未选中 | `IsChecked=false` |
| `:indeterminate` | 半选 | `IsChecked=null`（Avalonia 内置） |
| `:pointerover` | 悬停 | Avalonia 内置 |
| `:pressed` | 按下 | Avalonia 内置 |
| `:focus` / `:focus-within` | 聚焦 | Avalonia 内置 |
| `:disabled` | 禁用 | Avalonia 内置 |
| `:error` | 错误态 | `HasError` 属性 |
| `:three-state` | 三态启用 | `IsThreeState` 属性 |

#### AvCheckBoxGroup

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:orientation-horizontal` / `:orientation-vertical` | 排列方向 | `Orientation` 属性 |
| `:grid` | 使用固定列布局 | `Columns > 0` |
| `:disabled` | 组级禁用 | Avalonia 内置 |
| `:error` | 错误态 | `HasError` 属性 |

---

## 14. 键盘交互

### AvCheckBox

| 按键 | 行为 |
|------|------|
| `Space` | 切换选中态；`IsThreeState=true` 时按 `Unchecked → Checked → Indeterminate → Unchecked` 循环 |
| `Enter` | 同 `Space`（若未被外层 Dialog/Form 拦截） |
| `Tab` | 移动焦点到下一个控件 |
| `Shift+Tab` | 移动焦点到上一个控件 |

### AvCheckBoxGroup

| 按键 | 行为 |
|------|------|
| `Tab` | 依次进入组内每个子 `AvCheckBox`（保持系统 Tab 行为） |
| `↑ / ↓ / ← / →` | 组内焦点导航（可选实现，默认沿用 Tab） |
| `Space` | 切换当前聚焦子项 |

---

## 15. 无障碍（Accessibility）

- **AutomationProperties.Name**：默认取 `Label`（或 `Content` 文本）；空则由外层 `AvFormItem.Label` 提供
- **AutomationProperties.ToggleState**：直接映射 `CheckState`
- **键盘可达**：所有交互均可通过 Space/Tab 完成
- **错误状态**：`:error` 伪类同时改变边框色 + 标签色 + 图标色，不仅依赖颜色
- **对比度**：默认前景/背景对比度 ≥ 4.5:1（WCAG AA）；勾图 vs 主题主色对比度 ≥ 3:1
- **减弱动效**：`ThemeManager.MotionScale == 0` 时禁用勾入动画

---

## 16. 与 FormItem 集成契约

`AvFormItem` 通过下列约定与内嵌 `AvCheckBox` / `AvCheckBoxGroup` 联动：

1. **值获取**：
   - 单 `AvCheckBox` → 取 `IsChecked`（`bool?`）
   - `AvCheckBoxGroup` → 取 `SelectedValues`（`IList?`）
2. **绑定注入**：FormItem 自动根据字段类型选择目标属性（`IsChecked` 或 `SelectedValues`），无需手动绑定
3. **必填校验**：
   - `AvCheckBox`：`IsRequired=true` 时 `IsChecked != true` 视为未通过
   - `AvCheckBoxGroup`：`IsRequired=true` 时 `SelectedValues == null || Count == 0` 视为未通过
4. **错误消息传递**：`AvFormItem.ValidationErrors` 首条错误 → 子控件 `ErrorMessage`；`HasError` 置为 `true`
5. **尺寸继承**：`AvFormItem.Size` 变更时，若子控件 `Size` 未显式设置则同步变更
6. **禁用继承**：`AvFormItem.IsEnabled=false` 时，子控件强制禁用

---

## 17. 依赖

- `Avalonia` 11.3.6（`ToggleButton` / `ItemsControl` / `WrapPanel` / `UniformGrid`）
- `Av.Animation`（`TransitionBehavior` 附加属性）
- `Av.Theme`（`Av.Brush.CheckBox.*` 语义规则由 `CheckBoxRule` 提供）

---

## 18. 已知边界与后续增强

- **本组件不含**：树形复选（父子级联勾选交由 `AvTree` 组件）、Segment 分段按钮组样式（属 `AvRadioGroup Variant=Button` 或独立 `AvSegmented`）
- **暂不支持**：虚拟化大数据组（当前 `AvCheckBoxGroup` 面向 <100 条选项）、拖拽排序
- **B2.2 阶段可先跳过**：`SelectAll` 双向联动优化、`DisabledPath` 高级路径解析（先满足字符串/固定对象）

---

**文档结束**。后续 Task B2.2 起将按此文档实现控件骨架，本文档为需求单一来源。
