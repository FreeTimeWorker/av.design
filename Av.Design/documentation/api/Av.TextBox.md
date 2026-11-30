# Av.TextBox

## `Av.TextBox.Controls.AvTextBox`

> 类 · 继承自 `Avalonia.Controls.TextBox`

AvTextBox：Av UI 设计系统的文本输入控件。 

基于 Avalonia.Controls.TextBox 实现，复用其完整的输入处理能力（键盘输入、IME、剪贴板、选区等）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Placeholder` | `string` | get; set |  |
| `IsClearable` | `bool` | get; set |  |
| `InputType` | `TextInputType` | get; set |  |
| `ShowCount` | `bool` | get; set |  |
| `Prefix` | `object` | get; set |  |
| `Suffix` | `object` | get; set |  |
| `PrefixIcon` | `Geometry` | get; set |  |
| `SuffixIcon` | `Geometry` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `Size` | `TextBoxSize` | get; set |  |
| `Variant` | `TextBoxVariant` | get; set |  |
| `DebounceDelay` | `int` | get; set |  |
| `CharCount` | `int` | get; set |  |
| `MultilineTextAlignment` | `VerticalAlignment` | get; set |  |
| `IsEmpty` | `bool` | get |  |
| `HasFocus` | `bool` | get |  |
| `IsOverLimit` | `bool` | get |  |
| `DisplayCountText` | `string` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `TextChanged` | `EventHandler<TextChangedEventArgs>` | 文本变更事件（受防抖影响，包含旧/新文本）。 |
| `Cleared` | `EventHandler<RoutedEventArgs>` | 清空事件。 |
| `CharCountChanged` | `EventHandler<CharCountChangedEventArgs>` | 字数变化事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Clear()` | `void` | 编程式清空 Avalonia.Controls.TextBox.Text，同时触发 AvTextBox.Cleared 路由事件。 |

**依赖属性字段**（19 个，均与同名属性一一对应）：`PlaceholderProperty`、`IsClearableProperty`、`InputTypeProperty`、`ShowCountProperty`、`PrefixProperty`、`SuffixProperty`、`PrefixIconProperty`、`SuffixIconProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`SizeProperty`、`VariantProperty`、`DebounceDelayProperty`、`CharCountProperty`、`MultilineTextAlignmentProperty`、`IsEmptyProperty`、`HasFocusProperty`、`IsOverLimitProperty`、`DisplayCountTextProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `TextChangedEvent` | `RoutedEvent<TextChangedEventArgs>` | 文本内容变更后触发（受 AvTextBox.DebounceDelay 影响）。 |
| `ClearedEvent` | `RoutedEvent<RoutedEventArgs>` | 用户点击清空按钮后触发。 |
| `CharCountChangedEvent` | `RoutedEvent<CharCountChangedEventArgs>` | 字符数变化事件（含 old/new 值）。 |
| `PART_ClearButton` | `string` | 模板部件：清空按钮。 |
| `PART_PasswordToggle` | `string` | 模板部件：密码切换按钮。 |
| `PART_TextPresenter` | `string` | 模板部件：文本呈现器（用于自定义拖选命中）。 |


## `Av.TextBox.Controls.CharCountChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvTextBox 字符数变化事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldCount` | `int` | get | 旧字符数。 |
| `NewCount` | `int` | get | 新字符数。 |


## `Av.TextBox.Controls.TextChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvTextBox 文本变更事件参数（含 old/new 文本）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldText` | `string` | get | 旧文本（外部改动时可能为 null）。 |
| `NewText` | `string` | get | 新文本。 |


## `Av.TextBox.Enums.TextBoxSize`

> 枚举

AvTextBox 尺寸变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 超小（26 px）。 |
| `SM` | 1 | 小（30 px）。 |
| `MD` | 2 | 中（34 px，默认）。 |
| `LG` | 3 | 大（42 px）。 |


## `Av.TextBox.Enums.TextBoxVariant`

> 枚举

AvTextBox 视觉样式变体。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Outline` | 0 | 描边输入框（默认）：透明背景 + 边框线。 |
| `Filled` | 1 | 填充输入框：浅色背景 + 无边框（下沉式）。 |
| `Underline` | 2 | 下划线输入框：仅底部边框，视觉最轻。 |


## `Av.TextBox.Enums.TextInputType`

> 枚举

AvTextBox 输入类型枚举。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Text` | 0 | 普通文本（默认，无限制）。 |
| `Number` | 1 | 数字输入，仅接受 0-9、小数点、负号。 |
| `Password` | 2 | 密码输入，字符以掩码显示。 |
| `Email` | 3 | 邮箱输入，失焦时进行简单正则校验。 |


## `Av.TextBox.Utils.FontSizeRatioConverter`

> 类

将正文字号按指定比例缩放后得到附属文本（如字数统计）的字号。 

用法：


```
            FontSize="{Binding FontSize,
                                RelativeSource={RelativeSource TemplatedParent},
                                Converter={StaticResource FontSizeRatio},
                                ConverterParameter=0.7}"
            
```

| 方法 | 返回 | 说明 |
|---|---|---|
| `Convert(object value, Type targetType, object parameter, CultureInfo culture)` | `object` | 把正文字号（绑定值，须是 System.Double）乘以缩放比例（`ConverterParameter`，按不变文化解析的字符串，如 `0.7`）后返回。 两个前提任一不成立（值不是 double、参数为 `null` 或解析失败）就原样返回绑定值（值为 `null` 时返回 `0.0`）—— 即参数写错不会报错，只会得到未缩放的原始字号。targetType 与 culture 被忽略。 |
| `ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)` | `object` | 不支持反向转换，调用即抛 System.NotSupportedException（字号缩放没有可逆的确定解）。 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `Instance` | `FontSizeRatioConverter` | 单实例，XAML 中通过 `StaticResource FontSizeRatio` 引用。 |


