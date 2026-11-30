# Av.DateTimePicker 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-19
> **状态**: 规划中（Task C3.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase C · 组件 C3 · Task C3.1 ~ C3.3
> **参考蓝本**: [Av.DatePicker.md](./Av.DatePicker.md) / [Av.TimePicker.md](./Av.TimePicker.md)

> **本文档与 Av.DatePicker.md 和 Av.TimePicker.md 高度同步**。`AvDateTimePicker` 是一个**组合控件**，在单个 Popup 内显示左侧日历面板（`AvCalendarPanel`）+ 右侧时间面板（`AvTimePanel`），一次性选择日期+时间。所有未在本文档显式扩展的属性（`Placeholder` / `IsClearable` / `Size` / `Variant` / `IsEnabled` / `HasError` / `ErrorMessage` 等）**完全复用** DatePicker 和 TimePicker 的定义。

---

## 目录

1. [概述](#1-概述)
2. [属性列表](#2-属性列表)
3. [枚举类型](#3-枚举类型)
4. [路由事件](#4-路由事件)
5. [主题资源令牌](#5-主题资源令牌)
6. [模板结构](#6-模板结构)
7. [伪类映射](#7-伪类映射)
8. [键盘交互](#8-键盘交互)
9. [焦点链](#9-焦点链)
10. [主题 token](#10-主题-token)
11. [Size / Variant](#11-size--variant)
12. [IsClearable / Shortcuts](#12-isclearable--shortcuts)
13. [国际化](#13-国际化)
14. [无障碍（Accessibility）](#14-无障碍accessibility)
15. [与 FormItem 集成契约](#15-与-formitem-集成契约)
16. [单元测试矩阵](#16-单元测试矩阵)
17. [Demo 11 区规划](#17-demo-11-区规划)
18. [迁移指南](#18-迁移指南)
19. [常见问题](#19-常见问题)
20. [版本历史](#20-版本历史)

---

## 1. 概述

`AvDateTimePicker` 是 Av UI 设计系统的**日期时间选择**组件，一次性选择日期+时间。UI 由"输入框 + 触发按钮 + 弹出式组合面板"三部分组成，面板内左侧为日历（`AvCalendarPanel`）、右侧为时间选择器（`AvTimePanel`）。命名空间为 `Av.DatePicker.Controls`，程序集为 `Av.DatePicker`（与 DatePicker/TimePicker 共享）。

### 核心能力

- **日期时间值**：`SelectedDateTime`（`DateTime?`，受控/非受控均支持）
- **格式**：`DateFormat` / `TimeFormat` 分别控制日期和时间显示格式
- **日期范围**：`MinDate` / `MaxDate` 限制可选日期范围
- **时间范围**：`MinTime` / `MaxTime` 限制可选时间范围
- **禁用日期/时间**：`DisabledDates` / `DisabledTimes` 提供不可选项集合
- **步长**：`MinuteStep` / `SecondStep` 控制分钟/秒选择步进
- **12/24 小时制**：`Use12Hours` 切换时间显示模式
- **周首日**：`FirstDayOfWeek`（Auto / Sunday / Monday / Saturday）
- **多视图**：`DisplayMode` 支持 Date / Week / Month / Year 四种日期选择粒度
- **清空**：`IsClearable` 显示"清空"按钮
- **快捷选择**：`DateShortcuts` / `TimeShortcuts` 提供预置快捷入口
- **触发方式**：点击输入框右侧触发按钮弹出 Popup
- **FormItem 集成**：`SelectedDateTime` 触发 `FormItem.Validate()`
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用

### 视觉概览

```
┌─────────────────────────────────────────────────┬──────┐
│ 2026-07-19 14:30              📅    ×           │ ▼    │   ← AvTextBox 区域 (PART_TextBox)
│                                                 │      │   ← 触发按钮 (PART_TriggerButton)
└─────────────────────────────────────────────────┴──────┘
        ↑ 点击触发按钮 → 打开 Popup
        ↓
   ┌─ Popup（PART_Popup）───────────────────────────────────────────────┐
   │ ┌─────────────────────────────┬───────────────────────────────┐   │
   │ │ AvCalendarPanel（左侧）      │ AvTimePanel（右侧）            │   │
   │ │ ┌─────────────────────────┐ │ ┌───────────────────────────┐ │   │
   │ │ │ ‹  2026 年 7 月  ›      │ │ │  时    分    秒    AM/PM  │ │   │
   │ │ │ 日 一 二 三 四 五 六     │ │ │  12    00    00     AM    │ │   │
   │ │ │ 28 29 30  1  2  3  4    │ │ │  13    15    15     PM    │ │   │
   │ │ │  5  6 [19] 8  9 10 11   │ │ │ [14]  [30]  [45]          │ │   │
   │ │ │ 12 13 14 15 16 17 18    │ │ │  15    45    60           │ │   │
   │ │ │ ...                     │ │ │  16     0     0           │ │   │
   │ │ └─────────────────────────┘ │ └───────────────────────────┘ │   │
   │ └─────────────────────────────┴───────────────────────────────┘   │
   │ ─────────────────────────────────────────────────────────────────  │
   │ 快捷:  [现在]  [今天9点]  [明天上午10点]                            │   ← 快捷栏 (PART_Shortcuts)
   └────────────────────────────────────────────────────────────────────┘
```

### 继承关系

`AvDateTimePicker` 以**组合（Composition）** 模式持有 `AvTextBox` + `AvCalendarPanel` + `AvTimePanel`。

```csharp
public class AvDateTimePicker : TemplatedControl
{
    private AvTextBox? _textBox;           // 组合持有
    private AvCalendarPanel? _calendarPanel; // 日历面板
    private AvTimePanel? _timePanel;       // 时间面板
    private Popup? _popup;                 // 弹出层
    // ...
}
```

---

## 2. 属性列表

### 2.1 日期时间核心属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `SelectedDateTime` | `DateTime?` | `null` | 当前选中日期时间，受控属性，双向绑定 |
| `DateFormat` | `string` | `"yyyy-MM-dd"` | 日期显示格式 |
| `TimeFormat` | `string` | `"HH:mm"` | 时间显示格式 |
| `DisplayMonth` | `DateTime` | `DateTime.Today` | 日历面板显示月 |
| `DisplayMode` | `DatePickerMode` | `Date` | 日历视图模式：Date / Week / Month / Year |

### 2.2 日期相关属性（代理到 AvCalendarPanel）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `MinDate` | `DateTime?` | `null` | 最小可选日期 |
| `MaxDate` | `DateTime?` | `null` | 最大可选日期 |
| `DisabledDates` | `IList<DateTime>?` | `null` | 禁用日期集合 |
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | 周首日 |
| `ShowToday` | `bool` | `true` | 是否显示"今天"按钮 |
| `DateShortcuts` | `IList<DatePickerShortcut>?` | `null` | 日期快捷选项 |

### 2.3 时间相关属性（代理到 AvTimePanel）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `MinTime` | `TimeSpan?` | `null` | 最小可选时间 |
| `MaxTime` | `TimeSpan?` | `null` | 最大可选时间 |
| `DisabledTimes` | `IList<TimeSpan>?` | `null` | 禁用时间集合 |
| `MinuteStep` | `int` | `1` | 分钟步长 |
| `SecondStep` | `int` | `1` | 秒步长 |
| `Use12Hours` | `bool` | `false` | 是否使用 12 小时制 |
| `TimeShortcuts` | `IList<TimePickerShortcut>?` | `null` | 时间快捷选项 |

### 2.4 视觉属性（代理到 AvTextBox）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Placeholder` | `string?` | `null` | 空值占位提示 |
| `IsClearable` | `bool` | `false` | 是否显示清空按钮 |
| `Size` | `TextBoxSize` | `MD` | 尺寸变体 |
| `Variant` | `TextBoxVariant` | `Outline` | 视觉样式变体 |
| `HasError` | `bool` | `false` | 错误态开关 |
| `ErrorMessage` | `string?` | `null` | 错误提示信息 |

### 2.5 Popup 属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `IsDropDownOpen` | `bool` | `false` | 弹出层是否打开 |

### 2.6 只读派生属性

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `DisplayText` | `string` | 格式化后的日期时间字符串 |
| `SelectedDate` | `DateTime?` | SelectedDateTime 的日期部分 |
| `SelectedTime` | `TimeSpan?` | SelectedDateTime 的时间部分 |
| `IsValid` | `bool` | 值是否有效（在范围内且未被禁用） |

---

## 3. 枚举类型

DateTimePicker **复用** DatePicker 和 TimePicker 的枚举：

| 枚举 | 来源 | 说明 |
|------|------|------|
| `DatePickerMode` | DatePicker | Date / Week / Month / Year |
| `FirstDayOfWeek` | DatePicker | Auto / Sunday / Monday / Saturday |
| `DatePickerShortcut` | DatePicker | Today / Yesterday / ThisWeek / ... |
| `TimePickerShortcut` | TimePicker | Now / NextHour / Morning9 / ... |
| `TextBoxSize` | TextBox | XS / SM / MD / LG |
| `TextBoxVariant` | TextBox | Outline / Filled / Underline |

---

## 4. 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectedDateTimeChanged` | Direct | `DateTimeChangedEventArgs` | 值变更时立即触发 |
| `DateTimeSelected` | Direct | `DateTimeChangedEventArgs` | 用户确认选择时触发 |
| `DropDownOpened` | Direct | `RoutedEventArgs` | 弹出层打开时触发 |
| `DropDownClosed` | Direct | `RoutedEventArgs` | 弹出层关闭时触发 |
| `DatePartChanged` | Direct | `DateChangedEventArgs` | 日期部分变更时触发 |
| `TimePartChanged` | Direct | `TimeChangedEventArgs` | 时间部分变更时触发 |

---

## 5. 主题资源令牌

DateTimePicker 复用 DatePicker 和 TimePicker 的主题令牌，不新增独立令牌：

- 整体外观：`Av.Brush.DatePicker.*`
- 日历面板：`Av.Brush.DatePicker.Panel.*`
- 时间面板：`Av.Brush.TimePicker.Panel.*`
- 触发按钮：`Av.Brush.DatePicker.Trigger.*`

---

## 6. 模板结构

```csharp
public static class DateTimePickerPart
{
    public const string RootGrid = "PART_RootGrid";
    public const string TextBox = "PART_TextBox";
    public const string TriggerButton = "PART_TriggerButton";
    public const string Popup = "PART_Popup";
    public const string CalendarPanel = "PART_CalendarPanel";
    public const string TimePanel = "PART_TimePanel";
    public const string ClearButton = "PART_ClearButton";
    public const string Shortcuts = "PART_Shortcuts";
}
```

### 模板结构图

```xml
<ControlTemplate x:Key="AvDateTimePickerTemplate" TargetType="AvDateTimePicker">
  <Border x:Name="PART_RootGrid">
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*" />
        <ColumnDefinition Width="Auto" />
      </Grid.ColumnDefinitions>

      <local:AvTextBox x:Name="PART_TextBox" Grid.Column="0" IsReadOnly="True" />
      <Button x:Name="PART_TriggerButton" Grid.Column="1" />

      <Popup x:Name="PART_Popup" IsOpen="{TemplateBinding IsDropDownOpen}">
        <Grid ColumnDefinitions="Auto,Auto">
          <!-- 左侧日历面板 -->
          <local:AvCalendarPanel x:Name="PART_CalendarPanel" Grid.Column="0" />
          <!-- 右侧时间面板 -->
          <local:AvTimePanel x:Name="PART_TimePanel" Grid.Column="1" />
        </Grid>
      </Popup>
    </Grid>
  </Border>
</ControlTemplate>
```

---

## 7. 伪类映射

| 伪类名 | 触发条件 |
|--------|----------|
| `:pointerover` | 鼠标悬停 |
| `:focus-within` | 内部任一控件获得焦点 |
| `:disabled` | `IsEnabled=false` |
| `:has-value` | `SelectedDateTime != null` |
| `:has-error` | `HasError=true` |
| `:is-open` | `IsDropDownOpen=true` |
| `:use-12-hours` | `Use12Hours=true` |
| `:show-seconds` | TimeFormat 包含 `ss` |
| `:size-xs` / `:size-sm` / `:size-md` / `:size-lg` | Size 属性映射 |
| `:variant-outline` / `:variant-filled` / `:variant-underline` | Variant 属性映射 |

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Enter` / `Space` | 打开弹出层 |
| `Esc` | 关闭弹出层（保留原值） |
| `Tab` | 在日历面板和时间面板之间切换焦点 |
| `Shift+Tab` | 反向切换焦点 |
| 日历面板内 `↑↓←→` | 移动日期选择 |
| 时间面板内 `↑↓` | 移动时间选择 |
| `Enter`（面板内） | 确认选择并关闭弹出层 |

---

## 9. 焦点链

1. `AvDateTimePicker` 本身（TabStop=true）
2. 点击后打开 Popup，焦点自动移至日历面板
3. `Tab` 切换：日历面板 → 时间面板 → 快捷栏
4. `Esc` 或点击外部关闭弹出层，焦点返回 `AvDateTimePicker`

---

## 10. 主题 token

DateTimePicker 通过 `DatePickerRule` 和 `TimePickerRule` 接入主题系统，无需独立规则。

---

## 11. Size / Variant

完全复用 `AvTextBox` 的尺寸和样式定义。

---

## 12. IsClearable / Shortcuts

### IsClearable

当 `IsClearable=true` 时：
- 输入框右侧显示清空按钮（`×`）
- 点击清空按钮 → `SelectedDateTime=null`

### Shortcuts

DateTimePicker 支持日期+时间组合快捷选项：

```xml
<AvDateTimePicker DateShortcuts="Today, Tomorrow"
                  TimeShortcuts="Now, Morning9" />
```

组合快捷示例（内置）：
- "现在" → 当前日期 + 当前时间
- "今天 9 点" → 今天 + 09:00
- "明天上午 10 点" → 明天 + 10:00

---

## 13. 国际化

复用 DatePicker 和 TimePicker 的本地化资源。

---

## 14. 无障碍（Accessibility）

- **键盘可达**：所有操作可通过键盘完成
- **焦点指示**：清晰的焦点环
- **高对比度**：支持 Windows 高对比度模式
- **屏幕阅读器**：支持 UIA / AutomationProperties

---

## 15. 与 FormItem 集成契约

```xml
<AvFormItem Label="会议时间" Required="True">
  <AvDateTimePicker SelectedDateTime="{Binding MeetingTime, Mode=TwoWay}" />
</AvFormItem>
```

- `Required` 校验失败时，`HasError=true`
- 错误信息通过 `ErrorMessage` 显示

---

## 16. 单元测试矩阵

| 测试场景 | 测试方法 |
|----------|----------|
| 属性默认值 | `SelectedDateTime_defaultIsNull` |
| 双向绑定 | `SelectedDateTime_twoWayBinding` |
| 格式化 | `Format_displaysCorrectly` |
| 日期选择 | `DateSelection_updatesDateTime` |
| 时间选择 | `TimeSelection_updatesDateTime` |
| 范围限制 | `MinMax_clampsValue` |
| 禁用项 | `DisabledItems_notSelectable` |
| 键盘操作 | `Keyboard_navigation_works` |
| 快捷选择 | `Shortcut_setsCorrectValue` |

---

## 17. Demo 11 区规划

1. **基础用法**：默认设置，选择日期+时间
2. **格式化**：DateFormat / TimeFormat 自定义
3. **12/24 小时制**：Use12Hours 切换
4. **步长设置**：MinuteStep=15
5. **日期范围**：MinDate / MaxDate
6. **时间范围**：MinTime / MaxTime
7. **禁用日期/时间**：DisabledDates / DisabledTimes
8. **多视图模式**：DisplayMode 切换
9. **快捷选择**：组合快捷入口
10. **错误态**：HasError / ErrorMessage
11. **FormItem 集成**：校验联动

---

## 18. 迁移指南

### 从 Avalonia CalendarDatePicker 迁移

```xml
<!-- 旧代码 -->
<CalendarDatePicker SelectedDate="{Binding Date}" />

<!-- 新代码 -->
<AvDateTimePicker SelectedDateTime="{Binding DateTime}" />
```

主要差异：
- `SelectedDate` → `SelectedDateTime`（`DateTime?`）
- 新增时间选择能力
- 新增 `MinuteStep` / `Use12Hours` 等时间属性
- 新增 `DateShortcuts` / `TimeShortcuts` 快捷功能

---

## 19. 常见问题

### Q: 如何只选择日期，不选择时间？

设置 `TimeFormat=""` 或使用 `AvDatePicker` 代替。

### Q: 如何设置默认日期时间？

```xml
<AvDateTimePicker SelectedDateTime="2026-07-19 14:30" />
```

### Q: 如何限制工作时间选择？

```xml
<AvDateTimePicker MinTime="09:00" MaxTime="18:00"
                  MinuteStep="30" />
```

---

## 20. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-19 | 初始版本，支持日期+时间一体化选择 |

---

## 附录：与 DatePicker / TimePicker 对比

| 特性 | AvDatePicker | AvTimePicker | AvDateTimePicker |
|------|--------------|--------------|------------------|
| 值类型 | `DateTime?` | `TimeSpan?` | `DateTime?` |
| 选择粒度 | 日期 | 时间 | 日期+时间 |
| 面板数量 | 1（日历） | 1（时间） | 2（日历+时间） |
| Popup 宽度 | 中等 | 较窄 | 较宽 |
| 快捷选项 | 日期相关 | 时间相关 | 组合快捷 |