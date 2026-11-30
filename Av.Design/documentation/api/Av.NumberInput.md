# Av.NumberInput

## `Av.NumberInput.Controls.AvNumberInput`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvNumberInput：Av UI 设计系统的数字输入控件。 

 骨架实现（Task B5.2）：基于 

Avalonia.Controls.Primitives.TemplatedControl

（**不**继承自 

AvTextBox

， 采用组合模式 —— 内部 

`PART_TextBox`

 为 

AvTextBox

）。

 复用 

TextBoxSize

 / 

TextBoxVariant

 枚举，

不

重新定义 

`NumberInputSize`

 / 

`NumberInputVariant`

。

 提供 

AvNumberInput.Value

 / 

AvNumberInput.Min

 / 

AvNumberInput.Max

 / 

AvNumberInput.Step

 / 

AvNumberInput.Precision

 / 

AvNumberInput.Formatter

 / 

AvNumberInput.Parser

 / 

AvNumberInput.ShowStepper

 等数字语义属性；

 代理 

AvTextBox.Placeholder

 / 

AvNumberInput.IsReadOnly

 / 

AvNumberInput.IsClearable

 / 

AvNumberInput.DebounceDelay

；

 派生只读属性 

AvNumberInput.IsAtMin

 / 

AvNumberInput.IsAtMax

 / 

AvNumberInput.IsFocused

 / 

AvNumberInput.DisplayText

 / 

AvNumberInput.CommittedValue

 / 

AvNumberInput.EffectiveIsEnabled

；

 路由事件 

AvNumberInput.ValueChanged

 / 

AvNumberInput.ValueCommitted

 / 

AvNumberInput.MinReached

 / 

AvNumberInput.MaxReached

 / 

AvNumberInput.StepperClick

。 

验证管道

：Parser → Clamp → Precision(Round) → Formatter（详见 

`Av.NumberInput.md`

 §10）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `double` | get; set |  |
| `Min` | `double?` | get; set |  |
| `Max` | `double?` | get; set |  |
| `Step` | `double` | get; set |  |
| `Precision` | `int` | get; set |  |
| `Formatter` | `Func<double, string>` | get; set |  |
| `Parser` | `Func<string, double?>` | get; set |  |
| `ShowStepper` | `bool` | get; set |  |
| `Size` | `TextBoxSize` | get; set |  |
| `Variant` | `TextBoxVariant` | get; set |  |
| `IsReadOnly` | `bool` | get; set |  |
| `IsClearable` | `bool` | get; set |  |
| `Placeholder` | `string` | get; set |  |
| `DebounceDelay` | `int` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `Prefix` | `object` | get; set |  |
| `Suffix` | `object` | get; set |  |
| `IsAtMin` | `bool` | get |  |
| `IsAtMax` | `bool` | get |  |
| `IsFocused` | `bool` | get |  |
| `DisplayText` | `string` | get |  |
| `CommittedValue` | `double` | get |  |
| `EffectiveIsEnabled` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ValueChanged` | `EventHandler<ValueChangedEventArgs>` | 值变化事件（含 OldValue / NewValue / Source / IsUserInitiated）。 |
| `ValueCommitted` | `EventHandler<ValueChangedEventArgs>` | 值提交事件（失焦 / Enter）。 |
| `MinReached` | `EventHandler<RoutedEventArgs>` | 触底 Min 事件。 |
| `MaxReached` | `EventHandler<RoutedEventArgs>` | 触顶 Max 事件。 |
| `StepperClick` | `EventHandler<StepperClickEventArgs>` | Stepper 按钮事件（单击 + long-press 重复）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `TryParse(string text, double& value)` | `bool` | 解析字符串为 `double?`。返回 `false` 表示失败。 |
| `ClampValue(double v)` | `double` | 夹紧到 AvNumberInput.Min / AvNumberInput.Max 范围内。 |
| `RoundToPrecision(double v)` | `double` | 按 AvNumberInput.Precision 四舍五入。-1 = 不动。 |
| `FormatValue(double v)` | `string` | 格式化为展示字符串（用户可见）。 |
| `GetFormatString()` | `string` | 从 AvNumberInput.Precision 派生 .NET 格式串。 |
| `TryCommitValue(ValueChangeSource source)` | `bool` | 尝试提交当前 AvTextBox 文本为 AvNumberInput.Value。失败时回退到 AvNumberInput.CommittedValue。 |

**依赖属性字段**（24 个，均与同名属性一一对应）：`ValueProperty`、`MinProperty`、`MaxProperty`、`StepProperty`、`PrecisionProperty`、`FormatterProperty`、`ParserProperty`、`ShowStepperProperty`、`SizeProperty`、`VariantProperty`、`IsReadOnlyProperty`、`IsClearableProperty`、`PlaceholderProperty`、`DebounceDelayProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`PrefixProperty`、`SuffixProperty`、`IsAtMinProperty`、`IsAtMaxProperty`、`IsFocusedProperty`、`DisplayTextProperty`、`CommittedValueProperty`、`EffectiveIsEnabledProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ValueChangedEvent` | `RoutedEvent<ValueChangedEventArgs>` | AvNumberInput.Value 变化时触发，Direct 路由。注：基类 `InputElement` 无同名事件，`TextBox.TextChanged` 同名但属 `AvTextBox`，本类通过 `new` 隐藏避免类型冲突。 |
| `ValueCommittedEvent` | `RoutedEvent<ValueChangedEventArgs>` | 失焦 / Enter 提交时触发，Direct 路由。 |
| `MinReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触底 AvNumberInput.Min 时触发，Direct 路由。 |
| `MaxReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触顶 AvNumberInput.Max 时触发，Direct 路由。 |
| `StepperClickEvent` | `RoutedEvent<StepperClickEventArgs>` | Stepper 按钮点击 / long-press 时触发，Direct 路由。 |


## `Av.NumberInput.Enums.StepperDirection`

> 枚举

Stepper 按钮的方向。 

见 

`Av.NumberInput.md`

 §20.5 —— 区分 Up（增加）与 Down（减少）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Up` | 0 | Up 按钮（增加数值）。 |
| `Down` | 1 | Down 按钮（减少数值）。 |


## `Av.NumberInput.Enums.ValueChangeSource`

> 枚举

标识 ValueChangedEventArgs.Source 字段的触发源。 

见 

`Av.NumberInput.md`

 §20.5 —— 决定事件源是键盘 / 步进按钮 / 滚轮 / 粘贴 / 失焦提交 / Enter 提交 / 解析错误。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Unknown` | 0 | 未知来源（兜底值，用于代码赋值等非交互场景）。 |
| `Keyboard` | 1 | 键盘输入（数字键 / 方向键 / PageUp/PageDown / Home/End）。 |
| `StepperButton` | 2 | Stepper Up/Down 按钮点击或 long-press 重复。 |
| `MouseWheel` | 3 | 鼠标滚轮在控件上滚动。 |
| `Paste` | 4 | 粘贴板内容被粘贴到 `AvTextBox`。 |
| `LostFocusCommit` | 5 | 失焦触发的 `TryCommitValue` 提交。 |
| `EnterCommit` | 6 | 按 Enter 键触发的提交。 |
| `ParserError` | 7 | 解析失败（用户输入无法转为有效 double）。 |


## `Av.NumberInput.Events.StepperClickEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvNumberInput.StepperClick 事件参数，标识 Stepper 按钮的方向、是否 long-press 与累计重复次数。 

见 

`Av.NumberInput.md`

 §11.2 —— 单击 

`IsLongPress=false, RepeatCount=1`

；按住 500ms 进入 long-press 后每 60ms 触发一次，

`RepeatCount`

 累加。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Direction` | `StepperDirection` | get | 方向（Up 增加 / Down 减少）。 |
| `IsLongPress` | `bool` | get | 是否 long-press 触发的重复事件（单击为 `false`）。 |
| `RepeatCount` | `int` | get | 本次 long-press 序列内的累计重复次数（单击 = 1）。 |
| `Source` | `AvNumberInput` | get | 类型化访问器：事件源（`AvNumberInput` 实例）。 |


## `Av.NumberInput.Events.ValueChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvNumberInput.ValueChanged / AvNumberInput.ValueCommitted 事件参数，携带旧/新数值、来源与"是否用户主动"标志。 

见 

`Av.NumberInput.md`

 §20.5 —— ValueChanged 在值变化时触发，ValueCommitted 在失焦 / Enter 提交时触发。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `double` | get | 旧数值。 |
| `NewValue` | `double` | get | 新数值。 |
| `ChangeSource` | `ValueChangeSource` | get | 触发源（键盘 / Stepper / 滚轮 / 粘贴 / 失焦 / Enter / 解析错误）。 |
| `IsUserInitiated` | `bool` | get | 是否为用户主动操作（键盘 / 鼠标 / 粘贴）。`false` 表示数据绑定或代码触发。 |
| `Source` | `AvNumberInput` | get | 类型化访问器：事件源（`AvNumberInput` 实例）。可能为 `null`，例如手动构造时。 |


