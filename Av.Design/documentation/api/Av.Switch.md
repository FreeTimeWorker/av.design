# Av.Switch

## `Av.Switch.Controls.AvSwitch`

> 类 · 继承自 `Avalonia.Controls.Primitives.ToggleButton`

AvSwitch：Av UI 设计系统的开关控件。 

骨架实现（Task B4.2）：继承 

Avalonia.Controls.Primitives.ToggleButton

 复用其 

`IsChecked`

（

`bool?`

 三态）/ 

`Checked`

 / 

`Unchecked`

 / 

`Indeterminate`

 / 

`IsThreeState`

 / 

`Click`

； 追加 

`Size`

 / 

`CheckedContent`

 / 

`UncheckedContent`

 / 

`OnLabel`

 / 

`OffLabel`

 / 

`IsLoading`

 / 

`LoadingState`

 / 

`HasError`

 / 

`ErrorMessage`

 / 

`Label`

 / 

`LabelPlacement`

 / 

`LabelSpacing`

 / 

`ToggleCommand`

 / 

`ToggleCommandParameter`

 等设计系统属性； 提供 

AvSwitch.IsOn

 / 

AvSwitch.HasFocus

 / 

AvSwitch.EffectiveIsEnabled

 派生只读属性； 通过伪类 

`:size-*`

 / 

`:label-*`

 / 

`:error`

 / 

`:state-loading`

 / 

`:state-success`

 / 

`:state-error`

 驱动主题样式； 模板与状态视觉稍后补齐；加载中态的 

`Success`

 / 

`Error`

 1.2s 自动回退由 

Avalonia.Threading.DispatcherTimer

 驱动。

本组件明确不重写 OnChecked / OnUnchecked 虚方法

，统一走 

AvSwitch.IsCheckedChanged

 事件 —— 详见 

`Av.Switch.md`

 §6.3 / §17.1。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Size` | `SwitchSize` | get; set |  |
| `CheckedContent` | `object` | get; set |  |
| `UncheckedContent` | `object` | get; set |  |
| `OnLabel` | `string` | get; set |  |
| `OffLabel` | `string` | get; set |  |
| `IsLoading` | `bool` | get; set |  |
| `LoadingState` | `SwitchLoadingState` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `Label` | `string` | get; set |  |
| `LabelPlacement` | `SwitchLabelPlacement` | get; set |  |
| `LabelSpacing` | `double` | get; set |  |
| `ToggleCommand` | `ICommand` | get; set |  |
| `ToggleCommandParameter` | `object` | get; set |  |
| `IsOn` | `bool` | get |  |
| `HasFocus` | `bool` | get |  |
| `EffectiveIsEnabled` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `IsCheckedChanged` | `EventHandler<SwitchIsCheckedChangedEventArgs>` | `IsChecked` 任意态变更事件（Direct 路由，含 OldValue / NewValue / Source / IsUserInitiated）。 |
| `IsLoadingChanged` | `EventHandler<SwitchLoadingChangedEventArgs>` | `IsLoading` 变化事件。 |

**依赖属性字段**（17 个，均与同名属性一一对应）：`SizeProperty`、`CheckedContentProperty`、`UncheckedContentProperty`、`OnLabelProperty`、`OffLabelProperty`、`IsLoadingProperty`、`LoadingStateProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`LabelProperty`、`LabelPlacementProperty`、`LabelSpacingProperty`、`ToggleCommandProperty`、`ToggleCommandParameterProperty`、`IsOnProperty`、`HasFocusProperty`、`EffectiveIsEnabledProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `IsCheckedChangedEvent` | `RoutedEvent<SwitchIsCheckedChangedEventArgs>` | 任意态变更后触发，Direct 路由；推荐替代 `OnChecked` / `OnUnchecked` 重写。  注：基类   Avalonia.Controls.Primitives.ToggleButton   已声明同名   `IsCheckedChanged`   事件，本声明通过   `new`   关键字隐藏并改用 Direct 路由 + 自定义   SwitchIsCheckedChangedEventArgs  。 |
| `IsLoadingChangedEvent` | `RoutedEvent<SwitchLoadingChangedEventArgs>` | `IsLoading` 变化时触发，Direct 路由。 |


## `Av.Switch.Enums.SwitchLabelPlacement`

> 枚举

AvSwitch 标签相对开关的位置。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Right` | 0 | 标签在开关右侧（默认）。 |
| `Left` | 1 | 标签在开关左侧（右对齐表单、设置项列表左对齐）。 |


## `Av.Switch.Enums.SwitchLoadingState`

> 枚举

AvSwitch 加载态细分。详细规格参见 `Av.Switch.md` §7.3 与 §14。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `None` | 0 | 非加载态（默认）。 |
| `Loading` | 1 | 加载中：Spinner 旋转环 + Thumb 透明度 0.5；`IsLoading=true` 时强制覆盖为此值。 |
| `Success` | 2 | 加载成功：✓ 图标 + 主色，停留 ~1.2s 后自动恢复 `None`。 |
| `Error` | 3 | 加载失败：✕ 图标 + 错误色，停留 ~1.2s 后自动恢复 `None`；可同时设 `HasError=true`。 |


## `Av.Switch.Enums.SwitchSize`

> 枚举

AvSwitch 尺寸变体。详细规格参见 `Av.Switch.md` §7.1。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `SM` | 0 | 小（Track 24×14，Thumb 12，字号 12，间距 6）。密集场景。 |
| `MD` | 1 | 中（Track 36×20，Thumb 16，字号 14，间距 8，默认）。 |
| `LG` | 2 | 大（Track 48×28，Thumb 22，字号 15，间距 10）。醒目场景。 |


## `Av.Switch.Events.SwitchIsCheckedChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvSwitch `IsCheckedChanged` 事件参数：附带旧/新三态值、触发源与"是否用户主动"标志。 

推荐替代基类 

`ToggleButton.OnChecked`

 / 

`OnUnchecked`

 虚方法重写 —— 详见 

`Av.Switch.md`

 §6.3。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `bool?` | get | 旧的三态值（`false` 关 / `true` 开 / `null` 半选）。 |
| `NewValue` | `bool?` | get | 新的三态值。 |
| `Source` | `AvSwitch` | get | 触发源控件，便于事件转发 / 冒泡场景定位源头。Avalonia.Interactivity.RoutedEventArgs.Source 的语义化类型化访问器（可能为 `null`，例如在路由构造期外主动构造的事件参数）。 |
| `IsUserInitiated` | `bool` | get | 是否为用户主动操作（点击 / 键盘）。`false` 表示数据绑定或代码触发。 |


## `Av.Switch.Events.SwitchLoadingChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

AvSwitch `IsLoadingChanged` 事件参数：附带 `IsLoading` 旧/新值与 `LoadingState` 旧/新值。 

详见 

`Av.Switch.md`

 §5 / §14。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldValue` | `bool` | get | 旧 `IsLoading`。 |
| `NewValue` | `bool` | get | 新 `IsLoading`。 |
| `OldState` | `SwitchLoadingState` | get | 旧 `LoadingState`。 |
| `NewState` | `SwitchLoadingState` | get | 新 `LoadingState`。 |


