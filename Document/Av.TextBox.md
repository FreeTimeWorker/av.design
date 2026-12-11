# Av.TextBox 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-02
> **状态**: 规划中（Task B1.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B1 · Task B1.1 ~ B1.4
> **参考蓝本**: [Av.Button.md](./Av.Button.md)

---

## 1. 概述

`AvTextBox` 是 Av UI 设计系统的文本输入组件，继承自 Avalonia 的 `TemplatedControl`，命名空间为 `Av.TextBox.Controls`，程序集为 `Av.TextBox`。

该组件提供 3 种视觉样式变体（Outline、Filled、Underline）和 4 种尺寸（XS、SM、MD、LG），支持单行/多行输入、密码输入、数字输入、邮箱输入等多种输入类型，具备前后缀插槽、字数统计、一键清空、防抖输入、错误校验态展示等能力。作为 `AvFormItem` 的默认输入控件，与表单校验体系深度集成，所有样式均通过 `DynamicResource` 实现，支持主题动态切换。

---

## 2. 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Text` | `string?` | `null` | 文本内容，支持双向绑定；受 `DebounceDelay` 影响 |
| `Placeholder` | `string?` | `null` | 占位提示文字，仅在 `Text` 为空时显示 |
| `IsReadOnly` | `bool` | `false` | 是否只读，只读时保持可选中/复制但禁止编辑 |
| `IsClearable` | `bool` | `false` | 是否显示清空按钮（仅在获得焦点且有内容时可见） |
| `MaxLength` | `int` | `0` | 最大输入长度，`0` 或负数表示不限；超限时截断 |
| `InputType` | `TextInputType` | `Text` | 输入类型（Text/Number/Password/Email） |
| `ShowCount` | `bool` | `false` | 是否显示字数统计（形如 `12 / 50`） |
| `Prefix` | `object?` | `null` | 前缀插槽内容（可为字符串、图标、任意控件） |
| `Suffix` | `object?` | `null` | 后缀插槽内容（可为字符串、图标、任意控件） |
| `HasError` | `bool` | `false` | 是否处于错误态，触发 `:error` 伪类 |
| `ErrorMessage` | `string?` | `null` | 错误提示信息，供 FormItem 或 Tooltip 消费 |
| `Size` | `TextBoxSize` | `MD` | 尺寸变体 |
| `Variant` | `TextBoxVariant` | `Outline` | 视觉样式变体 |
| `DebounceDelay` | `int` | `0` | 输入防抖延迟（毫秒），`0` 表示无防抖立即同步 `Text` |
| `AcceptsReturn` | `bool` | `false` | 是否接受回车键换行（多行模式） |
| `TextWrapping` | `TextWrapping` | `NoWrap` | 文本换行策略 |
| `PrefixIcon` | `Geometry?` | `null` | 前缀矢量图标快捷通道（与 `Prefix` 二选一） |
| `SuffixIcon` | `Geometry?` | `null` | 后缀矢量图标快捷通道（与 `Suffix` 二选一） |
| `SelectionStart` | `int` | `0` | 光标/选区起始位置 |
| `SelectionEnd` | `int` | `0` | 光标/选区结束位置 |
| `CaretIndex` | `int` | `0` | 光标当前位置 |
| `Background` | `IBrush?` (继承) | `Av.Brush.TextBox.Background` | 背景色 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.TextBox.Foreground` | 前景色（文本颜色） |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.TextBox.Border` | 边框颜色 |
| `BorderThickness` | `Thickness` (继承) | `1` | 边框粗细 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.TextBox (6)` | 圆角半径 |
| `Padding` | `Thickness` (继承) | 随 `Size` 动态变化 | 内边距 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `CharCount` | `int` | 当前字符数，可用于外部读取 |
| `IsEmpty` | `bool` | `Text` 是否为空或仅空白 |
| `HasFocus` | `bool` | 是否拥有键盘焦点 |

---

## 3. 枚举类型

### TextInputType — 输入类型

| 值 | 说明 |
|----|------|
| `Text` | 普通文本输入（默认） |
| `Number` | 数字输入，仅允许 `0-9`、`.`、`-`；粘贴时自动过滤非法字符 |
| `Password` | 密码输入，字符以 `●` 掩码显示；提供尾部"眼睛"图标切换明文 |
| `Email` | 邮箱输入，失焦时校验格式，非法则触发 `:error` |

### TextBoxVariant — 视觉样式

| 值 | 说明 |
|----|------|
| `Outline` | 描边输入框，透明背景 + 边框线（默认） |
| `Filled` | 填充输入框，浅色背景 + 无边框（下沉式） |
| `Underline` | 下划线输入框，仅底部边框，视觉最轻 |

### TextBoxSize — 尺寸

| 值 | 高度 | 内边距 | 字号 | 图标间距 |
|----|------|--------|------|----------|
| `XS` | 26 | 6,2,6,2 | 12 | 4 |
| `SM` | 30 | 8,4,8,4 | 13 | 5 |
| `MD` | 34 | 10,6,10,6 | 14 | 6 |
| `LG` | 42 | 14,8,14,8 | 15 | 8 |

---

## 4. 事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `TextChanged` | Bubble（冒泡） | `TextChangedEventArgs` | 文本内容变更时触发；受 `DebounceDelay` 影响 |
| `TextChanging` | Direct | `TextChangingEventArgs` | 文本即将变更（可取消），用于拦截非法输入 |
| `Cleared` | Bubble | `RoutedEventArgs` | 用户点击清空按钮后触发 |
| `PressedEnter` | Bubble | `KeyEventArgs` | 单行模式下按下回车键触发（不冒泡系统按键） |
| `GotFocus` / `LostFocus` | 继承 | `GotFocusEventArgs` | Avalonia 内置焦点事件 |

### TextChanged 触发条件

- `DebounceDelay = 0`：每次按键立即触发
- `DebounceDelay > 0`：停止输入 N 毫秒后触发一次；期间连续输入合并为一次事件
- 外部通过绑定修改 `Text` 属性：立即触发，不受防抖影响

---

## 5. 样式变体

### Outline（描边）

默认变体。透明背景 + 边框线，聚焦时边框变为主题主色，错误态变为主题错误色。适用于大多数表单场景。

```xml
<avtextbox:AvTextBox Text="{Binding UserName}" Placeholder="请输入用户名" Variant="Outline" />
```

### Filled（填充）

浅色背景 + 无边框（或极浅边框）。聚焦时背景变深、显示下边框。视觉更"下沉"，适用于卡片内嵌表单或深色紧凑场景。

```xml
<avtextbox:AvTextBox Placeholder="搜索..." Variant="Filled" />
```

### Underline（下划线）

仅底部边框，视觉层级最低。适用于 Material Design 风格页面或高密度表单。

```xml
<avtextbox:AvTextBox Placeholder="备注" Variant="Underline" />
```

---

## 6. 尺寸变体

### XS（超小，26px）

用于工具栏筛选、内嵌单元格编辑等空间受限场景。

```xml
<avtextbox:AvTextBox Size="XS" Placeholder="快速过滤" />
```

### SM（小，30px）

用于标签组、密集表单等中等紧凑场景。

### MD（中，34px）

默认尺寸，适用于大多数常规表单场景。

### LG（大，42px）

用于登录/注册页、引导型表单等需要醒目的输入场景。

---

## 7. 输入类型（InputType）

### Text（普通文本）

无输入限制，接受任意字符。

```xml
<avtextbox:AvTextBox InputType="Text" />
```

### Number（数字）

仅接受数字与小数点、负号；粘贴时自动过滤非法字符。若需完整数字增强能力（步进、精度、格式化）请使用 `AvNumberInput`（B5）。

```xml
<avtextbox:AvTextBox InputType="Number" Placeholder="请输入年龄" />
```

### Password（密码）

字符以 `●` 掩码显示，右侧自动挂载"眼睛"图标（Suffix 未被占用时），点击可切换明/暗文。

```xml
<avtextbox:AvTextBox InputType="Password" Placeholder="请输入密码" />
```

### Email（邮箱）

失焦时使用简单正则 `^[^@\s]+@[^@\s]+\.[^@\s]+$` 校验；不合法时自动置 `HasError=true`。若与 FormItem 组合，则遵循 FormItem 的 Validator。

```xml
<avtextbox:AvTextBox InputType="Email" Placeholder="you@example.com" />
```

---

## 8. 前后缀与状态

### Prefix / Suffix 插槽

`Prefix` / `Suffix` 支持任意内容（string、Geometry、控件）。用于放置货币符号、单位、操作按钮等。

```xml
<!-- 前缀图标 -->
<avtextbox:AvTextBox Placeholder="搜索">
  <avtextbox:AvTextBox.Prefix>
    <Path Data="M10,3 A7,7 0 1 1 3,10 A7,7 0 0 1 10,3 Z" Fill="{DynamicResource Av.Brush.TextBox.Icon}" />
  </avtextbox:AvTextBox.Prefix>
</avtextbox:AvTextBox>

<!-- 后缀单位 -->
<avtextbox:AvTextBox InputType="Number" Suffix="kg" />

<!-- 前后缀图标快捷通道 -->
<avtextbox:AvTextBox PrefixIcon="{StaticResource SearchIcon}" SuffixIcon="{StaticResource ClearIcon}" />
```

### 一键清空（IsClearable）

设置 `IsClearable="True"` 后，在获得焦点且 `Text` 非空时，右侧自动显示 `×` 清空按钮；点击后触发 `Cleared` 事件并置空 `Text`。

```xml
<avtextbox:AvTextBox IsClearable="True" Placeholder="可清空" />
```

### 字数统计（ShowCount）

设置 `ShowCount="True"` 后，控件下方右侧显示 `<当前字符数> / <MaxLength>`；若 `MaxLength=0` 则仅显示 `<当前字符数>`。

```xml
<avtextbox:AvTextBox ShowCount="True" MaxLength="140" />
```

### 错误态（HasError / ErrorMessage）

`HasError=True` 时触发 `:error` 伪类：边框、聚焦色改为错误色；`ErrorMessage` 由 `AvFormItem` 或 Tooltip 消费展示。

```xml
<avtextbox:AvTextBox HasError="True" ErrorMessage="用户名不能为空" />
```

### 只读与禁用

```xml
<avtextbox:AvTextBox IsReadOnly="True" Text="只读内容" />
<avtextbox:AvTextBox IsEnabled="False" Text="禁用" />
```

---

## 9. 多行输入

设置 `AcceptsReturn="True"` 并搭配 `TextWrapping="Wrap"` / `MinHeight` 可实现多行输入区域。

```xml
<avtextbox:AvTextBox
    AcceptsReturn="True"
    TextWrapping="Wrap"
    MinHeight="96"
    Placeholder="备注（多行）" />
```

---

## 10. 防抖输入（DebounceDelay）

设置 `DebounceDelay="300"` 后，用户连续输入时不会立即同步 `Text`，直至停止输入 300ms 后一次性同步并触发 `TextChanged`；适用于搜索框、异步校验场景，降低外部命令频次。

```xml
<avtextbox:AvTextBox
    Placeholder="搜索"
    Text="{Binding Keyword}"
    DebounceDelay="300"
    IsClearable="True" />
```

**注意**：内部 `TextPresenter` 显示始终跟随用户输入即时更新，防抖仅影响对外 `Text` 属性与 `TextChanged` 事件。

---

## 11. 动画集成

AvTextBox 通过 `Av.Animation.Behaviors.TransitionBehavior` 附加属性集成动画系统，聚焦/失焦时的边框颜色、下划线宽度等过渡通过 `Av.Transition.*` 声明。

| 附加属性 | 值 | 触发时机 |
|----------|------|----------|
| `TransitionBehavior.IsEnabled` | `True` | 启用动画行为 |
| `TransitionBehavior.Scope` | `TextBox` | 动画作用域标识 |
| `TransitionBehavior.HoverEnterName` | `TextBox.Hover` | 鼠标进入时边框色过渡 |
| `TransitionBehavior.HoverLeaveName` | `TextBox.HoverLeave` | 鼠标离开时边框色恢复 |
| `TransitionBehavior.FocusName` | `TextBox.Focus` | 聚焦时边框色/下划线过渡（100ms） |
| `TransitionBehavior.BlurName` | `TextBox.Blur` | 失焦时恢复 |

**Underline 变体额外动画**：聚焦时底部下划线从中心向两端扩展（`ScaleX 0→1` 缓动），失焦反向。

---

## 12. 使用示例

### 基础用法

```xml
<avtextbox:AvTextBox Text="{Binding UserName}" Placeholder="请输入用户名" />
```

### 所有样式变体

```xml
<StackPanel Spacing="8">
  <avtextbox:AvTextBox Placeholder="Outline" Variant="Outline" />
  <avtextbox:AvTextBox Placeholder="Filled"  Variant="Filled" />
  <avtextbox:AvTextBox Placeholder="Underline" Variant="Underline" />
</StackPanel>
```

### 所有尺寸

```xml
<StackPanel Spacing="8">
  <avtextbox:AvTextBox Placeholder="XS" Size="XS" />
  <avtextbox:AvTextBox Placeholder="SM" Size="SM" />
  <avtextbox:AvTextBox Placeholder="MD" Size="MD" />
  <avtextbox:AvTextBox Placeholder="LG" Size="LG" />
</StackPanel>
```

### 前后缀 + 计数 + 清空

```xml
<avtextbox:AvTextBox
    Placeholder="请输入昵称"
    Prefix="@"
    Suffix=".com"
    IsClearable="True"
    ShowCount="True"
    MaxLength="20" />
```

### 密码输入

```xml
<avtextbox:AvTextBox InputType="Password" Placeholder="请输入密码" />
```

### 多行输入

```xml
<avtextbox:AvTextBox
    AcceptsReturn="True"
    TextWrapping="Wrap"
    MinHeight="120"
    ShowCount="True"
    MaxLength="200"
    Placeholder="请输入备注" />
```

### 校验错误态

```xml
<avtextbox:AvTextBox
    Text="{Binding Email}"
    InputType="Email"
    HasError="{Binding EmailInvalid}"
    ErrorMessage="邮箱格式不正确" />
```

### 与 FormItem 集成

```xml
<avform:AvFormItem Label="用户名" IsRequired="True" ValidationErrors="{Binding NameErrors}">
  <avtextbox:AvTextBox Text="{Binding UserName}" Placeholder="请输入用户名" />
</avform:AvFormItem>
```

### 搜索框（防抖 + 前缀图标 + 清空）

```xml
<avtextbox:AvTextBox
    Text="{Binding SearchKeyword}"
    Placeholder="搜索..."
    DebounceDelay="300"
    IsClearable="True">
  <avtextbox:AvTextBox.PrefixIcon>
    M10,3 A7,7 0 1 1 3,10 A7,7 0 0 1 10,3 Z M15,15 L20,20
  </avtextbox:AvTextBox.PrefixIcon>
</avtextbox:AvTextBox>
```

---

## 13. 资源令牌

以下为组件使用的全部资源令牌，均可在主题资源字典中覆盖以自定义外观。

### 尺寸令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.TextBoxSize.XS` | `26` | 超小输入框高度 |
| `Av.Double.TextBoxSize.SM` | `30` | 小输入框高度 |
| `Av.Double.TextBoxSize.MD` | `34` | 中输入框高度（默认） |
| `Av.Double.TextBoxSize.LG` | `42` | 大输入框高度 |

### 内边距令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Thickness.TextBoxPadding.XS` | `6,2,6,2` | 超小输入框内边距 |
| `Av.Thickness.TextBoxPadding.SM` | `8,4,8,4` | 小输入框内边距 |
| `Av.Thickness.TextBoxPadding.MD` | `10,6,10,6` | 中输入框内边距 |
| `Av.Thickness.TextBoxPadding.LG` | `14,8,14,8` | 大输入框内边距 |

### 字号令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.TextBoxFontSize.XS` | `12` | 超小输入框字号 |
| `Av.Double.TextBoxFontSize.SM` | `13` | 小输入框字号 |
| `Av.Double.TextBoxFontSize.MD` | `14` | 中输入框字号 |
| `Av.Double.TextBoxFontSize.LG` | `15` | 大输入框字号 |

### 图标间距令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.TextBoxIconGap.XS` | `4` | 超小输入框图标间距 |
| `Av.Double.TextBoxIconGap.SM` | `5` | 小输入框图标间距 |
| `Av.Double.TextBoxIconGap.MD` | `6` | 中输入框图标间距 |
| `Av.Double.TextBoxIconGap.LG` | `8` | 大输入框图标间距 |

### 外观令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.TextBox` | `6` | 输入框圆角半径 |
| `Av.Thickness.TextBox.Border` | `1` | 输入框边框粗细 |
| `Av.Thickness.TextBox.UnderlineBorder` | `0,0,0,1` | Underline 变体底部边框粗细 |

### 不透明度令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.Opacity.TextBox.Placeholder` | `0.55` | 占位提示不透明度 |
| `Av.Double.Opacity.TextBox.ReadOnly` | `0.85` | 只读态不透明度 |

> 禁用态不设整体不透明度：由 `Av.Brush.TextBox.Background.Disabled` / `Border.Disabled` / `Foreground.Disabled`
> 三个实色画刷表达（禁用文字对其禁用底色对比度约 3.5:1）。再叠一层整体 `Opacity` 会把文字压到与底色
> 几乎同色（实测 1.2:1），这也是早期禁用态"看不清内容"的原因。

### 动画时长令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.TextBox.Hover` | `0:0:0.100` (100ms) | 悬停动画持续时间 |
| `Av.Duration.TextBox.Focus` | `0:0:0.140` (140ms) | 聚焦动画持续时间 |

### 主题画刷令牌

以下画刷通过 `DynamicResource` 引用，由主题系统（ThemeManager + TextBoxRule）注入：

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.TextBox.Background` | 默认背景色（Outline） |
| `Av.Brush.TextBox.Background.Hover` | 悬停背景色 |
| `Av.Brush.TextBox.Background.Focus` | 聚焦背景色 |
| `Av.Brush.TextBox.Background.Disabled` | 禁用背景色 |
| `Av.Brush.TextBox.Background.Filled` | Filled 变体背景色 |
| `Av.Brush.TextBox.Background.Filled.Hover` | Filled 变体悬停背景色 |
| `Av.Brush.TextBox.Background.Filled.Focus` | Filled 变体聚焦背景色 |
| `Av.Brush.TextBox.Border` | 默认边框色 |
| `Av.Brush.TextBox.Border.Hover` | 悬停边框色 |
| `Av.Brush.TextBox.Border.Focus` | 聚焦边框色（通常为主题主色） |
| `Av.Brush.TextBox.Border.Error` | 错误态边框色 |
| `Av.Brush.TextBox.Border.Disabled` | 禁用边框色 |
| `Av.Brush.TextBox.Foreground` | 默认文本颜色 |
| `Av.Brush.TextBox.Foreground.Disabled` | 禁用文本颜色 |
| `Av.Brush.TextBox.Placeholder` | 占位提示文本颜色 |
| `Av.Brush.TextBox.Icon` | 前后缀图标默认颜色 |
| `Av.Brush.TextBox.Icon.Hover` | 前后缀图标悬停颜色 |
| `Av.Brush.TextBox.Caret` | 光标颜色 |
| `Av.Brush.TextBox.Selection` | 选中文本高亮背景色 |
| `Av.Brush.TextBox.Count` | 字数统计文本颜色 |
| `Av.Brush.TextBox.Count.Overflow` | 字数超限时统计文本颜色 |

---

## 14. 模板结构

AvTextBox 的控件模板定义在 `TextBox.Template.axaml`，以下为模板各部分的详细说明：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_Root` | 最外层容器，承载背景色、边框、圆角、外边距 |
| 布局容器 | `Grid` | `PART_LayoutRoot` | 上下 2 行：主输入行 + 底部信息行（字数/错误提示） |
| 主输入行 | `DockPanel` | `PART_InputRow` | 水平排列 Prefix / TextPresenter / ClearButton / Suffix |
| 前缀插槽 | `ContentPresenter` | `PART_Prefix` | 承载 `Prefix` 或 `PrefixIcon`；无内容时折叠 |
| 文本呈现 | `TextPresenter` | `PART_TextPresenter` | Avalonia 原生文本编辑核心，绑定 Text/SelectionStart/SelectionEnd/CaretIndex |
| 清空按钮 | `Button` | `PART_ClearButton` | 圆形 × 按钮，`IsClearable && HasFocus && !IsEmpty` 时可见 |
| 密码切换 | `ToggleButton` | `PART_PasswordToggle` | 眼睛图标，仅 `InputType=Password` 时显示 |
| 后缀插槽 | `ContentPresenter` | `PART_Suffix` | 承载 `Suffix` 或 `SuffixIcon`；无内容时折叠 |
| 底部信息行 | `Grid` | `PART_Footer` | 承载 ErrorMessage（左） + 字数统计（右）；无内容时折叠 |
| 错误提示 | `TextBlock` | `PART_ErrorText` | 绑定 `ErrorMessage`，`HasError` 时可见 |
| 字数统计 | `TextBlock` | `PART_CountText` | `ShowCount` 时可见，格式 `<len>` 或 `<len> / <MaxLength>` |
| Underline 下划线 | `Border` | `PART_Underline` | 仅 Underline 变体使用，聚焦时缩放动画 |

### 伪类映射

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:variant-outline` | Outline 样式变体 | Variant 属性变更 |
| `:variant-filled` | Filled 样式变体 | Variant 属性变更 |
| `:variant-underline` | Underline 样式变体 | Variant 属性变更 |
| `:size-xs` | XS 尺寸 | Size 属性变更 |
| `:size-sm` | SM 尺寸 | Size 属性变更 |
| `:size-md` | MD 尺寸 | Size 属性变更 |
| `:size-lg` | LG 尺寸 | Size 属性变更 |
| `:input-text` | 普通文本输入 | InputType 属性变更 |
| `:input-number` | 数字输入 | InputType 属性变更 |
| `:input-password` | 密码输入 | InputType 属性变更 |
| `:input-email` | 邮箱输入 | InputType 属性变更 |
| `:error` | 错误状态 | HasError 属性变更 |
| `:empty` | 内容为空 | Text 属性联动 |
| `:clearable` | 已开启清空按钮 | IsClearable 属性变更 |
| `:show-count` | 已开启字数统计 | ShowCount 属性变更 |
| `:multiline` | 多行模式 | AcceptsReturn 属性变更 |
| `:readonly` | 只读状态 | IsReadOnly 属性变更 |
| `:disabled` | 禁用状态 | Avalonia 内置伪类 |
| `:pointerover` | 悬停状态 | Avalonia 内置伪类 |
| `:focus` / `:focus-within` | 聚焦状态 | Avalonia 内置伪类 |

---

## 15. 键盘交互

| 按键 | 单行模式行为 | 多行模式行为 |
|------|-------------|-------------|
| `Enter` | 触发 `PressedEnter` 事件；提交表单 | 插入换行符（`AcceptsReturn=True` 时） |
| `Escape` | 若 `IsClearable` 则清空并触发 `Cleared` | 同左 |
| `Ctrl+A` | 全选 | 全选 |
| `Ctrl+C/V/X` | 复制/粘贴/剪切 | 同左 |
| `Ctrl+Z/Y` | 撤销/重做 | 同左 |
| `Tab` | 移动焦点到下一个控件 | 同左 |
| `↑ ↓ ← →` | 光标移动 | 光标移动 |
| `Home / End` | 移动到行首/行尾 | 同左 |

---

## 16. 无障碍（Accessibility）

- **AutomationProperties.Name**：自动使用 `Placeholder` 或外层 `AvFormItem.Label` 作为可访问名称
- **键盘可达**：支持 Tab 焦点，聚焦时视觉焦点环通过 `:focus` 伪类展现
- **错误状态**：`:error` 伪类同时改变边框色 + 显示错误图标 + Text 颜色，不仅依赖颜色
- **对比度**：默认前景/背景对比度 ≥ 4.5:1（WCAG AA）
- **减弱动效**：`ThemeManager.MotionScale == 0` 时禁用聚焦/悬停过渡动画

---

## 17. 与 FormItem 集成契约

`AvFormItem` 通过下列约定与内嵌 `AvTextBox` 联动：

1. **必填标记**：`AvFormItem.IsRequired=True` 时，若 `AvTextBox.Text` 为空且已失焦，自动置 `HasError=True`
2. **错误消息传递**：`AvFormItem.ValidationErrors` 变更时，首条错误注入到子 `AvTextBox.ErrorMessage`
3. **尺寸继承**：`AvFormItem.Size` 变更时，若子 `AvTextBox.Size` 未显式设置则同步变更
4. **禁用继承**：`AvFormItem.IsEnabled=False` 时，子 `AvTextBox.IsEnabled` 强制为 `False`
5. **失焦触发校验**：`ValidationTiming.OnBlur` 模式下，`AvTextBox.LostFocus` 事件驱动 `AvFormItem` 校验

---

## 18. 依赖

- `Avalonia` 11.3.6（`TemplatedControl` / `TextPresenter`）
- `Av.Animation`（`TransitionBehavior` 附加属性）
- `Av.Theme`（`Av.Brush.TextBox.*` 语义规则由 `TextBoxRule` 提供）

---

## 19. 已知边界与后续增强

- **本组件不含**：数字步进按钮（见 B5 `AvNumberInput`）、日期解析（见 C1 `AvDatePicker`）、下拉选项（见 `AvSelect`）
- **暂不支持**：富文本输入（下阶段单独立项）、拖拽上传文件（Upload 组件负责）
- **B1.2 阶段可先跳过**：`Email` 输入类型的正则校验、密码强度指示等，先满足基础输入

---

**文档结束**。后续 Task B1.2 起将按此文档实现控件骨架，本文档为需求单一来源。
