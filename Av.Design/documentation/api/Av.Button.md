# Av.Button

## `Av.Button.Controls.AvButton`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

Av 按钮：6 种视觉变体（ButtonVariant）× 4 种尺寸（ButtonSize）， 支持图标（矢量 / 位图 / 字形三通道）、加载态与命令绑定。

**备注**

供自定义样式使用的伪类：`:variant-primary|secondary|text|danger|outline|ghost`、 `:size-xs|sm|md|lg`、`:loading`。 图标与文字之间的间距由主题令牌 `Av.Double.ButtonIconGap.MD` 控制。

**示例**

```
            <av:AvButton Content="提交" Variant="Primary" Size="Lg" Command="{Binding SubmitCommand}" />
            <av:AvButton Content="删除" Variant="Danger" GeometryIcon="{Binding DeleteIcon}" />
            <av:AvButton Content="取消" Variant="Text" Size="SM" />
            
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Variant` | `ButtonVariant` | get; set | 视觉变体。默认 ButtonVariant.Primary。 |
| `Size` | `ButtonSize` | get; set | 尺寸。默认 ButtonSize.MD。 |
| `IsLoading` | `bool` | get; set | 加载态。为 `true` 时显示模板中的加载指示（`PART_LoaderOverlay`）并屏蔽指针交互， 不会触发 AvButton.Click 也不会执行 AvButton.Command。 |
| `Glyph` | `string` | get; set | 字形图标文本，配合 AvButton.GlyphFontFamily 使用（如图标字体）。 |
| `GlyphFontFamily` | `FontFamily` | get; set | 字形图标所用字体。 |
| `GlyphFontSize` | `double` | get; set | 字形图标字号。默认 14。 |
| `GeometryIcon` | `Geometry` | get; set | 矢量图标（任意 Avalonia.Media.Geometry，含共享几何图标注册表中的条目）。 |
| `ImageIcon` | `IImage` | get; set | 位图图标。 |
| `IconPlacement` | `IconPlacement` | get; set | 图标相对文字的位置。默认 IconPlacement.Left； 设为 IconPlacement.Only 时隐藏文字内容。 |
| `IconType` | `IconType` | get; set | 图标通道。默认 IconType.Auto；多个图标属性同时赋值时用它强制指定生效者。 |
| `Command` | `ICommand` | get; set | 点击时执行的命令。注意：执行前不校验 `ICommand.CanExecute()`， 需要禁用交互时请设置 Avalonia.Input.InputElement.IsEnabled 或自行在命令内判断。 |
| `CommandParameter` | `object` | get; set | 传给 AvButton.Command 的参数。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `Click` | `EventHandler<RoutedEventArgs>` | 点击时触发（冒泡路由事件）：鼠标左键在按钮边界内释放、且不处于加载态、且已启用时才触发。 触摸/键盘触发的交互不会引发本事件——这类场景请使用 AvButton.Command。 |

**依赖属性字段**（12 个，均与同名属性一一对应）：`VariantProperty`、`SizeProperty`、`IsLoadingProperty`、`GlyphProperty`、`GlyphFontFamilyProperty`、`GlyphFontSizeProperty`、`GeometryIconProperty`、`ImageIconProperty`、`IconPlacementProperty`、`IconTypeProperty`、`CommandProperty`、`CommandParameterProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ClickEvent` | `RoutedEvent<RoutedEventArgs>` | 点击时触发（冒泡路由事件）：鼠标左键在按钮边界内释放、且不处于加载态、且已启用时才触发。 触摸/键盘触发的交互不会引发本事件——这类场景请使用 AvButton.Command。 |


## `Av.Button.Controls.ButtonSize`

> 枚举

按钮尺寸。对应伪类 `:size-*`。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 超小。 |
| `SM` | 1 | 小。 |
| `MD` | 2 | 默认。 |
| `LG` | 3 | 大。 |


## `Av.Button.Controls.ButtonVariant`

> 枚举

按钮视觉变体。对应伪类 `:variant-*`。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Primary` | 0 | 主按钮：实心强调色，页面的主操作（一个视图内通常只放一个）。 |
| `Secondary` | 1 | 次按钮：次级视觉，与主按钮搭配使用。 |
| `Text` | 2 | 文字按钮：无背景无边框，用于行内操作等低干扰位置。 |
| `Danger` | 3 | 危险按钮：错误色，用于删除、撤销等破坏性操作。 |
| `Outline` | 4 | 描边按钮：以边框表达轮廓。 |
| `Ghost` | 5 | 幽灵按钮：默认透明，悬停时才出现背景。 |


## `Av.Button.Controls.IconPlacement`

> 枚举

图标相对文字内容的位置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Left` | 0 | 图标在文字左侧。 |
| `Right` | 1 | 图标在文字右侧。 |
| `Only` | 2 | 仅显示图标，隐藏文字内容（用于纯图标按钮）。 |


## `Av.Button.Controls.IconType`

> 枚举

图标通道。三个图标属性可同时赋值，用它强制指定生效的那一个。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Auto` | 0 | 自动：按 AvButton.GeometryIcon → AvButton.ImageIcon → AvButton.Glyph 的顺序取第一个已设置的。默认值。 |
| `Glyph` | 1 | 字形图标：取自 AvButton.Glyph，字体由 AvButton.GlyphFontFamily 指定。 |
| `Geometry` | 2 | 矢量图标：取自 AvButton.GeometryIcon。 |
| `Bitmap` | 3 | 位图图标：取自 AvButton.ImageIcon。 |


