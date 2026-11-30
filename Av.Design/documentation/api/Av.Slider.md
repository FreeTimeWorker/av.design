# Av.Slider

## `Av.Slider.Controls.AvRangeSlider`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvRangeSlider：Av UI 设计系统的双值范围滑块控件。 

 骨架实现（Task B6.2）：基于 

Avalonia.Controls.Primitives.TemplatedControl

（

不

继承自 

AvSlider

， 避免双 Value 语义与单 Value 冲突）。

 提供 

AvRangeSlider.LowerValue

 / 

AvRangeSlider.UpperValue

 / 

AvRangeSlider.Min

 / 

AvRangeSlider.Max

 / 

AvRangeSlider.Step

 / 

AvRangeSlider.MinRange

 / 

AvRangeSlider.MaxRange

 / 

AvRangeSlider.AllowOverlap

 等范围语义属性；

 继承（独立定义）

AvRangeSlider.IsSnapToTick

 / 

AvRangeSlider.TickFrequency

 / 

AvRangeSlider.Ticks

 / 

AvRangeSlider.TickPlacement

 / 

AvRangeSlider.Orientation

 / 

AvRangeSlider.Size

 / 

AvRangeSlider.Variant

 / 

AvRangeSlider.IsReadOnly

 / 

AvRangeSlider.Header

 / 

AvRangeSlider.IsTooltipVisible

 / 

AvRangeSlider.TooltipFormat

 / 

AvRangeSlider.HasError

 / 

AvRangeSlider.ErrorMessage

。

 派生只读属性 

AvRangeSlider.IsAtMinRange

 / 

AvRangeSlider.IsAtMaxRange

 / 

AvRangeSlider.IsOverlap

 / 

AvRangeSlider.CommittedLowerValue

 / 

AvRangeSlider.CommittedUpperValue

 / 

AvRangeSlider.EffectiveRange

 / 

AvRangeSlider.IsLowerDragging

 / 

AvRangeSlider.IsUpperDragging

。

 11 个路由事件：

AvRangeSlider.RangeChanged

 / 

AvRangeSlider.RangeCommitted

 / 

AvRangeSlider.LowerDragStarted

 / 

AvRangeSlider.LowerDragCompleted

 / 

AvRangeSlider.UpperDragStarted

 / 

AvRangeSlider.UpperDragCompleted

 / 

AvRangeSlider.MinRangeReached

 / 

AvRangeSlider.MaxRangeReached

 / 

AvRangeSlider.MinReached

 / 

AvRangeSlider.MaxReached

 / 

AvRangeSlider.RangeOverlap

。

 模板部件 

`PART_Root`

 / 

`PART_Track`

 / 

`PART_SelectedTrack`

 / 

`PART_LowerThumb`

 / 

`PART_UpperThumb`

 / 

`PART_LowerTooltip`

 / 

`PART_UpperTooltip`

。

 18 个伪类（14 共享 AvSlider + 

`:at-min-range`

 / 

`:at-max-range`

 / 

`:overlap`

 / 

`:lower-focused`

 / 

`:upper-focused`

）。 

范围管道

：Clamp(Min/Max) → Snap-to-Tick(可选) → Step 对齐(可选) → RangeOverlap 修正（

`AllowOverlap=false`

 时强制 

`Upper - Lower ≥ MinRange`

，

`MaxRange`

 上限约束）→ RangeChanged 事件。

提交管道

：DragCompleted / LostFocus / Enter / Escape → RangeCommitted 事件。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `LowerValue` | `double` | get; set |  |
| `UpperValue` | `double` | get; set |  |
| `Min` | `double` | get; set |  |
| `Max` | `double` | get; set |  |
| `Step` | `double` | get; set |  |
| `MinRange` | `double?` | get; set |  |
| `MaxRange` | `double?` | get; set |  |
| `AllowOverlap` | `bool` | get; set |  |
| `IsSnapToTick` | `bool` | get; set |  |
| `TickFrequency` | `double` | get; set |  |
| `Ticks` | `IEnumerable<double>` | get; set |  |
| `TickPlacement` | `SliderTickPlacement` | get; set |  |
| `Orientation` | `SliderOrientation` | get; set |  |
| `Size` | `SliderSize` | get; set |  |
| `Variant` | `SliderVariant` | get; set |  |
| `IsReadOnly` | `bool` | get; set |  |
| `Header` | `string` | get; set |  |
| `IsTooltipVisible` | `bool` | get; set |  |
| `TooltipFormat` | `string` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `IsAtMin` | `bool` | get |  |
| `IsAtMax` | `bool` | get |  |
| `IsAtMinRange` | `bool` | get |  |
| `IsAtMaxRange` | `bool` | get |  |
| `IsOverlap` | `bool` | get |  |
| `CommittedLowerValue` | `double` | get |  |
| `CommittedUpperValue` | `double` | get |  |
| `EffectiveRange` | `double` | get |  |
| `IsLowerDragging` | `bool` | get |  |
| `IsUpperDragging` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `RangeChanged` | `EventHandler<RangeValueChangeEventArgs>` | 范围变化事件（含 Old/New Lower+Upper / ChangedThumb / ChangeSource）。 |
| `RangeCommitted` | `EventHandler<RangeValueChangeEventArgs>` | 范围提交事件。 |
| `LowerDragStarted` | `EventHandler<RoutedEventArgs>` | LowerThumb 拖拽开始事件。 |
| `LowerDragCompleted` | `EventHandler<RoutedEventArgs>` | LowerThumb 拖拽结束事件。 |
| `UpperDragStarted` | `EventHandler<RoutedEventArgs>` | UpperThumb 拖拽开始事件。 |
| `UpperDragCompleted` | `EventHandler<RoutedEventArgs>` | UpperThumb 拖拽结束事件。 |
| `MinRangeReached` | `EventHandler<RoutedEventArgs>` | 触达 MinRange 事件。 |
| `MaxRangeReached` | `EventHandler<RoutedEventArgs>` | 触达 MaxRange 事件。 |
| `MinReached` | `EventHandler<RoutedEventArgs>` | 触达 Min 事件。 |
| `MaxReached` | `EventHandler<RoutedEventArgs>` | 触达 Max 事件。 |
| `RangeOverlap` | `EventHandler<RoutedEventArgs>` | 范围重叠事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Clamp(double value)` | `double` | Clamp 到 [Min, Max] 范围。 |
| `ClampRange(double newLower, double newUpper)` | `ValueTuple<double, double>` | 修正后的 Range 重叠 / 最小最大范围约束（核心算法 ClampRange）。 |
| `SnapToAllowed(double value)` | `double` | Step 对齐 + Snap-to-Tick。先做 Step 对齐，再做 Snap-to-Tick。 Step=0 表示连续模式（不进行 Step 对齐）。 |

**依赖属性字段**（29 个，均与同名属性一一对应）：`LowerValueProperty`、`UpperValueProperty`、`MinProperty`、`MaxProperty`、`StepProperty`、`MinRangeProperty`、`MaxRangeProperty`、`AllowOverlapProperty`、`IsSnapToTickProperty`、`TickFrequencyProperty`、`TicksProperty`、`TickPlacementProperty`、`OrientationProperty`、`SizeProperty`、`VariantProperty`、`IsReadOnlyProperty`、`HeaderProperty`、`IsTooltipVisibleProperty`、`TooltipFormatProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`IsAtMinRangeProperty`、`IsAtMaxRangeProperty`、`IsOverlapProperty`、`CommittedLowerValueProperty`、`CommittedUpperValueProperty`、`EffectiveRangeProperty`、`IsLowerDraggingProperty`、`IsUpperDraggingProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `RangeChangedEvent` | `RoutedEvent<RangeValueChangeEventArgs>` | Lower / Upper 任一变化时触发，Direct 路由。 |
| `RangeCommittedEvent` | `RoutedEvent<RangeValueChangeEventArgs>` | 范围提交时触发（DragCompleted / LostFocus / Enter / Escape），Direct 路由。 |
| `LowerDragStartedEvent` | `RoutedEvent<RoutedEventArgs>` | LowerThumb 拖拽开始，Bubbling 路由。 |
| `LowerDragCompletedEvent` | `RoutedEvent<RoutedEventArgs>` | LowerThumb 拖拽结束，Bubbling 路由。 |
| `UpperDragStartedEvent` | `RoutedEvent<RoutedEventArgs>` | UpperThumb 拖拽开始，Bubbling 路由。 |
| `UpperDragCompletedEvent` | `RoutedEvent<RoutedEventArgs>` | UpperThumb 拖拽结束，Bubbling 路由。 |
| `MinRangeReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触达 AvRangeSlider.MinRange 时触发，Direct 路由。 |
| `MaxRangeReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触达 AvRangeSlider.MaxRange 时触发，Direct 路由。 |
| `MinReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触达 AvRangeSlider.Min 时触发（Lower == Min），Direct 路由。 |
| `MaxReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触达 AvRangeSlider.Max 时触发（Upper == Max），Direct 路由。 |
| `RangeOverlapEvent` | `RoutedEvent<RoutedEventArgs>` | Lower 与 Upper 重叠时触发（AvRangeSlider.AllowOverlap=`true` 时），Direct 路由。 |


## `Av.Slider.Controls.AvSlider`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvSlider：Av UI 设计系统的单值滑块控件。 

 骨架实现（Task B6.2）：基于 

Avalonia.Controls.Primitives.TemplatedControl

（

不

继承自 

`RangeBase`

， 避免 WPF/UWP RangeBase 概念混淆，API 面更小且更专注）。

 提供 

AvSlider.Value

 / 

AvSlider.Min

 / 

AvSlider.Max

 / 

AvSlider.Step

 / 

AvSlider.IsSnapToTick

 / 

AvSlider.TickFrequency

 / 

AvSlider.Ticks

 / 

AvSlider.TickPlacement

 / 

AvSlider.Orientation

 / 

AvSlider.Size

 / 

AvSlider.Variant

 / 

AvSlider.IsReadOnly

 / 

AvSlider.Header

 / 

AvSlider.IsTooltipVisible

 / 

AvSlider.TooltipFormat

 / 

AvSlider.HasError

 / 

AvSlider.ErrorMessage

 等滑块语义属性；

 派生只读属性 

AvSlider.IsAtMin

 / 

AvSlider.IsAtMax

 / 

AvSlider.CommittedValue

 / 

AvSlider.IsDragging

。

 4 个 Direct 路由事件：

AvSlider.ValueChanged

 / 

AvSlider.ValueCommitted

 / 

AvSlider.MinReached

 / 

AvSlider.MaxReached

。

 2 个 Bubbling 拖拽事件：

AvSlider.DragStarted

 / 

AvSlider.DragCompleted

。

 模板部件 

`PART_Root`

 / 

`PART_Track`

 / 

`PART_Thumb`

 / 

`PART_Tooltip`

。

 14 个伪类（

`:size-*`

 / 

`:variant-*`

 / 

`:orientation-*`

 / 

`:tick-*`

 / 

`:focus`

 / 

`:hover`

 / 

`:pressed`

 / 

`:at-min`

 / 

`:at-max`

 / 

`:dragging`

 / 

`:readonly`

 / 

`:disabled`

 / 

`:error`

 / 

`:tooltip-visible`

）。 

取值管道

：Clamp(Min/Max) → Snap-to-Tick(可选) → Step 对齐(可选) → ValueChanged 事件。 

提交管道

：DragCompleted / LostFocus / Enter / Escape → ValueCommitted 事件。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `double` | get; set |  |
| `Min` | `double` | get; set |  |
| `Max` | `double` | get; set |  |
| `Step` | `double` | get; set |  |
| `IsSnapToTick` | `bool` | get; set |  |
| `TickFrequency` | `double` | get; set |  |
| `Ticks` | `IEnumerable<double>` | get; set |  |
| `TickPlacement` | `SliderTickPlacement` | get; set |  |
| `Orientation` | `SliderOrientation` | get; set |  |
| `Size` | `SliderSize` | get; set |  |
| `Variant` | `SliderVariant` | get; set |  |
| `IsReadOnly` | `bool` | get; set |  |
| `Header` | `string` | get; set |  |
| `IsTooltipVisible` | `bool` | get; set |  |
| `TooltipFormat` | `string` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `IsAtMin` | `bool` | get |  |
| `IsAtMax` | `bool` | get |  |
| `CommittedValue` | `double` | get |  |
| `IsDragging` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ValueChanged` | `EventHandler<SliderValueChangeEventArgs>` | 值变化事件（含 OldValue / NewValue / Source）。 |
| `ValueCommitted` | `EventHandler<SliderValueCommitEventArgs>` | 值提交事件。 |
| `MinReached` | `EventHandler<RoutedEventArgs>` | 触底 Min 事件。 |
| `MaxReached` | `EventHandler<RoutedEventArgs>` | 触顶 Max 事件。 |
| `DragStarted` | `EventHandler<RoutedEventArgs>` | 拖拽开始事件。 |
| `DragCompleted` | `EventHandler<RoutedEventArgs>` | 拖拽结束事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Clamp(double value)` | `double` | Clamp 到 [Min, Max] 范围。 |
| `SnapToAllowed(double value)` | `double` | Step 对齐 + Snap-to-Tick。先做 Step 对齐（如果 Step > 0），再做 Snap-to-Tick（如果 IsSnapToTick = true）。 Step=0 表示连续模式（不进行 Step 对齐）。 |

**依赖属性字段**（21 个，均与同名属性一一对应）：`ValueProperty`、`MinProperty`、`MaxProperty`、`StepProperty`、`IsSnapToTickProperty`、`TickFrequencyProperty`、`TicksProperty`、`TickPlacementProperty`、`OrientationProperty`、`SizeProperty`、`VariantProperty`、`IsReadOnlyProperty`、`HeaderProperty`、`IsTooltipVisibleProperty`、`TooltipFormatProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`IsAtMinProperty`、`IsAtMaxProperty`、`CommittedValueProperty`、`IsDraggingProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `ValueChangedEvent` | `RoutedEvent<SliderValueChangeEventArgs>` | AvSlider.Value 变化时触发，Direct 路由。 |
| `ValueCommittedEvent` | `RoutedEvent<SliderValueCommitEventArgs>` | 值提交时触发（DragCompleted / LostFocus / Enter / Escape），Direct 路由。 |
| `MinReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触底 AvSlider.Min 时触发，Direct 路由。 |
| `MaxReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 触顶 AvSlider.Max 时触发，Direct 路由。 |
| `DragStartedEvent` | `RoutedEvent<RoutedEventArgs>` | 拖拽开始时触发（PointerPressed on Thumb），Bubbling 路由。 |
| `DragCompletedEvent` | `RoutedEvent<RoutedEventArgs>` | 拖拽结束时触发（PointerReleased on Thumb），Bubbling 路由。 |


## `Av.Slider.Enums.RangeThumb`

> 枚举

RangeSlider 中触发变化的 Thumb 标识。 

见 

`Av.RangeSlider.md`

 §6 —— 用于 

`RangeValueChangeEventArgs.Thumb`

 区分是 Lower 还是 Upper 拖动触发的变化。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Lower` | 0 | 下界 Thumb（控制 LowerValue）。 |
| `Upper` | 1 | 上界 Thumb（控制 UpperValue）。 |


## `Av.Slider.Enums.SliderOrientation`

> 枚举

Slider / RangeSlider 的轴向。 

见 

`Av.Slider.md`

 §4.9 / 

`Av.RangeSlider.md`

 §4.7 —— 决定 Track 是水平还是垂直。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 水平轴。Track 横向延伸，Thumb 沿水平方向移动。默认。 |
| `Vertical` | 1 | 垂直轴。Track 纵向延伸，Thumb 沿垂直方向移动。 |


## `Av.Slider.Enums.SliderSize`

> 枚举

Slider / RangeSlider 的尺寸变体（3 级）。 

见 

`Av.Slider.md`

 §3.3 / 

`Av.RangeSlider.md`

 §4.8 —— 决定 Track 高度、Thumb 尺寸、字体大小、Tick 间距。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小（Thumb 直径 14px；轨道高度 3px；Tick 长度 6px）。 |
| `MD` | 1 | 中（Thumb 直径 18px；轨道高度 4px；Tick 长度 8px）。默认。 |
| `LG` | 2 | 大（Thumb 直径 22px；轨道高度 6px；Tick 长度 10px）。 |


## `Av.Slider.Enums.SliderTickPlacement`

> 枚举

Tick（刻度）相对于 Track 的显示位置。 

见 

`Av.Slider.md`

 §3.1 / 

`Av.RangeSlider.md`

 §4.5 —— 仅影响 Tick 视觉位置，不影响 Thumb / Value 行为。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `None` | 0 | 不显示 Tick。 |
| `TopLeft` | 1 | 水平：刻度在线上方；垂直：刻度在线左方。 |
| `BottomRight` | 2 | 水平：刻度在线下方（默认）；垂直：刻度在线右方。 |
| `Outside` | 3 | 水平：刻度在线两侧（上下都画）；垂直：刻度在线两侧（左右都画）。 |
| `Inside` | 4 | 刻度从轨道向内延伸（拇指滑过时盖住刻度）。 |


## `Av.Slider.Enums.SliderValueChangeSource`

> 枚举

标识 `SliderValueChangeEventArgs.Source` / `RangeValueChangeEventArgs.Source` 字段的触发源。 

见 

`Av.Slider.md`

 §4.1 / 

`Av.RangeSlider.md`

 §6.2 —— 决定事件源是键盘 / 指针 / 点击 / 代码赋值。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Unknown` | 0 | 代码 / 绑定赋值（非用户主动）。 |
| `Pointer` | 1 | 鼠标 / 触摸拖拽。 |
| `Keyboard` | 2 | 键盘输入（方向键 / PageUp/PageDown / Home/End）。 |
| `TrackClick` | 3 | 点击轨道空白处直接跳转。 |
| `Snap` | 4 | IsSnapToTick 对齐后的二次修正（OldValue != NewValue）。 |
| `Clamp` | 5 | Min/Max 夹紧后的二次修正。 |


## `Av.Slider.Enums.SliderValueCommitSource`

> 枚举

标识 `SliderValueCommitEventArgs.Source` / `RangeValueCommitEventArgs.Source` 字段的触发源。 

见 

`Av.Slider.md`

 §6.3 / 

`Av.RangeSlider.md`

 §6.3 —— 决定事件源是拖拽结束 / 失焦 / Enter / Escape。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Unknown` | 0 | 未知来源（兜底值）。 |
| `DragCompleted` | 1 | 拖拽 Thumb 释放（PointerRelease）。 |
| `LostFocus` | 2 | 控件失焦。 |
| `Enter` | 3 | 按 Enter 键（与失焦共同触发时以 DragCompleted 优先）。 |
| `Escape` | 4 | 按 Escape 键（值回滚到 CommittedValue）。 |


## `Av.Slider.Enums.SliderVariant`

> 枚举

Slider / RangeSlider 的视觉变体。 

见 

`Av.Slider.md`

 §3.4 / 

`Av.RangeSlider.md`

 §4.9 —— 决定 Track 与 Thumb 的配色与边框风格。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Solid` | 0 | 实心填充：已选区段填充实色（默认）。 |
| `Outline` | 1 | 描边：整个轨道为描边样式，已选区段填充半透明。 |
| `Soft` | 2 | 柔色：已选区段填充 10% 透明度的 Primary 色。 |


## `Av.Slider.Events.RangeValueChangeEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvRangeSlider.RangeChanged / AvRangeSlider.RangeCommitted 事件参数，携带旧/新范围、变化的 Thumb 标识与触发源。 

见 

`Av.RangeSlider.md`

 §6.2 / §6.3 —— RangeChanged 在 LowerValue / UpperValue 任一变化时触发， 

RangeValueChangeEventArgs.ChangedThumb

 标识是哪一侧 Thumb 触发的。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldLowerValue` | `double` | get | 旧 LowerValue。 |
| `NewLowerValue` | `double` | get | 新 LowerValue。 |
| `OldUpperValue` | `double` | get | 旧 UpperValue。 |
| `NewUpperValue` | `double` | get | 新 UpperValue。 |
| `ChangedThumb` | `RangeThumb` | get | 触发本次变化的 Thumb（Lower / Upper）。 |
| `ChangeSource` | `SliderValueChangeSource` | get | 触发源（键盘 / 拖拽 / 点击 / 滚轮 / 代码赋值 / 提交）。 |
| `SourceControl` | `AvRangeSlider` | get | 类型化访问器：事件源（`AvRangeSlider` 实例）。 |


## `Av.Slider.Events.SliderValueChangeEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvSlider.ValueChanged 事件参数，携带旧/新数值、触发源与用户主动标志。 

见 

`Av.Slider.md`

 §4.1 —— Value 变化时触发，

SliderValueChangeEventArgs.ChangeSource

 标识来源， 

SliderValueChangeEventArgs.IsUserInitiated

 区分用户主动（拖拽 / 键盘 / 点击轨道）与代码 / 绑定赋值。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `double` | get | 旧数值。 |
| `NewValue` | `double` | get | 新数值（已 Clamp + Snap）。 |
| `IsUserInitiated` | `bool` | get | 是否由用户主动触发：`true` = 拖拽 / 键盘 / 点击轨道；`false` = 代码或绑定赋值。   等价于   SliderValueChangeEventArgs.ChangeSource   !=   SliderValueChangeSource.Unknown  。 |
| `ChangeSource` | `SliderValueChangeSource` | get | 触发源（键盘 / 指针 / 点击 / Snap / Clamp / 代码赋值）。 |
| `SourceControl` | `AvSlider` | get | 类型化访问器：事件源（`AvSlider` 实例）。 |


## `Av.Slider.Events.SliderValueCommitEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvSlider.ValueCommitted 事件参数，携带最终值与触发源。 

见 

`Av.Slider.md`

 §6.3 —— 拖拽结束 / 失焦 / Enter / Escape 时触发。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `double` | get | 提交后的最终值（Escape 提交时为回滚后的 CommittedValue）。 |
| `CommitSource` | `SliderValueCommitSource` | get | 提交源（拖拽结束 / 失焦 / Enter / Escape）。 |
| `IsUserInitiated` | `bool` | get | 是否用户主动提交（`true`）；`Escape` 也算用户主动操作。 |
| `SourceControl` | `AvSlider` | get | 类型化访问器：事件源（`AvSlider` 实例）。 |


