# Av.Loading

## `Av.Loading.Controls.AvLoading`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvLoading：加载指示器控件（旋转圆环：背景轨道 + 1/4 前景弧）。 也可作为**附加属性**给任意控件叠加加载遮罩，无需改动目标模板与布局。

**备注**

供自定义样式使用的伪类：`:size-sm|md|lg`（按 AvLoading.Size 分档：≤24 / ≤32 / >32）、`:active`。 遮罩由 `AvLoading.IsLoading` 附加属性经 `AdornerLayer` 挂载：目标尚未挂入可视树或无 AdornerLayer 时会挂起， 待挂树后自动补挂；目标离开可视树时自动卸载，不会残留孤儿 Adorner。

**示例**

```
             <!-- 直接使用：独立转圈 -->
             <av:AvLoading Size="40" />
            
             <!-- 推荐用法：给任意控件叠遮罩（AdornerLayer 承载，附加属性挂在目标控件上） -->
             <Grid av:AvLoading.IsLoading="{Binding IsBusy}" av:AvLoading.Tip="加载中…">
                 <av:AvDataGrid ItemsSource="{Binding Rows}" />
             </Grid>
             
```

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Size` | `double` | get; set | 转圈直径（像素）。默认 32。同时决定尺寸伪类档位（≤24 `:size-sm`、≤32 `:size-md`、>32 `:size-lg`）。 |
| `StrokeWidth` | `double` | get; set | 圆环线宽。默认 3。 |
| `StrokeBrush` | `IBrush` | get; set | 圆环画刷。为 `null` 时使用主题默认色。 |
| `IsSpinning` | `bool` | get; set | 是否旋转。默认 `true`；置 `false` 停止动画并保留当前角度。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetIsLoading(Control element)` | `bool` | 读取目标控件是否正在显示加载遮罩。 |
| `SetIsLoading(Control element, bool value)` | `void` | 设置目标控件是否显示加载遮罩。置 `true` 时经 AdornerLayer 挂上叠加层，置 `false` 时卸载。 |
| `GetTip(Control element)` | `string` | 读取目标控件的遮罩提示文案。 |
| `SetTip(Control element, string value)` | `void` | 设置遮罩提示文案；遮罩正在显示时会立即刷新。 |

**依赖属性字段**（6 个，均与同名属性一一对应）：`IsLoadingProperty`、`TipProperty`、`SizeProperty`、`StrokeWidthProperty`、`StrokeBrushProperty`、`IsSpinningProperty`


## `Av.Loading.Controls.AvLoadingOverlay`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

Loading 叠加层内容控件（G3.1）：小号转圈 + 可选提示文案。 视觉模板在 Themes/Generic.axaml（PART_Tip 提示文字，颜色 Av.Brush.Loading.TextFg）； 实例由 AvLoading.IsLoading 附加属性经 AdornerLayer 挂到任意目标 Control 上，使用方一般不直接实例化。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Tip` | `string` | get; set | 提示文案（`null` / 空白 = 只显示转圈，模板隐藏文字部分）。 |

**依赖属性字段**（1 个，均与同名属性一一对应）：`TipProperty`


