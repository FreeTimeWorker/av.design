# Av.DatePicker 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-06
> **状态**: 规划中（Task C1.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase C · 组件 C1 · Task C1.1 ~ C1.4
> **参考蓝本**: [Av.TextBox.md](./Av.TextBox.md) / [Av.NumberInput.md](./Av.NumberInput.md) / [Av.Switch.md](./Av.Switch.md) / [Av.Select.md](./Av.Select.md)

> **本文档与 Av.TextBox.md 高度同步**。`AvDatePicker` 在 `AvTextBox` 基础上扩展**日期语义**（`SelectedDate` / `Format` / `MinDate` / `MaxDate` / `DisabledDates` / `ShowToday` / `FirstDayOfWeek` / `Shortcuts`）、**多视图模式**（`DisplayMode = Date / Week / Month / Year`）、**弹出式日历面板**（`AvCalendarPanel`）。所有未在本文档显式扩展的属性（`Placeholder` / `IsReadOnly` / `IsClearable` / `Size` / `Variant` / `IsEnabled` / `HasError` / `ErrorMessage` / `Background` / `Foreground` / `BorderBrush` / `BorderThickness` / `CornerRadius` / `Padding`）**完全复用** `Av.TextBox.md` 的定义。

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
13. [AvCalendarPanel 面板控件](#13-avcalendarpanel-面板控件)
14. [国际化](#14-国际化)
15. [无障碍（Accessibility）](#15-无障碍accessibility)
16. [与 FormItem 集成契约](#16-与-formitem-集成契约)
17. [与 AvSelect 集成](#17-与-avselect-集成)
18. [单元测试矩阵](#18-单元测试矩阵)
19. [Demo 11 区规划](#19-demo-11-区规划)
20. [迁移指南](#20-迁移指南)
21. [常见问题](#21-常见问题)
22. [版本历史](#22-版本历史)
23. [Demo 索引（5 场景 C1.4）](#23-demo-索引5-场景-c14)

---

## 1. 概述

`AvDatePicker` 是 Av UI 设计系统的**日期选择**组件，提供在 `MinDate` ~ `MaxDate` 范围内选择**单日 / 周 / 月 / 年**的能力，UI 由"输入框 + 触发按钮 + 弹出式 `AvCalendarPanel` 面板"三部分组成。命名空间为 `Av.DatePicker.Controls`，程序集为 `Av.DatePicker`（独立程序集，**不**与 `AvTextBox` 共用）。

> **Why 独立程序集**：DatePicker 涉及 4 个枚举（`DatePickerMode` / `FirstDayOfWeek` / `CalendarView` / `DatePickerShortcut`）+ 9+ 路由事件 + `AvCalendarPanel` 子控件 + 弹出式面板 + 国际化文件，代码量显著大于 `AvNumberInput`；拆为独立程序集便于按需引用、避免污染 `AvTextBox` 用户。

### 核心能力

- **日期值**：`SelectedDate`（`DateTime?`，受控/非受控均支持）
- **格式**：`Format` 控制显示文本（默认 `yyyy-MM-dd`）
- **范围**：`MinDate` / `MaxDate` 限制可选范围（`null` 表示不限制）
- **禁用日期**：`DisabledDates` 提供不可选日期集合（用于节假日、已订满等场景）
- **周首日**：`FirstDayOfWeek`（`Auto` / `Sunday` / `Monday` / `Saturday`）
- **今日快捷**：`ShowToday` 控制是否显示"今天"按钮 + "今天"高亮
- **多视图**：`DisplayMode` 支持 `Date` / `Week` / `Month` / `Year` 四种选择粒度
- **面板标题**：`DisplayMonth` 暴露当前面板显示月（受控）
- **清空**：`IsClearable` 显示"清空"按钮
- **快捷选择**：`Shortcuts` 提供预置快捷入口（"今天" / "昨天" / "本周一" / "上周" / "本月" / "上月" / "近 7 天" / "近 30 天" / 自定义）
- **触发方式**：点击输入框右侧 `PART_TriggerButton` 弹出 Popup，也可通过 `IsDropDownOpen=true` 代码触发
- **FormItem 集成**：`SelectedDate` 触发 `FormItem.Validate()`；`HasError` / `ErrorMessage` 双向驱动
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用
- **国际化**：内置 `zh-CN` / `en-US` 两套本地化文件（月份/星期/按钮文字），可通过 `Av.I18N` 扩展

### 视觉概览

```
┌─────────────────────────────────────┬──────┐
│ 2026-07-06            📅    ×       │ ▼    │   ← AvTextBox 区域 (PART_TextBox)
│                                     │      │   ← 触发按钮 (PART_TriggerButton)
└─────────────────────────────────────┴──────┘
        ↑ 点击触发按钮或输入框 → 打开 Popup
        ↓
   ┌─ Popup（PART_Popup，IsLightDismissOnPress=False）────┐
   │ ┌─ AvCalendarPanel ──────────────────────────────┐  │
   │ │  ‹  2026 年 7 月  ›                  今天 [×]  │  │  ← 标题行 (PART_Header)
   │ │ ─────────────────────────────────────────────  │  │
   │ │  日   一   二   三   四   五   六              │  │  ← 星期行 (FirstDayOfWeek 决定起点)
   │ │ 28  29  30   1   2   3   4                    │  │
   │ │  5   6  [7]   8   9  10  11    ← 今日 = [7]  │  │  ← 日期网格 (PART_DayGrid)
   │ │ 12  13  14  15  16  17  18                    │  │
   │ │ 19  20  21  22  23  24  25                    │  │
   │ │ 26  27  28  29  30  31   1                    │  │
   │ │ ─────────────────────────────────────────────  │  │
   │ │ 快捷:  [今天]  [昨天]  [本周]  [上周]         │  │  ← 快捷栏 (PART_Shortcuts)
   │ └────────────────────────────────────────────────┘  │
   └────────────────────────────────────────────────────┘
```

> **多视图模式视觉**：
> - `DisplayMode=Date`：显示日网格（默认）
> - `DisplayMode=Week`：显示周网格（每行 1 周，行高点击选中整周）
> - `DisplayMode=Month`：显示月份网格（12 个月份名，行=4 / 列=3）
> - `DisplayMode=Year`：显示年份网格（12 个年份，行=4 / 列=3，跨年代滚动）

### 继承关系

`AvDatePicker` **不**继承自 `AvTextBox`（避免暴露 19 个文本输入属性导致 API 膨胀），而是以**组合（Composition）** 模式持有 `AvTextBox` 实例作为输入展示区（`PART_TextBox`）。

```csharp
public class AvDatePicker : TemplatedControl
{
    private AvTextBox? _textBox;        // 组合持有，非继承
    private AvCalendarPanel? _panel;    // 日历面板（Task C1.2）
    private Popup? _popup;              // 弹出层
    // ...
}
```

> **Why 组合优于继承**：与 `AvNumberInput` 同理 —— `AvTextBox` 持续演进（未来可能新增 `IconLeft` / `IconRight` 等属性），继承会让 `AvDatePicker` 跟着膨胀且破坏语义边界。组合模式让 `AvTextBox` 始终是"输入框实现细节"，`AvDatePicker` 对外只暴露日期语义属性。
>
> **变更影响**：模板 `PART_TextBox` 即为内部 `AvTextBox` 实例，外部需要访问其属性时通过 `AvDatePicker.PART_TextBox`（受保护）拿到；常用属性如 `Placeholder` / `IsReadOnly` / `IsClearable` 已在 `AvDatePicker` 上代理暴露。

### 范围与关系

- `AvDatePicker` 与 `AvTimePicker`（C2）/`AvDateTimePicker`（C3）/`AvDateRangePicker`（C4）共享 `Av.DatePicker` 程序集
- `AvDatePicker` 内部 `AvTextBox` 实例强制 `IsReadOnly=true`（v1.0 禁止键盘直接编辑日期文本，必须通过面板选择；v1.1 计划支持键盘文本编辑）
- `AvDatePicker` 依赖 `Av.TextBox`（编译期）+ `Av.Theme` + `Av.Animation`
- `AvDatePicker` 暴露 `PART_CalendarPanel` 子控件，可单独作为 `AvCalendarPanel` 使用

---

## 2. 属性列表

`AvDatePicker` 自身定义 14 个日期语义相关属性 + 复用 `AvTextBox` 14+ 视觉属性。

### 2.1 日期语义属性（核心）

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `SelectedDate` | `DateTime?` | `null` | **新增** | 当前选中日期（UTC 0:00:00 标准化），受控属性，双向绑定 |
| `DisplayMonth` | `DateTime` | `DateTime.Today` | **新增** | 日历面板显示月（取年月部分），受控属性 |
| `DisplayMode` | `DatePickerMode` | `Date` | **新增** | 面板视图模式：Date / Week / Month / Year |
| `Format` | `string` | `"yyyy-MM-dd"` | **新增** | 显示/解析格式字符串（C# `DateTime.ToString` / `DateTime.ParseExact`） |
| `MinDate` | `DateTime?` | `null` | **新增** | 最小可选日期（包含），`null` 表示不设下界 |
| `MaxDate` | `DateTime?` | `null` | **新增** | 最大可选日期（包含），`null` 表示不设上界 |
| `DisabledDates` | `IList<DateTime>?` | `null` | **新增** | 不可选日期集合；用于节假日、已订满等场景 |
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | **新增** | 周首日：Auto / Sunday / Monday / Saturday |
| `ShowToday` | `bool` | `true` | **新增** | 是否显示"今天"按钮 + 今日单元格高亮 |
| `Placeholder` | `string?` | `null` | **新增** | 空值占位提示（代理至内部 `AvTextBox.Placeholder`） |
| `IsClearable` | `bool` | `false` | **新增** | 是否显示"清空"按钮（代理至内部 `AvTextBox.IsClearable`） |
| `IsDropDownOpen` | `bool` | `false` | **新增** | 弹出层是否打开（受控/非受控） |
| `Shortcuts` | `IList<DatePickerShortcut>?` | `null` | **新增** | 预置快捷入口集合 |
| `TodayHighlightBrush` | `IBrush?` | `null` | **新增** | "今日"高亮画刷（覆盖主题） |

> v1.0 范围属性统计：`AvDatePicker` 新增 14 个日期语义属性 + 复用 `AvTextBox` 14+ 视觉属性 = **28+** 公共属性。

### 2.2 复用 AvTextBox 属性

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `Size` | `TextBoxSize` | `MD` | **复用** | 尺寸变体（XS / SM / MD / LG），**复用** `Av.TextBox.Enums.TextBoxSize` |
| `Variant` | `TextBoxVariant` | `Outline` | **复用** | 视觉样式变体（Outline / Filled / Underline） |
| `IsReadOnly` | `bool` | `true` | **强制** | DatePicker 内嵌 AvTextBox 强制只读（避免键盘直接编辑日期文本） |
| `IsEnabled` | `bool` | `true` | 继承 | 是否可交互；`false` 触发 `:disabled` 伪类 |
| `HasError` | `bool` | `false` | 包装 | 错误态开关，触发 `:error` 伪类 + 同步至内部 `AvTextBox.HasError` |
| `ErrorMessage` | `string?` | `null` | 包装 | 错误提示信息，同步至内部 `AvTextBox.ErrorMessage` |
| `Background` | `IBrush?` | `Av.Brush.DatePicker.Background` | 继承 | 整体背景色 |
| `Foreground` | `IBrush?` | `Av.Brush.DatePicker.Foreground` | 继承 | 文本颜色 |
| `BorderBrush` | `IBrush?` | `Av.Brush.DatePicker.Border` | 继承 | 外边框色 |
| `BorderThickness` | `Thickness` | `1` | 继承 | 外边框粗细 |
| `CornerRadius` | `CornerRadius` | `Av.Corner.DatePicker (6)` | 继承 | 整体圆角 |
| `Padding` | `Thickness` | 随 `Size` 动态 | 继承 | 内边距（仅作用于 AvTextBox 区域） |
| `FlowDirection` | `FlowDirection` | `LeftToRight` | 继承 | RTL 模式下日历面板自动镜像 |

### 2.3 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `IsToday` | `bool` | `SelectedDate == DateTime.Today`（按 Date 部分比较）时为 `true` |
| `IsAtMinDate` | `bool` | `SelectedDate == MinDate`（且 MinDate 非 null）时为 `true` |
| `IsAtMaxDate` | `bool` | `SelectedDate == MaxDate`（且 MaxDate 非 null）时为 `true` |
| `IsValid` | `bool` | `SelectedDate == null` 或 `MinDate ≤ SelectedDate ≤ MaxDate` 且 `!DisabledDates.Contains(SelectedDate)` |
| `DisplayText` | `string` | 格式化后的字符串，由 `SelectedDate?.ToString(Format) ?? string.Empty` 计算 |
| `CommittedDate` | `DateTime?` | 上次"提交"的日期（失焦 / 关闭面板时更新），用于 `Esc` 还原 |
| `EffectiveIsEnabled` | `bool` | `IsEnabled && !IsReadOnly` |

### 2.4 新增属性详解

#### `SelectedDate`

| 维度 | 说明 |
|------|------|
| 类型 | `DateTime?` |
| 默认 | `null` |
| 受控 | 双向绑定（TwoWay） |
| 标准化 | setter 接受任何 `DateTime`，内部统一转为 UTC 0:00:00（避免时区/时分秒污染） |
| 约束 | 受 `MinDate` / `MaxDate` / `DisabledDates` 影响（约束失败的设置会被静默忽略并恢复原值） |
| 触发事件 | `SelectedDateChanged`（值变更时立即触发） |
| `null` 语义 | 表示"未选中"，面板打开时不预选任何日期 |

```csharp
// 受控写法
public DateTime? BirthDate { get; set; }
datePicker.SelectedDate = BirthDate;  // 同步
datePicker.SelectedDateChanged += (s, e) => BirthDate = e.NewDate;
```

#### `DisplayMonth`

| 维度 | 说明 |
|------|------|
| 类型 | `DateTime`（仅使用 Year + Month 部分） |
| 默认 | `DateTime.Today`（取年月） |
| 受控 | 双向绑定（TwoWay） |
| 行为 | 控制 `AvCalendarPanel` 标题行显示的月份 + 月份网格内容 |
| 自动跟随 | 若 `SelectedDate` 不为 null 且 `DisplayMonth` 未显式设置，默认跟随 `SelectedDate` 的年月 |
| 触发事件 | `MonthChanged`（年月变更时触发） |

#### `DisplayMode`

| 维度 | 说明 |
|------|------|
| 类型 | `DatePickerMode` 枚举 |
| 默认 | `Date` |
| 行为 | 决定 `AvCalendarPanel` 渲染哪种网格 + 点击行为 |
| `Date` | 日网格（7 列 × 6 行 = 42 单元格，含跨月日期） |
| `Week` | 周网格（7 列 × 6 行，行高放大；点击行选中整周） |
| `Month` | 月份网格（3 列 × 4 行 = 12 个月） |
| `Year` | 年份网格（3 列 × 4 行 = 12 年，跨年代滚动） |
| 切换效果 | 月↔年↔日 切换时面板播放 100ms 淡入淡出过渡 |

#### `Format`

| 维度 | 说明 |
|------|------|
| 类型 | `string` |
| 默认 | `"yyyy-MM-dd"`（ISO 8601） |
| 格式字符 | 支持 .NET `DateTime.ToString` 全部格式字符（`yyyy` / `MM` / `dd` / `HH` / `mm` / `ss` / `ddd` / `MMMM` 等） |
| 解析 | 解析时优先用 `DateTime.ParseExact(Format)`；失败回退到 `DateTime.Parse(DisplayText)` |
| 常用格式 | `yyyy-MM-dd` / `yyyy/MM/dd` / `dd/MM/yyyy` / `MM/dd/yyyy` / `yyyy 年 MM 月 dd 日` |
| 本地化 | 月份/星期名称受 `CultureInfo.CurrentCulture` 影响 |
| 校验 | 格式非法时 `DateTime.ParseExact` 抛 `FormatException`；`AvDatePicker` 捕获后触发 `ParseError` 事件 |

#### `MinDate` / `MaxDate`

| 维度 | 说明 |
|------|------|
| 类型 | `DateTime?` |
| 默认 | `null`（不限制） |
| 约束 | `MinDate > MaxDate` 时 `AvDatePicker` 抛 `ArgumentException`（在 setter 内校验） |
| 行为 | 小于 `MinDate` / 大于 `MaxDate` 的日期在日历网格中显示为不可选（半透明 + 不可点击） |
| 联动 | `SelectedDate` 落在范围外时自动夹紧到边界（`MinDate` / `MaxDate`） |
| 触发事件 | 触界时触发 `MinDateReached` / `MaxDateReached` 路由事件 |

#### `DisabledDates`

| 维度 | 说明 |
|------|------|
| 类型 | `IList<DateTime>?` |
| 默认 | `null`（不禁用任何日期） |
| 用途 | 节假日、已订满日期、用户已有预约的日期等 |
| 性能 | 内部用 `HashSet<DateTime>` 索引，O(1) 查询 |
| 行为 | 命中集合的日期在日历网格中显示为不可选 |
| 变更监听 | 实现 `INotifyCollectionChanged` 时自动响应集合变更（v1.0 仅支持 `ObservableCollection<DateTime>`） |
| 数量上限 | 建议 < 10000（超出后建议改用 `DisabledDateEvaluator` 函数，见 §22 后续增强） |

#### `Shortcuts`

| 维度 | 说明 |
|------|------|
| 类型 | `IList<DatePickerShortcut>?` |
| 默认 | `null`（不显示快捷栏） |
| 元素 | `DatePickerShortcut` 枚举值或自定义 `IDatePickerShortcutItem`（含 `Label` / `Date` / `IsEnabled`） |
| 内置 | `Today` / `Yesterday` / `ThisWeek`（本周一）/ `LastWeek`（上周一）/ `ThisMonth`（本月 1 号）/ `LastMonth`（上月 1 号）/ `Last7Days`（近 7 天 → 单日 = 今天）/ `Last30Days`（近 30 天 → 单日 = 今天） |
| 行为 | 点击快捷项 → 设置 `SelectedDate` → 关闭 Popup |
| 位置 | 渲染在日历面板底部（PART_Shortcuts） |

### 2.5 受控 vs 非受控

`AvDatePicker` 同时支持受控与非受控模式：

- **受控**：外部通过 `TwoWay` 绑定 `SelectedDate` / `DisplayMonth`；用户选择时**先**更新内部值，关闭面板时**才**写回绑定源（通过 `DateSelected` 事件）
- **非受控**：外部仅设初值；用户选择时直接修改

```xml
<!-- 受控：双向绑定 -->
<AvDatePicker SelectedDate="{Binding BirthDate, Mode=TwoWay}"
              DisplayMonth="{Binding DisplayMonth, Mode=TwoWay}" />

<!-- 非受控：仅初值 -->
<AvDatePicker SelectedDate="2026-07-06" />
```

---

## 3. 枚举类型

`AvDatePicker` **新增 4 个枚举** + **复用 2 个 AvTextBox 枚举**。

### 3.1 `DatePickerMode`（新增）

| 值 | 网格尺寸 | 点击行为 | 适用场景 |
|----|----------|----------|----------|
| `Date` | 7 列 × 6 行 = 42 单元格 | 点击单元格选中单日 | 通用日期选择（默认） |
| `Week` | 7 列 × 6 行，行高放大 | 点击行选中整周（周一首日） | 周报、排班 |
| `Month` | 3 列 × 4 行 = 12 月份 | 点击月份名选中整月（1 号） | 月度统计、月份筛选 |
| `Year` | 3 列 × 4 行 = 12 年 | 点击年份选中整年（1 月 1 日） | 年度报告、年度筛选 |

> **说明**：枚举定义于 `Av.DatePicker.Enums.DatePickerMode`，与 `AvNumberInput` 不同，**不**复用 `AvTextBox` 的任何枚举（语义独立）。

### 3.2 `FirstDayOfWeek`（新增）

| 值 | 周首日 | 备注 |
|----|--------|------|
| `Auto` | 根据 `CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek` 自动推断 | 默认值（推荐） |
| `Sunday` | 周日 | 美式日历 |
| `Monday` | 周一 | 欧式/中式日历 |
| `Saturday` | 周六 | 中东部分国家 |

> **行为差异**：`Auto` 模式下，当应用 `CurrentCulture` 切换时（如 `zh-CN` ↔ `en-US`），日历自动重新计算星期行起点。

### 3.3 `CalendarView`（新增）

> **注意**：`CalendarView` 在 v1.0 仅作为**类型标识**（用于 `AvCalendarPanel` 内部子控件），**不**作为 `AvDatePicker` 的可设置属性。v1.1 计划将 `DisplayMode` 拆为 `DisplayMode`（Date/Week）+ `CalendarView`（Month/Year 视图层级）。

```csharp
[Flags]
public enum CalendarView
{
    None    = 0,
    Days    = 1,   // 日视图（DisplayMode=Date/Week）
    Months  = 2,   // 月视图（DisplayMode=Month）
    Years   = 4,   // 年视图（DisplayMode=Year）
    Decade  = 8,   // 年代视图（10 年一档，v1.1）
}
```

### 3.4 `DatePickerShortcut`（新增）

| 值 | 计算方式 | 适用场景 |
|----|----------|----------|
| `Today` | `DateTime.Today` | 今日 |
| `Yesterday` | `DateTime.Today.AddDays(-1)` | 昨日 |
| `ThisWeek` | 本周一 | 本周（排班、周报） |
| `LastWeek` | 上周一 | 上周 |
| `ThisMonth` | 本月 1 号 | 本月（统计） |
| `LastMonth` | 上月 1 号 | 上月 |
| `Last7Days` | `DateTime.Today`（v1.0 简化为今日） | 近 7 天（v1.1 切换为 `AvDateRangePicker`） |
| `Last30Days` | `DateTime.Today`（v1.0 简化为今日） | 近 30 天（v1.1 切换为 `AvDateRangePicker`） |
| `Custom` | 通过 `IDatePickerShortcutItem` 自定义 | 业务自定义 |

> **v1.0 决策**：`Last7Days` / `Last30Days` 是**单日选择**（=今日），不等同于"7 天范围"。真正的"7 天范围"由 `AvDateRangePicker`（C4）支持。

### 3.5 复用的枚举

| 枚举 | 行为 | 备注 |
|------|------|------|
| `TextBoxSize` | 与 AvTextBox 完全一致 | 高度/字号/内边距随 Size 缩放 |
| `TextBoxVariant` | 与 AvTextBox 完全一致 | Outline / Filled / Underline |

### 3.6 不定义的枚举

下列候选枚举在 v1.0 **不定义**，避免枚举膨胀：

| 候选枚举 | 说明 | 替代方案 |
|----------|------|----------|
| `DatePickerSize` | 独立尺寸枚举 | **复用** `TextBoxSize` |
| `DatePickerVariant` | 独立样式枚举 | **复用** `TextBoxVariant` |
| `DatePickerWeekRule` | 第一周/最后一周规则 | 通过 `CultureInfo.CurrentCulture.DateTimeFormat.CalendarWeekRule` 自动推断 |
| `DatePickerErrorKind` | 错误类型枚举 | `ErrorMessage` 已携带语义信息，无需细分 |
| `DatePickerPlacement` | Popup 弹出位置（Top/Bottom/Auto） | v1.0 固定 `Bottom`（PlacementMode=BottomEdgeAlignedLeft）；v1.1 计划 |

> **Why 复用 TextBox 枚举**：与 `AvNumberInput` 同理 —— 减少 C1.3 代码量（无需定义 3 个尺寸/样式枚举类 + 测试），同时让用户在 `AvTextBox` / `AvNumberInput` / `AvDatePicker` 间切换时代码改动最小。

---

## 4. 路由事件

`AvDatePicker` 暴露 **9 个业务事件** + **复用 AvTextBox 3 个事件**，**全部使用 Direct 策略**并以 `new` 关键字避免与 `AvTextBox` 事件名冲突。

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `SelectedDateChanged` | Direct | `DateChangedEventArgs` | `SelectedDate` 变更时立即触发（含受控同步） |
| `DateSelected` | Direct | `DateChangedEventArgs` | 用户在面板中**确认**选择时触发（关闭面板或点"今天"快捷） |
| `MonthChanged` | Direct | `MonthChangedEventArgs` | `DisplayMonth` 变更时触发 |
| `DisplayModeChanged` | Direct | `DisplayModeChangedEventArgs` | `DisplayMode` 变更时触发 |
| `DropDownOpened` | Direct | `RoutedEventArgs` | 弹出层打开时触发 |
| `DropDownClosed` | Direct | `RoutedEventArgs` | 弹出层关闭时触发 |
| `MinDateReached` | Direct | `RoutedEventArgs` | `SelectedDate` 触达 `MinDate` 时触发 |
| `MaxDateReached` | Direct | `RoutedEventArgs` | `SelectedDate` 触达 `MaxDate` 时触发 |
| `ParseError` | Direct | `ParseErrorEventArgs` | 文本解析失败时触发（v1.0 仅当外部代码设置 `DisplayText` 时） |

> v1.0 路由事件数：`AvDatePicker` 新增 9 个 + 复用 `AvTextBox` 3 个（`TextChanged` / `TextCommitted` / `Cleared`）。

### 4.1 事件参数类

#### `DateChangedEventArgs`

```csharp
public class DateChangedEventArgs : RoutedEventArgs
{
    public DateTime? OldDate { get; }       // 变更前的日期
    public DateTime? NewDate { get; }       // 变更后的日期
    public bool IsUserInitiated { get; }    // true: 用户触发（点击/键盘）; false: 代码或绑定触发
    public DateChangeSource Source { get; } // 变更来源枚举
}

public enum DateChangeSource
{
    Unknown,            // 代码或绑定设置
    UserClick,          // 鼠标点击日历单元格
    Keyboard,           // 键盘方向键 + Enter
    Shortcut,           // 快捷栏（今天/昨天/...）
    TodayButton,        // "今天"按钮
    ClearButton,        // "清空"按钮
    MinReached,         // 触达 MinDate 触界
    MaxReached,         // 触达 MaxDate 触界
    ParserError,        // 解析失败时（NewDate = OldDate）
}
```

> **使用示例**：

```csharp
datePicker.DateSelected += (sender, e) =>
{
    if (e.IsUserInitiated)
    {
        Console.WriteLine($"用户从 {e.OldDate:yyyy-MM-dd} 改为 {e.NewDate:yyyy-MM-dd} (来源: {e.Source})");
    }
};
```

#### `MonthChangedEventArgs`

```csharp
public class MonthChangedEventArgs : RoutedEventArgs
{
    public DateTime OldMonth { get; }  // 变更前 DisplayMonth
    public DateTime NewMonth { get; }  // 变更后 DisplayMonth
    public int MonthDelta { get; }     // 增减的月份数（正=前进，负=后退）
}
```

#### `DisplayModeChangedEventArgs`

```csharp
public class DisplayModeChangedEventArgs : RoutedEventArgs
{
    public DatePickerMode OldMode { get; }  // 变更前 DisplayMode
    public DatePickerMode NewMode { get; }  // 变更后 DisplayMode
}
```

#### `ParseErrorEventArgs`

```csharp
public class ParseErrorEventArgs : RoutedEventArgs
{
    public string InputText { get; }       // 待解析的文本
    public string Format { get; }          // 解析失败的 Format
    public string ErrorMessage { get; }    // 错误描述
    public Exception Exception { get; }    // 原始异常
}
```

### 4.2 事件触发时机

| 触发动作 | `SelectedDateChanged` | `DateSelected` | `MonthChanged` | `DisplayModeChanged` |
|----------|------------------------|----------------|----------------|----------------------|
| 点击日历单元格 | ✅ (`Source=UserClick`) | ✅ | ❌ | ❌ |
| 点击"今天"按钮 | ✅ (`Source=TodayButton`) | ✅ | 若月份变化 ✅ | ❌ |
| 点击"清空"按钮 | ✅ (`Source=ClearButton`) | ✅ | ❌ | ❌ |
| 点击快捷栏 | ✅ (`Source=Shortcut`) | ✅ | 若月份变化 ✅ | ❌ |
| 按 `↑↓←→` 移动 + Enter | ✅ (`Source=Keyboard`) | ✅ | 若跨月 ✅ | ❌ |
| 点击标题 `‹` / `›` | ❌ | ❌ | ✅ | ❌ |
| 标题点击进入月份视图 | ❌ | ❌ | ❌ | ✅ |
| 标题点击进入年份视图 | ❌ | ❌ | ❌ | ✅ |
| 代码 `datePicker.SelectedDate = ...` | ✅ (`Source=Unknown`, `IsUserInitiated=false`) | ❌ | 若月份变化 ✅ | ❌ |
| `SelectedDate` 落出 `MinDate` 范围 | ✅ (`Source=MinReached`) | ❌ | ❌ | ❌ |
| 面板打开 | ❌ | ❌ | ❌ | ❌ |
| 面板关闭 | ❌ | ❌ | ❌ | ❌ |

> **`DateSelected` vs `SelectedDateChanged`**：
> - `SelectedDateChanged`：值变化时**立即**触发（粒度细，可能多次触发）
> - `DateSelected`：用户**确认**时触发（粒度粗，仅 1 次；用于业务提交/数据持久化）

### 4.3 事件冲突规避

`AvTextBox` 已暴露 `TextChanged` / `TextCommitted` 事件，`AvDatePicker` **转发**这两个事件（因为日期值变化必然导致 `DisplayText` 变化）：

- **`TextChanged`**：内部 `AvTextBox.Text` 变化时触发（与 `SelectedDateChanged` 同步）
- **`TextCommitted`**：内部 `AvTextBox` 失焦/Enter 提交时触发（与 `DateSelected` 同步）
- **`Cleared`**：清空按钮点击时触发（与 `DateSelected(Source=ClearButton)` 同步）

```csharp
// 反面案例：不要同时监听两套日期事件
datePicker.SelectedDateChanged += ...;    // ✅ 监听日期值变化
datePicker.DateSelected += ...;           // ✅ 监听用户确认
datePicker.TextChanged += ...;            // ⚠️ 同时监听会导致重复处理（TextChanged 会先于 SelectedDateChanged 触发）
```

---

## 5. 主题资源令牌

所有令牌通过 `DynamicResource` 引用，由 `Av.Theme` 系统的 `DatePickerRule` 注入。下表列出全部令牌，分为 5 大类：**画刷**、**尺寸**、**动画时长**、**圆角**、**国际化字符串**。

### 5.1 画刷令牌（Av.Brush.DatePicker.*）

| 资源 Key | 用途 |
|----------|------|
| **整体** | |
| `Av.Brush.DatePicker.Background` | 输入框背景色（默认 / Hover / Focus） |
| `Av.Brush.DatePicker.Background.Disabled` | 禁用态输入框背景色（实色灰面） |
| `Av.Brush.DatePicker.Border` | 外边框色 |
| `Av.Brush.DatePicker.Border.Focus` | 聚焦态边框色 |
| `Av.Brush.DatePicker.Border.Error` | 错误态边框色 |
| `Av.Brush.DatePicker.Border.Disabled` | 禁用态边框色 |
| `Av.Brush.DatePicker.Foreground` | 文本颜色 |
| `Av.Brush.DatePicker.Foreground.Disabled` | 禁用态文本颜色 |
| `Av.Brush.DatePicker.Placeholder` | 占位提示文本颜色（代理至 AvTextBox） |
| **触发按钮** | |
| `Av.Brush.DatePicker.Trigger.Icon.Default` | 触发按钮图标默认色（日历图标） |
| `Av.Brush.DatePicker.Trigger.Icon.Hover` | 触发按钮图标悬停色 |
| `Av.Brush.DatePicker.Trigger.Icon.Pressed` | 触发按钮图标按下色 |
| `Av.Brush.DatePicker.Trigger.Icon.Disabled` | 触发按钮图标禁用色 |
| `Av.Brush.DatePicker.Trigger.Background.Hover` | 触发按钮悬停背景 |
| `Av.Brush.DatePicker.Trigger.Background.Pressed` | 触发按钮按下背景 |
| **面板** | |
| `Av.Brush.DatePicker.Panel.Background` | 日历面板背景 |
| `Av.Brush.DatePicker.Panel.Border` | 日历面板边框 |
| `Av.Brush.DatePicker.Panel.Shadow` | 日历面板阴影色 |
| `Av.Brush.DatePicker.Panel.Header.Foreground` | 面板标题行文字色 |
| `Av.Brush.DatePicker.Panel.Header.Icon` | 面板标题行图标色（‹ ›） |
| `Av.Brush.DatePicker.Panel.Header.Icon.Hover` | 面板标题行图标悬停色 |
| `Av.Brush.DatePicker.Panel.Weekday.Foreground` | 星期行文字色 |
| `Av.Brush.DatePicker.Panel.Day.Foreground` | 日期单元格默认文字色 |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Muted` | 跨月日期文字色（半透明） |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Disabled` | 不可选日期文字色 |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Today` | 今日文字色 |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Selected` | 选中日文字色 |
| `Av.Brush.DatePicker.Panel.Day.Background.Hover` | 日期单元格悬停背景 |
| `Av.Brush.DatePicker.Panel.Day.Background.Selected` | 选中日背景 |
| `Av.Brush.DatePicker.Panel.Day.Background.Today` | 今日背景（圆环） |
| `Av.Brush.DatePicker.Panel.Day.Background.Disabled` | 不可选日期背景 |
| `Av.Brush.DatePicker.Panel.Shortcut.Foreground` | 快捷按钮文字色 |
| `Av.Brush.DatePicker.Panel.Shortcut.Foreground.Hover` | 快捷按钮悬停文字色 |
| `Av.Brush.DatePicker.Panel.Shortcut.Background.Hover` | 快捷按钮悬停背景 |
| `Av.Brush.DatePicker.Panel.Shortcut.Background.Pressed` | 快捷按钮按下背景 |
| `Av.Brush.DatePicker.Panel.Shortcut.Border` | 快捷按钮边框 |

> **画刷合计**：输入框 8 + 触发按钮 6 + 面板 23 = **37 个画刷令牌**。

### 5.2 尺寸令牌（Av.Double.DatePicker.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.DatePicker.TriggerButton.Width` | `34` | 触发按钮宽度（包含下拉箭头） |
| `Av.Double.DatePicker.Panel.Width` | `280` | 面板默认宽度（MD 尺寸） |
| `Av.Double.DatePicker.Panel.Height` | `320` | 面板默认高度（MD 尺寸） |
| `Av.Double.DatePicker.Panel.MinWidth` | `240` | 面板最小宽度（XS 尺寸） |
| `Av.Double.DatePicker.Panel.Header.Height` | `40` | 标题行高度 |
| `Av.Double.DatePicker.Panel.WeekdayRow.Height` | `28` | 星期行高度 |
| `Av.Double.DatePicker.Panel.DayCell.Width` | `36` | 日期单元格宽度 |
| `Av.Double.DatePicker.Panel.DayCell.Height` | `36` | 日期单元格高度 |
| `Av.Double.DatePicker.Panel.DayCell.Corner` | `18` | 日期单元格圆角（=半径，与 Cell 宽度同步，形成圆形） |
| `Av.Double.DatePicker.Panel.Shortcut.Height` | `40` | 快捷栏高度 |
| `Av.Double.DatePicker.Panel.Shortcut.PaddingX` | `12` | 快捷栏左右内边距 |
| `Av.Double.DatePicker.Panel.Shortcut.Spacing` | `8` | 快捷按钮间距 |
| `Av.Double.DatePicker.Panel.Shadow.Blur` | `16` | 面板阴影模糊半径 |
| `Av.Double.DatePicker.Panel.Shadow.OffsetY` | `4` | 面板阴影 Y 偏移 |
| `Av.Double.DatePicker.Panel.Shadow.Opacity` | `0.15` | 面板阴影透明度 |

> **Size 缩放规则**：`TriggerButton.Width` / `DayCell.Width` / `DayCell.Height` / `DayCell.Corner` 按 `Size` 分键（`XS` / `SM` / `MD` / `LG`），模板中通过 `Selector.Match` 切换。

### 5.3 动画时长令牌（Av.Duration.DatePicker.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.DatePicker.DropDown.Open` | `0:0:0.120` (120ms) | 弹出层打开淡入 |
| `Av.Duration.DatePicker.DropDown.Close` | `0:0:0.100` (100ms) | 弹出层关闭淡出 |
| `Av.Duration.DatePicker.Panel.Switch` | `0:0:0.100` (100ms) | 月↔年↔日 视图切换过渡 |
| `Av.Duration.DatePicker.Day.Hover` | `0:0:0.080` (80ms) | 日期单元格悬停过渡 |
| `Av.Duration.DatePicker.Shortcut.Press` | `0:0:0.060` (60ms) | 快捷按钮按下过渡 |
| `Av.Duration.DatePicker.Trigger.Hover` | `0:0:0.100` (100ms) | 触发按钮悬停过渡 |

### 5.4 圆角令牌（Av.Corner.DatePicker.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.DatePicker` | `6` | 输入框整体圆角 |
| `Av.Corner.DatePicker.Panel` | `8` | 日历面板圆角 |
| `Av.Corner.DatePicker.Shortcut` | `4` | 快捷按钮圆角 |

### 5.5 主题切换支持

所有画刷令牌使用 `DynamicResource` 引用，主题切换（`RequestedThemeVariant="Dark"`）后自动重新解析：

```xml
<ThemeManager.RequestedThemeVariant>Dark</ThemeManager.RequestedThemeVariant>
<avdp:AvDatePicker SelectedDate="2026-07-06" />
```

切换后：
- 输入框背景从浅灰变深灰
- 面板背景从白色变深石板色
- 跨月日期文字透明度保留 50%
- "今日"圆环颜色自动适配深色背景对比度
- **不需要** 重新创建 `AvDatePicker` 实例

### 5.6 DatePickerRule 注册（C1.4 主题实现）

C1.4 阶段 `Av.Theme` 增加 `DatePickerRule`，作为本组件全部 41+ 资源令牌的**唯一注入入口**，与 `AvNumberInput.NumberInputRule` 对齐。

#### 5.6.1 Rule 类职责

```csharp
// Av.Theme/Rules/DatePickerRule.cs（C1.4 新增）
public sealed class DatePickerRule : ThemeRuleBase
{
    public override string ComponentKey => "DatePicker";

    public override void Apply(LightDark<ThemePalette> palettes,
                               IReadOnlyList<ThemeTokenDescriptor> tokens)
    {
        // 1. 注册 Light/Dark 两套 SolidColorBrush 到 Application.Current.Resources
        //    键格式：Av.Brush.DatePicker.* / Av.Corner.DatePicker.* / Av.Double.DatePicker.*
        // 2. 由 ThemeBuilder.ApplyDescriptors(...) 在应用启动时调用一次
        // 3. 主题切换时由 ThemeBuilder.SwitchTo(...) 触发 Reload，DynamicResource 自动更新
    }
}
```

#### 5.6.2 令牌源（Av.Theme/Keys/DatePicker.Keys.toml）

> **Why 单独 toml 文件**：参照 `NumberInputRule` 模式（见 `Av.Theme/Keys/NumberInput.Keys.toml`），按组件拆分 toml 文件让 Av.Theme 的 `KeysTomlPreprocessor` 在 `#include` 时可独立解析、缓存、热更新；新增组件不会影响其他组件 toml 解析。

```toml
# Av.Theme/Keys/DatePicker.Keys.toml
#include "Av.Theme/keys.toml"  # 引入全局基础令牌（Primary/Neutral/Surface/Text 等）

[[tokens]]
name = "DatePicker"
scoped = true
states = [
  "Background",
  "Border","Border.Focus","Border.Error","Border.Disabled",
  "Foreground","Foreground.Disabled",
  "Placeholder"
]

[[tokens]]
name = "DatePicker.Trigger.Icon"
scoped = true
states = ["Default","Hover","Pressed","Disabled"]

[[tokens]]
name = "DatePicker.Trigger.Background"
scoped = true
states = ["Hover","Pressed"]

[[tokens]]
name = "DatePicker.Panel"
scoped = true
states = ["Background","Border","Shadow"]

# ... 其余 5 大类共 30+ 令牌分组
```

> **`#include` 指令**：由 `Av.Theme/Tokens/KeysTomlPreprocessor.cs` 自定义处理，**不是** TOML 注释；新组件必须同时 include + 注册 Rule 才生效（详见 memory `project_avtheme_keys_include.md`）。

#### 5.6.3 主题热切实现细节

```csharp
// Av.Theme/Rules/DatePickerRule.cs
public override void Apply(LightDark<ThemePalette> palettes,
                           IReadOnlyList<ThemeTokenDescriptor> tokens)
{
    var resources = Application.Current!.Resources;

    // 整体（8 画刷）
    resources["Av.Brush.DatePicker.Background"] =
        new SolidColorBrush(palettes.Light.Surface.Base);
    resources["Av.Brush.DatePicker.Border"] =
        new SolidColorBrush(palettes.Light.Neutral[300]);
    resources["Av.Brush.DatePicker.Border.Focus"] =
        new SolidColorBrush(palettes.Light.Primary[500]);
    resources["Av.Brush.DatePicker.Border.Error"] =
        new SolidColorBrush(palettes.Light.Error[500]);
    resources["Av.Brush.DatePicker.Border.Disabled"] =
        new SolidColorBrush(palettes.Light.Neutral[200]);
    resources["Av.Brush.DatePicker.Foreground"] =
        new SolidColorBrush(palettes.Light.Text.Primary);
    resources["Av.Brush.DatePicker.Foreground.Disabled"] =
        new SolidColorBrush(palettes.Light.Text.Disabled);
    resources["Av.Brush.DatePicker.Placeholder"] =
        new SolidColorBrush(palettes.Light.Neutral[400]);

    // 触发按钮（6 画刷）
    resources["Av.Brush.DatePicker.Trigger.Icon.Default"] =
        new SolidColorBrush(palettes.Light.Neutral[500]);
    resources["Av.Brush.DatePicker.Trigger.Icon.Hover"] =
        new SolidColorBrush(palettes.Light.Primary[600]);
    resources["Av.Brush.DatePicker.Trigger.Icon.Pressed"] =
        new SolidColorBrush(palettes.Light.Primary[700]);
    resources["Av.Brush.DatePicker.Trigger.Icon.Disabled"] =
        new SolidColorBrush(palettes.Light.Neutral[300]);
    resources["Av.Brush.DatePicker.Trigger.Background.Hover"] =
        new SolidColorBrush(palettes.Light.Neutral[100]);
    resources["Av.Brush.DatePicker.Trigger.Background.Pressed"] =
        new SolidColorBrush(palettes.Light.Primary[100]);

    // 面板（23 画刷）...
    // 尺寸（15 个 double）+ 圆角（3 个）+ 动画时长（6 个）...
}
```

#### 5.6.4 尺寸 / 圆角 / 时长令牌

| 资源 Key | 默认值 | 备注 |
|----------|--------|------|
| `Av.Double.DatePicker.TriggerButton.Width` | `34` | 触发按钮宽度 |
| `Av.Double.DatePicker.Panel.Width` | `280` | 面板宽度（MD 尺寸） |
| `Av.Double.DatePicker.Panel.Height` | `320` | 面板高度（MD 尺寸） |
| `Av.Double.DatePicker.Panel.Header.Height` | `40` | 标题行高度 |
| `Av.Double.DatePicker.Panel.DayCell.Width` | `36` | 日期单元格宽度（MD） |
| `Av.Double.DatePicker.Panel.DayCell.Height` | `36` | 日期单元格高度（MD） |
| `Av.Double.DatePicker.Panel.Shadow.Blur` | `16` | 面板阴影模糊半径 |
| `Av.Corner.DatePicker` | `6` | 输入框整体圆角 |
| `Av.Corner.DatePicker.Panel` | `8` | 日历面板圆角 |
| `Av.Corner.DatePicker.Shortcut` | `4` | 快捷按钮圆角 |
| `Av.Duration.DatePicker.DropDown.Open` | `0:0:0.120` | 弹出层打开 |
| `Av.Duration.DatePicker.DropDown.Close` | `0:0:0.100` | 弹出层关闭 |
| `Av.Duration.DatePicker.Day.Hover` | `0:0:0.080` | 日期单元格悬停 |
| `Av.Duration.DatePicker.Panel.Switch` | `0:0:0.100` | 视图切换 |
| `Av.Duration.DatePicker.Shortcut.Press` | `0:0:0.060` | 快捷按钮按下 |
| `Av.Duration.DatePicker.Trigger.Hover` | `0:0:0.100` | 触发按钮悬停 |

> **合计**：37 画刷 + 14 尺寸 + 6 时长 + 3 圆角 = **60 个资源令牌**（其中 19 个由 DatePickerRule 注入，41 个由全局 tokens.toml 解析生成）。

---

## 6. 模板结构

`AvDatePicker` 的控件模板定义在 `DatePicker.Template.axaml`（C1.3 阶段实现），以下为模板各部分的详细说明。

### 6.1 模板 PART 列表

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_Root` | 最外层 `Border`，承载整体背景、边框、圆角 |
| 输入区 | `Grid` | `PART_InputRow` | 2 列：左 = AvTextBox（`*` 宽），右 = TriggerButton（`Auto` 宽） |
| 内部 AvTextBox | `AvTextBox` | `PART_TextBox` | 宿主 `AvTextBox`，`IsReadOnly=true` 强制锁定；绑定 `Placeholder` / `Text`（受控回写） |
| 触发按钮 | `Button` | `PART_TriggerButton` | 右侧下拉箭头按钮；`Click` 切换 `IsDropDownOpen` |
| 弹出层 | `Popup` | `PART_Popup` | 包含 `AvCalendarPanel`；`IsLightDismissOnPress=False`（防止点击面板误关） |
| 日历面板 | `AvCalendarPanel` | `PART_CalendarPanel` | 纯呈现层日历控件（Task C1.2） |
| 面板根 | `Border` | `PART_PanelRoot` | 面板背景容器，含 `Background` / `Border` / `Shadow` |
| 标题行 | `Grid` | `PART_Header` | 标题行：左箭头 + 月份文字 + 右箭头 + "今天"按钮 + "清空"按钮 |
| 月份导航左 | `Button` | `PART_PrevButton` | 上个月按钮（‹） |
| 月份文字 | `TextBlock` | `PART_HeaderText` | 显示当前 `DisplayMonth`（如 "2026 年 7 月"） |
| 月份导航右 | `Button` | `PART_NextButton` | 下个月按钮（›） |
| "今天"按钮 | `Button` | `PART_TodayButton` | 标题行右侧"今天"按钮（`ShowToday=False` 时 `IsVisible=False`） |
| "清空"按钮 | `Button` | `PART_ClearButton` | 标题行右侧"清空"按钮（`IsClearable=False` 时 `IsVisible=False`） |
| 星期行 | `ItemsControl` | `PART_WeekdayRow` | 7 个星期缩写（`日 / 一 / 二 / 三 / 四 / 五 / 六`） |
| 日期网格容器 | `ItemsControl` | `PART_DayGrid` | 42 个日期单元格（`DisplayMode=Date`）；或 6 个周行（`Week`）；或 12 个月份（`Month`）；或 12 个年份（`Year`） |
| 快捷栏 | `ItemsControl` | `PART_Shortcuts` | 快捷按钮集合（`Shortcuts=null` 时 `IsVisible=False`） |

> v1.0 模板 PART 数：**14 个**（输入区 2 + 弹出层 1 + 面板 11）。

### 6.2 模板伪 XAML 预览

```xml
<Border x:Name="PART_Root"
        Background="{TemplateBinding Background}"
        BorderBrush="{TemplateBinding BorderBrush}"
        BorderThickness="{TemplateBinding BorderThickness}"
        CornerRadius="{TemplateBinding CornerRadius}">
  <Grid>
    <!-- 输入区 -->
    <Grid x:Name="PART_InputRow">
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*" />
        <ColumnDefinition Width="Auto" />
      </Grid.ColumnDefinitions>

      <avtb:AvTextBox x:Name="PART_TextBox"
                      Grid.Column="0"
                      IsReadOnly="True"
                      Placeholder="{TemplateBinding Placeholder}"
                      HasError="{TemplateBinding HasError}"
                      ErrorMessage="{TemplateBinding ErrorMessage}" />

      <Button x:Name="PART_TriggerButton"
              Grid.Column="1"
              Classes="datePickerTrigger"
              Width="{DynamicResource Av.Double.DatePicker.TriggerButton.Width}">
        <Path Data="M 5 7 L 5 17 M 9 7 L 9 17 M 3 11 L 17 11 M 5 5 L 5 3 M 15 5 L 15 3 M 3 7 L 17 7 L 17 19 L 3 19 Z"
              Stroke="{DynamicResource Av.Brush.DatePicker.Trigger.Icon.Default}"
              StrokeThickness="1.5" />
      </Button>
    </Grid>

    <!-- 弹出层 -->
    <Popup x:Name="PART_Popup"
           IsOpen="{TemplateBinding IsDropDownOpen, Mode=TwoWay}"
           PlacementTarget="PART_Root"
           PlacementMode="BottomEdgeAlignedLeft"
           IsLightDismissOnPress="False">
      <Border x:Name="PART_PanelRoot"
              Background="{DynamicResource Av.Brush.DatePicker.Panel.Background}"
              BorderBrush="{DynamicResource Av.Brush.DatePicker.Panel.Border}"
              BorderThickness="1"
              CornerRadius="{DynamicResource Av.Corner.DatePicker.Panel}"
              Padding="0">
        <StackPanel>
          <!-- 标题行 -->
          <Grid x:Name="PART_Header" Height="{DynamicResource Av.Double.DatePicker.Panel.Header.Height}">
            <Grid.ColumnDefinitions>
              <ColumnDefinition Width="Auto" />
              <ColumnDefinition Width="*" />
              <ColumnDefinition Width="Auto" />
              <ColumnDefinition Width="Auto" />
              <ColumnDefinition Width="Auto" />
            </Grid.ColumnDefinitions>

            <Button x:Name="PART_PrevButton" Grid.Column="0" Classes="datePickerNav">
              <Path Data="M 12 5 L 6 11 L 12 17" StrokeThickness="1.5" />
            </Button>
            <TextBlock x:Name="PART_HeaderText" Grid.Column="1"
                       Text="{TemplateBinding DisplayMonth, StringFormat='{}{0:yyyy 年 M 月}'}"
                       Classes="datePickerHeader" />
            <Button x:Name="PART_NextButton" Grid.Column="2" Classes="datePickerNav">
              <Path Data="M 8 5 L 14 11 L 8 17" StrokeThickness="1.5" />
            </Button>
            <Button x:Name="PART_TodayButton" Grid.Column="3" Classes="datePickerToday"
                    IsVisible="{TemplateBinding ShowToday}">
              <TextBlock Text="今天" />
            </Button>
            <Button x:Name="PART_ClearButton" Grid.Column="4" Classes="datePickerClear"
                    IsVisible="{TemplateBinding IsClearable}">
              <TextBlock Text="清空" />
            </Button>
          </Grid>

          <!-- 星期行 -->
          <ItemsControl x:Name="PART_WeekdayRow" Height="{DynamicResource Av.Double.DatePicker.Panel.WeekdayRow.Height}">
            <ItemsControl.ItemsPanel><ItemsPanelTemplate><UniformGrid Columns="7" /></ItemsPanelTemplate></ItemsControl.ItemsPanel>
            <!-- Items 由代码生成（FirstDayOfWeek 决定顺序） -->
          </ItemsControl>

          <!-- 日期网格（DisplayMode=Date） -->
          <ItemsControl x:Name="PART_DayGrid">
            <ItemsControl.ItemsPanel><ItemsPanelTemplate><UniformGrid Columns="7" Rows="6" /></ItemsPanelTemplate></ItemsControl.ItemsPanel>
            <!-- Items 由代码生成（42 个日期单元格） -->
          </ItemsControl>

          <!-- 快捷栏 -->
          <ItemsControl x:Name="PART_Shortcuts"
                        IsVisible="{TemplateBinding Shortcuts, Converter={x:Static ObjectConverters.IsNotNull}}"
                        Height="{DynamicResource Av.Double.DatePicker.Panel.Shortcut.Height}">
            <ItemsControl.ItemsPanel><ItemsPanelTemplate><StackPanel Orientation="Horizontal" Spacing="8" Margin="12,0" /></ItemsPanelTemplate></ItemsControl.ItemsPanel>
            <!-- Items 由 Shortcuts 属性生成 -->
          </ItemsControl>
        </StackPanel>
      </Border>
    </Popup>
  </Grid>
</Border>
```

### 6.3 模板大小写规约

- **首字母大写**：`PART_*`（与 AvTextBox / AvSwitch / AvSlider 一致）
- **命名空间**：`x:Name="PART_TriggerButton"` 严格驼峰，模板代码通过 `OnApplyTemplate` 的 `e.NameScope.Find<Button>("PART_TriggerButton")` 获取
- **样式化**：所有交互元素（Trigger / Prev / Next / Today / Clear / DayCell / Shortcut）通过 `Classes="datePicker*"` 应用 `DatePicker.States.axaml` 中的伪类样式

### 6.4 自定义模板指南

外部可重写 `AvDatePicker.Template` 实现自定义视觉：

```xml
<Style Selector="AvDatePicker">
  <Setter Property="Template">
    <ControlTemplate>
      <Border x:Name="PART_Root" Classes="myDateRoot">
        <Grid>
          <TextBox x:Name="PART_TextBox" Classes="myDateText" />
          <Button x:Name="PART_TriggerButton" Classes="myDateTrigger">📅</Button>
          <Popup x:Name="PART_Popup" IsOpen="{TemplateBinding IsDropDownOpen}">
            <calendar:AvCalendarPanel x:Name="PART_CalendarPanel"
                                      DisplayMonth="{TemplateBinding DisplayMonth}"
                                      SelectedDate="{TemplateBinding SelectedDate, Mode=TwoWay}" />
          </Popup>
        </Grid>
      </Border>
    </ControlTemplate>
  </Setter>
</Style>
```

> 必填 PART：`PART_Root` / `PART_TextBox` / `PART_TriggerButton` / `PART_Popup` / `PART_CalendarPanel`。若未提供 `PART_TodayButton` / `PART_ClearButton` / `PART_Shortcuts`，则相应功能**静默禁用**（不报错）。

---

## 7. 伪类映射

`AvDatePicker` 通过 16 个伪类（**1 个状态伪类 + 3 个模式伪类 + 12 个变体/状态伪类**）控制交互视觉。

### 7.1 状态伪类

| 伪类 | 触发条件 | 应用位置 |
|------|----------|----------|
| `:pointerover` | 鼠标悬停在输入框/触发按钮 | `PART_Root` / `PART_TriggerButton` |
| `:pressed` | 触发按钮按下 | `PART_TriggerButton` |
| `:focus-within` | 输入框或其子元素获得焦点 | `PART_Root` |
| `:disabled` | `IsEnabled=false` | `PART_Root` / `PART_TextBox` / `PART_TriggerButton` |
| `:readonly` | `IsReadOnly=true` | `PART_TextBox` |
| `:error` | `HasError=true` | `PART_Root` / `PART_Border` |
| `:empty` | `SelectedDate=null` | `PART_TextBox`（显示 Placeholder） |
| `:has-value` | `SelectedDate!=null` | `PART_TextBox`（隐藏 Placeholder） |
| `:today` | `IsToday=true` | `PART_TextBox`（今日特殊文字色，可选） |
| `:clearable` | `IsClearable=true` | `PART_ClearButton` IsVisible=True |
| `:show-today` | `ShowToday=true` | `PART_TodayButton` IsVisible=True |
| `:is-open` | `IsDropDownOpen=true` | `PART_Popup` IsOpen=True / 触发按钮 `:active` 态 |

### 7.2 模式伪类（来自 DisplayMode）

| 伪类 | 触发条件 | 应用位置 |
|------|----------|----------|
| `:mode-date` | `DisplayMode=Date` | `PART_DayGrid` 显示 42 单元格日视图 |
| `:mode-week` | `DisplayMode=Week` | `PART_DayGrid` 显示 6 行周视图 |
| `:mode-month` | `DisplayMode=Month` | `PART_DayGrid` 显示 12 月份视图 |
| `:mode-year` | `DisplayMode=Year` | `PART_DayGrid` 显示 12 年份视图 |

### 7.3 日期单元格子项伪类（PART_DayGrid 内 ItemsControl）

| 伪类 | 触发条件 | 应用位置 |
|------|----------|----------|
| `:muted` | 跨月日期（上月/下月） | 日期单元格（半透明） |
| `:disabled` | `DisabledDates` 命中 / `MinDate/MaxDate` 范围外 / 周日（v1.0 决策：周日默认不禁用；可由 `IsSundayDisabled` 开启，v1.1） | 日期单元格（不可点击） |
| `:today` | `Date == DateTime.Today` | 日期单元格（圆环高亮） |
| `:selected` | `Date == SelectedDate` | 日期单元格（主题色背景 + 反白文字） |
| `:hover` | 鼠标悬停（`:pointerover` 透传） | 日期单元格（悬停背景） |

### 7.4 伪类维护规则

`AvDatePicker` 在静态构造 + `OnApplyTemplate` 阶段挂载 `PropertyChanged` 回调维护伪类：

```csharp
static AvDatePicker()
{
    // 模式伪类
    DisplayModeProperty.Changed.AddClassHandler<AvDatePicker>((picker, e) =>
        picker.UpdateModePseudoClasses());

    // 状态伪类
    SelectedDateProperty.Changed.AddClassHandler<AvDatePicker>((picker, e) =>
    {
        picker.PseudoClasses.Set(":empty", picker.SelectedDate == null);
        PseudoClasses.Set(":has-value", picker.SelectedDate != null);
        PseudoClasses.Set(":today", picker.IsToday);
    });

    IsDropDownOpenProperty.Changed.AddClassHandler<AvDatePicker>((picker, e) =>
        PseudoClasses.Set(":is-open", picker.IsDropDownOpen));
}
```

### 7.5 主题样式应用示例

```xml
<!-- DatePicker.States.axaml 节选 -->
<Style Selector="AvDatePicker:focus-within /template/ Border#PART_Root">
  <Setter Property="BorderBrush" Value="{DynamicResource Av.Brush.DatePicker.Border.Focus}" />
  <Setter Property="BorderThickness" Value="2" />
</Style>

<Style Selector="AvDatePicker:error /template/ Border#PART_Root">
  <Setter Property="BorderBrush" Value="{DynamicResource Av.Brush.DatePicker.Border.Error}" />
</Style>

<Style Selector="AvDatePicker:mode-date /template/ ItemsControl#PART_DayGrid">
  <Setter Property="IsVisible" Value="True" />
</Style>

<Style Selector="AvDatePicker:mode-month /template/ ItemsControl#PART_DayGrid">
  <Setter Property="IsVisible" Value="True" />
</Style>

<!-- 日期单元格 :selected 样式 -->
<Style Selector="AvDatePicker ListBoxItem.dayCell:selected /template/ ContentPresenter">
  <Setter Property="Background" Value="{DynamicResource Av.Brush.DatePicker.Panel.Day.Background.Selected}" />
  <Setter Property="Foreground" Value="{DynamicResource Av.Brush.DatePicker.Panel.Day.Foreground.Selected}" />
</Style>
```

---

## 8. 键盘交互

`AvDatePicker` 提供完整的键盘交互能力。**焦点在输入框**时与**焦点在面板**时行为不同。

### 8.1 焦点在输入框时

| 按键 | 行为 |
|------|------|
| `Tab` / `Shift+Tab` | 输入框 ↔ 触发按钮 ↔ 表单下一字段 |
| `Enter` | 打开 Popup（等价于点击触发按钮） |
| `Space` | 打开 Popup（等价于点击触发按钮） |
| `Alt + ↓` | 打开 Popup（标准 Windows 模式） |
| `Esc` | 若 `IsDropDownOpen=true` → 关闭 Popup；否则还原 `CommittedDate`（若 SelectedDate 与 CommittedDate 不同） |
| `F4` | 切换 Popup（打开 ↔ 关闭） |
| `Delete` | 若 `IsClearable=true` → 清空 `SelectedDate`（等价于点击"清空"按钮） |
| 任意字符键 | 无操作（`IsReadOnly=true`） |

### 8.2 焦点在面板时（Popup 打开）

打开 Popup 后，焦点自动转移到面板的 `PART_CalendarPanel` 上（默认焦点在 `SelectedDate` 单元格或"今日"单元格）。

| 按键 | DisplayMode=Date / Week | DisplayMode=Month | DisplayMode=Year |
|------|-------------------------|---------------------|---------------------|
| `Tab` / `Shift+Tab` | 标题栏 → 星期行 → 日期网格 → 快捷栏 | 标题栏 → 月份网格 → 快捷栏 | 标题栏 → 年份网格 → 快捷栏 |
| `↑` | 上一天（Date） / 上一周（Week） | 上个月份 | 上一年份 |
| `↓` | 下一天（Date） / 下一周（Week） | 下个月份 | 下一年份 |
| `←` | 前一天（Date） / 前一周（Week） | 前一个月份 | 前一年份 |
| `→` | 后一天（Date） / 后一周（Week） | 后一个月份 | 后一年份 |
| `PageUp` | 上个月（保留选中日） | 上一年月份 | 上一个年代（10 年） |
| `PageDown` | 下个月（保留选中日） | 下一年月份 | 下一个年代（10 年） |
| `Shift+PageUp` | 上一年（保留月日） | 上一个年代 | 上一个世纪（v1.1） |
| `Shift+PageDown` | 下一年（保留月日） | 下一个年代 | 下一个世纪（v1.1） |
| `Home` | 当前月第 1 天 | 当前年第 1 月（1 月） | 当前年代第 1 年 |
| `End` | 当前月最后一天 | 当前年第 12 月（12 月） | 当前年代最后 1 年 |
| `Enter` | **确认**选择（触发 `DateSelected`，关闭 Popup） | **确认**整月（设为 1 号，关闭 Popup） | **确认**整年（设为 1/1，关闭 Popup） |
| `Space` | **确认**选择（同 Enter） | **确认**整月 | **确认**整年 |
| `Esc` | 关闭 Popup（取消选择） | 同左 | 同左 |
| `T` | 跳到"今天"单元格（不自动确认） | 跳到当前月 | 跳到当前年 |
| `Y` | 切换到年份视图（`DisplayMode=Year`） | 切换到年代视图（v1.1） | — |
| `M` | 切换到月份视图（`DisplayMode=Month`） | 切换到日视图（`DisplayMode=Date`） | 切换到月份视图 |
| `D` | 切换到日视图（`DisplayMode=Date`） | — | — |

> **多视图切换行为**：在日视图按 `Y` 切换到年份视图时，**保留**当前 `DisplayMonth` 的年份；在月份视图按 `Y` 切换到年代视图时（同上逻辑）；在年份视图按 `M` 切换到月份视图时，**保留**当前年份。

### 8.3 焦点在快捷栏时

| 按键 | 行为 |
|------|------|
| `Tab` / `Shift+Tab` | 在快捷按钮间循环 → 离开面板 |
| `←` / `→` | 在快捷按钮间循环 |
| `Home` | 第一个快捷按钮 |
| `End` | 最后一个快捷按钮 |
| `Enter` / `Space` | 触发当前快捷按钮（设置 `SelectedDate` + 关闭 Popup） |
| `Esc` | 关闭 Popup |

### 8.4 完整按键行为矩阵

| 按键 | 输入框 | 面板 | 触发按钮 |
|------|--------|------|----------|
| `Enter` | 打开 Popup | 确认选择 | 打开 Popup |
| `Space` | 打开 Popup | 确认选择 | 打开 Popup |
| `Esc` | 还原 + 关闭 Popup | 关闭 Popup | 关闭 Popup |
| `F4` | 切换 Popup | 关闭 Popup | 切换 Popup |
| `Alt + ↓` | 打开 Popup | 关闭 Popup | 打开 Popup |
| `Alt + ↑` | 关闭 Popup | 关闭 Popup | 关闭 Popup |
| `Delete` | 清空（若 IsClearable） | 无操作 | 无操作 |
| 字符键 | 无（只读） | 视图切换 / 跳到今日 | 无 |
| `Tab` | → 触发按钮 → 下一字段 | 在面板内循环 | → 下一字段 |
| `Shift+Tab` | ← 上一字段 | 在面板内循环 | ← 输入框 |

---

## 9. 焦点链

`AvDatePicker` 的焦点链由 **5 个焦点站点** 组成：输入框 → 触发按钮 → 标题栏（5 个子元素）→ 星期行 / 日期网格 → 快捷栏。

### 9.1 焦点链拓扑

```
AvDatePicker
  ├─ PART_TextBox (AvTextBox)         ← 焦点站点 1（默认入口）
  ├─ PART_TriggerButton (Button)     ← 焦点站点 2
  └─ PART_Popup (Popup)              ← 仅 IsOpen=true 时可焦点
        └─ PART_CalendarPanel
              ├─ PART_PrevButton    ← 焦点站点 3a
              ├─ PART_HeaderText    ← 不可焦点（仅显示）
              ├─ PART_NextButton    ← 焦点站点 3b
              ├─ PART_TodayButton   ← 焦点站点 3c
              ├─ PART_ClearButton   ← 焦点站点 3d
              ├─ PART_WeekdayRow    ← 不可焦点（仅显示）
              ├─ PART_DayGrid       ← 焦点站点 4（含 42 / 6 / 12 单元格）
              └─ PART_Shortcuts     ← 焦点站点 5（含 N 个快捷按钮）
```

### 9.2 Tab 顺序

- **面板关闭**：`AvTextBox` → `PART_TriggerButton` → 表单下一字段
- **面板打开**：焦点**先**进入 `PART_Header` 的第一个按钮（`PART_PrevButton`）→ `PART_NextButton` → `PART_TodayButton` → `PART_ClearButton` → `PART_DayGrid` 的焦点单元格 → `PART_Shortcuts` 的第一个按钮 → 循环到 `PART_PrevButton`

### 9.3 焦点转移时机

| 操作 | 焦点转移 |
|------|----------|
| 点击触发按钮 | 输入框 → 面板（焦点在 `PART_PrevButton` 或焦点日期单元格） |
| 点击输入框 | 保持输入框（不打开 Popup） |
| `Enter` / `Space` 在输入框 | 输入框 → 面板（焦点在 `PART_PrevButton`） |
| 打开 Popup 后 | 自动焦点到面板（焦点在 SelectedDate 单元格或 PART_PrevButton） |
| 关闭 Popup（点击 Esc） | 面板 → 输入框（焦点回到 `PART_TextBox`） |
| 关闭 Popup（点击外部） | 面板 → 输入框（焦点回到 `PART_TextBox`） |
| 关闭 Popup（按 Enter 确认） | 面板 → 输入框（焦点回到 `PART_TextBox`） |

### 9.4 日期单元格焦点定位

打开 Popup 时，焦点自动定位到以下单元格（按优先级）：

1. **SelectedDate 单元格**（若 `SelectedDate` 在 `MinDate` ~ `MaxDate` 范围内）
2. **今日单元格**（若 `ShowToday=true` 且今日在 `MinDate` ~ `MaxDate` 范围内）
3. **`MinDate` 单元格**（若 `MinDate` 不为 null）
4. **`DisplayMonth` 第 1 个可选日期**

> **Why 此优先级**：用户体验最佳 —— 已有选中则定位到原选中；无选中则定位到今日（最常见入口）；都没有则定位到月初/范围下界。

### 9.5 焦点离开时的处理

- 若面板内有未确认的选择：触发 `DateSelected`（`Source=LostFocus`，仅当 `IsDropDownOpen` 切换为 false）
- 移除 `:is-open` 伪类
- 若 `IsReadOnly=true`：**不**触发 `DateSelected`（值未变化）
- 焦点回到 `PART_TextBox`（关闭 Popup 后）

---

## 10. 主题 token

`AvDatePicker` 的 41 个主题令牌在 §5 已分 4 类列出。本节给出令牌的**内部使用映射**，说明每个令牌被模板/控件代码引用的位置。

### 10.1 画刷令牌使用映射

| 资源 Key | 使用位置 |
|----------|----------|
| `Av.Brush.DatePicker.Background` | `PART_Root` 默认背景 |
| `Av.Brush.DatePicker.Border` | `PART_Root` 默认边框 |
| `Av.Brush.DatePicker.Border.Focus` | `PART_Root` `:focus-within` 边框 |
| `Av.Brush.DatePicker.Border.Error` | `PART_Root` `:error` 边框 |
| `Av.Brush.DatePicker.Border.Disabled` | `PART_Root` `:disabled` 边框 |
| `Av.Brush.DatePicker.Foreground` | `PART_TextBox` 文字色（代理） |
| `Av.Brush.DatePicker.Placeholder` | `PART_TextBox` Placeholder 文字色（代理） |
| `Av.Brush.DatePicker.Trigger.Icon.Default` | `PART_TriggerButton` 图标 Path Stroke |
| `Av.Brush.DatePicker.Trigger.Icon.Hover` | `PART_TriggerButton` `:pointerover` 图标色 |
| `Av.Brush.DatePicker.Trigger.Icon.Pressed` | `PART_TriggerButton` `:pressed` 图标色 |
| `Av.Brush.DatePicker.Panel.Background` | `PART_PanelRoot` 背景 |
| `Av.Brush.DatePicker.Panel.Border` | `PART_PanelRoot` 边框 |
| `Av.Brush.DatePicker.Panel.Header.Foreground` | `PART_HeaderText` 文字色 |
| `Av.Brush.DatePicker.Panel.Header.Icon` | `PART_PrevButton` / `PART_NextButton` 图标色 |
| `Av.Brush.DatePicker.Panel.Header.Icon.Hover` | 上述按钮 `:pointerover` 图标色 |
| `Av.Brush.DatePicker.Panel.Weekday.Foreground` | `PART_WeekdayRow` 文字色 |
| `Av.Brush.DatePicker.Panel.Day.Foreground` | 日期单元格默认文字色 |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Muted` | 跨月日期文字色（`:muted`） |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Disabled` | 不可选日期文字色（`:disabled`） |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Today` | 今日文字色（`:today`） |
| `Av.Brush.DatePicker.Panel.Day.Foreground.Selected` | 选中日文字色（`:selected`） |
| `Av.Brush.DatePicker.Panel.Day.Background.Hover` | 日期单元格 `:pointerover` 背景 |
| `Av.Brush.DatePicker.Panel.Day.Background.Selected` | 选中日背景（`:selected`） |
| `Av.Brush.DatePicker.Panel.Day.Background.Today` | 今日背景（`:today` 圆环） |
| `Av.Brush.DatePicker.Panel.Shortcut.Foreground` | 快捷按钮文字色 |
| `Av.Brush.DatePicker.Panel.Shortcut.Background.Hover` | 快捷按钮 `:pointerover` 背景 |

> **未在模板引用**的令牌（保留为 API）：`Av.Brush.DatePicker.Panel.Shadow`（由 `Border.Effect` 引用，v1.0 通过 `BoxShadow` 间接实现）/ `Av.Brush.DatePicker.Panel.Day.Background.Disabled`（建议给`:disabled` 单元格加底色）/ `Av.Brush.DatePicker.Trigger.Background.{Hover,Pressed}`（可由开发者在自定义模板中引用）。

### 10.2 尺寸令牌使用映射

| 资源 Key | 使用位置 |
|----------|----------|
| `Av.Double.DatePicker.TriggerButton.Width` | `PART_TriggerButton` `Width` |
| `Av.Double.DatePicker.Panel.Width` | `PART_PanelRoot` `MinWidth` |
| `Av.Double.DatePicker.Panel.Height` | `PART_PanelRoot` `MinHeight` |
| `Av.Double.DatePicker.Panel.Header.Height` | `PART_Header` `Height` |
| `Av.Double.DatePicker.Panel.WeekdayRow.Height` | `PART_WeekdayRow` `Height` |
| `Av.Double.DatePicker.Panel.DayCell.{Width,Height,Corner}` | 日期单元格 `Width` / `Height` / `CornerRadius` |
| `Av.Double.DatePicker.Panel.Shortcut.Height` | `PART_Shortcuts` `Height` |
| `Av.Double.DatePicker.Panel.Shadow.{Blur,OffsetY,Opacity}` | `PART_PanelRoot.Effect`（BoxShadow） |

### 10.3 动画时长令牌使用映射

| 资源 Key | 使用位置 |
|----------|----------|
| `Av.Duration.DatePicker.DropDown.Open` | `PART_Popup` 淡入动画 |
| `Av.Duration.DatePicker.DropDown.Close` | `PART_Popup` 淡出动画 |
| `Av.Duration.DatePicker.Panel.Switch` | 视图切换淡入淡出 |
| `Av.Duration.DatePicker.Day.Hover` | 日期单元格 `:pointerover` 过渡 |
| `Av.Duration.DatePicker.Shortcut.Press` | 快捷按钮 `:pressed` 过渡 |
| `Av.Duration.DatePicker.Trigger.Hover` | 触发按钮 `:pointerover` 过渡 |

### 10.4 圆角令牌使用映射

| 资源 Key | 使用位置 |
|----------|----------|
| `Av.Corner.DatePicker` | `PART_Root` `CornerRadius`（整体输入框） |
| `Av.Corner.DatePicker.Panel` | `PART_PanelRoot` `CornerRadius` |
| `Av.Corner.DatePicker.Shortcut` | 快捷按钮 `CornerRadius` |

### 10.5 主题实现

- `Av.Theme/Semantic/Rules/DatePickerRule.cs` —— 注入 26 个 `Av.Brush.DatePicker.*` 键到 `Semantic.Resources`
- `Av.Theme/Themes/Semantic/DatePicker.axaml` —— Light/Dark 主题差异
- `Av.Theme/Themes/tokens/datepicker.toml` —— 36+ 标量令牌（FontSize / Padding / IconStroke / Shadow 等）
- `Av.Theme/Themes/keys.toml` —— `#include "tokens/datepicker.toml"`

---

## 11. Size / Variant

`AvDatePicker` **完全复用** `AvTextBox` 的 `TextBoxSize` / `TextBoxVariant` 枚举（见 §3.5）。本节说明这些枚举对 DatePicker 各组件的影响。

### 11.1 Size 对各组件的影响

| 组件 | XS (26px) | SM (30px) | MD (34px, 默认) | LG (42px) |
|------|-----------|-----------|-----------------|-----------|
| **整体输入框** | 高度 26 | 高度 30 | 高度 34 | 高度 42 |
| **触发按钮** | 宽 24 | 宽 28 | 宽 34 | 宽 40 |
| **触发按钮图标** | 12×12 | 14×14 | 16×16 | 18×18 |
| **面板宽度** | 240 | 260 | 280 | 320 |
| **面板高度** | 280 | 300 | 320 | 360 |
| **日期单元格** | 28×28 | 32×32 | 36×36 | 40×40 |
| **日期单元格字号** | 12 | 13 | 14 | 15 |
| **日期单元格圆角** | 14 | 16 | 18 | 20 |
| **星期行字号** | 11 | 12 | 13 | 14 |
| **快捷按钮字号** | 12 | 13 | 13 | 14 |
| **快捷按钮高度** | 28 | 32 | 36 | 40 |
| **标题行字号** | 13 | 14 | 15 | 16 |

> **Size 选择建议**：
> - **XS**：表格行内（与 AvTextBox XS 一致）
> - **SM**：表单次要字段
> - **MD**：标准表单字段（默认）
> - **LG**：弹窗/详情页主要字段

### 11.2 Variant 的影响

| 变体 | 视觉特征 | 适用场景 |
|------|----------|----------|
| `Outline` | 描边输入框（默认），透明背景 + 边框线 | 通用场景 |
| `Filled` | 填充输入框，浅色背景 + 无边框 | 卡片内 / 高密度布局 |
| `Underline` | 下划线输入框，仅底部边框 | Material 风 / 极简设计 |

> **`Underline` 变体特殊说明**：触发按钮的下边框与输入框下边框对齐；面板弹出时面板背景使用纯白（无边框），与输入框底边形成"连接"效果。

### 11.3 Size + Variant 矩阵

| Variant \\ Size | XS | SM | MD | LG |
|------------------|----|----|----|----|
| Outline | ✅ 26 | ✅ 30 | ✅ 34（默认） | ✅ 42 |
| Filled | ✅ 26 | ✅ 30 | ✅ 34 | ✅ 42 |
| Underline | ✅ 26 | ✅ 30 | ✅ 34 | ✅ 42 |

> **注**：`AvDatePicker` 不支持 `Borderless` 变体（与 `AvTextBox` 一致；Borderless 变体在 `AvTextBox` 中也未启用）。触发按钮区域始终有可见背景（与输入框边框对齐）。

### 11.4 Size 切换的运行时行为

- **关闭 Popup 时**切换 Size：立即生效（Popup 重新测量）
- **打开 Popup 时**切换 Size：当前 Popup 不变，下次打开时生效
- **首次加载时**读取 Size：作为模板初始值

```xml
<!-- 动态切换 Size -->
<Button Click="OnChangeSize">切换到 LG</Button>
<AvDatePicker x:Name="picker" SelectedDate="2026-07-06" Size="MD" />
```

```csharp
private void OnChangeSize(object s, RoutedEventArgs e) => picker.Size = TextBoxSize.LG;
```

---

## 12. IsClearable / Shortcuts

`IsClearable` 和 `Shortcuts` 是 `AvDatePicker` 提供的两个**增强可用性**的属性。

### 12.1 `IsClearable`

#### 行为

| 状态 | 视觉 |
|------|------|
| `IsClearable=true` | 标题行右侧显示"清空"按钮（`PART_ClearButton`） |
| `IsClearable=false`（默认） | 不显示"清空"按钮 |
| `IsClearable=true` 且 `SelectedDate=null` | 按钮**禁用**（`IsEnabled=False`） |

#### 触发方式

- **点击"清空"按钮** → `SelectedDate=null` + 关闭 Popup + 触发 `SelectedDateChanged(Source=ClearButton)` + 触发 `DateSelected(Source=ClearButton)`
- **键盘 Delete** 在输入框聚焦时（仅 `IsClearable=true`）→ 同上
- **代码 `datePicker.SelectedDate=null`** → 不关闭 Popup（仅值变更）

#### 视觉位置

```
标题行：‹  2026 年 7 月  ›  [今天]  [清空]  ← IsClearable=true 时
标题行：‹  2026 年 7 月  ›  [今天]         ← IsClearable=false 时（默认）
```

#### 与 `IsEnabled` 的交互

- 若 `IsEnabled=false`：所有按钮（包括"清空"）均禁用
- 若 `IsReadOnly=true`：禁用键盘 Delete 快捷清空，但仍可点击"清空"按钮（v1.0 决策）

#### 国际化

"清空"按钮的默认文字支持 i18n：
- `zh-CN`：`清空`
- `en-US`：`Clear`
- 通过 `Av.Brush.DatePicker.Panel.Shortcut.Foreground` 控制文字色（与快捷按钮共用）

### 12.2 `Shortcuts`

#### 元素类型

`Shortcuts` 集合支持**两种元素类型**：

```csharp
// 类型 1：枚举值（使用内置计算逻辑）
public IList<DatePickerShortcut> Shortcuts { get; set; } = new[]
{
    DatePickerShortcut.Today,
    DatePickerShortcut.Yesterday,
    DatePickerShortcut.ThisWeek,
    DatePickerShortcut.LastMonth,
};

// 类型 2：自定义对象（高级场景）
public IList<IDatePickerShortcutItem> Shortcuts { get; set; } = new IDatePickerShortcutItem[]
{
    new CustomShortcutItem { Label = "项目启动日", Date = new DateTime(2026, 1, 1) },
    new CustomShortcutItem { Label = "季度末", Date = new DateTime(2026, 6, 30), IsEnabled = true },
};

public interface IDatePickerShortcutItem
{
    string Label { get; }              // 显示文字（必填）
    DateTime Date { get; }             // 选中后设置的值
    bool IsEnabled { get; }            // 是否可点击（默认 true）
    int Order { get; }                 // 显示顺序（默认 0，按升序）
}
```

#### 行为

- **点击快捷按钮** → `SelectedDate = shortcut.Date` + 关闭 Popup + 触发 `DateSelected(Source=Shortcut)`
- **未提供 `Shortcuts` 属性**（`null`）→ 不显示快捷栏
- **提供空集合** → 显示快捷栏但无按钮（不推荐）

#### 视觉位置

```
日期网格（42 单元格）
─────────────────────────────────
快捷：  [今天]  [昨天]  [本周]  [上周]  [本月]  [上月]
```

#### 性能

- 推荐数量 ≤ 8 个（超过 8 个时面板高度不足，需滚动）
- 每个按钮在 v1.0 使用 `Button` 实现（非 `RepeatButton`，不需 long-press）

#### 国际化

内置 `DatePickerShortcut` 枚举值的标签支持 i18n（见 §14）：
- `zh-CN`：`今天` / `昨天` / `本周` / `上周` / `本月` / `上月` / `近 7 天` / `近 30 天`
- `en-US`：`Today` / `Yesterday` / `This Week` / `Last Week` / `This Month` / `Last Month` / `Last 7 Days` / `Last 30 Days`

#### 自定义快捷

```csharp
public class QuarterEndShortcut : IDatePickerShortcutItem
{
    public string Label => "季度末";
    public DateTime Date => GetQuarterEnd(DateTime.Today);
    public bool IsEnabled => true;
    public int Order => 100;
    
    private DateTime GetQuarterEnd(DateTime today)
    {
        var quarter = (today.Month - 1) / 3 + 1;
        return new DateTime(today.Year, quarter * 3, DateTime.DaysInMonth(today.Year, quarter * 3));
    }
}
```

### 12.3 `IsClearable` 与 `Shortcuts` 的协同

- 同时启用时，"清空"按钮在标题行右侧；快捷栏在面板底部
- 快捷按钮被点击后 `SelectedDate` 变化 + 自动关闭 Popup
- "清空"按钮被点击后 `SelectedDate=null` + 自动关闭 Popup

---

## 13. AvCalendarPanel 面板控件

`AvCalendarPanel` 是 `AvDatePicker` 的**核心子控件**（Task C1.2 实现），也是 Av UI 设计系统中**可独立使用**的纯呈现层日历面板。

### 13.1 命名空间与程序集

```csharp
namespace Av.DatePicker.Controls;

public class AvCalendarPanel : TemplatedControl
{
    // ...
}
```

> **Why 独立可复用**：`AvCalendarPanel` 不含 Popup、不含触发逻辑，**只**负责渲染日期网格 + 接收交互。允许用户在自己的业务场景中嵌入（如 Dashboard 自定义日历、自定义 Popup 等）。

### 13.2 独立使用示例

```xml
<!-- 1. 直接嵌入到自定义 Popup -->
<Popup IsOpen="{Binding IsCalendarOpen}">
  <avdp:AvCalendarPanel
      DisplayMonth="{Binding DisplayMonth, Mode=TwoWay}"
      SelectedDate="{Binding SelectedDate, Mode=TwoWay}"
      MinDate="{Binding MinDate}"
      MaxDate="{Binding MaxDate}"
      DisabledDates="{Binding Holidays}"
      FirstDayOfWeek="Monday"
      DisplayMode="Date"
      ShowToday="True"
      Shortcuts="{Binding QuickPicks}" />
</Popup>

<!-- 2. 嵌入到 Dashboard 中作为只读日历 -->
<avdp:AvCalendarPanel
    DisplayMonth="2026-07-01"
    SelectedDate="2026-07-06"
    IsHitTestVisible="False"
    ShowToday="True" />

<!-- 3. 作为日期选择器弹窗的内容 -->
<Button Click="OpenCalendar">选择日期</Button>
<Popup x:Name="popup" PlacementTarget="...">
  <avdp:AvCalendarPanel
      SelectedDate="{Binding SelectedDate, Mode=TwoWay}"
      DateSelected="OnDateSelected" />
</Popup>
```

### 13.3 AvCalendarPanel 公共属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `SelectedDate` | `DateTime?` | `null` | 双向绑定的当前选中日期 |
| `DisplayMonth` | `DateTime` | `DateTime.Today` | 双向绑定的当前显示月 |
| `DisplayMode` | `DatePickerMode` | `Date` | 视图模式（Date / Week / Month / Year） |
| `MinDate` | `DateTime?` | `null` | 最小可选日期 |
| `MaxDate` | `DateTime?` | `null` | 最大可选日期 |
| `DisabledDates` | `IList<DateTime>?` | `null` | 不可选日期集合 |
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | 周首日 |
| `ShowToday` | `bool` | `true` | 是否显示"今天"按钮 |
| `Shortcuts` | `IList<DatePickerShortcut>?` | `null` | 快捷按钮集合 |
| `IsSundayDisabled` | `bool` | `false` | 是否禁用所有周日（v1.0 决策默认不禁用） |
| `IsWeekendHighlighted` | `bool` | `true` | 周末是否特殊样式（淡红色） |
| `ShowWeekNumbers` | `bool` | `false` | 是否显示周序号列（ISO 周号） |

> **AvCalendarPanel 相比 AvDatePicker 的差异**：
> - **无 `Format` / `IsReadOnly` / `HasError` / `ErrorMessage` / `Placeholder` / `IsClearable`**（这些是"输入框"属性，面板不涉及）
> - **新增 `IsSundayDisabled` / `IsWeekendHighlighted` / `ShowWeekNumbers`**（面板级配置）

### 13.4 AvCalendarPanel 路由事件

| 事件名 | 路由策略 | EventArgs | 说明 |
|--------|----------|-----------|------|
| `DateSelected` | Direct | `DateChangedEventArgs` | 用户点击单元格/快捷时触发（v1.0 **直接**触发，不区分 SelectedDateChanged） |
| `MonthChanged` | Direct | `MonthChangedEventArgs` | 标题栏翻页时触发 |
| `DisplayModeChanged` | Direct | `DisplayModeChangedEventArgs` | 视图模式切换时触发 |
| `MinDateReached` | Direct | `RoutedEventArgs` | 选中触达 MinDate |
| `MaxDateReached` | Direct | `RoutedEventArgs` | 选中触达 MaxDate |

> **Why 不区分 SelectedDateChanged / DateSelected**：作为纯呈现层，`AvCalendarPanel` 每次值变化都"立即提交"（不像 `AvDatePicker` 有"内部状态 → 提交"两阶段）。`AvDatePicker` 监听 `AvCalendarPanel.DateSelected` 时，在内部转换为 `SelectedDateChanged`（`Source=UserClick`）和 `DateSelected`（用户确认时）。

### 13.5 AvCalendarPanel 模板结构

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_Root` | 面板根（背景/边框/阴影） |
| 标题行 | `Grid` | `PART_Header` | 标题行（与 AvDatePicker 共享） |
| 星期行 | `ItemsControl` | `PART_WeekdayRow` | 7 个星期缩写 |
| 周序号列（可选） | `ItemsControl` | `PART_WeekNumberColumn` | ISO 周号（`ShowWeekNumbers=true` 时显示） |
| 主网格 | `ItemsControl` | `PART_MainGrid` | 42 单元格（Date/Week）/ 12 月份（Month）/ 12 年份（Year） |
| 快捷栏 | `ItemsControl` | `PART_Shortcuts` | 快捷按钮集合 |

> **与 `AvDatePicker` 模板差异**：`AvCalendarPanel` 没有 `PART_TextBox` / `PART_TriggerButton` / `PART_Popup`（这些是"输入框"特有的）；`PART_PanelRoot` 改名为 `PART_Root`。

### 13.6 AvCalendarPanel 单元测试

`Av.DatePicker.Tests` 项目中，**至少 30 个 xUnit 测试** 覆盖以下场景：

| 测试类别 | 测试数 | 覆盖 |
|----------|--------|------|
| 属性默认值 | 5 | SelectedDate/DisplayMonth/DisplayMode/MinDate/MaxDate |
| SelectedDate 双向绑定 | 4 | 双向同步 / 约束夹紧 / 触发事件 |
| DisplayMonth 双向绑定 | 3 | 翻页 / 自动跟随 SelectedDate / 触发事件 |
| DisplayMode 切换 | 4 | Date/Week/Month/Year 切换 + 触发事件 |
| MinDate / MaxDate 约束 | 4 | 触界事件 / 自动夹紧 / MinDate>MaxDate 抛异常 |
| DisabledDates | 3 | 命中不可选 / ObservableCollection 响应 / 数量性能 |
| FirstDayOfWeek | 3 | Auto/Sunday/Monday 渲染顺序 / 切换重渲染 |
| Shortcuts | 4 | 内置枚举值 / 自定义 IDatePickerShortcutItem / 点击触发 / IsEnabled 禁用 |
| 键盘导航 | 6 | ↑↓←→ 移动 / PageUp/PageDown 翻月 / Home/End / Y/M 切换 / Esc 取消 |
| DateSelected 事件 | 2 | 点击单元格触发 / 快捷触发 |

**合计**：**38 个测试**（任务 C1.2 目标 30+，实际 38）。

---

## 14. 国际化

`AvDatePicker` 通过 `Av.I18N` 框架支持多语言。**所有用户可见文本**都通过 i18n 解析，包括：星期行、月份名、"今天"按钮、"清空"按钮、快捷按钮、Title 格式。

### 14.1 内置语言

| Culture | 资源 Key 前缀 | 适用区域 |
|---------|---------------|----------|
| `zh-CN` | `Av.I18N.DatePicker.zh-CN` | 简体中文（中国大陆） |
| `en-US` | `Av.I18N.DatePicker.en-US` | 英语（美国） |
| `ja-JP` | `Av.I18N.DatePicker.ja-JP` | 日语（日本）（v1.0 计划） |

> **当前实现**（C1.4 阶段）：`zh-CN` + `en-US` 全部内置；`ja-JP` 计划 v1.1。

### 14.2 资源 Key 完整列表

#### 星期行（7 项）

| 资源 Key | zh-CN | en-US |
|----------|-------|-------|
| `Av.I18N.DatePicker.Weekday.Sunday` | 日 | Sun |
| `Av.I18N.DatePicker.Weekday.Monday` | 一 | Mon |
| `Av.I18N.DatePicker.Weekday.Tuesday` | 二 | Tue |
| `Av.I18N.DatePicker.Weekday.Wednesday` | 三 | Wed |
| `Av.I18N.DatePicker.Weekday.Thursday` | 四 | Thu |
| `Av.I18N.DatePicker.Weekday.Friday` | 五 | Fri |
| `Av.I18N.DatePicker.Weekday.Saturday` | 六 | Sat |

> **缩写 vs 全称**：v1.0 固定使用缩写（1 字 / 3 字母）。v1.1 计划提供 `WeekdayDisplayMode` 属性（`Short` / `Long`）。

#### 月份名（12 项）

| 资源 Key | zh-CN | en-US |
|----------|-------|-------|
| `Av.I18N.DatePicker.Month.January` | 1 月 | January |
| `Av.I18N.DatePicker.Month.February` | 2 月 | February |
| ...（12 项） | | |
| `Av.I18N.DatePicker.Month.December` | 12 月 | December |

> **完整月份名（用于 DisplayMode=Month 视图）**：

| 资源 Key | zh-CN | en-US |
|----------|-------|-------|
| `Av.I18N.DatePicker.MonthLong.January` | 一月 | January |
| `Av.I18N.DatePicker.MonthLong.February` | 二月 | February |
| ...（12 项） | | |
| `Av.I18N.DatePicker.MonthLong.December` | 十二月 | December |

#### 按钮 / 快捷（10 项）

| 资源 Key | zh-CN | en-US |
|----------|-------|-------|
| `Av.I18N.DatePicker.Button.Today` | 今天 | Today |
| `Av.I18N.DatePicker.Button.Clear` | 清空 | Clear |
| `Av.I18N.DatePicker.Shortcut.Today` | 今天 | Today |
| `Av.I18N.DatePicker.Shortcut.Yesterday` | 昨天 | Yesterday |
| `Av.I18N.DatePicker.Shortcut.ThisWeek` | 本周 | This Week |
| `Av.I18N.DatePicker.Shortcut.LastWeek` | 上周 | Last Week |
| `Av.I18N.DatePicker.Shortcut.ThisMonth` | 本月 | This Month |
| `Av.I18N.DatePicker.Shortcut.LastMonth` | 上月 | Last Month |
| `Av.I18N.DatePicker.Shortcut.Last7Days` | 近 7 天 | Last 7 Days |
| `Av.I18N.DatePicker.Shortcut.Last30Days` | 近 30 天 | Last 30 Days |

#### 标题格式（2 项）

| 资源 Key | zh-CN | en-US | 说明 |
|----------|-------|-------|------|
| `Av.I18N.DatePicker.Header.DateMode` | `{0:yyyy 年 M 月}` | `{0:MMMM yyyy}` | DisplayMode=Date 时标题 |
| `Av.I18N.DatePicker.Header.YearMode` | `{0:yyyy 年}` | `{0:yyyy}` | DisplayMode=Month/Year 时标题 |

> **格式占位符 `{0}`**：替换为 `DisplayMonth` 实际值。

### 14.3 Culture 切换

```csharp
// 切换应用语言
AvI18N.CurrentCulture = new CultureInfo("en-US");

// 重新渲染所有 DatePicker（应用层）
foreach (var picker in FindAllDatePickers())
    picker.RequestCultureRefresh();
```

或通过 Avalonia 11 标准的 `LocalizationProvider`：

```xml
<Application.RequestedCulture>en-US</Application.RequestedCulture>
```

### 14.4 自定义语言扩展

业务方可通过 `AvI18N.Register("zh-TW", new Dictionary<string, string> { ... })` 注册自定义语言。

```csharp
// 注册 zh-TW 资源
AvI18N.Register("zh-TW", "Av.I18N.DatePicker", new Dictionary<string, string>
{
    ["Weekday.Sunday"] = "日",
    ["Weekday.Monday"] = "一",
    // ...
    ["Button.Today"] = "今天",
    ["Button.Clear"] = "清除",
    // ...
});

// 应用
AvI18N.CurrentCulture = new CultureInfo("zh-TW");
```

### 14.5 本地化文件路径

- `Av.DatePicker/Resources/I18N/zh-CN.json` —— 简体中文（30 个 Key）
- `Av.DatePicker/Resources/I18N/en-US.json` —— 英语（30 个 Key）
- `Av.DatePicker/Resources/I18N/ja-JP.json` —— 日语（v1.1）

---

## 15. 无障碍（Accessibility）

`AvDatePicker` 遵循 WCAG 2.1 AA 标准，提供完整的键盘可达性、屏幕阅读器支持、高对比度模式。

### 15.1 自动化属性

| 属性 | 来源 | 用途 |
|------|------|------|
| `AutomationProperties.Name` | `Placeholder` 或控件 `Name` | 屏幕阅读器朗读（如"请选择日期"） |
| `AutomationProperties.HelpText` | `ErrorMessage`（`HasError=true` 时） | 错误描述 |
| `AccessibilityRole` | `ComboBox` | UIA Role（最接近的模式） |
| `AccessibilityValue.Value` | `DisplayText` | UIA Value |
| `AccessibilityValue.IsReadOnly` | `IsReadOnly` | UIA IsReadOnly |
| `AccessibilityValue.IsEnabled` | `IsEnabled` | UIA IsEnabled |
| `AccessibilityLiveSetting` | `Polite` | 选中变更时朗读新值 |

> **v1.0 决策**：`AccessibilityRole` 使用 `ComboBox`（UIA 没有专门的 DatePicker 类型；与 WPF/WinUI 行为一致）。

### 15.2 屏幕阅读器朗读示例

| 状态 | 朗读内容（zh-CN） |
|------|-------------------|
| 默认聚焦 | "请选择日期，输入框" |
| 已选中 2026-07-06 | "2026-07-06，输入框" |
| Popup 打开 | "日历弹出" |
| 焦点在 7 号 | "7，今天，2026 年 7 月" |
| 焦点在 6 号（非今日） | "6，2026 年 7 月" |
| 焦点在跨月 30 号 | "30，6 月，跨月" |
| 焦点在禁用日 | "8，禁用" |
| 错误态 | "2026-07-06，无效日期，出生日期不能晚于今天" |

### 15.3 键盘可达性

- **输入框**：标准文本输入框键盘（实际只读，但 Enter/Space/F4 可触发）
- **触发按钮**：`Tab` / `Shift+Tab` 可达；`Enter` / `Space` 打开 Popup
- **弹出层**：
  - 7 列 6 行的日期网格（`↑↓←→` 移动焦点）
  - `PageUp` / `PageDown` 翻月
  - `Home` / `End` 跳月初/月末
  - `Enter` 确认 / `Esc` 取消
  - `Y` / `M` 切换视图模式
- **快捷栏**：`Tab` / `Shift+Tab` / `←` / `→` 循环 / `Enter` 触发

### 15.4 高对比度模式

`Av.Theme` 在系统启用高对比度时自动将以下元素调整为高对比度配色：

- 面板边框：4px 宽实线
- 触发按钮：4px 描边
- 日期单元格：`:selected` 态使用 4px 反色描边
- 今日圆环：2px 描边
- 跨月日期：透明度 70%（默认 50%）

### 15.5 触摸可达性

| 元素 | 最小触摸目标 |
|------|--------------|
| 触发按钮 | 44×44 px（Apple HIG / Material Design 标准） |
| 日期单元格 | 36×36 px（MD 尺寸） |
| 快捷按钮 | 80×40 px |
| Prev/Next 按钮 | 44×44 px |

> v1.0 在桌面/笔记本触摸场景验证；手机端 v1.1 计划提供专门的 `Mobile Mode`（更大单元格 + 底部抽屉式 Popup）。

### 15.6 焦点指示器

- 输入框：`:focus-within` 时 2px 主色边框 + 2px 半透明外光晕
- 触发按钮：`:focus` 时 2px 主色描边
- 日期单元格：`:focus` 时 2px 主色描边
- 快捷按钮：`:focus` 时 2px 主色描边

---

## 16. 与 FormItem 集成契约

`AvDatePicker` 可作为 `AvFormItem.Control` 嵌入；集成时遵循与 `AvNumberInput` / `AvSelect` 一致的契约。

### 16.1 数据流

```
FormItem
  ├─ Label="出生日期"     ─→ DatePicker.Placeholder (可选覆盖)
  ├─ Required="True"     ─→ DatePicker.IsClearable 联动（可选）
  ├─ HasError="True"     ─→ DatePicker.HasError="True"
  ├─ ErrorMessage="…"    ─→ DatePicker.ErrorMessage="…"
  └─ Value               ─→ DatePicker.SelectedDate (双向)
```

### 16.2 校验联动

```xml
<AvFormItem Label="出生日期"
             HasError="{Binding HasBirthDateError}"
             ErrorMessage="{Binding BirthDateError}">
    <AvFormItem.Control>
        <AvDatePicker SelectedDate="{Binding BirthDate, Mode=TwoWay}"
                      MinDate="1900-01-01"
                      MaxDate="{Binding Today}"
                      HasError="{Binding HasBirthDateError, Mode=OneWay}"
                      ErrorMessage="{Binding BirthDateError, Mode=OneWay}" />
    </AvFormItem.Control>
</AvFormItem>
```

`AvDatePicker` 不主动触发 `FormItem.Validate()`；校验由 ViewModel 负责。`SelectedDate` 变化时通过 `FormItem.Value` 通知触发校验。

### 16.3 必填校验

`FormItem.Required` 对 `AvDatePicker` 表现为"是否必须选中"：

```xml
<!-- 必填：用户必须选择日期 -->
<AvFormItem Label="出生日期" Required="True">
    <AvFormItem.Control>
        <AvDatePicker SelectedDate="{Binding BirthDate, Mode=TwoWay}" />
    </AvFormItem.Control>
</AvFormItem>
```

ViewModel 中：

```csharp
[Required(ErrorMessage = "请选择出生日期")]
public DateTime? BirthDate { get; set; }
```

> **注意**：`[Required]` 对 `DateTime?` 校验"不为 null"；若业务要求"必须是过去日期"，需自定义 `ValidationAttribute` 或在 ViewModel 中手动校验。

### 16.4 FormItem 的 AvTextBox 分支

`Av.FormItem` 内部在 `GetControlValue` / `ApplyBindingByControlType` 字典中需新增 `Av.DatePicker.Controls.AvDatePicker` 分支：

```csharp
// Av.FormItem/Controls/FormItem.cs
private static readonly Dictionary<Type, string> _valuePropertyMap = new()
{
    [typeof(AvTextBox)] = nameof(AvTextBox.Text),
    [typeof(AvNumberInput)] = nameof(AvNumberInput.Value),
    [typeof(AvDatePicker)] = nameof(AvDatePicker.SelectedDate),  // 新增
    [typeof(AvSelect)] = nameof(AvSelect.SelectedValue),          // 已有
    // ...
};
```

> **v1.0 注意**：`FormItem` 内置的 `IDataAnnotations` 校验器对 `DateTime?` 类型的 `[Required]` 校验已支持；`[Range]` 校验（`MinDate` / `MaxDate` 替代）需手动在 ViewModel 中实现。

### 16.5 错误态行为

`HasError=true` 时：

- `PART_Root` 边框切换为 `Av.Brush.DatePicker.Border.Error` 颜色
- 触发 `:error` 伪类
- 不打开 Popup（即使点击触发按钮）；但 `IsDropDownOpen` 仍可由代码设置（不限制）
- `SelectedDate` 仍可修改（用户可纠错）

---

## 17. 与 AvSelect 集成

`AvDatePicker` 与 `AvSelect` 通过 `AvFormItem` 协同工作，常见模式有 **3 种**：

### 17.1 模式 A：DatePicker 直接嵌入 FormItem（推荐）

```xml
<AvFormItem Label="出生日期">
    <AvFormItem.Control>
        <AvDatePicker SelectedDate="{Binding BirthDate, Mode=TwoWay}" />
    </AvFormItem.Control>
</AvFormItem>
```

### 17.2 模式 B：DatePicker + AvSelect 联动（条件筛选）

业务场景：根据"日期范围"或"预设时间段"切换 DatePicker 的 MinDate / MaxDate。

```xml
<AvSelect ItemsSource="{Binding DateRangePresets}"
          SelectedValue="{Binding DateRangePreset, Mode=TwoWay}"
          Placeholder="选择时间范围" />

<AvDatePicker SelectedDate="{Binding SelectedDate, Mode=TwoWay}"
              MinDate="{Binding EffectiveMinDate}"
              MaxDate="{Binding EffectiveMaxDate}" />
```

```csharp
public DateTime? EffectiveMinDate => DateRangePreset switch
{
    "近 7 天" => DateTime.Today.AddDays(-7),
    "近 30 天" => DateTime.Today.AddDays(-30),
    "本季度" => new DateTime(Today.Year, (Today.Month - 1) / 3 * 3 + 1, 1),
    _ => null,
};
```

### 17.3 模式 C：Select 替代 DatePicker（简单选择）

若只需选择"今天/昨天/本周"，可使用 `AvSelect` 替代 `AvDatePicker`：

```xml
<AvSelect ItemsSource="{Binding QuickDateOptions}"
          SelectedValue="{Binding SelectedQuickDate, Mode=TwoWay}"
          DisplayMemberPath="Label"
          ValueMemberPath="Date" />
```

```csharp
public record QuickDateOption(string Label, DateTime Date);

public ObservableCollection<QuickDateOption> QuickDateOptions { get; } = new()
{
    new("今天", DateTime.Today),
    new("昨天", DateTime.Today.AddDays(-1)),
    new("本周一", GetThisWeekStart()),
    // ...
};
```

> **何时用 AvSelect、何时用 AvDatePicker**：
> - **AvDatePicker**：需要自由选择任意日期，或需要日期范围（MinDate/MaxDate）
> - **AvSelect**：只有少量固定选项（≤ 10 个），或选项语义不连续（"今天/明天/后天" vs 任意日期）

### 17.4 DataGrid 筛选器集成

`AvDatePicker` 经常作为 `AvDataGrid` 列筛选器使用：

```xml
<AvDataGrid ItemsSource="{Binding Orders}">
    <AvDataGrid.Columns>
        <AvDataGridTextColumn Header="订单日期" Binding="{Binding OrderDate}" />
    </AvDataGrid.Columns>

    <AvDataGrid.Filters>
        <AvDataGridColumnFilter Column="OrderDate" Header="日期筛选">
            <AvDataGridColumnFilter.Editor>
                <AvDatePicker SelectedDate="{Binding FilterValue, Mode=TwoWay}"
                              MinDate="2020-01-01" />
            </AvDataGridColumnFilter.Editor>
        </AvDataGridColumnFilter>
    </AvDataGrid.Filters>
</AvDataGrid>
```

> **v1.0 决策**：`AvDataGridColumnFilter.Editor` 仅支持 `TemplatedControl`；`AvDatePicker` 作为 editor 时由 `DataGridRule` 提供默认值（参考 `AvSelect` editor 模式）。

---

## 18. 单元测试矩阵

`Av.DatePicker.Tests` 项目至少需要 **80+ 个 xUnit 测试**（C1.2 + C1.3 + C1.4 累计），覆盖以下矩阵。

### 18.1 属性默认值（15 个）

| 属性 | 测试数 | 覆盖 |
|------|--------|------|
| `SelectedDate` | 2 | null 默认 / DateTime 接受 |
| `DisplayMonth` | 2 | Today 默认 / 仅年月部分生效 |
| `DisplayMode` | 1 | Date 默认 |
| `Format` | 1 | yyyy-MM-dd 默认 |
| `MinDate` / `MaxDate` | 2 | null 默认 / setter 接受 |
| `DisabledDates` | 1 | null 默认 |
| `FirstDayOfWeek` | 1 | Auto 默认 |
| `ShowToday` | 1 | true 默认 |
| `IsClearable` | 1 | false 默认 |
| `IsDropDownOpen` | 1 | false 默认 |
| `Placeholder` | 1 | null 默认 |
| `Shortcuts` | 1 | null 默认 |

### 18.2 SelectedDate 双向绑定与约束（12 个）

| 场景 | 测试数 |
|------|--------|
| 受控：外部设值 → DatePicker 反映 | 2 |
| 受控：DatePicker 改变 → 事件触发 | 2 |
| 约束：MinDate 越界 → 自动夹紧 + 触发 MinDateReached | 2 |
| 约束：MaxDate 越界 → 自动夹紧 + 触发 MaxDateReached | 2 |
| 约束：DisabledDates 命中 → 拒绝设值 | 2 |
| 约束：MinDate > MaxDate → 抛 ArgumentException | 1 |
| 时分秒归零：传入 `2026-07-06 14:30:00` → 存为 `2026-07-06 00:00:00` | 1 |

### 18.3 DisplayMonth 行为（6 个）

| 场景 | 测试数 |
|------|--------|
| 默认跟随 Today | 1 |
| 跟随 SelectedDate（自动同步） | 1 |
| 翻月：PageUp / PageDown | 1 |
| 翻年：Shift+PageUp / Shift+PageDown | 1 |
| 触发 MonthChanged 事件 + MonthDelta | 1 |
| 超出范围：MinDate 年 / MaxDate 年 | 1 |

### 18.4 DisplayMode 切换（6 个）

| 场景 | 测试数 |
|------|--------|
| Date → Week | 1 |
| Week → Month | 1 |
| Month → Year | 1 |
| Year → Date | 1 |
| 触发 DisplayModeChanged 事件 | 1 |
| SelectedDate 跨模式保留 | 1 |

### 18.5 FirstDayOfWeek（4 个）

| 场景 | 测试数 |
|------|--------|
| Auto：根据 CurrentCulture 推断 | 1 |
| Sunday：周日为首 | 1 |
| Monday：周一为首 | 1 |
| Saturday：周六为首 | 1 |

### 18.6 Format 解析（5 个）

| 场景 | 测试数 |
|------|--------|
| `yyyy-MM-dd` 解析 | 1 |
| `yyyy/MM/dd` 解析 | 1 |
| `dd/MM/yyyy` 解析（欧式） | 1 |
| 非法格式 → 触发 ParseError | 1 |
| 格式切换时 DisplayText 重新生成 | 1 |

### 18.7 DisabledDates（4 个）

| 场景 | 测试数 |
|------|--------|
| 集合命中不可选 | 1 |
| ObservableCollection 增量更新 | 1 |
| 10000+ 元素性能（< 10ms 查询） | 1 |
| 跨月日期与 DisabledDates 共存 | 1 |

### 18.8 Shortcuts（6 个）

| 场景 | 测试数 |
|------|--------|
| 内置枚举值：Today / Yesterday / ThisWeek | 2 |
| 自定义 IDatePickerShortcutItem | 2 |
| 点击触发 SelectedDate 变更 + 关闭 Popup | 1 |
| IsEnabled=false 时按钮禁用 | 1 |

### 18.9 键盘交互（10 个）

| 场景 | 测试数 |
|------|--------|
| 输入框 Enter → 打开 Popup | 1 |
| 输入框 Delete → 清空（IsClearable=true） | 1 |
| 面板 ↑↓←→ 移动焦点 | 4 |
| 面板 PageUp / PageDown 翻月 | 1 |
| 面板 Home / End 跳月初/月末 | 1 |
| 面板 Esc 取消 + 关闭 Popup | 1 |
| 面板 Y / M 切换视图模式 | 1 |

### 18.10 事件触发（8 个）

| 事件 | 测试数 | 覆盖 |
|------|--------|------|
| `SelectedDateChanged` | 3 | 立即触发 / Source 枚举 / IsUserInitiated |
| `DateSelected` | 2 | 用户确认时触发 / Source 枚举 |
| `MonthChanged` | 1 | 翻月触发 |
| `DisplayModeChanged` | 1 | 模式切换触发 |
| `DropDownOpened` / `DropDownClosed` | 1 | 开关 Popup 各触发一次 |

### 18.11 AvCalendarPanel 独立测试（30+ 个，见 §13.6）

> **测试总数目标**：**80+ 个**（C1.2: 30+ / C1.3: 30+ / C1.4: 20+）。

### 18.12 集成测试（10 个）

| 场景 | 测试数 |
|------|--------|
| AvFormItem 集成（值 + 校验） | 3 |
| AvSelect 联动（条件筛选） | 2 |
| AvDataGrid 筛选器 | 2 |
| 主题切换（Light → Dark） | 1 |
| 国际化（zh-CN → en-US） | 1 |
| 视觉回归（黄金图片对比，可选） | 1 |

---

## 19. Demo 11 区规划

`Gallery/Views/DatePickerDemo/DatePickerDemoView.axaml` 必须覆盖 **`AvDatePicker` 全部公开属性**，按以下 **11 个 Demo 区** 规划（C1.4 阶段实现）。

### 19.1 区 1：基础用法

**目标属性**：`SelectedDate` / `Placeholder` / `Format` / `Size` / `Variant`

```
┌─────────────────────────────────────────────┐
│  基础用法                                    │
│  ────────                                   │
│  [选择日期 _________________ 📅 ▼]          │  ← Placeholder
│  [2026-07-06 ________________ 📅 ▼]         │  ← SelectedDate
│  [2026/07/06 ________________ 📅 ▼]         │  ← Format=yyyy/MM/dd
│  [06/07/2026 ________________ 📅 ▼]         │  ← Format=dd/MM/yyyy
│  [2026年07月06日 _____________ 📅 ▼]        │  ← Format=yyyy年MM月dd日
│                                             │
│  [XS] [SM] [MD] [LG]                       │  ← Size 4 档切换
│  [Outline] [Filled] [Underline]             │  ← Variant 3 种切换
└─────────────────────────────────────────────┘
```

### 19.2 区 2：DisplayMode 多视图

**目标属性**：`DisplayMode` (Date/Week/Month/Year)

```
┌─────────────────────────────────────────────┐
│  DisplayMode 多视图                         │
│  ──────────────                             │
│  [单日 Date ▼]   [日历面板]                 │
│  [整周 Week ▼]   [日历面板]                 │
│  [整月 Month ▼]  [日历面板]                 │
│  [整年 Year ▼]   [日历面板]                 │
└─────────────────────────────────────────────┘
```

> 切换 DisplayMode 时通过 `TransitioningContentControl` 播放 100ms 淡入淡出。

### 19.3 区 3：范围限制 MinDate / MaxDate

**目标属性**：`MinDate` / `MaxDate` / `MinDateReached` / `MaxDateReached`

```
┌─────────────────────────────────────────────┐
│  范围限制                                    │
│  ────────                                   │
│  Min: [2000-01-01]   Max: [2030-12-31]     │
│  [选择日期 _________________ 📅 ▼]          │  ← 2000 ~ 2030
│                                             │
│  触界事件：                                  │
│  [监听 MinDateReached] [监听 MaxDateReached] │
│  事件触发: [无]                             │
└─────────────────────────────────────────────┘
```

### 19.4 区 4：DisabledDates 禁用日期

**目标属性**：`DisabledDates` (ObservableCollection)

```
┌─────────────────────────────────────────────┐
│  禁用日期                                    │
│  ────────                                   │
│  节假日: [+ 春节] [+ 国庆] [+ 中秋]         │
│  [2026-07-06 _________________ 📅 ▼]        │  ← 已选 7-6
│  节假日在日历中显示为灰色 + 不可点击         │
│                                             │
│  命中次数: 0  ← 监听 SelectedDate 拒绝事件  │
└─────────────────────────────────────────────┘
```

### 19.5 区 5：FirstDayOfWeek 周首日

**目标属性**：`FirstDayOfWeek` (Auto / Sunday / Monday / Saturday)

```
┌─────────────────────────────────────────────┐
│  周首日                                      │
│  ──────                                     │
│  [Auto ▼]   [日历面板]                      │
│  [Sunday ▼] [日历面板]                      │  ← 日 一 二 三 四 五 六
│  [Monday ▼] [日历面板]                      │  ← 一 二 三 四 五 六 日
│  [Saturday ▼] [日历面板]                    │  ← 六 日 一 二 三 四 五
└─────────────────────────────────────────────┘
```

### 19.6 区 6：IsClearable + Shortcuts

**目标属性**：`IsClearable` / `Shortcuts` / `ShowToday` / 触发事件

```
┌─────────────────────────────────────────────┐
│  增强可用性                                  │
│  ─────────                                  │
│  ☑ IsClearable  ☑ ShowToday                 │
│  ☑ Shortcuts: [Today, Yesterday, ThisWeek,  │
│               LastMonth]                    │
│  [2026-07-06 _________________ 📅 × ▼]      │  ← 显示清空按钮
│                                             │
│  [打开] → 日历 + 标题栏"今天" + 快捷栏       │
└─────────────────────────────────────────────┘
```

### 19.7 区 7：FormItem 集成 + 校验

**目标属性**：`AvFormItem` 集成 / `HasError` / `ErrorMessage`

```xml
<AvFormItem Label="出生日期" Required="True"
             HasError="{Binding HasError}"
             ErrorMessage="{Binding Error}">
  <AvDatePicker SelectedDate="{Binding BirthDate, Mode=TwoWay}"
                MinDate="1900-01-01"
                MaxDate="{Binding Today}"
                HasError="{Binding HasError, Mode=OneWay}"
                ErrorMessage="{Binding Error, Mode=OneWay}" />
</AvFormItem>
```

**显示**：表单 1（正确填写）+ 表单 2（错误状态）+ 提交按钮触发校验。

### 19.8 区 8：键盘交互

**目标属性**：键盘行为可视化

```
┌─────────────────────────────────────────────┐
│  键盘交互                                    │
│  ────────                                   │
│  [打开] → 焦点: PART_PrevButton             │
│  [M] → 切换到月视图                          │
│  [Y] → 切换到年视图                          │
│  [D] → 切换到日视图                          │
│  [T] → 跳到今日                              │
│  [Esc] → 关闭 Popup                          │
│  [Enter] → 确认选择                          │
└─────────────────────────────────────────────┘
```

> 实时显示当前焦点元素（通过 `FocusManager`）。

### 19.9 区 9：受控 + 双向绑定

**目标属性**：受控/非受控对比

```xml
<!-- 受控 -->
<AvDatePicker SelectedDate="{Binding CtrlDate, Mode=TwoWay}"
              DisplayMonth="{Binding CtrlMonth, Mode=TwoWay}" />
<TextBlock Text="{Binding CtrlDate, StringFormat='{}{0:yyyy-MM-dd}'}" />

<!-- 非受控 -->
<AvDatePicker SelectedDate="2026-07-06" />
<Button Click="ResetUncontrolled">重置为 2026-07-06</Button>
```

### 19.10 区 10：主题切换

**目标属性**：`ThemeVariant` 切换 + `TodayHighlightBrush` 自定义

```xml
<ToggleSwitch IsChecked="{Binding IsDark, Mode=TwoWay}"
              OnContent="Dark" OffContent="Light" />
<AvDatePicker SelectedDate="2026-07-06" />
<AvDatePicker SelectedDate="2026-07-06" TodayHighlightBrush="Orange" />
```

### 19.11 区 11：国际化

**目标属性**：Culture 切换

```xml
<AvSelect ItemsSource="{Binding Cultures}"
          SelectedValue="{Binding Culture, Mode=TwoWay}" />
<AvDatePicker SelectedDate="2026-07-06" />
<AvDatePicker SelectedDate="2026-07-06" Shortcuts="{Binding Shortcuts}" />
```

切换 `zh-CN` / `en-US` / `ja-JP` 时所有文字（星期/月份/按钮/快捷）实时切换。

---

## 20. 迁移指南

### 20.1 从 Avalonia 原生 `DatePicker` 迁移

Avalonia 内置 `DatePicker`（`Avalonia.Controls.DatePicker`）是早期版本提供的简单日期选择器，与 `AvDatePicker` 的差异如下：

| 维度 | Avalonia DatePicker | AvDatePicker |
|------|---------------------|---------------|
| 程序集 | `Avalonia.Controls` | `Av.DatePicker` |
| 命名空间 | `Avalonia.Controls` | `Av.DatePicker.Controls` |
| SelectedDate | `DateTime?` | `DateTime?` ✅ 一致 |
| SelectedDateChanged 事件 | ✅ | ✅（同名） |
| 主题 | 内置 Simple 主题 | Av.Theme 主题系统（Light/Dark + 主题切换） |
| Format | 固定 `d`（短日期） | 自定义（`Format` 属性） |
| MinDate / MaxDate | ✅ | ✅（同名，行为一致） |
| DisabledDates | ❌ 无 | ✅ `IList<DateTime>` |
| DisplayMode | 仅 Date | Date/Week/Month/Year |
| FirstDayOfWeek | ❌ | ✅ Auto/Sunday/Monday/Saturday |
| Shortcuts | ❌ | ✅ |
| AvFormItem 集成 | 需自定义 | ✅ 开箱即用 |
| 国际化 | 依赖 CurrentCulture | ✅ Av.I18N 框架 + 自定义资源 |
| AvTheme 主题切换 | ❌ | ✅ |

#### 迁移步骤

```xml
<!-- 1. 修改命名空间 -->
<!-- before -->
<DatePicker xmlns="https://github.com/avaloniaui"
            SelectedDate="{Binding Date}" />

<!-- after -->
<AvDatePicker xmlns="https://github.com/avaloniaui"
              xmlns:avdp="clr-namespace:Av.DatePicker.Controls;assembly=Av.DatePicker"
              SelectedDate="{Binding Date}" />
```

```csharp
// 2. 引用命名空间
using Av.DatePicker.Controls;  // 替换 using Avalonia.Controls; 中的 DatePicker 引用
```

```xml
<!-- 3. 主题（AvDatePicker 需 Av.Theme 主题） -->
<!-- Gallery/App.axaml -->
<Application.Styles>
  <StyleInclude Source="avrod:/Av.Theme/Themes/Generic.axaml" />
  <StyleInclude Source="avrod:/Av.DatePicker/Themes/Generic.axaml" />
</Application.Styles>
```

#### 行为差异

- **SelectedDateChanged 事件**：`Avalonia.DatePicker` 中使用 `EventPattern<DatePickerSelectedValueChangedEventArgs>`；`AvDatePicker` 使用 `EventHandler<DateChangedEventArgs>`。需要更新事件订阅代码：

```csharp
// before
datePicker.SelectedDateChanged += (s, e) =>
{
    Console.WriteLine($"New: {e.NewDate}");
};

// after
datePicker.SelectedDateChanged += (s, e) =>
{
    Console.WriteLine($"New: {e.NewDate}");  // ✅ EventArgs 字段名相同
};
```

- **Format 属性**：`Avalonia.DatePicker` 无 `Format` 属性（固定短日期）；`AvDatePicker` 默认 `yyyy-MM-dd`（ISO 8601），可自定义。

### 20.2 从 WPF `DatePicker` 迁移

WPF `DatePicker`（`System.Windows.Controls.DatePicker`）迁移到 `AvDatePicker` 需注意：

| 维度 | WPF DatePicker | AvDatePicker |
|------|----------------|---------------|
| 命名空间 | `System.Windows.Controls` | `Av.DatePicker.Controls` |
| SelectedDate | `DateTime?` | `DateTime?` ✅ |
| DisplayDate | `DateTime` | `DisplayMonth`（受控语义略有差异） |
| DisplayDateStart / DisplayDateEnd | `DateTime?` | `MinDate` / `MaxDate` |
| BlackoutDates | `CalendarBlackoutDatesCollection` | `DisabledDates: IList<DateTime>` |
| FirstDayOfWeek | `DayOfWeek`（DayOfWeek.Sunday = 0） | `FirstDayOfWeek` 枚举 |
| SelectedDateFormat | `DatePickerFormat.Short` / `Long` | `Format` 字符串 |
| 资源引用 | 静态 Resource | 动态 DynamicResource（推荐） |

#### 主要迁移点

```xml
<!-- before (WPF) -->
<DatePicker SelectedDate="{Binding Date}"
            DisplayDateStart="2000-01-01"
            DisplayDateEnd="2030-12-31"
            FirstDayOfWeek="Monday"
            SelectedDateFormat="Long" />

<!-- after (Avalonia Av) -->
<AvDatePicker SelectedDate="{Binding Date, Mode=TwoWay}"
              MinDate="2000-01-01"
              MaxDate="2030-12-31"
              FirstDayOfWeek="Monday"
              Format="yyyy年MM月dd日" />
```

### 20.3 从 MaterialDesignInXAML 的 DatePicker 迁移

```xml
<!-- before (MaterialDesign) -->
<materialDesign:DatePicker SelectedDate="{Binding Date}"
                           DisplayDateStart="2000-01-01" />

<!-- after (Av) -->
<AvDatePicker SelectedDate="{Binding Date, Mode=TwoWay}"
              MinDate="2000-01-01" />
```

### 20.4 迁移检查清单

- [ ] 命名空间从 `Avalonia.Controls` / `System.Windows.Controls` 切换到 `Av.DatePicker.Controls`
- [ ] 程序集引用从 `Avalonia.Controls` 切换到 `Av.DatePicker`
- [ ] `SelectedDate` 绑定改为 `Mode=TwoWay`（v1.0 必需）
- [ ] `BlackoutDates` 替换为 `DisabledDates`（IList<DateTime>）
- [ ] `FirstDayOfWeek` 类型从 `DayOfWeek` 改为 `FirstDayOfWeek` 枚举
- [ ] `SelectedDateFormat` 替换为 `Format` 字符串
- [ ] 添加 `Av.Theme` 主题引用
- [ ] 添加 `AvDatePicker/Themes/Generic.axaml` 样式引用
- [ ] 测试键盘交互（与原生 DatePicker 一致）
- [ ] 测试 `IsReadOnly` 行为（原 DatePicker 允许键盘文本编辑，AvDatePicker 强制只读）
- [ ] 测试 DisabledDates 集合变更监听（需 `INotifyCollectionChanged`）
- [ ] 测试 FormItem 集成（`Av.FormItem` 需新增 AvDatePicker 分支）

---

## 21. 常见问题

### 21.1 SelectedDate 设值无效

**症状**：`datePicker.SelectedDate = new DateTime(2030, 1, 1);` 看似不生效。

**原因**：值落在 `MaxDate` 范围外，被自动夹紧（`Source=MaxReached`）。

**解决**：

```csharp
// 检查 MaxDate
if (datePicker.MaxDate.HasValue && newValue > datePicker.MaxDate.Value)
{
    // 选项 1: 调整 MaxDate
    datePicker.MaxDate = newValue;
    datePicker.SelectedDate = newValue;

    // 选项 2: 强制设值（不推荐，绕过约束）
    // 暂不支持；v1.1 计划提供 `SetSelectedDateSilently()` 方法
}
```

### 21.2 Popup 无法关闭

**症状**：点击"今天"快捷后 Popup 仍打开。

**原因**：`IsDropDownOpen` 未正确设置为 false（v1.0 决策：快捷点击后**自动**关闭）。

**解决**：

```csharp
// 手动关闭
datePicker.IsDropDownOpen = false;
```

### 21.3 SelectedDate 与 DisplayMonth 不一致

**症状**：`SelectedDate=2026-07-06` 但 `DisplayMonth=2026-08-01`（看起来跳月了）。

**原因**：`DisplayMonth` 是受控属性，外部已显式设置。

**解决**：

```csharp
// 选项 1: DisplayMonth 不显式设置，让其自动跟随
datePicker.ClearValue(AvDatePicker.DisplayMonthProperty);

// 选项 2: 双向绑定（推荐）
datePicker.Bind(AvDatePicker.DisplayMonthProperty,
    new Binding("DisplayMonth") { Mode = BindingMode.TwoWay });
```

### 21.4 自定义 DisabledDates 不生效

**症状**：传入的 `IList<DateTime>` 不被识别为禁用。

**原因**：
- 集合未实现 `INotifyCollectionChanged`（v1.0 仅监听 `ObservableCollection<DateTime>`）
- 日期包含时分秒（v1.0 标准化为 0:00:00）

**解决**：

```csharp
// 方案 1: 使用 ObservableCollection
datePicker.DisabledDates = new ObservableCollection<DateTime>
{
    new DateTime(2026, 10, 1),  // 必须为 0:00:00
    new DateTime(2026, 10, 2),
};

// 方案 2: v1.0 决策：先用集合，再设置 SelectedDate
datePicker.DisabledDates = new List<DateTime> { ... };
datePicker.SelectedDate = DateTime.Today;  // 触发约束检查
```

### 21.5 主题切换后颜色没变

**症状**：`RequestedThemeVariant=Dark` 后，DatePicker 颜色未变。

**原因**：
- 模板中使用了 `StaticResource` 而非 `DynamicResource`
- `Av.Theme` 主题未正确注册

**解决**：

```xml
<!-- ✅ 正确 -->
<Border Background="{DynamicResource Av.Brush.DatePicker.Background}" />

<!-- ❌ 错误 -->
<Border Background="{StaticResource Av.Brush.DatePicker.Background}" />
```

### 21.6 IsReadOnly=false 后仍无法编辑文本

**症状**：尝试在输入框中输入"2026-07-07" 无效。

**原因**：`AvDatePicker` **强制** `IsReadOnly=true`（v1.0 决策，避免键盘直接编辑日期文本，必须通过面板选择）。

**解决**：

- **接受现状**：通过面板选择（推荐）
- **v1.1 计划**：开放 `IsKeyboardEditable` 属性，允许 `IsReadOnly=false` 时键盘直接编辑

### 21.7 国际化不生效

**症状**：切换到 en-US 后仍是中文。

**原因**：
- `Av.I18N` 未注册语言
- 控件未触发 `RequestCultureRefresh`

**解决**：

```csharp
// 注册语言（仅需一次）
AvI18N.Register("en-US", "Av.I18N.DatePicker", new Dictionary<string, string>
{
    ["Weekday.Sunday"] = "Sun",
    ["Button.Today"] = "Today",
    // ...
});

// 切换 + 触发刷新
AvI18N.CurrentCulture = new CultureInfo("en-US");
foreach (var picker in FindAllDatePickers())
    picker.RequestCultureRefresh();
```

### 21.8 与 AvTextBox 的 IsReadOnly 冲突

**症状**：在外部 `AvTextBox` 中使用 `IsReadOnly=false`，但 DatePicker 内部 AvTextBox 仍只读。

**原因**：DatePicker 内部 AvTextBox **强制** `IsReadOnly=true`，与外部无关。

**解决**：v1.0 不支持。v1.1 计划提供 `IsKeyboardEditable` 公开属性。

### 21.9 大量 DisabledDates 导致性能问题

**症状**：10000+ 节假日加载后，面板打开卡顿。

**原因**：`HashSet<DateTime>` 查询是 O(1)，但模板渲染仍需遍历 42 单元格 × 10000 集合 = 42 万次查询。

**解决**（v1.1 计划）：

```csharp
// v1.1 计划提供 DisabledDateEvaluator（函数式判断）
datePicker.DisabledDateEvaluator = date => IsHoliday(date);

// 自定义实现
public static class HolidayEvaluator
{
    public static bool IsHoliday(DateTime date)
    {
        // 业务逻辑：基于 Calendar 组件的节假日表
        return HolidayCache.IsHoliday(date);
    }
}
```

### 21.10 DateSelected 与 SelectedDateChanged 触发顺序

**问题**：哪个先触发？

**答案**：

| 场景 | 触发顺序 |
|------|----------|
| 用户点击单元格 | `SelectedDateChanged` 立即 → `DateSelected` 立即（同一个 dispatcher 周期） |
| 用户点击"今天"按钮 | `SelectedDateChanged` → `DateSelected` → 关闭 Popup |
| 代码设置 `SelectedDate` | `SelectedDateChanged` 立即（`DateSelected` 不触发） |
| 受控：用户操作 → 外部回写 | `SelectedDateChanged`（代码 Source=Unknown） |

### 21.11 主题切换后 SelectedDate 显示异常

**症状**：Dark 主题下，已选日期的背景色对比度不足。

**原因**：自定义 `TodayHighlightBrush` 在 Dark 下未适配。

**解决**：

```xml
<!-- 在 DatePicker.States.axaml 中通过 Selector.Match 适配 -->
<Style Selector="AvDatePicker:dark /template/ /CalendarItem[IsToday=True]">
  <Setter Property="Background" Value="{DynamicResource Av.Brush.DatePicker.Panel.Day.Background.Today.Dark}" />
</Style>
```

或使用**主题感知**的 `DynamicResource`（推荐）：

```xml
<Application.RequestedThemeVariant>Dark</Application.RequestedThemeVariant>
<ResourceInclude Source="avrod:/Av.Theme/Themes/Semantic/DatePicker.Dark.axaml" />
```

### 21.12 DateTime 与 DateTimeOffset

**问题**：`AvDatePicker` 使用 `DateTime` 还是 `DateTimeOffset`？

**答案**：v1.0 使用 `DateTime`（标准化为 UTC 0:00:00）。`DateTimeOffset` 计划 v1.1 通过 `SelectedDateOffset` 属性支持。

```csharp
// v1.0 推荐：业务侧在 ViewModel 中转换
public DateTimeOffset? BirthDateOffset
{
    get => BirthDate.HasValue ? new DateTimeOffset(BirthDate.Value, TimeSpan.Zero) : null;
    set => BirthDate = value?.UtcDateTime;
}
```

---

## 22. 版本历史

### v1.0.0（2026-07-06 · 规划中 · Task C1.1 文档先行）

**新增**：
- 14 个日期语义属性（`SelectedDate` / `DisplayMonth` / `DisplayMode` / `Format` / `MinDate` / `MaxDate` / `DisabledDates` / `FirstDayOfWeek` / `ShowToday` / `Placeholder` / `IsClearable` / `IsDropDownOpen` / `Shortcuts` / `TodayHighlightBrush`）
- 4 个枚举（`DatePickerMode` / `FirstDayOfWeek` / `CalendarView` / `DatePickerShortcut`）
- 9 个路由事件（`SelectedDateChanged` / `DateSelected` / `MonthChanged` / `DisplayModeChanged` / `DropDownOpened` / `DropDownClosed` / `MinDateReached` / `MaxDateReached` / `ParseError`）
- 7 个 DirectProperty（`IsToday` / `IsAtMinDate` / `IsAtMaxDate` / `IsValid` / `DisplayText` / `CommittedDate` / `EffectiveIsEnabled`）
- `AvCalendarPanel` 子控件（可独立使用）
- 14 个模板 PART
- 16 个伪类
- 41 个主题令牌（37 画刷 + 14 尺寸 + 6 时长 + 3 圆角 + 30+ i18n key）
- 内置 `zh-CN` / `en-US` 两套 i18n
- 完整键盘交互（输入框 / 面板 / 快捷栏 / 多视图）
- FormItem 集成 / AvSelect 联动 / DataGrid 筛选器集成
- Demo 11 区
- 80+ 单元测试（C1.2 + C1.3 + C1.4 累计）

**复用**：
- `AvTextBox`（14+ 视觉属性 + 3 个事件）
- `TextBoxSize` / `TextBoxVariant` 枚举
- Av.Theme 主题系统 + DynamicResource
- Av.Animation 动画基础设施

**已知限制**：
- `IsReadOnly=true` 强制（不允许键盘直接编辑日期文本）
- `Last7Days` / `Last30Days` 简化为单日（=今日）
- `MinDate > MaxDate` 时抛异常（不静默纠正）
- DisabledDates 仅监听 `ObservableCollection<DateTime>`（其他 `INotifyCollectionChanged` 实现需 v1.1）
- `DateTimeOffset` 不支持（v1.1 计划）
- `Mobile Mode` 不提供（v1.1 计划）

### v1.1.0（计划中 · 候选日期 2026 Q4）

**计划新增**：
- `IsKeyboardEditable` 属性（允许键盘直接编辑日期文本）
- `DateTimeOffset SelectedDateOffset` 支持
- `DisabledDateEvaluator` 函数式禁用判断
- `CalendarView.Decade` 年代视图
- `MobileMode` 移动端模式（更大单元格 + 底部抽屉）
- `IsSundayDisabled` 启用（v1.0 仅 AvCalendarPanel 暴露）
- `WeekdayDisplayMode` 缩写/全称切换
- `DisabledDatesPredicate` 异步判断（节假日 API 远程拉取）
- `MultiDateSelect` 多选模式（按住 Ctrl/Cmd 多选）
- `AvDateRangePicker` 父组件支持

**计划优化**：
- 大数据集 DisabledDates 渲染性能（虚拟化）
- 受控模式下松手前不触发 `SelectedDateChanged` 改为 `DateSelected`
- 跨平台触摸优化（WinUI / macOS / Linux GTK）

### v1.2.0（远期计划 · 2027 H1）

**候选**：
- `ICalendarLocale` 完整本地化接口（自定义月份名、星期名）
- 农历支持（ChineseCalendar / PersianCalendar 等）
- `QuickRangeSelector` 一键选择"7 天/30 天/季度"范围（与 AvDateRangePicker 联动）
- `AvDatePicker` 作为 `AvDataGrid` 单元编辑器（CellEditTemplate）
- 与 `AvSelect` 深度联动（AvSelect 改变预设 → AvDatePicker 改变 MinDate/MaxDate）
- 触觉反馈（移动端）

---

## 23. Demo 索引（5 场景 C1.4）

> **C1.4 范围**：C1.4 阶段交付 **5 个核心 Demo 场景**，覆盖最常用的 80% 使用场景；§19 描述的完整 11 区（多视图切换/FirstDayOfWeek/FormItem 集成/键盘交互可视化/受控双向绑定/主题切换/国际化）将在 v1.1 Demo 阶段补齐。

`Gallery/Views/DatePickerDemo/DatePickerDemoView.axaml` 包含以下 **5 个垂直区域**，按 5 大业务场景组织：

| 区 | 标题 | 核心属性 | 典型应用 |
|----|------|----------|----------|
| 1 | 基础用法 | `SelectedDate` / `Placeholder` / `Format` / `IsClearable` | 默认值 + 占位提示 + 清除按钮 |
| 2 | 限制范围 | `MinDate` / `MaxDate` / `DisplayMode` | 出生日期 + 周/月/年视图切换 |
| 3 | 禁用日期 | `DisabledDates` | 周末禁用 + 今日不可选 |
| 4 | 快捷选择 | `Shortcuts` + `DateSelected` 事件 | 报表时间窗（今天/本周/本月） |
| 5 | 自定义格式 | `Format` 多样化 | 中文 / 美式 / 周缩写格式 |

### 23.1 区 1：基础用法

**目标属性**：`SelectedDate`（受控双向绑定）/ `Placeholder`（占位提示）/ `Format`（默认 `yyyy-MM-dd`）/ `IsClearable`（清除按钮）

**展示控件**（4 个）：
1. **默认 DatePicker**（受控双绑 `SelectedDate`）
2. **仅 Placeholder**（无值时显示）
3. **`Format="yyyy-MM-dd"`**（显式指定格式，效果同默认）
4. **`IsClearable=True`**（输入框尾部显示 × 清除按钮）

**ViewModel 关键字段**：
```csharp
[ObservableProperty] private DateTime? _basicDate;          // 受控值
[ObservableProperty] private DateTime? _placeholderDate;     // 占位演示
[ObservableProperty] private DateTime? _formatDefaultDate;  // 显式 Format
[ObservableProperty] private DateTime? _clearableDate;      // IsClearable 演示
```

### 23.2 区 2：限制范围

**目标属性**：`MinDate` / `MaxDate`（可选范围夹紧）/ `DisplayMode`（`Date` / `Week` / `Month` / `Year` 4 种视图模式）

**展示控件**（4 个）：
1. **范围限制**：`MinDate=2020-01-01` / `MaxDate=2030-12-31`（出生日期场景）
2. **`DisplayMode=Date`**（日网格，默认）
3. **`DisplayMode=Week`**（整周选择）
4. **`DisplayMode=Month`**（整月选择）

> **Why 4 模式而非 4 个单独 DatePicker**：v1.0 已支持 `DisplayMode` 切换，Demo 通过 ComboBox 切换 `DisplayMode` 实时观察面板变化（避免 4 个实例占据 4 倍空间）。

### 23.3 区 3：禁用日期

**目标属性**：`DisabledDates`（`IList<DateTime>?`，用于节假日/已订满/已禁用日期）

**展示控件**（2 个）：
1. **周末禁用**：`DisabledDates` 包含本周末所有周六/周日（动态生成当前月 ±2 周）
2. **今日不可选**：`DisabledDates = { DateTime.Today }`（演示"过往日期不可选"场景）

**ViewModel 关键字段**：
```csharp
[ObservableProperty] private ObservableCollection<DateTime> _weekendDisabled = new();
[ObservableProperty] private ObservableCollection<DateTime> _todayDisabled = new() { DateTime.Today };
```

### 23.4 区 4：快捷选择

**目标属性**：`Shortcuts`（`IList<object>?`）+ 订阅 `DateSelected` 事件

**展示控件**（1 个 + 1 个日志面板）：
1. **含 Shortcuts 的 DatePicker**：`Shortcuts = { DatePickerShortcut.Today, DatePickerShortcut.Yesterday, DatePickerShortcut.ThisWeek, DatePickerShortcut.LastWeek, DatePickerShortcut.ThisMonth, DatePickerShortcut.LastMonth }`（6 个预置快捷入口）
2. **DateSelected 事件日志面板**：以 `TextBlock` 滚动展示 `old=... → new=...` 历史

**ViewModel 关键字段**：
```csharp
public ObservableCollection<object> CommonShortcuts { get; } = new()
{
    DatePickerShortcut.Today,
    DatePickerShortcut.Yesterday,
    DatePickerShortcut.ThisWeek,
    DatePickerShortcut.LastWeek,
    DatePickerShortcut.ThisMonth,
    DatePickerShortcut.LastMonth
};

[ObservableProperty] private string _shortcutLog = "等待用户操作…";
public void OnShortcutDateSelected(object? sender, DateChangedEventArgs e)
{
    ShortcutLog = $"[{DateTime.Now:HH:mm:ss}] DateSelected: {e.OldDate:yyyy-MM-dd} → {e.NewDate:yyyy-MM-dd} ({e.ChangeSource})";
}
```

### 23.5 区 5：自定义格式

**目标属性**：`Format`（`string`，C# `DateTime.ToString` 格式串）

**展示控件**（4 个）：
1. **ISO 标准**：`Format="yyyy-MM-dd"` → `2026-07-07`
2. **中文格式**：`Format="yyyy年MM月dd日"` → `2026年07月07日`
3. **美式格式**：`Format="MM/dd/yyyy"` → `07/07/2026`
4. **周缩写**：`Format="ddd, MMM d"` → `Tue, Jul 7`（依赖 CurrentCulture）

> **Format 与 SelectedDate 关系**：`Format` 仅影响显示文本，**不影响** `SelectedDate` 底层值；解析/回填均按 `Format` 双向转换。

### 23.6 5 场景属性覆盖总表

| 属性 | 区 1 | 区 2 | 区 3 | 区 4 | 区 5 | 覆盖率 |
|------|:----:|:----:|:----:|:----:|:----:|:------:|
| `SelectedDate` | ✅ | ✅ | ✅ | ✅ | ✅ | 5/5 |
| `Placeholder` | ✅ | | | | | 1/5 |
| `Format` | ✅ | | | | ✅ | 2/5 |
| `IsClearable` | ✅ | | | | | 1/5 |
| `MinDate` | | ✅ | | | | 1/5 |
| `MaxDate` | | ✅ | | | | 1/5 |
| `DisplayMode` | | ✅ | | | | 1/5 |
| `DisabledDates` | | | ✅ | | | 1/5 |
| `Shortcuts` | | | | ✅ | | 1/5 |
| `DateSelected` 事件 | | | | ✅ | | 1/5 |
| **5 区 Demo 总覆盖** | 4 | 3 | 2 | 2 | 1 | **14 项核心属性** |

> **未在 C1.4 Demo 覆盖的**：`Size`（4 档缩放）/ `Variant`（3 种样式）/ `FirstDayOfWeek`（4 种周首日）/ `ShowToday`（今日按钮）/ `TodayHighlightBrush`（今日画刷覆盖）/ `MonthChanged` / `DisplayModeChanged` / `DropDownOpened` / `DropDownClosed` / `MinDateReached` / `MaxDateReached` / `ParseError` 事件将在 v1.1 Demo 阶段补齐。

### 23.7 5 场景导航路径

```
Design 主页 → 左侧导航 "DatePicker 日期选择" 按钮 → DatePickerDemoView
   ├─ 区 1：基础（4 控件 + 双向绑定）
   ├─ 区 2：限制范围（4 控件 + DisplayMode ComboBox）
   ├─ 区 3：禁用日期（2 控件 + 动态 DisabledDates 集合）
   ├─ 区 4：快捷选择（1 控件 + 事件日志面板）
   └─ 区 5：自定义格式（4 控件 + 格式对比）
```

**顶部操作栏**：
- `返回` 按钮：导航回 Design 主页
- `填充示例` 按钮：填充所有 5 区受控字段为示例值（演示受控双绑）
- `清空全部` 按钮：清空所有受控字段（演示受控状态回写）

---

**文档结束**。后续 Task C1.2 起将按此文档实现控件骨架，本文档为需求单一来源。

> **下一步行动**：
> 1. C1.2 阶段在 `d:\Avalonia_Project\Design\Design\Av.DatePicker\Av.DatePicker.csproj` 建立 `Av.DatePicker` 独立项目
> 2. 实现 `AvCalendarPanel.cs`（继承 `TemplatedControl`，定义 §13.3 全部属性 + §13.4 全部事件 + 模板 PART 5 个）
> 3. 实现 `DatePicker.Enums.cs`（`DatePickerMode` / `FirstDayOfWeek` / `CalendarView` / `DatePickerShortcut` 4 个枚举）
> 4. 实现 `DatePicker.Events.cs`（`DateChangedEventArgs` / `MonthChangedEventArgs` / `DisplayModeChangedEventArgs` / `ParseErrorEventArgs` + `DateChangeSource` 枚举）
> 5. 在 `Av.DatePicker.Tests` 项目中增加 `AvCalendarPanel` 测试（≥30 个 xUnit 测试）
> 6. C1.3 阶段实现 `AvDatePicker.cs`（继承 `TemplatedControl`，组合持有 `AvTextBox` + `AvCalendarPanel` + `Popup`，定义 §2.1 全部 14 个属性 + §4 全部 9 个事件 + 模板 PART 14 个）
> 7. C1.4 阶段实现 `Av.Theme/Themes/Semantic/DatePicker.axaml` + DatePickerRule + Demo 5 区视图（参见 §23 Demo 索引）
>
> **C1.4 完成状态（2026-07-07）**：§5.5 主题切换支持 + §5.6 DatePickerRule 注册 + §23 Demo 索引（5 场景 C1.4）已写入本文档，详见各小节。





