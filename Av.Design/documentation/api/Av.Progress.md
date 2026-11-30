# Av.Progress

## `Av.Progress.Controls.AvProgress`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvProgress：进度条，支持线性 / 环形两种形态、三档尺寸与四种状态色，可显示自定义格式的进度文本。

**备注**

供自定义样式使用的伪类：`:type-line|circle`、`:size-sm|md|lg`、`:status-active|success|warning|error`。

**示例**

```
            <av:AvProgress Value="30" Max="100" />
            <av:AvProgress Type="Circle" Size="LG" Value="{Binding Uploaded}" Max="{Binding Total}" />
            <av:AvProgress Status="Error" ShowText="False" Value="100" />
            <av:AvProgress Format="{}{0:F0}%（{1}/{2}）" Value="3" Max="10" />
            
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `double` | get; set | 当前值。默认 0。 |
| `Max` | `double` | get; set | 最大值。默认 100。进度百分比按 `Value / Max` 计算并钳制到 0~100；`Max ≤ 0` 时百分比按 0 处理。 |
| `Type` | `ProgressType` | get; set | 形态：线性或环形。默认 ProgressType.Line。 |
| `Size` | `ProgressSize` | get; set | 尺寸。默认 ProgressSize.MD。 |
| `Status` | `ProgressStatus` | get; set | 状态（语义色）：进行中 / 成功 / 警告 / 错误。默认 ProgressStatus.Active。 |
| `ShowText` | `bool` | get; set | 是否显示进度文本（AvProgress.PercentText）。默认 `true`。 |
| `Format` | `string` | get; set | 进度文本格式串。占位符：`{0}`=百分比数字（0-100）、`{1}`=当前值、`{2}`=最大值。 默认 `"{0:F0}%"`；格式串非法（如缺右括号）时回退为默认文本，不会抛异常。 |
| `StrokeWidth` | `double` | get; set | 描边宽度（环形线宽）。默认 6。 |
| `Percent` | `double` | get | 只读：当前进度百分比（0~100，已按 AvProgress.Max 归一化并钳制）。 |
| `PercentText` | `string` | get | 只读：按 AvProgress.Format 生成的进度显示文本。 |

**依赖属性字段**（10 个，均与同名属性一一对应）：`ValueProperty`、`MaxProperty`、`TypeProperty`、`SizeProperty`、`StatusProperty`、`ShowTextProperty`、`FormatProperty`、`StrokeWidthProperty`、`PercentProperty`、`PercentTextProperty`


## `Av.Progress.Controls.CircleProgressView`

> 类 · 继承自 `Avalonia.Controls.Control`

CircleProgressView：圆形进度条绘制控件。 使用 DrawingContext 绘制背景圆弧和前景圆弧。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Percent` | `double` | get; set | 进度值，单位是百分比数值（`0`–`100`，不是 0–1 的归一化比例）。默认 `0`。 绘制时用 `Math.Clamp(Percent, 0, 100)` 夹取，超出范围不会画错但也无额外提示； 小于等于 0 时不绘制前景弧（只画底环）。变更会触发 `InvalidateVisual`。 通常不直接设置本控件，而是由 `AvProgress.Percent` 通过模板绑定传入。 |
| `StrokeWidth` | `double` | get; set | 圆弧线宽（像素）。默认 `6`。 同时决定控件期望尺寸（`MeasureOverride` 返回 `StrokeWidth * 2 + 10` 的正方形，并经 `AffectsMeasure` 触发重新测量） 与圆弧半径（`min(宽,高) / 2 - StrokeWidth / 2`）；半径算出来小于等于 0 时整个控件不绘制任何内容。 |
| `TrackBrush` | `IBrush` | get; set | 底环（完整 360° 轨道）画刷。默认 `null`，即不绘制底环（Avalonia 默认主题把外层 `AvProgress` 绑定到 `Av.Brush.Progress.CircleTrackBg`）。变更触发 `InvalidateVisual`。 |
| `FillBrush` | `IBrush` | get; set | 前景弧（从 12 点位置顺时针扫过 CircleProgressView.Percent 对应的角度、圆头线帽）画刷。默认 `null`，即不绘制前景弧。 变更触发 `InvalidateVisual`；`AvProgress` 会按 `:status-*` 伪类把它改成成功/警告/错误色。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Render(DrawingContext context)` | `void` | 立即重绘：先按 CircleProgressView.TrackBrush 画一整圈底环，再按 CircleProgressView.FillBrush 从 12 点位置顺时针 扫过 CircleProgressView.Percent 对应的角度画前景弧。 圆心与半径取控件实际尺寸（`min(宽,高)/2`，再内缩半个 CircleProgressView.StrokeWidth），因此控件非正方形时按短边作圆； 半径小于等于 0 时直接返回、不绘制任何内容。前景弧用 `StreamGeometry` 单次构建， 扫过角度超过 180° 时置 `isLargeArc=true`。该方法只读属性、无副作用，由 Avalonia 渲染管线调用。 |

**依赖属性字段**（4 个，均与同名属性一一对应）：`PercentProperty`、`StrokeWidthProperty`、`TrackBrushProperty`、`FillBrushProperty`


## `Av.Progress.Enums.ProgressSize`

> 枚举

进度条尺寸。对应伪类 `:size-*`。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小。 |
| `MD` | 1 | 默认。 |
| `LG` | 2 | 大。 |


## `Av.Progress.Enums.ProgressStatus`

> 枚举

进度状态，决定语义色（主题令牌驱动）。对应伪类 `:status-*`。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Active` | 0 | 进行中（默认）。 |
| `Success` | 1 | 成功。 |
| `Warning` | 2 | 警告。 |
| `Error` | 3 | 错误（失败）。 |


## `Av.Progress.Enums.ProgressType`

> 枚举

进度条形态。对应伪类 `:type-*`。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Line` | 0 | 线性（横向进度条）。 |
| `Circle` | 1 | 环形（圆环进度，常用于卡片/仪表场景）。 |


