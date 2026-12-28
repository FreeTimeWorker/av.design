# Av.DatePicker

## `Av.DatePicker.Controls.AvCalendarPanel`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvCalendarPanel：AvDatePicker 的核心子控件（Task C1.2），也是 Av UI 设计系统中可独立使用的 纯呈现层日历面板。 

 骨架实现：继承 

Avalonia.Controls.Primitives.TemplatedControl

（不依赖 

Avalonia.Controls.Primitives.TemplatedControl

 之外的复杂基类）。 接收 

AvCalendarPanel.DisplayMonth

 / 

AvCalendarPanel.SelectedDate

；emit 

AvCalendarPanel.DateSelected

； 支持 

AvCalendarPanel.DisplayMode

 = Date / Week / Month / Year 四种视图模式； 内部 6×7 网格 

DayCell

 生成器按 

AvCalendarPanel.DisplayMode

 切换日 / 周 / 月 / 年单元格； 键盘导航支持 ↑↓←→ 移动 / Enter 选中 / PageUp/PageDown 翻月 / Shift+PageUp/PageDown 翻年。 

 与 

`AvDatePicker`

 主控件的差异（见 

`Av.DatePicker.md`

 §13）： 

无 `Format` / `IsReadOnly` / `HasError` / `ErrorMessage` / `Placeholder` / `IsClearable` （输入框属性）

新增 AvCalendarPanel.IsSundayDisabled / AvCalendarPanel.IsWeekendHighlighted / AvCalendarPanel.ShowWeekNumbers （面板级配置）

本类为 partial，详见 

`AvCalendarPanel.Properties.cs`

 / 

`.Events.cs`

 / 

`.DayCell.cs`

 / 

`.Interaction.cs`

。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `DayCells` | `IReadOnlyList<DayCell>` | get | 对外暴露 6×7 网格（模板内 `ItemsControl#PART_DayGrid` 通过 ItemsSource 绑定）。 |
| `WeekdayLabels` | `IReadOnlyList<string>` | get | 对外暴露星期行（模板内 `ItemsControl#PART_WeekdayRow` 通过 ItemsSource 绑定）。 |
| `WeekNumbers` | `IReadOnlyList<int>` | get | 对外暴露周序号列（模板内 `ItemsControl#PART_WeekNumberColumn` 通过 ItemsSource 绑定）。 |
| `SelectedDate` | `DateTime?` | get; set |  |
| `DisplayMonth` | `DateTime` | get; set |  |
| `DisplayMode` | `DatePickerMode` | get; set |  |
| `MinDate` | `DateTime?` | get; set |  |
| `MaxDate` | `DateTime?` | get; set |  |
| `DisabledDates` | `IList<DateTime>` | get; set |  |
| `FirstDayOfWeek` | `FirstDayOfWeek` | get; set |  |
| `ShowToday` | `bool` | get; set |  |
| `IsSundayDisabled` | `bool` | get; set |  |
| `IsWeekendHighlighted` | `bool` | get; set |  |
| `ShowWeekNumbers` | `bool` | get; set |  |
| `IsReadOnly` | `bool` | get; set |  |
| `Shortcuts` | `IList<object>` | get; set |  |
| `RangeStartDate` | `DateTime?` | get; set |  |
| `RangeEndDate` | `DateTime?` | get; set |  |
| `HoverDate` | `DateTime?` | get; set |  |
| `IsToday` | `bool` | get |  |
| `IsAtMinDate` | `bool` | get |  |
| `IsAtMaxDate` | `bool` | get |  |
| `IsValid` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `DateSelected` | `EventHandler<DateChangedEventArgs>` | 用户点击单元格/快捷时触发，Direct 路由。 |
| `MonthChanged` | `EventHandler<MonthChangedEventArgs>` | 标题栏翻页事件。 |
| `DisplayModeChanged` | `EventHandler<DisplayModeChangedEventArgs>` | 视图模式切换事件。 |
| `MinDateReached` | `EventHandler<RoutedEventArgs>` | 触达最小日期事件。 |
| `MaxDateReached` | `EventHandler<RoutedEventArgs>` | 触达最大日期事件。 |
| `HoverDateChanged` | `EventHandler<DateChangedEventArgs>` | 鼠标悬停日期变化事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `RebuildDayCells()` | `void` | 重建 6×7 网格（按 AvCalendarPanel.DisplayMode 切换日/周/月/年单元格）。 |
| `RefreshDayCellsSelection()` | `void` | 仅刷新选中态（避免重建整网格）—— 在 AvCalendarPanel.SelectedDate 变化时调用。 |
| `OnDayCellClick(DateTime date, DateChangeSource source)` | `void` | 由模板中的 DayCell Button 点击事件调用（详见 `Themes/CalendarPanel.Template.axaml`）。 |

**依赖属性字段**（22 个，均与同名属性一一对应）：`SelectedDateProperty`、`DisplayMonthProperty`、`DisplayModeProperty`、`MinDateProperty`、`MaxDateProperty`、`DisabledDatesProperty`、`FirstDayOfWeekProperty`、`ShowTodayProperty`、`IsSundayDisabledProperty`、`IsWeekendHighlightedProperty`、`ShowWeekNumbersProperty`、`IsReadOnlyProperty`、`ShortcutsProperty`、`RangeStartDateProperty`、`RangeEndDateProperty`、`HoverDateProperty`、`IsTodayProperty`、`IsAtMinDateProperty`、`IsAtMaxDateProperty`、`IsValidProperty`、`DayCellsProperty`、`WeekdayLabelsProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `DateSelectedEvent` | `RoutedEvent<DateChangedEventArgs>` | 用户点击单元格/快捷时触发（v1.0 直接触发，不区分 SelectedDateChanged），Direct 路由。 |
| `MonthChangedEvent` | `RoutedEvent<MonthChangedEventArgs>` | 标题栏翻页时触发，Direct 路由。 |
| `DisplayModeChangedEvent` | `RoutedEvent<DisplayModeChangedEventArgs>` | 视图模式切换时触发，Direct 路由。 |
| `MinDateReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 选中触达 AvCalendarPanel.MinDate，Direct 路由。 |
| `MaxDateReachedEvent` | `RoutedEvent<RoutedEventArgs>` | 选中触达 AvCalendarPanel.MaxDate，Direct 路由。 |
| `HoverDateChangedEvent` | `RoutedEvent<DateChangedEventArgs>` | 鼠标悬停日期变化时触发，Direct 路由。 |


## `Av.DatePicker.Controls.AvDatePicker`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvDatePicker：Av UI 设计系统的日期选择控件。 

 骨架实现（Task C1.3）：基于 

Avalonia.Controls.Primitives.TemplatedControl

（

不

继承自 

AvTextBox

， 采用组合模式 —— 内部 

`PART_TextBox`

 为 

AvTextBox

，

`PART_CalendarPanel`

 为 

AvCalendarPanel

）。

 14 个日期语义属性：

AvDatePicker.SelectedDate

 / 

AvDatePicker.DisplayMonth

 / 

AvDatePicker.DisplayMode

 / 

AvDatePicker.Format

 / 

AvDatePicker.MinDate

 / 

AvDatePicker.MaxDate

 / 

AvDatePicker.DisabledDates

 / 

AvDatePicker.FirstDayOfWeek

 / 

AvDatePicker.ShowToday

 / 

AvDatePicker.Placeholder

 / 

AvDatePicker.IsClearable

 / 

AvDatePicker.IsDropDownOpen

 / 

AvDatePicker.Shortcuts

 / 

AvDatePicker.TodayHighlightBrush

；

 9 个路由事件：

AvDatePicker.SelectedDateChanged

 / 

AvDatePicker.DateSelected

 / 

AvDatePicker.MonthChanged

 / 

AvDatePicker.DisplayModeChanged

 / 

AvDatePicker.DropDownOpened

 / 

AvDatePicker.DropDownClosed

 / 

AvDatePicker.MinDateReached

 / 

AvDatePicker.MaxDateReached

 / 

AvDatePicker.ParseError

；

 14 个 PART：Root / InputRow / TextBox / TriggerButton / Popup / CalendarPanel / PanelRoot / Header / PrevButton / HeaderText / NextButton / TodayButton / ClearButton / WeekdayRow / DayGrid / Shortcuts（详见 

`Av.DatePicker.md`

 §6.1）；

 16 个伪类：

`:pointerover / :pressed / :focus-within / :disabled / :readonly / :error / :empty / :has-value / :today / :clearable / :show-today / :is-open / :mode-date / :mode-week / :mode-month / :mode-year`

。 

焦点链

：TextBox ↔ TriggerButton，Popup 打开时焦点切到 CalendarPanel；ESC 关闭 Popup 但保留 SelectedDate。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedDate` | `DateTime?` | get; set |  |
| `DisplayMonth` | `DateTime` | get; set |  |
| `DisplayMode` | `DatePickerMode` | get; set |  |
| `Format` | `string` | get; set |  |
| `MinDate` | `DateTime?` | get; set |  |
| `MaxDate` | `DateTime?` | get; set |  |
| `DisabledDates` | `IList<DateTime>` | get; set |  |
| `Shortcuts` | `IList<object>` | get; set |  |
| `FirstDayOfWeek` | `FirstDayOfWeek` | get; set |  |
| `ShowToday` | `bool` | get; set |  |
| `Placeholder` | `string` | get; set |  |
| `IsClearable` | `bool` | get; set |  |
| `IsDropDownOpen` | `bool` | get; set |  |
| `Size` | `TextBoxSize` | get; set |  |
| `Variant` | `TextBoxVariant` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `TodayHighlightBrush` | `IBrush` | get; set |  |
| `IsToday` | `bool` | get |  |
| `IsAtMinDate` | `bool` | get |  |
| `IsAtMaxDate` | `bool` | get |  |
| `IsValid` | `bool` | get |  |
| `DisplayText` | `string` | get |  |
| `CommittedDate` | `DateTime?` | get |  |
| `EffectiveIsEnabled` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectedDateChanged` | `EventHandler<DateChangedEventArgs>` | AvDatePicker.SelectedDate 变更事件。 |
| `DateSelected` | `EventHandler<DateChangedEventArgs>` | 日期确认事件（粒度粗，仅 1 次；用于业务提交/数据持久化）。 |
| `MonthChanged` | `EventHandler<MonthChangedEventArgs>` | 月份变更事件。 |
| `DisplayModeChanged` | `EventHandler<DisplayModeChangedEventArgs>` | 视图模式变更事件。 |
| `DropDownOpened` | `EventHandler<RoutedEventArgs>` | 下拉打开事件。 |
| `DropDownClosed` | `EventHandler<RoutedEventArgs>` | 下拉关闭事件。 |
| `MinDateReached` | `EventHandler<RoutedEventArgs>` | 触达最小日期事件。 |
| `MaxDateReached` | `EventHandler<RoutedEventArgs>` | 触达最大日期事件。 |
| `ParseError` | `EventHandler<ParseErrorEventArgs>` | 解析错误事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `FormatDate(DateTime d, string format)` | `string` | 将 System.DateTime 格式化为字符串（使用 AvDatePicker.Format）。 |
| `TryParseDate(string text, DateTime?& value, string& errorMessage, Exception& exception)` | `bool` | 尝试解析文本为 System.DateTime，失败返回 `false` 并填充错误信息。 |
| `OpenDropDown()` | `void` | 编程式打开下拉面板（等价于点击触发按钮）。 |
| `CloseDropDown()` | `void` | 编程式关闭下拉面板。 |
| `TryApplyDisplayText(string text)` | `bool` | 解析 DisplayText 为 System.DateTime，写入 AvDatePicker.SelectedDate。失败时触发 AvDatePicker.ParseError。 |
| `ApplyShortcut(DatePickerShortcut shortcut)` | `void` | 通过 DatePickerShortcut 枚举选中日期（用于快捷栏）。 |

**依赖属性字段**（25 个，均与同名属性一一对应）：`SelectedDateProperty`、`DisplayMonthProperty`、`DisplayModeProperty`、`FormatProperty`、`MinDateProperty`、`MaxDateProperty`、`DisabledDatesProperty`、`ShortcutsProperty`、`FirstDayOfWeekProperty`、`ShowTodayProperty`、`PlaceholderProperty`、`IsClearableProperty`、`IsDropDownOpenProperty`、`SizeProperty`、`VariantProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`TodayHighlightBrushProperty`、`IsTodayProperty`、`IsAtMinDateProperty`、`IsAtMaxDateProperty`、`IsValidProperty`、`DisplayTextProperty`、`CommittedDateProperty`、`EffectiveIsEnabledProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectedDateChangedEvent` | `RoutedEvent<DateChangedEventArgs>` | AvDatePicker.SelectedDate 变化时立即触发（含受控同步），Direct 路由。 |
| `DateSelectedEvent` | `RoutedEvent<DateChangedEventArgs>` | 用户在面板中确认选择时触发（关闭面板或点"今天"快捷），Direct 路由。 |
| `MonthChangedEvent` | `RoutedEvent<MonthChangedEventArgs>` | AvDatePicker.DisplayMonth 变更时触发，Direct 路由。 |
| `DisplayModeChangedEvent` | `RoutedEvent<DisplayModeChangedEventArgs>` | AvDatePicker.DisplayMode 变更时触发，Direct 路由。 |
| `DropDownOpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层打开时触发，Direct 路由。 |
| `DropDownClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层关闭时触发，Direct 路由。 |
| `MinDateReachedEvent` | `RoutedEvent<RoutedEventArgs>` | AvDatePicker.SelectedDate 触达 AvDatePicker.MinDate 时触发，Direct 路由。 |
| `MaxDateReachedEvent` | `RoutedEvent<RoutedEventArgs>` | AvDatePicker.SelectedDate 触达 AvDatePicker.MaxDate 时触发，Direct 路由。 |
| `ParseErrorEvent` | `RoutedEvent<ParseErrorEventArgs>` | 文本解析失败时触发（v1.0 仅当外部代码设置 AvDatePicker.DisplayText 时），Direct 路由。 |
| `PART_Root` | `string` | 模板部件：根容器 Border。 |
| `PART_InputRow` | `string` | 模板部件：输入行 Grid（左 AvTextBox + 右 TriggerButton）。 |
| `PART_TextBox` | `string` | 模板部件：内部 AvTextBox。 |
| `PART_TriggerButton` | `string` | 模板部件：触发按钮。 |
| `PART_ClickOverlay` | `string` | 模板部件：点击覆盖层（用于触发弹出面板）。 |
| `PART_Popup` | `string` | 模板部件：弹出层 Popup。 |
| `PART_CalendarPanel` | `string` | 模板部件：日历面板（AvCalendarPanel 实例）。 |
| `PART_PanelRoot` | `string` | 模板部件：面板根 Border。 |
| `PART_Header` | `string` | 模板部件：标题行 Grid。 |
| `PART_PrevButton` | `string` | 模板部件：上个月/上一年 Button。 |
| `PART_HeaderText` | `string` | 模板部件：月份/年份文字 TextBlock。 |
| `PART_NextButton` | `string` | 模板部件：下个月/下一年 Button。 |
| `PART_TodayButton` | `string` | 模板部件："今天"按钮。 |
| `PART_ClearButton` | `string` | 模板部件："清空"按钮（与 AvTextBox 的 Clear 按钮区分）。 |
| `PART_WeekdayRow` | `string` | 模板部件：星期行 ItemsControl。 |
| `PART_DayGrid` | `string` | 模板部件：日期网格 ItemsControl。 |
| `PART_Shortcuts` | `string` | 模板部件：快捷栏 ItemsControl。 |


## `Av.DatePicker.Controls.AvDateRangePicker`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvDateRangePicker：Av UI 设计系统的日期范围选择控件。 

 组合实现：基于 

Avalonia.Controls.Primitives.TemplatedControl

，内部组合 

AvTextBox

 + 双 

AvCalendarPanel

 面板。

 支持选择日期范围、快捷选项、范围限制等功能。 

本类为 partial，详见 

`AvDateRangePicker.Properties.cs`

 / 

`.Events.cs`

 / 

`.Interaction.cs`

。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `StartDate` | `DateTime?` | get; set |  |
| `EndDate` | `DateTime?` | get; set |  |
| `Range` | `ValueTuple<DateTime, DateTime>?` | get; set | 便捷属性：范围元组 (Start, End)。 设置时会自动处理 Start < End 的交换。 |
| `Format` | `string` | get; set |  |
| `Separator` | `string` | get; set |  |
| `MinDate` | `DateTime?` | get; set |  |
| `MaxDate` | `DateTime?` | get; set |  |
| `MaxRangeDays` | `int?` | get; set |  |
| `DisabledDates` | `IList<DateTime>` | get; set |  |
| `FirstDayOfWeek` | `FirstDayOfWeek` | get; set |  |
| `ShowToday` | `bool` | get; set |  |
| `Shortcuts` | `IList<IDateRangeShortcutItem>` | get; set |  |
| `Placeholder` | `string` | get; set |  |
| `IsClearable` | `bool` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `IsDropDownOpen` | `bool` | get; set |  |
| `DisplayText` | `string` | get |  |
| `RangeDays` | `int?` | get | 选中范围的天数（含首尾）。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `RangeChanged` | `EventHandler<DateRangeChangedEventArgs>` | 范围变化事件。 |
| `StartDateChanged` | `EventHandler<DateChangedEventArgs>` | 起始日期变化事件。 |
| `EndDateChanged` | `EventHandler<DateChangedEventArgs>` | 结束日期变化事件。 |
| `DropDownOpened` | `EventHandler<RoutedEventArgs>` | 弹出层打开事件。 |
| `DropDownClosed` | `EventHandler<RoutedEventArgs>` | 弹出层关闭事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `OpenDropDown()` | `void` | 打开弹出层。 |
| `CloseDropDown()` | `void` | 关闭弹出层。 |
| `Clear()` | `void` | 清空选择。 |
| `ApplyShortcut(DateRangeShortcut shortcut)` | `void` | 应用快捷选项。 |

**依赖属性字段**（17 个，均与同名属性一一对应）：`StartDateProperty`、`EndDateProperty`、`FormatProperty`、`SeparatorProperty`、`MinDateProperty`、`MaxDateProperty`、`MaxRangeDaysProperty`、`DisabledDatesProperty`、`FirstDayOfWeekProperty`、`ShowTodayProperty`、`ShortcutsProperty`、`PlaceholderProperty`、`IsClearableProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`IsDropDownOpenProperty`、`DisplayTextProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `RangeChangedEvent` | `RoutedEvent<DateRangeChangedEventArgs>` | 范围变化事件。 |
| `StartDateChangedEvent` | `RoutedEvent<DateChangedEventArgs>` | 起始日期变化事件。 |
| `EndDateChangedEvent` | `RoutedEvent<DateChangedEventArgs>` | 结束日期变化事件。 |
| `DropDownOpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层打开事件。 |
| `DropDownClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层关闭事件。 |
| `PART_Root` | `string` | 根容器。 |
| `PART_TextBox` | `string` | 输入框。 |
| `PART_TriggerButton` | `string` | 触发按钮。 |
| `PART_Popup` | `string` | 弹出层。 |
| `PART_PanelRoot` | `string` | 面板根容器。 |
| `PART_LeftCalendar` | `string` | 左侧日历面板。 |
| `PART_RightCalendar` | `string` | 右侧日历面板。 |
| `PART_Shortcuts` | `string` | 快捷栏。 |


## `Av.DatePicker.Controls.AvDateTimePicker`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvDateTimePicker：Av UI 设计系统的日期时间选择控件。 

 组合实现（Task C3.2）：基于 

Avalonia.Controls.Primitives.TemplatedControl

，内部组合 

AvTextBox

 + 

AvCalendarPanel

 + 

AvTimePanel

。

 左侧日历 + 右侧时间面板，一次性选择日期+时间。

 核心属性：

AvDateTimePicker.SelectedDateTime

 / 

AvDateTimePicker.DateFormat

 / 

AvDateTimePicker.TimeFormat

 等； 日期相关属性代理到 

AvCalendarPanel

；时间相关属性代理到 

AvTimePanel

。 

本类为 partial，详见 

`AvDateTimePicker.Properties.cs`

 / 

`.Events.cs`

 / 

`.Interaction.cs`

。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedDateTime` | `DateTime?` | get; set |  |
| `DateFormat` | `string` | get; set |  |
| `TimeFormat` | `string` | get; set |  |
| `DisplayMonth` | `DateTime` | get; set |  |
| `DisplayMode` | `DatePickerMode` | get; set |  |
| `MinDate` | `DateTime?` | get; set |  |
| `MaxDate` | `DateTime?` | get; set |  |
| `DisabledDates` | `IList<DateTime>` | get; set |  |
| `FirstDayOfWeek` | `FirstDayOfWeek` | get; set |  |
| `ShowToday` | `bool` | get; set |  |
| `DateShortcuts` | `IList<object>` | get; set |  |
| `MinuteStep` | `int` | get; set |  |
| `SecondStep` | `int` | get; set |  |
| `Use12Hours` | `bool` | get; set |  |
| `MinTime` | `TimeSpan?` | get; set |  |
| `MaxTime` | `TimeSpan?` | get; set |  |
| `DisabledTimes` | `IList<TimeSpan>` | get; set |  |
| `TimeShortcuts` | `IList<object>` | get; set |  |
| `Placeholder` | `string` | get; set |  |
| `IsClearable` | `bool` | get; set |  |
| `Size` | `TextBoxSize` | get; set |  |
| `Variant` | `TextBoxVariant` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `IsDropDownOpen` | `bool` | get; set |  |
| `DisplayText` | `string` | get |  |
| `CommittedDateTime` | `DateTime?` | get |  |
| `EffectiveIsEnabled` | `bool` | get |  |
| `SelectedDate` | `DateTime?` | get | SelectedDateTime 的日期部分。 |
| `SelectedTime` | `TimeSpan?` | get | SelectedDateTime 的时间部分。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectedDateTimeChanged` | `EventHandler<DateTimeChangedEventArgs>` |  |
| `DateTimeSelected` | `EventHandler<DateTimeChangedEventArgs>` |  |
| `DropDownOpened` | `EventHandler<RoutedEventArgs>` |  |
| `DropDownClosed` | `EventHandler<RoutedEventArgs>` |  |
| `DatePartChanged` | `EventHandler<DateChangedEventArgs>` |  |
| `TimePartChanged` | `EventHandler<TimeChangedEventArgs>` |  |

| 方法 | 返回 | 说明 |
|---|---|---|
| `OpenDropDown()` | `void` | 打开弹出层。 |
| `CloseDropDown()` | `void` | 关闭弹出层。 |

**依赖属性字段**（28 个，均与同名属性一一对应）：`SelectedDateTimeProperty`、`DateFormatProperty`、`TimeFormatProperty`、`DisplayMonthProperty`、`DisplayModeProperty`、`MinDateProperty`、`MaxDateProperty`、`DisabledDatesProperty`、`FirstDayOfWeekProperty`、`ShowTodayProperty`、`DateShortcutsProperty`、`MinuteStepProperty`、`SecondStepProperty`、`Use12HoursProperty`、`MinTimeProperty`、`MaxTimeProperty`、`DisabledTimesProperty`、`TimeShortcutsProperty`、`PlaceholderProperty`、`IsClearableProperty`、`SizeProperty`、`VariantProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`IsDropDownOpenProperty`、`DisplayTextProperty`、`CommittedDateTimeProperty`、`EffectiveIsEnabledProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectedDateTimeChangedEvent` | `RoutedEvent<DateTimeChangedEventArgs>` | SelectedDateTime 变更时立即触发。 |
| `DateTimeSelectedEvent` | `RoutedEvent<DateTimeChangedEventArgs>` | 用户确认选择时触发（关闭面板或点快捷）。 |
| `DropDownOpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层打开时触发。 |
| `DropDownClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层关闭时触发。 |
| `DatePartChangedEvent` | `RoutedEvent<DateChangedEventArgs>` | 日期部分变更时触发。 |
| `TimePartChangedEvent` | `RoutedEvent<TimeChangedEventArgs>` | 时间部分变更时触发。 |
| `PART_RootGrid` | `string` | 根容器。 |
| `PART_TextBox` | `string` | 输入框。 |
| `PART_TriggerButton` | `string` | 触发按钮。 |
| `PART_Popup` | `string` | 弹出层。 |
| `PART_CalendarPanel` | `string` | 日历面板。 |
| `PART_TimePanel` | `string` | 时间面板。 |
| `PART_ClearButton` | `string` | 清空按钮。 |
| `PART_Shortcuts` | `string` | 快捷栏。 |


## `Av.DatePicker.Controls.AvTimePanel`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvTimePanel：AvTimePicker 的核心子控件（Task C2.2），提供三列滚动选择器（时/分/秒）。 

 骨架实现：继承 

Avalonia.Controls.Primitives.TemplatedControl

。接收 

AvTimePanel.SelectedTime

； 支持滚轮滚动 + 键盘导航；可选 12 小时制（AM/PM 第四列）。 

 本类为 partial，详见： 

`AvTimePanel.Properties.cs` — 属性声明

`AvTimePanel.Events.cs` — 路由事件

`AvTimePanel.Interaction.cs` — 键盘/模板交互

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedTime` | `TimeSpan?` | get; set |  |
| `Format` | `string` | get; set |  |
| `MinuteStep` | `int` | get; set |  |
| `SecondStep` | `int` | get; set |  |
| `Use12Hours` | `bool` | get; set |  |
| `MinTime` | `TimeSpan?` | get; set |  |
| `MaxTime` | `TimeSpan?` | get; set |  |
| `DisabledTimes` | `IList<TimeSpan>` | get; set |  |
| `Shortcuts` | `IList<object>` | get; set |  |
| `HourItems` | `IReadOnlyList<TimeItem>` | get |  |
| `MinuteItems` | `IReadOnlyList<TimeItem>` | get |  |
| `SecondItems` | `IReadOnlyList<TimeItem>` | get |  |
| `AmPmItems` | `IReadOnlyList<TimeItem>` | get |  |
| `ShowSeconds` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectedTimeChanged` | `EventHandler<TimeChangedEventArgs>` | SelectedTime 变更事件。 |
| `TimeSelected` | `EventHandler<TimeChangedEventArgs>` | 用户确认选择事件。 |
| `MinTimeReached` | `EventHandler<RoutedEventArgs>` | 触达最小时间事件。 |
| `MaxTimeReached` | `EventHandler<RoutedEventArgs>` | 触达最大时间事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `SelectHour(int hour)` | `void` | 选择小时。 |
| `SelectMinute(int minute)` | `void` | 选择分钟。 |
| `SelectSecond(int second)` | `void` | 选择秒。 |
| `SelectAmPm(bool isPm)` | `void` | 选择 AM/PM。 |
| `ApplyShortcut(TimePickerShortcut shortcut)` | `void` | 应用快捷项。 |

**依赖属性字段**（14 个，均与同名属性一一对应）：`SelectedTimeProperty`、`FormatProperty`、`MinuteStepProperty`、`SecondStepProperty`、`Use12HoursProperty`、`MinTimeProperty`、`MaxTimeProperty`、`DisabledTimesProperty`、`ShortcutsProperty`、`HourItemsProperty`、`MinuteItemsProperty`、`SecondItemsProperty`、`AmPmItemsProperty`、`ShowSecondsProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectedTimeChangedEvent` | `RoutedEvent<TimeChangedEventArgs>` | SelectedTime 变更时触发（值变化立即触发）。 |
| `TimeSelectedEvent` | `RoutedEvent<TimeChangedEventArgs>` | 用户在面板中确认选择时触发（关闭面板或点快捷）。 |
| `MinTimeReachedEvent` | `RoutedEvent<RoutedEventArgs>` | SelectedTime 触达 MinTime 时触发。 |
| `MaxTimeReachedEvent` | `RoutedEvent<RoutedEventArgs>` | SelectedTime 触达 MaxTime 时触发。 |


## `Av.DatePicker.Controls.AvTimePanel.TimePanelPart`

> 类 · 静态类

模板部件常量。

| 字段 | 类型 | 说明 |
|---|---|---|
| `HourScroller` | `string` | 小时列的滚动宿主部件名，模板中应为 `ScrollViewer`（默认模板 `VerticalScrollBarVisibility=Hidden`）。 代码用 `NameScope.Find<ScrollViewer>` 解析（找不到得到 `null`，不抛异常）并订阅其 `ScrollChanged`/`PointerReleased`/`PointerWheelChanged`(Tunnel)， 同时用 `Offset = 选中项序号 × 32` 把选中项滚到可视区正中（可视区固定 224px = 7 项 × 32px，首尾各有 96px 占位）。 缺失后果：该列既不能自动居中，也失去滚轮与"滚动停止后确认选中"能力（不报错，静默降级）。 |
| `MinuteScroller` | `string` | 分钟列的滚动宿主部件名，语义与 AvTimePanel.TimePanelPart.HourScroller 相同（订阅同样的三个事件、同样的居中公式），只是换到 `MinuteItems`。缺失即该列静默失去滚动交互。 |
| `SecondScroller` | `string` | 秒列的滚动宿主部件名，语义与 AvTimePanel.TimePanelPart.HourScroller 相同。默认模板把该列 `IsVisible="{TemplateBinding ShowSeconds}"`，秒列隐藏时通常一并隐藏在模板之外。 |
| `AmPmScroller` | `string` | AM/PM 列的滚动宿主部件名，语义与 AvTimePanel.TimePanelPart.HourScroller 相同。仅在 `Use12Hours=true` 时才需要（默认模板 `IsVisible="{TemplateBinding Use12Hours}"`）； 12 小时制下 `ScrollToSelected` 才会去滚它，非 12 小时制时解析到 `null` 也无影响。 |
| `HourList` | `string` | 小时列的项容器部件名，模板中应为 `ItemsControl`。 注意：数据来自模板绑定 `ItemsSource="{TemplateBinding HourItems}"`，代码只在 `OnApplyTemplate` 里解析到字段、之后**从未读取**， 因此它对功能没有作用（缺失不会报错也不会影响渲染）。保留它便于宿主模板/子类定位该列。 |
| `MinuteList` | `string` | 分钟列的项容器部件名，模板中应为 `ItemsControl`（数据靠 `{TemplateBinding MinuteItems}`）。与 AvTimePanel.TimePanelPart.HourList 一样，代码解析后未再读取，缺失不影响功能。 |
| `SecondList` | `string` | 秒列的项容器部件名，模板中应为 `ItemsControl`（数据靠 `{TemplateBinding SecondItems}`）。与 AvTimePanel.TimePanelPart.HourList 一样，代码解析后未再读取，缺失不影响功能。 |
| `AmPmList` | `string` | AM/PM 列的项容器部件名，模板中应为 `ItemsControl`（数据靠 `{TemplateBinding AmPmItems}`）。与 AvTimePanel.TimePanelPart.HourList 一样，代码解析后未再读取，缺失不影响功能。 |
| `ShortcutsPanel` | `string` | 快捷时间栏部件名。本常量在当前实现里是未使用的声明：`AvTimePanel` 既不解析它也不读取它； 各宿主控件（`AvTimePicker`/`AvDatePicker`/`AvDateTimePicker`/`AvDateRangePicker`）各自在自己的交互文件里用同名私有常量解析自己的 `PART_Shortcuts`。 保留它只为让时间面板的部件名集合保持完整。 |


## `Av.DatePicker.Controls.AvTimePicker`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

AvTimePicker：Av UI 设计系统的时间选择控件。 

 骨架实现（Task C2.3）：基于 

Avalonia.Controls.Primitives.TemplatedControl

（

不

继承自 

AvTextBox

， 采用组合模式 —— 内部 

`PART_TextBox`

 为 

AvTextBox

，

`PART_TimePanel`

 为 

AvTimePanel

）。

 12 个时间语义属性：

AvTimePicker.SelectedTime

 / 

AvTimePicker.Format

 / 

AvTimePicker.MinuteStep

 / 

AvTimePicker.SecondStep

 / 

AvTimePicker.Use12Hours

 / 

AvTimePicker.MinTime

 / 

AvTimePicker.MaxTime

 / 

AvTimePicker.DisabledTimes

 / 

AvTimePicker.Placeholder

 / 

AvTimePicker.IsClearable

 / 

AvTimePicker.IsDropDownOpen

 / 

AvTimePicker.Shortcuts

；

 7 个路由事件：

AvTimePicker.SelectedTimeChanged

 / 

AvTimePicker.TimeSelected

 / 

AvTimePicker.DropDownOpened

 / 

AvTimePicker.DropDownClosed

 / 

AvTimePicker.MinTimeReached

 / 

AvTimePicker.MaxTimeReached

 / 

AvTimePicker.ParseError

；

 7 个 PART：Root / TextBox / TriggerButton / Popup / TimePanel / ClearButton / Shortcuts （详见 

`Av.DatePicker.md`

 §6.1）；

 12 个伪类：

`:pointerover / :focus-within / :disabled / :readonly / :error / :empty / :has-value / :clearable / :is-open / :use-12-hours / :show-seconds / :size-* / :variant-*`

。 

焦点链

：TextBox ↔ TriggerButton，Popup 打开时焦点切到 TimePanel；ESC 关闭 Popup 但保留 SelectedTime。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SelectedTime` | `TimeSpan?` | get; set |  |
| `Format` | `string` | get; set |  |
| `MinuteStep` | `int` | get; set |  |
| `SecondStep` | `int` | get; set |  |
| `Use12Hours` | `bool` | get; set |  |
| `MinTime` | `TimeSpan?` | get; set |  |
| `MaxTime` | `TimeSpan?` | get; set |  |
| `DisabledTimes` | `IList<TimeSpan>` | get; set |  |
| `Shortcuts` | `IList<object>` | get; set |  |
| `Placeholder` | `string` | get; set |  |
| `IsClearable` | `bool` | get; set |  |
| `IsDropDownOpen` | `bool` | get; set |  |
| `Size` | `TextBoxSize` | get; set |  |
| `Variant` | `TextBoxVariant` | get; set |  |
| `HasError` | `bool` | get; set |  |
| `ErrorMessage` | `string` | get; set |  |
| `IsAtMinTime` | `bool` | get |  |
| `IsAtMaxTime` | `bool` | get |  |
| `IsValid` | `bool` | get |  |
| `DisplayText` | `string` | get |  |
| `CommittedTime` | `TimeSpan?` | get |  |
| `EffectiveIsEnabled` | `bool` | get |  |

| 事件 | 类型 | 说明 |
|---|---|---|
| `SelectedTimeChanged` | `EventHandler<TimeChangedEventArgs>` | AvTimePicker.SelectedTime 变更事件。 |
| `TimeSelected` | `EventHandler<TimeChangedEventArgs>` | 时间确认事件（粒度粗，仅 1 次；用于业务提交/数据持久化）。 |
| `DropDownOpened` | `EventHandler<RoutedEventArgs>` | 下拉打开事件。 |
| `DropDownClosed` | `EventHandler<RoutedEventArgs>` | 下拉关闭事件。 |
| `MinTimeReached` | `EventHandler<RoutedEventArgs>` | 触达最小时间事件。 |
| `MaxTimeReached` | `EventHandler<RoutedEventArgs>` | 触达最大时间事件。 |
| `ParseError` | `EventHandler<ParseErrorEventArgs>` | 解析错误事件。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `OpenDropDown()` | `void` | 编程式打开下拉面板（等价于点击触发按钮）。 |
| `CloseDropDown()` | `void` | 编程式关闭下拉面板。 |
| `TryApplyDisplayText(string text)` | `bool` | 尝试解析文本为 System.TimeSpan，写入 AvTimePicker.SelectedTime。失败时触发 AvTimePicker.ParseError。 |
| `ApplyShortcut(TimePickerShortcut shortcut)` | `void` | 通过 TimePickerShortcut 枚举选中时间（用于快捷栏）。 |

**依赖属性字段**（22 个，均与同名属性一一对应）：`SelectedTimeProperty`、`FormatProperty`、`MinuteStepProperty`、`SecondStepProperty`、`Use12HoursProperty`、`MinTimeProperty`、`MaxTimeProperty`、`DisabledTimesProperty`、`ShortcutsProperty`、`PlaceholderProperty`、`IsClearableProperty`、`IsDropDownOpenProperty`、`SizeProperty`、`VariantProperty`、`HasErrorProperty`、`ErrorMessageProperty`、`IsAtMinTimeProperty`、`IsAtMaxTimeProperty`、`IsValidProperty`、`DisplayTextProperty`、`CommittedTimeProperty`、`EffectiveIsEnabledProperty`

| 字段 | 类型 | 说明 |
|---|---|---|
| `SelectedTimeChangedEvent` | `RoutedEvent<TimeChangedEventArgs>` | AvTimePicker.SelectedTime 变化时立即触发（含受控同步），Direct 路由。 |
| `TimeSelectedEvent` | `RoutedEvent<TimeChangedEventArgs>` | 用户在面板中确认选择时触发（关闭面板或点快捷），Direct 路由。 |
| `DropDownOpenedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层打开时触发，Direct 路由。 |
| `DropDownClosedEvent` | `RoutedEvent<RoutedEventArgs>` | 弹出层关闭时触发，Direct 路由。 |
| `MinTimeReachedEvent` | `RoutedEvent<RoutedEventArgs>` | AvTimePicker.SelectedTime 触达 AvTimePicker.MinTime 时触发，Direct 路由。 |
| `MaxTimeReachedEvent` | `RoutedEvent<RoutedEventArgs>` | AvTimePicker.SelectedTime 触达 AvTimePicker.MaxTime 时触发，Direct 路由。 |
| `ParseErrorEvent` | `RoutedEvent<ParseErrorEventArgs>` | 文本解析失败时触发，Direct 路由。 |
| `PART_Root` | `string` | 模板部件：根容器 Border。 |
| `PART_TextBox` | `string` | 模板部件：内部 AvTextBox。 |
| `PART_TriggerButton` | `string` | 模板部件：触发按钮。 |
| `PART_ClickOverlay` | `string` | 模板部件：点击覆盖层（用于触发弹出面板）。 |
| `PART_Popup` | `string` | 模板部件：弹出层 Popup。 |
| `PART_TimePanel` | `string` | 模板部件：时间面板（AvTimePanel 实例）。 |
| `PART_ClearButton` | `string` | 模板部件："清空"按钮。 |
| `PART_Shortcuts` | `string` | 模板部件：快捷栏 ItemsControl。 |


## `Av.DatePicker.Controls.CalendarDayButton`

> 类 · 继承自 `Avalonia.Controls.Button`

日历面板中的日期单元格按钮，支持动态伪类设置。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsSelected` | `bool` | get; set | 是否为选中状态。 |
| `IsToday` | `bool` | get; set | 是否为今天。 |
| `IsCurrentMonth` | `bool` | get; set | 是否为当月日期。 |
| `IsDateDisabled` | `bool` | get; set | 该日期是否禁用。 |
| `CellType` | `string` | get; set | 单元格类型（如 day、week、month-year），默认 `day`。 |
| `IsInRange` | `bool` | get; set | 是否位于选定范围内。 |
| `IsRangeStart` | `bool` | get; set | 是否为范围起始。 |
| `IsRangeEnd` | `bool` | get; set | 是否为范围结束。 |
| `Date` | `DateTime?` | get; set | 关联的日期。 |

**依赖属性字段**（9 个，均与同名属性一一对应）：`IsSelectedProperty`、`IsTodayProperty`、`IsCurrentMonthProperty`、`IsDateDisabledProperty`、`CellTypeProperty`、`IsInRangeProperty`、`IsRangeStartProperty`、`IsRangeEndProperty`、`DateProperty`


## `Av.DatePicker.Controls.DayCell`

> 类

AvCalendarPanel 内部 DayCell 数据模型。 

每个单元格表示 6×7 网格（42 单元格）中的一个项目，根据 

AvCalendarPanel.DisplayMode

 渲染为日 / 周 / 月 / 年。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Date` | `DateTime` | get; set | 单元格对应日期（始终为该日 00:00:00）；Month/Year 模式下为该月 1 号 / 该年 1 月 1 日。 |
| `DisplayText` | `string` | get; set | 显示文本（"5" / "1 月" / "2026"）。 |
| `SecondaryText` | `string` | get; set | 次要显示文本（仅 Week 模式使用，如 "7月第1周 · 第28周"）。 |
| `IsCurrentMonth` | `bool` | get; set | 是否属于 AvCalendarPanel.DisplayMonth 所在的月份（仅 Date/Week 模式有意义）。 |
| `IsToday` | `bool` | get; set | 是否属于"今日"。 |
| `IsSelected` | `bool` | get; set | 是否被选中（`AvCalendarPanel.SelectedDate == Date`）。 |
| `IsDisabled` | `bool` | get; set | 是否被禁用（`MinDate/MaxDate/DisabledDates/IsSundayDisabled` 任意命中）。 |
| `IsWeekend` | `bool` | get; set | 是否为周末（仅 `IsWeekendHighlighted` 启用时为 true）。 |
| `Kind` | `DayCellKind` | get; set | 单元格类型（决定模板内 ContentTemplate 选择）。 |
| `IsInRange` | `bool` | get; set | 是否在已确认的范围内（RangeStartDate ≤ Date ≤ RangeEndDate）。 |
| `IsPreviewRange` | `bool` | get; set | 是否在预览范围内（选择过程中，鼠标悬停预览）。 |
| `IsRangeStart` | `bool` | get; set | 是否为范围的起始日期。 |
| `IsRangeEnd` | `bool` | get; set | 是否为范围的结束日期。 |
| `IsPreviewStart` | `bool` | get; set | 是否为预览范围的起始日期。 |
| `IsPreviewEnd` | `bool` | get; set | 是否为预览范围的结束日期。 |


## `Av.DatePicker.Controls.DayCellGenerator`

> 类 · 静态类

6×7 网格 DayCell 生成器（Task C1.2 核心算法）。 

伪代码（详见 

`Av.DatePicker.md`

 §13 算法）：


```
            switch (displayMode) {
              case Date:
                // 1. 取 DisplayMonth 第一天 weekday → 计算网格起点（前推 N 天到 FirstDayOfWeek）
                // 2. 生成 42 个连续日期（startDate .. startDate+41）
                // 3. 每个日期：IsCurrentMonth = (date.Month == displayMonth.Month)
                // 4. IsToday = (date == DateTime.Today)
                // 5. IsSelected = (date == SelectedDate)
                // 6. IsDisabled = (date < MinDate || date > MaxDate || DisabledDates.Contains(date) || (IsSundayDisabled && date 是周日))
                // 7. IsWeekend = (date 是周六/日) && IsWeekendHighlighted
              case Week:
                // 同 Date 但每行 7 个合成一个"周行"（v1.0 简化为 42 个日单元格 + WeekNumbers + IsCurrentMonth 沿用）—— 视图切换由 DisplayMode 驱动
              case Month:
                // 1. 取 DisplayMonth 所在年（DisplayMonth.Year）的 12 个月份
                // 2. 每格: Date = new DateTime(year, month, 1); DisplayText = $"{month} 月"
                // 3. IsToday = (Today.Year == year && Today.Month == month)
                // 4. IsSelected = (SelectedDate.Year == year && SelectedDate.Month == month)
                // 5. IsCurrentMonth = (date.Year == DisplayMonth.Year && date.Month == DisplayMonth.Month)
              case Year:
                // 1. 取 DisplayMonth.Year 所在 decade（floor to 10）
                // 2. 生成 12 个连续年份（decadeStart .. decadeStart+11）
                // 3. 每格: Date = new DateTime(year, 1, 1); DisplayText = year.ToString()
                // 4. IsToday = (Today.Year == year)
                // 5. IsSelected = (SelectedDate.Year == year)
                // 6. IsCurrentMonth = (year == DisplayMonth.Year)
            }
            
```

| 方法 | 返回 | 说明 |
|---|---|---|
| `Generate(DateTime displayMonth, DatePickerMode displayMode, DateTime? selectedDate, DateTime? minDate, DateTime? maxDate, IList<DateTime> disabledDates, bool isSundayDisabled, bool isWeekendHighlighted, FirstDayOfWeek firstDayOfWeek, DateTime? rangeStartDate, DateTime? rangeEndDate, DateTime? hoverDate)` | `IList<DayCell>` | 根据显示参数生成 6×7 网格（42 单元格）。 |


## `Av.DatePicker.Controls.DayCellKind`

> 枚举

DayCell 类型（决定 ContentTemplate + 点击行为）。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Day` | 0 | 日期单元格（DisplayMode=Date）。 |
| `Month` | 1 | 月份单元格（DisplayMode=Month）。 |
| `Year` | 2 | 年份单元格（DisplayMode=Year）。 |
| `Week` | 3 | 周单元格（DisplayMode=Week）。 |


## `Av.DatePicker.Controls.TimeItem`

> 类

AvTimePanel 内部时间项数据模型。 

每项表示时/分/秒/AM-PM 列表中的一个可选项。

实现 

System.ComponentModel.INotifyPropertyChanged

 以支持属性直接更新，避免替换对象导致的渲染问题。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Value` | `int` | get; set | 项值（小时 0-23 / 分钟 0-59 / 秒 0-59；AM/PM 列为 0 或 1）。 |
| `DisplayText` | `string` | get; set | 显示文本（"00" / "01" / ... / "23" 或 "AM" / "PM"）。 |
| `IsSelected` | `bool` | get; set | 是否被选中。 |
| `IsDisabled` | `bool` | get; set | 是否被禁用（超出 MinTime/MaxTime 或命中 DisabledTimes）。 |
| `Kind` | `TimeItemKind` | get; set | 项类型。 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `PropertyChanged` | `PropertyChangedEventHandler` |  |


## `Av.DatePicker.Controls.TimeItemButton`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

时间项按钮控件：用于 AvTimePanel 内部的时/分/秒/AM-PM 列表项。 

提供 IsSelected 属性和对应的伪类支持，以及禁用状态。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsSelected` | `bool` | get; set | 是否被选中。 |
| `IsItemDisabled` | `bool` | get; set | 是否禁用。 |
| `DisplayText` | `string` | get; set | 显示文本。 |
| `ItemValue` | `int` | get; set | 项值（小时/分钟/秒）。 |
| `ItemKind` | `TimeItemKind` | get; set | 项类型。 |

**依赖属性字段**（5 个，均与同名属性一一对应）：`IsSelectedProperty`、`IsItemDisabledProperty`、`DisplayTextProperty`、`ItemValueProperty`、`ItemKindProperty`


## `Av.DatePicker.Controls.TimeItemKind`

> 枚举

TimeItem 类型枚举。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Hour` | 0 | 小时项。 |
| `Minute` | 1 | 分钟项。 |
| `Second` | 2 | 秒项。 |
| `AmPm` | 3 | AM/PM 项。 |


## `Av.DatePicker.Enums.CalendarView`

> 枚举

日历视图层级（Flags 位运算枚举）。 

详见 

`Av.DatePicker.md`

 §3.3。在 v1.0 仅作为类型标识（

AvCalendarPanel

 内部子控件判断），不作为 

AvDatePicker

 可设置属性。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `None` | 0 | 无视图。 |
| `Days` | 1 | 日视图（DisplayMode=Date/Week）。 |
| `Months` | 2 | 月视图（DisplayMode=Month）。 |
| `Years` | 4 | 年视图（DisplayMode=Year）。 |
| `Decade` | 8 | 年代视图（10 年一档，v1.1 计划）。 |


## `Av.DatePicker.Enums.DatePickerMode`

> 枚举

AvDatePicker / AvCalendarPanel 视图模式。 

详见 

`Av.DatePicker.md`

 §3.1。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Date` | 0 | 日网格（7 列 × 6 行 = 42 单元格，默认）。 |
| `Week` | 1 | 周网格（7 列 × 6 行，行高放大；点击行选中整周）。 |
| `Month` | 2 | 月份网格（3 列 × 4 行 = 12 月份）。 |
| `Year` | 3 | 年份网格（3 列 × 4 行 = 12 年）。 |


## `Av.DatePicker.Enums.DatePickerShortcut`

> 枚举

预置快捷入口（与 `Av.DatePicker.md` §3.4 对齐）。 

v1.0 决策：

DatePickerShortcut.Last7Days

/

DatePickerShortcut.Last30Days

 是单日选择（=今日），不等同于"7 天范围"。真正的"7 天范围"由 AvDateRangePicker（Task C4）支持。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Today` | 0 | System.DateTime.Today。 |
| `Yesterday` | 1 | 今日 -1 天。 |
| `ThisWeek` | 2 | 本周一（按 FirstDayOfWeek 推断）。 |
| `LastWeek` | 3 | 上周一。 |
| `ThisMonth` | 4 | 本月 1 号。 |
| `LastMonth` | 5 | 上月 1 号。 |
| `Last7Days` | 6 | v1.0 简化为今日。 |
| `Last30Days` | 7 | v1.0 简化为今日。 |
| `Custom` | 8 | 通过 IDatePickerShortcutItem 自定义。 |


## `Av.DatePicker.Enums.DateRangeShortcut`

> 枚举

日期范围快捷选项类型。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Today` | 0 | 今天 |
| `Yesterday` | 1 | 昨天 |
| `ThisWeek` | 2 | 本周（周一~今天） |
| `LastWeek` | 3 | 上周（上周一~上周日） |
| `ThisMonth` | 4 | 本月（本月1日~今天） |
| `LastMonth` | 5 | 上月（上月1日~上月最后一天） |
| `Last7Days` | 6 | 近7天（今天往前7天） |
| `Last30Days` | 7 | 近30天（今天往前30天） |
| `Custom` | 8 | 自定义 |


## `Av.DatePicker.Enums.FirstDayOfWeek`

> 枚举

AvCalendarPanel 的周首日设置。 

详见 

`Av.DatePicker.md`

 §3.2。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Auto` | 0 | 根据 System.Globalization.CultureInfo.CurrentCulture.System.Globalization.DateTimeFormatInfo.FirstDayOfWeek 自动推断（默认，推荐）。 |
| `Sunday` | 1 | 周日（美式日历）。 |
| `Monday` | 2 | 周一（欧式/中式日历）。 |
| `Saturday` | 3 | 周六（中东部分国家）。 |


## `Av.DatePicker.Enums.TimeChangeSource`

> 枚举

时间变更来源。 

用于 

TimeChangedEventArgs.ChangeSource

 标识变更触发源。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Unknown` | 0 | 未知来源（代码设置、绑定更新）。 |
| `UserClick` | 1 | 鼠标点击时间项。 |
| `Scroll` | 2 | 滚轮滚动选择。 |
| `Keyboard` | 3 | 键盘上下键 + Enter。 |
| `Shortcut` | 4 | 快捷栏（现在/整点/...）。 |
| `ClearButton` | 5 | "清空"按钮。 |
| `MinReached` | 6 | 触达 MinTime 触界。 |
| `MaxReached` | 7 | 触达 MaxTime 触界。 |
| `ParseError` | 8 | 解析失败（保持原值）。 |


## `Av.DatePicker.Enums.TimePickerShortcut`

> 枚举

预置时间快捷选项。 

用于 

AvTimePanel

 和 

AvTimePicker

 底部快捷栏。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Now` | 0 | 当前时间（现在）。 |
| `NextHour` | 1 | 下一个整点（如 14:30 → 15:00）。 |
| `PrevHour` | 2 | 上一个整点（如 14:30 → 14:00）。 |
| `Morning9` | 3 | 上午 9 点（09:00:00）。 |
| `Afternoon2` | 4 | 下午 2 点（14:00:00）。 |
| `EndOfDay` | 5 | 一天结束（23:59:59）。 |
| `Midnight` | 6 | 零点（00:00:00）。 |
| `Noon` | 7 | 中午 12 点（12:00:00）。 |


## `Av.DatePicker.Events.DateChangeSource`

> 枚举

日期变更来源（用于 DateChangedEventArgs.ChangeSource）。 

详见 

`Av.DatePicker.md`

 §4.1。

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Unknown` | 0 | 代码或绑定设置。 |
| `UserClick` | 1 | 鼠标点击日历单元格。 |
| `Keyboard` | 2 | 键盘方向键 + Enter。 |
| `Shortcut` | 3 | 快捷栏（今天/昨天/...）。 |
| `TodayButton` | 4 | "今天"按钮。 |
| `ClearButton` | 5 | "清空"按钮。 |
| `MinReached` | 6 | 触达 MinDate 触界。 |
| `MaxReached` | 7 | 触达 MaxDate 触界。 |
| `ParserError` | 8 | 解析失败（NewDate = OldDate）。 |


## `Av.DatePicker.Events.DateChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

日期变更事件参数（AvCalendarPanel.DateSelected / AvDatePicker.SelectedDateChanged / AvDatePicker.DateSelected）。 

详见 

`Av.DatePicker.md`

 §4.1。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldDate` | `DateTime?` | get | 变更前的日期。 |
| `NewDate` | `DateTime?` | get | 变更后的日期。 |
| `IsUserInitiated` | `bool` | get | true: 用户触发（点击/键盘）；false: 代码或绑定触发。 |
| `ChangeSource` | `DateChangeSource` | get | 变更来源枚举。 |


## `Av.DatePicker.Events.DateRangeChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

日期范围变化事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldStartDate` | `DateTime?` | get | 旧起始日期。 |
| `NewStartDate` | `DateTime?` | get | 新起始日期。 |
| `OldEndDate` | `DateTime?` | get | 旧结束日期。 |
| `NewEndDate` | `DateTime?` | get | 新结束日期。 |


## `Av.DatePicker.Events.DateTimeChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

DateTimeChanged 事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldDateTime` | `DateTime?` | get | 变更前的日期时间。 |
| `NewDateTime` | `DateTime?` | get | 变更后的日期时间。 |


## `Av.DatePicker.Events.DisplayModeChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

视图模式变更事件参数（AvCalendarPanel.DisplayModeChanged / AvDatePicker.DisplayModeChanged）。 

详见 

`Av.DatePicker.md`

 §4.1。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldMode` | `DatePickerMode` | get | 变更前 DisplayMode。 |
| `NewMode` | `DatePickerMode` | get | 变更后 DisplayMode。 |


## `Av.DatePicker.Events.MonthChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

月份变更事件参数（AvCalendarPanel.MonthChanged / AvDatePicker.MonthChanged）。 

详见 

`Av.DatePicker.md`

 §4.1。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldMonth` | `DateTime` | get | 变更前 DisplayMonth。 |
| `NewMonth` | `DateTime` | get | 变更后 DisplayMonth。 |
| `MonthDelta` | `int` | get | 增减的月份数（正=前进，负=后退）。 |


## `Av.DatePicker.Events.ParseErrorEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

文本解析失败事件参数（AvDatePicker.ParseError）。 

详见 

`Av.DatePicker.md`

 §4.1。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `InputText` | `string` | get | 待解析的文本。 |
| `Format` | `string` | get | 解析失败的 `Format`。 |
| `ErrorMessage` | `string` | get | 错误描述。 |
| `Exception` | `Exception` | get | 原始异常。 |


## `Av.DatePicker.Events.TimeChangedEventArgs`

> 类 · 继承自 `Avalonia.Interactivity.RoutedEventArgs`

时间变更事件参数。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldTime` | `TimeSpan?` | get | 变更前的时间。 |
| `NewTime` | `TimeSpan?` | get | 变更后的时间。 |
| `IsUserInitiated` | `bool` | get | 是否由用户触发（true: 用户操作; false: 代码或绑定）。 |
| `ChangeSource` | `TimeChangeSource` | get | 变更来源。 |


## `Av.DatePicker.Models.BuiltInTimeShortcut`

> 类

内置时间快捷项实现。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Kind` | `TimePickerShortcut` | get | 快捷类型。 |
| `Label` | `string` | get |  |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ComputeTime(TimeSpan? currentTime)` | `TimeSpan` |  |


## `Av.DatePicker.Models.IDatePickerShortcutItem`

> 接口

快捷入口契约（用于 DatePickerShortcut.Custom 与替代默认列表）。 

详见 

`Av.DatePicker.md`

 §12.2。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Label` | `string` | get | 显示文本（支持 i18n 资源 key；如 "Av.I18N.DatePicker.Shortcut.Today"）。 |
| `Date` | `DateTime` | get | 点击后要选中的日期。 |
| `IsEnabled` | `bool` | get | 是否可点击（false 时按钮 IsEnabled=false）。 |


## `Av.DatePicker.Models.IDateRangeShortcutItem`

> 接口

日期范围快捷选项接口。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Label` | `string` | get | 显示文本。 |
| `Shortcut` | `DateRangeShortcut` | get | 快捷类型。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetRange()` | `ValueTuple<DateTime, DateTime>?` | 获取范围值。返回 null 表示需要用户自定义选择。 |


## `Av.DatePicker.Models.ITimePickerShortcutItem`

> 接口

时间快捷项接口，用于自定义快捷选项。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Label` | `string` | get | 显示文本。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ComputeTime(TimeSpan? currentTime)` | `TimeSpan` | 计算目标时间。 |


