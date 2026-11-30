# Av.DateRangePicker 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-19
> **状态**: 规划中（Task C4.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase C · 组件 C4 · Task C4.1 ~ C4.2
> **参考蓝本**: [Av.DatePicker.md](./Av.DatePicker.md)

> **本文档与 Av.DatePicker.md 高度同步**。`AvDateRangePicker` 在 `AvDatePicker` 基础上扩展**日期范围语义**（`StartDate` / `EndDate` / `Range`）、**双月历面板**、**范围快捷选项**（今天/本周/本月/最近7天/最近30天/自定义）。所有未在本文档显式扩展的属性**完全复用** `Av.DatePicker.md` 的定义。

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
10. [国际化](#10-国际化)
11. [无障碍（Accessibility）](#11-无障碍accessibility)
12. [与 FormItem 集成契约](#12-与-formitem-集成契约)
13. [单元测试矩阵](#13-单元测试矩阵)
14. [Demo 10 区规划](#14-demo-10-区规划)
15. [迁移指南](#15-迁移指南)
16. [常见问题](#16-常见问题)
17. [版本历史](#17-版本历史)

---

## 1. 概述

`AvDateRangePicker` 是 Av UI 设计系统的**日期范围选择**组件，提供选择**日期区间**的能力，UI 由"输入框 + 触发按钮 + 弹出式双月历面板"三部分组成。命名空间为 `Av.DatePicker.Controls`，程序集为 `Av.DatePicker`。

### 核心能力

- **日期范围**：`StartDate` / `EndDate`（均为 `DateTime?`，支持受控/非受控）
- **范围属性**：`Range` 便捷属性（`(DateTime Start, DateTime End)?` 元组）
- **格式化**：`Format` 控制显示文本（默认 `yyyy-MM-dd`，范围显示为 `yyyy-MM-dd ~ yyyy-MM-dd`）
- **范围限制**：`MinDate` / `MaxDate` 限制可选范围
- **禁用日期**：`DisabledDates` 提供不可选日期集合
- **最大跨度**：`MaxRangeDays` 限制最大选择天数（`null` 表示不限制）
- **双月历**：左侧显示上月/本月，右侧显示下月，支持跨月选择
- **快捷选择**：`Shortcuts` 提供预置快捷入口（"今天" / "昨天" / "本周" / "上周" / "本月" / "上月" / "近 7 天" / "近 30 天" / "自定义"）
- **清空**：`IsClearable` 显示"清空"按钮
- **FormItem 集成**：`Range` 触发 `FormItem.Validate()`；`HasError` / `ErrorMessage` 双向驱动
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用

### 视觉概览

```
┌───────────────────────────────────────────────┬──────┐
│ 2026-07-06 ~ 2026-07-13           ×            │ ▼    │   ← AvTextBox 区域 (PART_TextBox)
│                                               │      │   ← 触发按钮 (PART_TriggerButton)
└───────────────────────────────────────────────┴──────┘
        ↑ 点击触发按钮 → 打开 Popup
        ↓
   ┌─ Popup（PART_Popup）─────────────────────────────────────────┐
   │ ┌─ 双月历面板 ─────────────────────────────────────────┐    │
   │ │ ┌─ 左侧日历 ──────┐  ┌─ 右侧日历 ──────┐              │    │
   │ │ │  ‹  2026 年 7 月 │  │  2026 年 8 月  ›│              │    │
   │ │ │ ─────────────── │  │ ─────────────── │              │    │
   │ │ │ 日 一 二 三 四五六│  │ 日 一 二 三 四五六│              │    │
   │ │ │ 28 29 30  1  2  3│  │ 31  1  2  3  4  5│              │    │
   │ │ │  4  5  6 [7]  8  9│  │  6  7  8  9 10 11│              │    │
   │ │ │ 10 11 12 13 14 15│  │ 12 13 14 15 16 17│              │    │
   │ │ │16[17]18 19 20 21│  │ 18 19 20 21 22 23│              │    │
   │ │ │ ...              │  │ ...              │              │    │
   │ │ └──────────────────┘  └──────────────────┘              │    │
   │ │ ─────────────────────────────────────────────────────── │    │
   │ │ 快捷:  [今天]  [本周]  [本月]  [近7天]  [近30天]  [清空]│    │
   │ └─────────────────────────────────────────────────────────┘    │
   └────────────────────────────────────────────────────────────────┘
```

### 交互流程

1. 点击触发按钮 → 打开双月历 Popup
2. 点击起始日期 → 设置 `StartDate`，进入"选择结束日期"模式
3. 点击结束日期 → 设置 `EndDate`，高亮显示选中范围
4. 点击快捷按钮 → 直接设置范围并关闭 Popup
5. 点击 Popup 外部或按 ESC → 关闭 Popup，保留已选范围

---

## 2. 属性列表

### 2.1 核心属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `StartDate` | `DateTime?` | `null` | 范围起始日期，受控属性 |
| `EndDate` | `DateTime?` | `null` | 范围结束日期，受控属性 |
| `Range` | `(DateTime Start, DateTime End)?` | `null` | 便捷属性：`(StartDate, EndDate)` 元组 |
| `Format` | `string` | `"yyyy-MM-dd"` | 日期显示格式 |
| `Separator` | `string` | `" ~ "` | 范围分隔符 |

### 2.2 范围限制属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `MinDate` | `DateTime?` | `null` | 最小可选日期（`null` 表示不限制） |
| `MaxDate` | `DateTime?` | `null` | 最大可选日期（`null` 表示不限制） |
| `MaxRangeDays` | `int?` | `null` | 最大选择天数限制（`null` 表示不限制） |
| `DisabledDates` | `IList<DateTime>?` | `null` | 禁用日期集合 |

### 2.3 视觉属性（复用 DatePicker）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Placeholder` | `string?` | `"选择日期范围"` | 占位提示文字 |
| `IsClearable` | `bool` | `false` | 是否显示清空按钮 |
| `HasError` | `bool` | `false` | 是否处于错误态 |
| `ErrorMessage` | `string?` | `null` | 错误提示信息 |
| `IsDropDownOpen` | `bool` | `false` | Popup 是否打开 |

### 2.4 日历属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | 周首日 |
| `ShowToday` | `bool` | `true` | 是否显示"今天"高亮 |
| `Shortcuts` | `IList<IDateRangeShortcutItem>?` | `null` | 快捷选项集合 |

---

## 3. 枚举类型

### 3.1 DateRangeShortcut（快捷类型）

```csharp
namespace Av.DatePicker.Enums;

/// <summary>
/// 日期范围快捷选项类型。
/// </summary>
public enum DateRangeShortcut
{
    /// <summary>今天</summary>
    Today,
    /// <summary>昨天</summary>
    Yesterday,
    /// <summary>本周（周一~今天）</summary>
    ThisWeek,
    /// <summary>上周（上周一~上周日）</summary>
    LastWeek,
    /// <summary>本月（本月1日~今天）</summary>
    ThisMonth,
    /// <summary>上月（上月1日~上月最后一天）</summary>
    LastMonth,
    /// <summary>近7天（今天往前7天）</summary>
    Last7Days,
    /// <summary>近30天（今天往前30天）</summary>
    Last30Days,
    /// <summary>自定义</summary>
    Custom
}
```

---

## 4. 路由事件

| 事件名 | 路由策略 | 参数类型 | 说明 |
|--------|----------|----------|------|
| `RangeChangedEvent` | `Direct` | `DateRangeChangedEventArgs` | 范围变化时触发 |
| `StartDateChangedEvent` | `Direct` | `DateChangedEventArgs` | 起始日期变化时触发 |
| `EndDateChangedEvent` | `Direct` | `DateChangedEventArgs` | 结束日期变化时触发 |
| `DropDownOpenedEvent` | `Direct` | `RoutedEventArgs` | Popup 打开时触发 |
| `DropDownClosedEvent` | `Direct` | `RoutedEventArgs` | Popup 关闭时触发 |

---

## 5. 主题资源令牌

DateRangePicker 复用 DatePicker 的主题令牌，额外增加以下范围相关令牌：

| 资源键 | 类型 | 说明 |
|--------|------|------|
| `Av.Brush.DatePicker.Panel.Range.Background` | `SolidColorBrush` | 范围区域背景色 |
| `Av.Brush.DatePicker.Panel.Range.Start` | `SolidColorBrush` | 起始日期背景色 |
| `Av.Brush.DatePicker.Panel.Range.End` | `SolidColorBrush` | 结束日期背景色 |

---

## 6. 模板结构

```
AvDateRangePicker
├── PART_Root (Border)
│   ├── PART_InputRow (Grid)
│   │   ├── PART_TextBox (AvTextBox)
│   │   └── PART_TriggerButton (Button)
│   └── PART_Popup (Popup)
│       └── PART_PanelRoot (Border)
│           └── PART_DualCalendarPanel (Grid)
│               ├── PART_LeftCalendar (AvCalendarPanel)
│               ├── PART_Divider (Border)
│               └── PART_RightCalendar (AvCalendarPanel)
```

---

## 7. 伪类映射

| 伪类 | 条件 |
|------|------|
| `:disabled` | `IsEnabled == false` |
| `:error` | `HasError == true` |
| `:is-open` | `IsDropDownOpen == true` |
| `:empty` | `StartDate == null && EndDate == null` |
| `:has-range` | `StartDate != null && EndDate != null` |
| `:selecting-end` | 正在选择结束日期（点击起始日期后） |

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Enter` / `Space` | 打开 Popup |
| `Escape` | 关闭 Popup（恢复未确认的选择） |
| `Tab` | 在日历面板间移动焦点 |
| `Arrow Keys` | 在日期网格中导航 |
| `Enter`（在日期上） | 选择日期 |

---

## 9. 焦点链

```
AvDateRangePicker (Focusable=true)
  → PART_TextBox (Focusable=false, 阻止 Tab 进入)
  → PART_TriggerButton (Focusable=false)
Popup 打开后：
  → PART_LeftCalendar (AvCalendarPanel, Focusable=true)
  → PART_RightCalendar (AvCalendarPanel, Focusable=true)
```

---

## 10. 国际化

| Key | zh-CN | en-US |
|-----|-------|-------|
| `DateRangePicker.Placeholder` | 选择日期范围 | Select date range |
| `DateRangePicker.Today` | 今天 | Today |
| `DateRangePicker.ThisWeek` | 本周 | This Week |
| `DateRangePicker.ThisMonth` | 本月 | This Month |
| `DateRangePicker.Last7Days` | 近7天 | Last 7 Days |
| `DateRangePicker.Last30Days` | 近30天 | Last 30 Days |
| `DateRangePicker.Clear` | 清空 | Clear |

---

## 11. 无障碍（Accessibility）

- 焦点管理：Popup 打开后自动聚焦左侧日历
- 高对比度：选中范围使用边框 + 背景色双重区分
- 屏幕阅读器：`AutomationProperties.Name` = "日期范围选择器"
- 键盘完全可达：支持 Tab / Arrow / Enter / Escape

---

## 12. 与 FormItem 集成契约

- `Range` 作为表单值
- `HasError` 由 `FormItem.Validate()` 驱动
- `ErrorMessage` 显示校验失败提示
- 支持 `Required` 校验（`Range == null` 时失败）

---

## 13. 单元测试矩阵

| 测试场景 | 预期结果 |
|----------|----------|
| 默认值 | `Range == null`，Popup 关闭 |
| 设置 StartDate | `StartDate` 更新，进入选择结束日期模式 |
| 设置 EndDate | `Range` 更新，Popup 关闭 |
| EndDate < StartDate | 自动交换日期 |
| MaxRangeDays 限制 | 超出范围的结束日期不可选 |
| DisabledDates | 禁用日期不可选 |
| 快捷选项 | 点击后正确设置范围并关闭 Popup |
| 清空按钮 | 清空 `Range`，保持 Popup 打开 |
| ESC 关闭 | 恢复到上次确认的范围 |

---

## 14. Demo 10 区规划

1. **基础用法**：选择日期范围
2. **格式化**：自定义日期格式
3. **范围限制**：MinDate / MaxDate
4. **最大天数**：MaxRangeDays 限制
5. **禁用日期**：DisabledDates
6. **快捷选择**：Shortcuts 使用
7. **清空功能**：IsClearable
8. **错误态**：HasError / ErrorMessage
9. **双向绑定**：ViewModel 联动
10. **FormItem 集成**：校验联动

---

## 15. 迁移指南

### 从 DatePicker 迁移

如果已有两个 `AvDatePicker` 分别选择起始和结束日期，迁移到 `AvDateRangePicker`：

```xml
<!-- 旧方案 -->
<StackPanel Orientation="Horizontal">
    <avdp:AvDatePicker SelectedDate="{Binding StartDate}" />
    <TextBlock Text=" ~ " />
    <avdp:AvDatePicker SelectedDate="{Binding EndDate}" />
</StackPanel>

<!-- 新方案 -->
<avdp:AvDateRangePicker Range="{Binding Range, Mode=TwoWay}" />
```

---

## 16. 常见问题

### Q: 如何限制只能选择未来的日期范围？

```xml
<avdp:AvDateRangePicker MinDate="{x:Static system:DateTime.Today}" />
```

### Q: 如何获取选中范围的天数？

```csharp
var days = (picker.Range?.End - picker.Range?.Start)?.Days + 1 ?? 0;
```

### Q: 如何预设默认范围为本月？

```csharp
picker.Range = (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today);
```

---

## 17. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-19 | 初始版本，Task C4.1 完成 |