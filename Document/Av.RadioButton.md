# Av.RadioButton 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-02
> **状态**: 规划中（Task B3.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B3 · Task B3.1 ~ B3.3
> **参考蓝本**: [Av.CheckBox.md](./Av.CheckBox.md) / [Av.TextBox.md](./Av.TextBox.md) / [Av.Button.md](./Av.Button.md)

---

## 1. 概述

`Av.RadioButton` 程序集提供两个控件：

- **`AvRadioButton`**：单个单选按钮，继承自 Avalonia 的 `RadioButton`（内置互斥逻辑），命名空间 `Av.RadioButton.Controls`。
- **`AvRadioGroup`**：单选按钮组容器，继承自 `ItemsControl`，命名空间 `Av.RadioButton.Controls`。通过 `ItemsSource` 生成 `AvRadioButton` 子项，并把"组内唯一被选中"状态汇总为强类型值 `SelectedValue`。支持 **`Variant=Button` 分段选择器（Segmented）** 视觉变体。

两者提供 3 种尺寸（SM、MD、LG）、单选互斥（同一 `GroupName` 内最多一个 `IsChecked=true`）、选中态圆点 SVG 图标、hover / pressed / disabled / error 等视觉状态、勾入 `Scale` 微动画。组件与 `AvFormItem` 集成，支持表单校验错误态传导；`AvRadioGroup` 通过 `ValuePath`/`DisabledPath`/`LabelPath` 实现对象集合绑定。所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

> 与 `AvCheckBox` 的关键差异：单选按钮组内**最多一项为 true**，且**不存在半选态**（因此取消 §8"三态使用"章节，替换为"互斥联动"）；同时 `AvRadioGroup` 提供 **`Button` 变体（分段选择器）** 视觉模式。

---

## 2. AvRadioButton 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsChecked` | `bool` | `false` | 是否被选中；同一 `GroupName` 内**互斥**，最多一个为 `true` |
| `GroupName` | `string?` | `null` | 分组名称；相同 `GroupName` 的单选按钮构成一个互斥组（继承自 `RadioButton`） |
| `Label` | `string?` | `null` | 单选按钮右侧文字标签（等价于 `Content`，为语义清晰单独暴露） |
| `Content` | `object?` (继承) | `null` | 单选按钮右侧内容槽，可放置任意控件；若 `Label` 与 `Content` 同时存在，以 `Content` 为准 |
| `Size` | `RadioButtonSize` | `MD` | 尺寸变体（SM / MD / LG） |
| `Value` | `object?` | `null` | 组模式下的值键。`AvRadioGroup` 会将该属性与 `SelectedValue` 比较 |
| `HasError` | `bool` | `false` | 是否处于错误态，触发 `:error` 伪类，供 FormItem 联动 |
| `ErrorMessage` | `string?` | `null` | 错误提示信息（不在自身内展示，由外层 FormItem/Tooltip 消费） |
| `LabelPlacement` | `RadioButtonLabelPlacement` | `Right` | 标签位置：`Left` / `Right` |
| `LabelSpacing` | `double` | `-1` | 图标与标签之间的间距；`-1` 表示使用尺寸令牌默认值 |
| `IsEnabled` | `bool` (继承) | `true` | 是否可交互；`false` 触发 `:disabled` 伪类 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.RadioButton.Foreground` | 标签文本颜色 |
| `Background` | `IBrush?` (继承) | `Av.Brush.RadioButton.Background` | 圆环背景色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.RadioButton.Border` | 圆环边框色 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `HasFocus` | `bool` | 是否拥有键盘焦点 |

---

## 3. AvRadioGroup 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `ItemsSource` | `IEnumerable?` (继承) | `null` | 数据源，元素可为字符串 / 值对象 / `RadioOption` |
| `SelectedValue` | `object?` | `null` | 当前选中项的 `Value`，双向绑定；与子 `AvRadioButton.Value` 匹配 |
| `GroupName` | `string?` | `null` | 透传给所有子 `AvRadioButton.GroupName`，确保容器外互斥隔离 |
| `Orientation` | `Orientation` | `Vertical` | 排列方向（单选更常用垂直，水平多用于分段选择器） |
| `Columns` | `int` | `0` | 列数：`0` 表示自动流式布局；`>0` 时启用 `UniformGrid` 固定列数 |
| `ItemSpacing` | `double` | `8` | 子项水平间距 |
| `RowSpacing` | `double` | `8` | 子项行间距（`Columns > 0` 或换行时生效） |
| `Size` | `RadioButtonSize` | `MD` | 统一子项尺寸；若子项显式设置 `Size` 则以子项为准 |
| `Variant` | `RadioGroupVariant` | `Line` | 视觉变体：`Line`（默认单选样式）/ `Button`（分段选择器） |
| `IsEnabled` | `bool` (继承) | `true` | 组级禁用；`false` 时所有子 `AvRadioButton.IsEnabled` 强制为 `false` |
| `HasError` | `bool` | `false` | 组级错误态，触发 `:error` 伪类；由 FormItem 校验状态传入 |
| `ErrorMessage` | `string?` | `null` | 组级错误提示信息 |
| `LabelPath` | `string?` | `null` | 当 `ItemsSource` 为对象集合时，取该属性作为子项 `Label` 文本 |
| `ValuePath` | `string?` | `null` | 当 `ItemsSource` 为对象集合时，取该属性作为子项 `Value` 键 |
| `DisabledPath` | `string?` | `null` | 当 `ItemsSource` 为对象集合时，取该属性判定是否禁用某子项 |

### 只读派生属性

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `SelectedItem` | `object?` | 当前选中项的原始对象（解析自 `ItemsSource`），与 `SelectedValue` 对应 |
| `IsAnySelected` | `bool` | 组内是否有任一子项被选中（用于"请选择"校验） |

---

## 4. 枚举类型

### RadioButtonSize — 尺寸

| 值 | 圆环直径 | 圆点直径 | 字号 | 图标—标签间距 | 说明 |
|----|----------|----------|------|---------------|------|
| `SM` | 14 | 6 | 12 | 6 | 密集场景（工具栏、单元格） |
| `MD` | 16 | 8 | 14 | 8 | 默认尺寸，常规表单 |
| `LG` | 20 | 10 | 15 | 10 | 醒目场景（登录页、引导页、设置向导） |

### RadioGroupVariant — 视觉变体

| 值 | 说明 |
|----|------|
| `Line` | 经典单选样式：左侧/右侧小圆环 + 文字标签（默认） |
| `Button` | 分段选择器（Segmented Control）：每个选项以按钮形态排成一组，选中项高亮；常用于"日/周/月"切换、"列表/网格"切换等紧凑切换场景 |

### RadioButtonLabelPlacement — 标签位置

| 值 | 说明 |
|----|------|
| `Right` | 标签在圆环右侧（默认，中文/英文左对齐场景） |
| `Left` | 标签在圆环左侧（右对齐表单、数据表格勾选列） |

---

## 5. 事件

### AvRadioButton 事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Checked` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `true` 时触发 |
| `Unchecked` | Bubble | `RoutedEventArgs` | `IsChecked` 变更为 `false` 时触发 |
| `IsCheckedChanged` | Direct | `RoutedEventArgs` | 任意态变更后触发，附加 OldValue/NewValue（继承自 `ToggleButton`） |
| `Click` | Bubble | `RoutedEventArgs` | 用户点击后触发（Space 键激活也触发） |

### AvRadioGroup 事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectionChanged` | Bubble | `RadioGroupSelectionChangedEventArgs` | `SelectedValue` 变更后触发，附加旧/新值 |
| `SelectionChanging` | Tunnel | `RadioGroupSelectionChangingEventArgs` | 选中即将变更（可取消），用于"未保存提示"等拦截场景 |

### RadioGroupSelectionChangedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldValue` | `object?` | 旧选中值 |
| `NewValue` | `object?` | 新选中值 |
| `OldItem` | `object?` | 旧选中项原始对象 |
| `NewItem` | `object?` | 新选中项原始对象 |

### RadioGroupSelectionChangingEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `OldValue` | `object?` | 旧选中值 |
| `NewValue` | `object?` | 新选中值（候选） |
| `Cancel` | `bool` | 设为 `true` 可阻止本次切换 |

---

## 6. 视觉状态与单选图示

### 选中态可视化

| 态 | 视觉 | 圆点图示 |
|----|------|----------|
| Unchecked | 空心圆环 + 主题边框 | 无 |
| Checked | 主题主色填充圆环 + 内部白点（圆点） | 圆点，半径 ≈ 圆环直径的 40% |

### 状态过渡

- `Unchecked → Checked`：边框色淡入到主色 + 圆点 `Scale 0→1` 弹性 `Av.Easing.Standard` 140ms
- `Checked → Unchecked`：圆点 `Scale 1→0` 120ms
- `Hover`：边框色过渡到 `Av.Brush.RadioButton.Border.Hover`（100ms）
- `Pressed`：圆环 `Scale 0.94`（60ms 内），松开后回弹到 `1.0`
- `Disabled`：圆环底/边/圆点与标签前景全部换成实色禁用画刷（不叠整体透明度，禁用文字对底色约 3.5:1）；分段变体禁用并选中时主色换中性灰
- `Error`：边框色改为 `Av.Brush.RadioButton.Border.Error`，Hover/Focus 派生色相应变更

### Button 变体（分段选择器）

- 子项呈现为矩形按钮，按 `Orientation` 横向或纵向紧密排列
- 选中项：填充主题主色 + 白色文字 + 微微凸起的阴影
- 未选中项：透明背景 + 主题边框 + 主题前景色
- 容器圆角统一作用于外框，子项内部不绘制圆角，相邻子项通过边框拼接形成连续的"分段"外观
- 过渡动画：背景色 + 文字色 100ms 平滑切换；选中指示条（仅水平）从中心扩展 `ScaleX 0→1` 140ms

---

## 7. 尺寸变体

### SM（小，14 × 14 圆环）

用于工具栏、数据表格行内单选列。字号 12。

```xml
<avrb:AvRadioButton Size="SM" Label="仅显示未读" GroupName="filter" />
```

### MD（中，16 × 16 圆环）

默认尺寸。适用于大多数表单场景。字号 14。

### LG（大，20 × 20 圆环）

醒目场景：登录页、设置向导、引导型表单。字号 15。

---

## 8. 互斥联动（替代 CheckBox 的"三态使用"章节）

> 单选按钮**无半选态**，核心是"组内互斥联动"。本节取代 CheckBox 文档中的"三态使用"。

### 基础二态（默认）

```xml
<StackPanel>
  <avrb:AvRadioButton Label="男" GroupName="gender" />
  <avrb:AvRadioButton Label="女" GroupName="gender" />
</StackPanel>
```

- 同一 `GroupName` 内同时只能有**一个** `IsChecked=true`
- 用户点击未选中项时，自动取消同组内其它已选中项
- 用户点击已选中项：**保持选中**（与 CheckBox 行为不同，单选按钮不会"取消选择"以确保始终有选项）

### 与值绑定

```xml
<StackPanel>
  <avrb:AvRadioButton Label="男" GroupName="gender" Value="male" IsChecked="{Binding IsMale}" />
  <avrb:AvRadioButton Label="女" GroupName="gender" Value="female" IsChecked="{Binding IsFemale}" />
</StackPanel>
```

ViewModel 通过 `IsMale` / `IsFemale` 两个 `bool` 控制选中态（互斥由控件层保证）；适合枚举值较少的简单场景。

> 推荐使用 `AvRadioGroup` 配合 `SelectedValue` 单一强类型值，避免在 ViewModel 维护多个 bool 字段。

### 拦截切换（SelectionChanging）

```csharp
private void OnSelectionChanging(object? sender, RadioGroupSelectionChangingEventArgs e)
{
    if (HasUnsavedChanges)
    {
        e.Cancel = true;
        ShowConfirmDialog("存在未保存修改，是否放弃并继续？");
    }
}
```

---

## 9. 单选组（AvRadioGroup）

### 字符串数据源

```xml
<avrb:AvRadioGroup
    GroupName="size"
    ItemsSource="{Binding Sizes}"
    SelectedValue="{Binding SelectedSize}"
    Orientation="Vertical" />
```

### 对象数据源 + 路径映射

```xml
<avrb:AvRadioGroup
    GroupName="shipping"
    ItemsSource="{Binding ShippingMethods}"
    SelectedValue="{Binding SelectedShipping}"
    LabelPath="DisplayName"
    ValuePath="Code"
    DisabledPath="IsUnavailable" />
```

- `LabelPath`：子项 `Label` 文本来源
- `ValuePath`：子项 `Value` 键来源（必填，否则 SelectedValue 无法匹配）
- `DisabledPath`：该属性 `true` 时子项自动禁用

### 多列布局

- `Columns=0`（默认）：`WrapPanel` 流式布局，自动换行
- `Columns>0`：`UniformGrid` 固定列数，行高由子项对齐

### Button 变体（分段选择器）

```xml
<avrb:AvRadioGroup
    GroupName="view-mode"
    Variant="Button"
    ItemsSource="{Binding ViewModes}"
    SelectedValue="{Binding CurrentView}"
    LabelPath="Name"
    ValuePath="Key" />
```

- 渲染为水平/纵向排列的"按钮组"，选中项高亮
- 适合 2~5 个互斥选项的紧凑切换场景（视图模式、排序方式、过滤粒度等）
- **与 FormItem 集成时**：`SelectedValue` 为 `null` 时同样可触发必填校验

### 容器外互斥（GroupName 透传）

`AvRadioGroup` 内部生成的 `AvRadioButton` 会自动获得组级 `GroupName`（默认 = 控件自身 `x:Name` 或运行时 GUID），确保容器外不会与其它单选按钮组发生互斥串扰。开发者也可显式设置 `GroupName` 强制让两个 `AvRadioGroup` 共享同一互斥组。

### RadioOption 数据模型

组件库内置 `RadioOption` 类型（可选，用户可用自定义类型 + Path 映射代替）：

```csharp
public sealed class RadioOption
{
    public object? Value { get; set; }
    public string? Label { get; set; }
    public bool IsDisabled { get; set; }
}
```

### IsAnySelected 与 FormItem 必填校验

```xml
<avform:AvFormItem Label="性别" IsRequired="True"
                   ValidationErrors="{Binding GenderErrors}">
  <avrb:AvRadioGroup
      GroupName="gender"
      ItemsSource="{Binding Genders}"
      SelectedValue="{Binding SelectedGender}" />
</avform:AvFormItem>
```

- `IsRequired=true` 时，若 `IsAnySelected=false`（即 `SelectedValue == null`）视为未通过
- `SelectedValue` 写入非空值时清除错误

---

## 10. 动画集成

`AvRadioButton` 通过 `Av.Animation.Behaviors.TransitionBehavior` 附加属性集成动画系统。

| 附加属性 | 值 | 触发时机 |
|----------|------|----------|
| `TransitionBehavior.IsEnabled` | `True` | 启用动画行为 |
| `TransitionBehavior.Scope` | `RadioButton` | 动画作用域标识 |
| `TransitionBehavior.HoverEnterName` | `RadioButton.Hover` | 鼠标进入时边框/背景色过渡 |
| `TransitionBehavior.HoverLeaveName` | `RadioButton.HoverLeave` | 鼠标离开时恢复 |
| `TransitionBehavior.CheckedName` | `RadioButton.Check` | 选中态转换时圆点 `Scale` 动画 |
| `TransitionBehavior.PressedName` | `RadioButton.Press` | 按下时圆环短暂缩放 |
| `TransitionBehavior.SwitchName` | `RadioButton.Switch` | 切换选中项时旧/新圆点连贯动画（仅 Button 变体） |

**减弱动效**：`ThemeManager.MotionScale == 0` 时禁用所有过渡与缩放动画，圆点直接显隐。

---

## 11. 使用示例

### 基础单选

```xml
<StackPanel Spacing="8">
  <avrb:AvRadioButton Label="男" GroupName="gender" />
  <avrb:AvRadioButton Label="女" GroupName="gender" />
</StackPanel>
```

### 禁用与只读

```xml
<avrb:AvRadioButton Label="已确认" IsChecked="True" IsEnabled="False" />
<avrb:AvRadioButton Label="管理员" IsChecked="True" IsEnabled="False" />
```

### 组单选（字符串数据源）

```xml
<avrb:AvRadioGroup
    GroupName="size"
    ItemsSource="{Binding Sizes}"
    SelectedValue="{Binding SelectedSize}" />
```

### 组单选（对象数据源 + 路径映射）

```xml
<avrb:AvRadioGroup
    GroupName="shipping"
    ItemsSource="{Binding ShippingMethods}"
    SelectedValue="{Binding SelectedShipping}"
    LabelPath="DisplayName"
    ValuePath="Code"
    DisabledPath="IsUnavailable" />
```

### 分段选择器（Button 变体）

```xml
<avrb:AvRadioGroup
    GroupName="view-mode"
    Variant="Button"
    ItemsSource="{Binding ViewModes}"
    SelectedValue="{Binding CurrentView}" />
```

### 多列布局

```xml
<avrb:AvRadioGroup
    GroupName="city"
    ItemsSource="{Binding Cities}"
    SelectedValue="{Binding SelectedCity}"
    Columns="4"
    RowSpacing="8"
    ItemSpacing="12" />
```

### 尺寸

```xml
<StackPanel Spacing="8">
  <avrb:AvRadioButton Size="SM" Label="Small" GroupName="demo" />
  <avrb:AvRadioButton Size="MD" Label="Medium" GroupName="demo" />
  <avrb:AvRadioButton Size="LG" Label="Large" GroupName="demo" />
</StackPanel>
```

### 与 FormItem 集成

```xml
<avform:AvFormItem Label="性别" IsRequired="True" ValidationErrors="{Binding GenderErrors}">
  <avrb:AvRadioGroup
      GroupName="gender"
      ItemsSource="{Binding Genders}"
      SelectedValue="{Binding SelectedGender}" />
</avform:AvFormItem>

<avform:AvFormItem Label="配送方式" ValidationErrors="{Binding ShippingErrors}">
  <avrb:AvRadioGroup
      GroupName="shipping"
      ItemsSource="{Binding ShippingMethods}"
      SelectedValue="{Binding SelectedShipping}" />
</avform:AvFormItem>
```

### 错误态展示

```xml
<avrb:AvRadioButton
    Label="同意条款"
    IsChecked="{Binding Agreed}"
    HasError="{Binding AgreedInvalid}"
    ErrorMessage="必须选择同意方可继续" />
```

### 拦截切换

```csharp
// ViewModel
[RelayCommand]
private void OnSelectionChanging(RadioGroupSelectionChangingEventArgs e)
{
    if (HasUnsavedChanges)
    {
        e.Cancel = true;
        _ = _dialogService.ConfirmAsync("存在未保存修改，是否放弃？");
    }
}
```

```xml
<avrb:AvRadioGroup
    ItemsSource="{Binding Modes}"
    SelectedValue="{Binding CurrentMode}"
    SelectionChanging="OnSelectionChanging" />
```

### 自定义标签内容

```xml
<avrb:AvRadioButton GroupName="agreement">
  <TextBlock>
    <Run Text="我已阅读并同意 " />
    <Hyperlink>
      <Run Text="用户协议" />
    </Hyperlink>
  </TextBlock>
</avrb:AvRadioButton>
```

---

## 12. 资源令牌

以下为组件使用的全部资源令牌，均可在主题资源字典中覆盖。

### 尺寸令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.RadioButton.Outer.SM` | `14` | SM 尺寸圆环直径 |
| `Av.Double.RadioButton.Outer.MD` | `16` | MD 尺寸圆环直径 |
| `Av.Double.RadioButton.Outer.LG` | `20` | LG 尺寸圆环直径 |
| `Av.Double.RadioButton.Inner.SM` | `6` | SM 尺寸圆点直径 |
| `Av.Double.RadioButton.Inner.MD` | `8` | MD 尺寸圆点直径 |
| `Av.Double.RadioButton.Inner.LG` | `10` | LG 尺寸圆点直径 |
| `Av.Double.RadioButtonFontSize.SM` | `12` | SM 尺寸标签字号 |
| `Av.Double.RadioButtonFontSize.MD` | `14` | MD 尺寸标签字号 |
| `Av.Double.RadioButtonFontSize.LG` | `15` | LG 尺寸标签字号 |
| `Av.Double.RadioButtonLabelGap.SM` | `6` | SM 尺寸圆环与标签间距 |
| `Av.Double.RadioButtonLabelGap.MD` | `8` | MD 尺寸圆环与标签间距 |
| `Av.Double.RadioButtonLabelGap.LG` | `10` | LG 尺寸圆环与标签间距 |

### 外观令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.RadioButton` | `9999` | 圆环圆角（默认正圆） |
| `Av.Thickness.RadioButton.Border` | `1.6` | 圆环边框粗细 |
| `Av.Corner.RadioGroup.Button` | `6` | Button 变体外框圆角 |
| `Av.Thickness.RadioGroup.Button.Border` | `1` | Button 变体边框粗细 |
| `Av.Double.RadioGroup.Button.PaddingX` | `14` | Button 变体水平内边距 |
| `Av.Double.RadioGroup.Button.PaddingY` | `6` | Button 变体垂直内边距 |
| `Av.Double.RadioGroup.Button.MinWidth` | `72` | Button 变体最小宽度 |

### 组容器令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.RadioGroup.ItemSpacing` | `8` | 组内子项水平间距 |
| `Av.Double.RadioGroup.RowSpacing` | `8` | 组内子项行间距 |

### 不透明度令牌

> 禁用态不设整体不透明度：由 `Background.Disabled` / `Background.Checked.Disabled` / `Border.Disabled` /
> `Dot.Disabled` / `Foreground.Disabled` 五个实色画刷表达（取值口径见 `DisabledTone`）。

### 动画时长令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.RadioButton.Hover` | `0:0:0.100` (100ms) | 悬停边框/背景过渡时长 |
| `Av.Duration.RadioButton.Check` | `0:0:0.140` (140ms) | 圆点 Scale 动画时长 |
| `Av.Duration.RadioButton.Press` | `0:0:0.060` (60ms) | 按下缩放时长 |
| `Av.Duration.RadioButton.Switch` | `0:0:0.160` (160ms) | Button 变体切换指示条动画时长 |

### 主题画刷令牌

以下画刷通过 `DynamicResource` 引用，由主题系统（ThemeManager + RadioButtonRule）注入：

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.RadioButton.Background` | 未选中态圆环背景色 |
| `Av.Brush.RadioButton.Background.Hover` | 未选中态悬停背景色 |
| `Av.Brush.RadioButton.Background.Disabled` | 禁用背景色 |
| `Av.Brush.RadioButton.Background.Checked` | 选中态圆环填充色（通常为主题主色） |
| `Av.Brush.RadioButton.Background.Checked.Hover` | 选中态悬停背景色 |
| `Av.Brush.RadioButton.Background.Checked.Disabled` | 选中态禁用背景色 |
| `Av.Brush.RadioButton.Border` | 默认边框色 |
| `Av.Brush.RadioButton.Border.Hover` | 悬停边框色 |
| `Av.Brush.RadioButton.Border.Checked` | 选中态边框色（通常与 `Background.Checked` 同色） |
| `Av.Brush.RadioButton.Border.Error` | 错误态边框色 |
| `Av.Brush.RadioButton.Border.Disabled` | 禁用边框色 |
| `Av.Brush.RadioButton.Dot` | 内部圆点颜色（通常白色/反色） |
| `Av.Brush.RadioButton.Dot.Disabled` | 禁用态圆点颜色 |
| `Av.Brush.RadioButton.Foreground` | 标签文本颜色 |
| `Av.Brush.RadioButton.Foreground.Disabled` | 禁用标签文本颜色 |
| `Av.Brush.RadioButton.Foreground.Error` | 错误态标签文本颜色 |
| `Av.Brush.RadioButton.Focus` | 焦点环颜色 |
| `Av.Brush.RadioButton.Button.Background` | Button 变体未选中背景色 |
| `Av.Brush.RadioButton.Button.Background.Hover` | Button 变体悬停背景色 |
| `Av.Brush.RadioButton.Button.Background.Checked` | Button 变体选中背景色 |
| `Av.Brush.RadioButton.Button.Border` | Button 变体边框色 |
| `Av.Brush.RadioButton.Button.Foreground` | Button 变体未选中文字色 |
| `Av.Brush.RadioButton.Button.Foreground.Checked` | Button 变体选中文字色 |

---

## 13. 模板结构

### AvRadioButton 模板

模板定义在 `RadioButton.Template.axaml`：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Grid` | `PART_Root` | 承载圆环与标签，`LabelPlacement` 决定列顺序 |
| 圆环容器 | `Grid` | `PART_Outer` | 圆形边框 + 背景，承载状态动画 |
| 内部圆点 | `Ellipse` | `PART_Inner` | 选中时可见，`Scale` 动画驱动 |
| 标签容器 | `ContentPresenter` | `PART_Label` | 标签内容，绑定 `Label` 或 `Content` |
| 焦点环 | `Border` | `PART_FocusRing` | `:focus` 伪类下显示 |

> 与 `AvCheckBox` 的关键差异：`PART_Outer` 是 **Grid（内含 Ellipse `PART_Inner`）** 而非 `Border`；圆点通过 `Ellipse` 天然呈现正圆，无需 SVG 路径。

### AvRadioGroup 模板

模板定义在 `RadioGroup.Template.axaml`：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_GroupRoot` | 承载错误态边框 + Button 变体外框圆角 |
| 面板 | `WrapPanel` / `UniformGrid` / `StackPanel` | `PART_ItemsPanel` | 由 `Columns` 决定：`0` 使用 `WrapPanel`，`>0` 使用 `UniformGrid`；Button 变体优先 `StackPanel` 紧密排列 |
| 子项呈现 | `AvRadioButton` | — | 由 `ItemContainerStyle` 生成 |

### 伪类映射

#### AvRadioButton

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:size-sm` / `:size-md` / `:size-lg` | 尺寸变体 | `Size` 属性 |
| `:label-left` / `:label-right` | 标签位置 | `LabelPlacement` 属性 |
| `:checked` | 已选中 | `IsChecked=true`（继承自 `RadioButton`） |
| `:unchecked` | 未选中 | `IsChecked=false` |
| `:pointerover` | 悬停 | Avalonia 内置 |
| `:pressed` | 按下 | Avalonia 内置 |
| `:focus` / `:focus-within` | 聚焦 | Avalonia 内置 |
| `:disabled` | 禁用 | Avalonia 内置 |
| `:error` | 错误态 | `HasError` 属性 |

#### AvRadioGroup

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:variant-line` | 经典单选样式 | `Variant=Line` |
| `:variant-button` | 分段选择器 | `Variant=Button` |
| `:orientation-horizontal` / `:orientation-vertical` | 排列方向 | `Orientation` 属性 |
| `:grid` | 使用固定列布局 | `Columns > 0` |
| `:disabled` | 组级禁用 | Avalonia 内置 |
| `:error` | 错误态 | `HasError` 属性 |

---

## 14. 键盘交互

### AvRadioButton

| 按键 | 行为 |
|------|------|
| `Space` | 选中当前项（若未选中），同时取消同 `GroupName` 内其它已选中项 |
| `Enter` | 同 `Space`（若未被外层 Dialog/Form 拦截） |
| `Tab` | 移动焦点到下一个控件 |
| `Shift+Tab` | 移动焦点到上一个控件 |
| `↑ / ↓` | **仅 Button 变体**：在分段选择器内切换选中项 |
| `← / →` | **仅 Button 变体且 Orientation=Horizontal**：在分段选择器内切换选中项 |

### AvRadioGroup

| 按键 | 行为 |
|------|------|
| `Tab` | 依次进入组内每个子 `AvRadioButton`（保持系统 Tab 行为） |
| `↑ / ↓ / ← / →` | 沿 `Orientation` 方向切换组内子项的选中态（可选实现，默认沿用 Tab + Space） |
| `Space` | 选中当前聚焦子项（同 AvRadioButton） |

---

## 15. 无障碍（Accessibility）

- **AutomationProperties.Name**：默认取 `Label`（或 `Content` 文本）；空则由外层 `AvFormItem.Label` 提供
- **AutomationProperties.SelectionItem**：直接映射 `IsChecked`，配合 `RadioButtonListItem` 模式可被屏幕阅读器识别为"列表中的可选项"
- **键盘可达**：所有交互均可通过 Space/Tab 完成；Button 变体额外支持方向键
- **错误状态**：`:error` 伪类同时改变边框色 + 标签色 + 圆点色，不仅依赖颜色
- **对比度**：默认前景/背景对比度 ≥ 4.5:1（WCAG AA）；圆点 vs 圆环对比度 ≥ 3:1
- **减弱动效**：`ThemeManager.MotionScale == 0` 时禁用圆点 Scale 动画

---

## 16. 与 FormItem 集成契约

`AvFormItem` 通过下列约定与内嵌 `AvRadioButton` / `AvRadioGroup` 联动：

1. **值获取**：
   - 单 `AvRadioButton` → 取 `IsChecked`（`bool`）
   - `AvRadioGroup` → 取 `SelectedValue`（`object?`）
2. **绑定注入**：FormItem 自动根据字段类型选择目标属性（`IsChecked` 或 `SelectedValue`），无需手动绑定
3. **必填校验**：
   - `AvRadioButton`：通常不单独使用 `IsRequired`（单个单选按钮无意义），由所属组的 `IsAnySelected` 决定
   - `AvRadioGroup`：`IsRequired=true` 时 `SelectedValue == null`（即 `IsAnySelected=false`）视为未通过
4. **错误消息传递**：`AvFormItem.ValidationErrors` 首条错误 → 子控件 `ErrorMessage`；`HasError` 置为 `true`
5. **尺寸继承**：`AvFormItem.Size` 变更时，若子控件 `Size` 未显式设置则同步变更
6. **禁用继承**：`AvFormItem.IsEnabled=false` 时，子控件强制禁用

---

## 17. 依赖

- `Avalonia` 11.3.6（`RadioButton` / `ItemsControl` / `WrapPanel` / `UniformGrid` / `Ellipse`）
- `Av.Animation`（`TransitionBehavior` 附加属性）
- `Av.Theme`（`Av.Brush.RadioButton.*` 语义规则由 `RadioButtonRule` 提供）

---

## 18. 已知边界与后续增强

- **本组件不含**：树形单选（父子级联交由 `AvTree` 组件）、多选功能（请使用 `AvCheckBox`）、按钮式工具栏（请使用 `AvSegmented` 或 `AvTabs Variant=Segment`）
- **暂不支持**：自定义圆点 SVG 形状（当前固定为正圆 `Ellipse`）、虚拟化大数据组（当前 `AvRadioGroup` 面向 <50 条选项，>5 个选项时建议改用 `AvSelect`）
- **B3.2 阶段可先跳过**：`SelectionChanging` 拦截事件的高级用法（如 `Task` 异步确认）、`RadioGroup` 容器外 `GroupName` 共享的复杂场景
- **后续增强**：
  - 圆点形状可配置（`RadioButtonDotShape` 枚举：Circle / Square / Diamond）
  - 选中态支持 `Icon` 替换圆点
  - `AvRadioGroup` 集成 `AvTooltip` 在 `DisabledPath=true` 的子项上展示禁用原因

---

**文档结束**。后续 Task B3.2 起将按此文档实现控件骨架，本文档为需求单一来源。
