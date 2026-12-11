# Av.NumberInput 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-06
> **状态**: 规划中（Task B5.1 - 文档先行）
> **相关任务**: `组件开发后续计划.md` § Phase B · 组件 B5 · Task B5.1 ~ B5.3
> **参考蓝本**: [Av.TextBox.md](./Av.TextBox.md) / [Av.Switch.md](./Av.Switch.md) / [Av.Button.md](./Av.Button.md)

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
9. [数据源支持](#9-数据源支持)
10. [验证与夹紧逻辑](#10-验证与夹紧逻辑)
11. [动画集成](#11-动画集成)
12. [视觉规格（尺寸）](#12-视觉规格尺寸)
13. [使用示例](#13-使用示例)
14. [资源令牌完整表](#14-资源令牌完整表)
15. [模板结构（PART 速查）](#15-模板结构part-速查)
16. [键盘交互（详细表）](#16-键盘交互详细表)
17. [无障碍（Accessibility）](#17-无障碍accessibility)
18. [与 FormItem 集成契约](#18-与-formitem-集成契约)
19. [依赖](#19-依赖)
20. [完整 API 速查表](#20-完整-api-速查表)
21. [与 AvTextBox 的差异](#21-与-avtextbox-的差异)
22. [已知边界与后续增强](#22-已知边界与后续增强)

---

## 1. 概述

`AvNumberInput` 是 Av UI 设计系统的数字输入组件，**内部持有** `AvTextBox`（`InputType=Number` 强制锁定），并在其旁渲染 Stepper 按钮组（Up / Down）。命名空间为 `Av.NumberInput.Controls`，程序集为 `Av.NumberInput`。

> **继承关系说明**：v1.0 版本 `AvNumberInput` **不**继承自 `AvTextBox`（避免直接暴露 19 个文本输入属性导致 API 膨胀），而是以**组合（Composition）** 模式持有 `AvTextBox` 实例。`AvNumberInput` 自身继承自 `TemplatedControl`，对外仅暴露数字语义相关的 20+ 属性，文本相关属性通过代理（Proxy）转发至内部 `AvTextBox`。
>
> **Why**: 组合优于继承 —— `AvTextBox` 持续演进（未来可能新增 `IconLeft` / `IconRight` 等属性），继承会让 `AvNumberInput` 跟着膨胀且破坏语义边界。组合模式让 `AvTextBox` 始终是文本输入的"内部实现细节"。
>
> **变更影响**: 模板 `PART_TextBox` 即为内部 `AvTextBox` 实例，外部需要访问其属性时通过 `AvNumberInput.PART_TextBox`（受保护）拿到；常用属性如 `Placeholder` / `IsReadOnly` / `IsClearable` 已在 `AvNumberInput` 上代理暴露，无需直接访问内部。

### 核心能力

- **数值约束**：`Min` / `Max` 范围限制，超限时自动夹紧（Clamp）至边界
- **步进**：`Step` 控制 Up / Down 按钮、键盘 ↑↓、滚轮的增减幅度
- **精度控制**：`Precision` 控制小数位数（`-1` 表示不限制）
- **格式化**：`Formatter` / `Parser` 双向转换函数（用于货币、百分比、本地化数字等场景）
- **粘贴校验**：自动过滤非数字字符（保留首个 `.` 和首个 `-`），无法解析时拒绝并恢复上次值
- **键盘交互**：`↑` / `↓` 步进、`PageUp` / `PageDown` 大步进、`Home` / `End` 跳到边界、`Enter` 提交、`Esc` 还原、`Shift+↑↓` 10 倍步进
- **滚轮支持**：在 `AvTextBox` 上滚动时 ±Step，配 80ms 防抖
- **long-press 连续递增**：按住 Up / Down 按钮 500ms 后以 60ms 间隔连发
- **Stepper 可隐藏**：`ShowStepper=False` 时仅保留文本输入
- **FormItem 集成**：`HasError` / `ErrorMessage` 双向驱动；`Value` 触发 `FormItem.Validate()`
- **主题动态切换**：所有画刷 / 尺寸通过 `DynamicResource` 引用，支持 `RequestedThemeVariant` 切换

### 视觉概览

```
┌─────────────────────────────┬──┬──┐
│ PART_TextBox (AvTextBox)    │ ▲ │  │  ← ShowStepper=true 时
│   InputType=Number          │  │  │
│   Placeholder / Prefix / …  │  ├──┤
│                             │  │  │
│                             │ ▼ │  │
└─────────────────────────────┴──┴──┘
                                  ↑
                          24px 宽 Stepper
                          (随 Size 缩放)
```

> **布局细节**：`AvTextBox` 占据左侧主要空间（`Grid.Column=0`，`*` 宽度）；Stepper 容器占据右侧固定宽度（`Grid.Column=1`，`Auto` 宽度）。`PART_Stepper` 内为垂直 `StackPanel`，上半部分 `Up` 按钮，下半部分 `Down` 按钮，中间 `Border` 分隔线。RTL 模式下 Stepper 自动镜像至左侧。

---

## 2. 属性列表

`AvNumberInput` 自身定义 20+ 数字语义相关属性，**3 个枚举全部复用** `AvTextBox` 已有的 `TextInputType` / `TextBoxVariant` / `TextBoxSize`，不新增独立枚举。

| 属性名 | 类型 | 默认值 | 来源 | 说明 |
|--------|------|--------|------|------|
| `Value` | `double` | `0` | **新增** | 当前数值，受控属性，双向绑定 |
| `Min` | `double?` | `null` | **新增** | 最小值（包含），`null` 表示不设下界 |
| `Max` | `double?` | `null` | **新增** | 最大值（包含），`null` 表示不设上界 |
| `Step` | `double` | `1` | **新增** | 步进幅度，必须 > 0；`Up` 按钮 / `↑` / 滚轮上 均按此值递增 |
| `Precision` | `int` | `-1` | **新增** | 小数位数，`-1` 表示不限制；正值时四舍五入到指定位数 |
| `Formatter` | `Func<double, string>?` | `null` | **新增** | 数值 → 显示字符串转换函数；优先级高于默认 ToString |
| `Parser` | `Func<string, double?>?` | `null` | **新增** | 显示字符串 → 数值解析函数；返回 `null` 表示解析失败 |
| `ShowStepper` | `bool` | `true` | **新增** | 是否显示右侧 Up / Down 按钮组 |
| `Size` | `TextBoxSize` | `MD` | **复用** | 尺寸变体，**复用** `Av.TextBox.Enums.TextBoxSize` |
| `Variant` | `TextBoxVariant` | `Outline` | **复用** | 视觉样式变体，**复用** `Av.TextBox.Enums.TextBoxVariant` |
| `IsReadOnly` | `bool` | `false` | 代理 | 转发至内部 `AvTextBox.IsReadOnly` |
| `IsClearable` | `bool` | `false` | 代理 | 转发至内部 `AvTextBox.IsClearable` |
| `Placeholder` | `string?` | `null` | 代理 | 转发至内部 `AvTextBox.Placeholder` |
| `HasError` | `bool` | `false` | 包装 | 错误态开关，触发 `:error` 伪类 + 同步至 `AvTextBox.HasError` |
| `ErrorMessage` | `string?` | `null` | 包装 | 错误提示信息，同步至 `AvTextBox.ErrorMessage` |
| `DebounceDelay` | `int` | `0` | 代理 | 转发至内部 `AvTextBox.DebounceDelay` |
| `IsEnabled` | `bool` | `true` | 继承 | 是否可交互；`false` 触发 `:disabled` 伪类 |
| `FlowDirection` | `FlowDirection` (继承) | `LeftToRight` | 继承 | RTL 模式下 Stepper 自动镜像至左侧 |
| `Background` | `IBrush?` (继承) | `Av.Brush.NumberInput.Background` | 继承 | 整体背景色（包含 AvTextBox + Stepper） |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.NumberInput.Foreground` | 继承 | 文本颜色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.NumberInput.Border` | 继承 | 外边框色 |
| `BorderThickness` | `Thickness` (继承) | `1` | 继承 | 外边框粗细 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.NumberInput (6)` | 继承 | 整体圆角 |
| `Padding` | `Thickness` (继承) | 随 `Size` 动态 | 继承 | 内边距（仅作用于 AvTextBox 区域） |

### 2.1 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `IsAtMin` | `bool` | `Value == Min` 时为 `true`；`Min` 为 `null` 时返回 `false` |
| `IsAtMax` | `bool` | `Value == Max` 时为 `true`；`Max` 为 `null` 时返回 `false` |
| `IsFocused` | `bool` | 内部 `AvTextBox` 是否拥有键盘焦点（代理） |
| `DisplayText` | `string` | 格式化后的字符串，由 `Formatter?.Invoke(Value) ?? Value.ToString(GetFormatString())` 计算 |
| `CommittedValue` | `double` | 上次"提交"的数值（失焦 / 按 Enter 时更新），用于 `Esc` 还原 |
| `EffectiveIsEnabled` | `bool` | `IsEnabled && !IsReadOnly`；按下 Up / Down 时临时检查 |

### 2.2 内部 AvTextBox 访问

外部需要访问 `AvTextBox` 完整属性（如 `MaxLength` / `PrefixIcon`）时，通过 `OnApplyTemplate` 后的 `PART_TextBox` 字段（B5.2 阶段实现为 `protected AvTextBox? _textBox;`）。常见用法：

```csharp
// 在 B5.2 控件代码中
_textBox!.MaxLength = 10;
_textBox!.PrefixIcon = SearchIcon;
```

文档不对 `PART_TextBox` 公开暴露，因为 `AvNumberInput` 已覆盖 95% 使用场景；剩余 5% 通过 `internal` 访问器或扩展属性在 B5.2 阶段确定。

---

## 3. 枚举类型

**核心原则**：`AvNumberInput` 不定义任何独立枚举，全部复用 `AvTextBox` 已有枚举。

### 3.1 `TextBoxSize`（复用）

| 值 | 高度 | 内部 AvTextBox 高度 | Stepper 宽度 | 字号 |
|----|------|---------------------|--------------|------|
| `XS` | 26 | 26 | 18 | 12 |
| `SM` | 30 | 30 | 20 | 13 |
| `MD` | 34 | 34 | 24 | 14 |
| `LG` | 42 | 42 | 28 | 15 |

> **说明**：枚举定义位于 `Av.TextBox.Enums.TextBoxSize`，`AvNumberInput` 通过 `using Av.TextBox.Enums;` 直接引用。`Size` 属性类型为 `TextBoxSize` 而非 `NumberInputSize`，保持与 `AvTextBox` 一致。

### 3.2 `TextBoxVariant`（复用）

| 值 | 说明 |
|----|------|
| `Outline` | 描边输入框（默认），透明背景 + 边框线 |
| `Filled` | 填充输入框，浅色背景 + 无边框 |
| `Underline` | 下划线输入框，仅底部边框 |

> **说明**：`AvNumberInput` 不支持 `Borderless` 变体（与 `AvTextBox` 一致；Borderless 变体在 `AvTextBox` 中也未启用）。Stepper 按钮区域始终有可见背景（与 AvTextBox 边框对齐）。

### 3.3 `TextInputType`（强制）

`AvNumberInput` 内部 `AvTextBox` 的 `InputType` **强制锁定为 `Number`**，外部无法修改。若用户尝试 `InputType=Text` 将被忽略（v1.0 仅记录警告日志，不抛异常）。

> **Why**: 数字输入是 `AvNumberInput` 的语义核心；`InputType` 的多态性由 `AvTextBox` 自身提供，`AvNumberInput` 不应让用户绕过数字校验逻辑去输入文本。
>
> **未来增强**: v1.1 可考虑允许 `InputType=Password`（用于密码强度数值输入），但当前版本不开放。

### 3.4 不定义的枚举

下列候选枚举在 v1.0 **不定义**，避免枚举膨胀：

| 候选枚举 | 说明 | 替代方案 |
|----------|------|----------|
| `NumberInputSize` | 独立尺寸枚举 | **复用** `TextBoxSize` |
| `NumberInputVariant` | 独立样式枚举 | **复用** `TextBoxVariant` |
| `NumberInputStepMode` | Linear / Exponential 步进模式 | v1.0 仅支持 `Linear`；`Step` 数值足够覆盖典型场景，Exponential 可由 `Formatter` 模拟 |
| `NumberInputFormat` | Currency / Percent / Integer | 通过 `Formatter` / `Parser` 自定义实现 |
| `NumberInputErrorKind` | 错误类型枚举 | `ErrorMessage` 已携带语义信息，无需细分 |

> **Why**: 复用 `TextBox` 枚举减少 B5.2 代码量（无需定义 3 个枚举类 + 测试），同时让用户在两种控件间切换时代码改动最小。

---

## 4. 路由事件

`AvNumberInput` 暴露 5 个业务事件，**全部使用 Direct 策略**并以 `new` 关键字避免与 `AvTextBox` 事件名冲突。

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `ValueChanged` | Direct | `ValueChangedEventArgs<double>` | 值变更时立即触发（含受控同步） |
| `ValueCommitted` | Direct | `ValueChangedEventArgs<double>` | 失焦 / 按 Enter 时触发 |
| `MinReached` | Direct | `RoutedEventArgs` | `Value` 触底 `Min` 时触发 |
| `MaxReached` | Direct | `RoutedEventArgs` | `Value` 触顶 `Max` 时触发 |
| `StepperClick` | Direct | `StepperClickEventArgs` | Up / Down 按钮点击时触发（含 long-press） |

### 4.1 事件参数类

#### `ValueChangedEventArgs<T>`

```csharp
public class ValueChangedEventArgs : RoutedEventArgs
{
    public double OldValue { get; }      // 变更前的数值
    public double NewValue { get; }      // 变更后的数值
    public bool IsUserInitiated { get; } // true: 用户触发（键盘/按钮/滚轮/粘贴）; false: 代码或绑定触发
    public ValueChangeSource Source { get; } // 变更来源枚举
}

public enum ValueChangeSource
{
    Unknown,            // 代码或绑定设置
    Keyboard,           // 键盘 ↑↓ / PageUp / PageDown / Home / End
    StepperButton,      // Up / Down 按钮点击 / long-press
    MouseWheel,         // 滚轮
    Paste,              // 粘贴
    LostFocusCommit,    // 失焦提交
    EnterCommit,        // 按 Enter 提交
    ParserError         // 解析失败时（NewValue == OldValue, HasError=true）
}
```

> **使用示例**：

```csharp
numberInput.ValueChanged += (sender, e) =>
{
    if (e.IsUserInitiated)
    {
        Console.WriteLine($"用户从 {e.OldValue} 改为 {e.NewValue} (来源: {e.Source})");
    }
};
```

#### `StepperClickEventArgs`

```csharp
public class StepperClickEventArgs : RoutedEventArgs
{
    public StepperDirection Direction { get; } // Up / Down
    public bool IsLongPress { get; }           // true: 来自 long-press 连续递增
    public int RepeatCount { get; }            // long-press 期间累计次数（首次点击 = 1）
}

public enum StepperDirection
{
    Up,
    Down
}
```

> **使用示例**：外部可通过监听 `StepperClick` 自定义 long-press 连发节奏：

```csharp
numberInput.StepperClick += (sender, e) =>
{
    if (e.IsLongPress)
    {
        Console.WriteLine($"long-press {(int)e.Direction} 第 {e.RepeatCount} 次");
    }
};
```

### 4.2 事件触发时机

| 触发动作 | `ValueChanged` | `ValueCommitted` | `MinReached` / `MaxReached` | `StepperClick` |
|----------|----------------|------------------|------------------------------|----------------|
| 用户键入数字 → 解析成功 | ✅ (`Source=Paste` 或 `Unknown`) | ❌ | ❌ | ❌ |
| 按 `↑` / `↓` | ✅ (`Source=Keyboard`) | ❌ | 若触界 ✅ | ❌ |
| 按 `PageUp` / `PageDown` | ✅ (`Source=Keyboard`) | ❌ | 若触界 ✅ | ❌ |
| 按 `Home` / `End` | ✅ (`Source=Keyboard`) | ❌ | 若触界 ✅ | ❌ |
| 按 `Enter` | ✅ (`Source=EnterCommit`) | ✅ | 若触界 ✅ | ❌ |
| 失焦（值有变化） | ✅ (`Source=LostFocusCommit`) | ✅ | ❌ | ❌ |
| 点击 Up 按钮（首次） | ✅ (`Source=StepperButton`) | ❌ | 若触界 ✅ | ✅ (`IsLongPress=false`, `RepeatCount=1`) |
| long-press Up 第 N 次 | ✅ (`Source=StepperButton`) | ❌ | 若触界 ✅ | ✅ (`IsLongPress=true`, `RepeatCount=N`) |
| 滚轮上 / 下 | ✅ (`Source=MouseWheel`) | ❌ | 若触界 ✅ | ❌ |
| 代码 `numberInput.Value = 100;` | ✅ (`Source=Unknown`, `IsUserInitiated=false`) | ❌ | 若触界 ✅ | ❌ |
| 解析失败（粘贴 "abc"） | ✅ (`Source=ParserError`, `NewValue=OldValue`) | ❌ | ❌ | ❌ |

### 4.3 事件冲突规避

`AvTextBox` 已暴露 `TextChanged` / `TextCommitted` 事件，`AvNumberInput` **不**转发这些事件（避免双重事件触发）。需要监听文本变化时：

- **值变化**：监听 `AvNumberInput.ValueChanged`
- **用户提交**：监听 `AvNumberInput.ValueCommitted`
- **访问内部文本**：通过 `PART_TextBox` 拿到 `AvTextBox` 后监听 `TextChanged`（极少使用）

```csharp
// 反面案例：不要同时监听两套事件
numberInput.ValueChanged += ...;             // ✅ 监听数字值变化
internalTextBox.TextChanged += ...;          // ⚠️ 同时监听会导致重复处理
```

---

## 5. 主题资源令牌

所有令牌通过 `DynamicResource` 引用，由 `Av.Theme` 系统的 `NumberInputRule` 注入。下表列出全部令牌，分为 4 大类：**画刷**、**尺寸**、**动画时长**、**圆角**。

### 5.1 画刷令牌（Av.Brush.NumberInput.*）

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.NumberInput.Background` | 整体背景色（包含 AvTextBox + Stepper） |
| `Av.Brush.NumberInput.Background.Disabled` | 禁用态整体背景色 |
| `Av.Brush.NumberInput.Border` | 外边框色（默认 / Hover / Focus） |
| `Av.Brush.NumberInput.Border.Focus` | 聚焦态边框色（通常为主题主色） |
| `Av.Brush.NumberInput.Border.Error` | 错误态边框色 |
| `Av.Brush.NumberInput.Border.Disabled` | 禁用态边框色 |
| `Av.Brush.NumberInput.Foreground` | 文本颜色 |
| `Av.Brush.NumberInput.Foreground.Disabled` | 禁用态文本颜色 |
| `Av.Brush.NumberInput.Placeholder` | 占位提示文本颜色（代理至 AvTextBox） |
| **Stepper 专用** | |
| `Av.Brush.NumberInput.Stepper.Background.Default` | Stepper 默认背景色 |
| `Av.Brush.NumberInput.Stepper.Background.Hover` | Stepper 悬停背景色 |
| `Av.Brush.NumberInput.Stepper.Background.Pressed` | Stepper 按下背景色 |
| `Av.Brush.NumberInput.Stepper.Background.Disabled` | Stepper 禁用背景色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Default` | Stepper 箭头默认颜色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Hover` | Stepper 箭头悬停颜色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Pressed` | Stepper 箭头按下颜色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Disabled` | Stepper 箭头禁用颜色 |
| `Av.Brush.NumberInput.Stepper.Up.Hover` | Up 面板悬停色（区分上下两面） |
| `Av.Brush.NumberInput.Stepper.Down.Hover` | Down 面板悬停色 |
| `Av.Brush.NumberInput.Stepper.Border` | Stepper 外边框（与 AvTextBox 边框连接处） |
| `Av.Brush.NumberInput.Stepper.Separator` | Up / Down 之间分隔线 |
| `Av.Brush.NumberInput.ErrorBorder` | 错误态边框（与 `Border.Error` 同义，保留兼容） |

### 5.2 尺寸令牌（Av.Double.NumberInput.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.NumberInput.Stepper.Width.XS` | `18` | XS 尺寸 Stepper 宽度 |
| `Av.Double.NumberInput.Stepper.Width.SM` | `20` | SM 尺寸 Stepper 宽度 |
| `Av.Double.NumberInput.Stepper.Width.MD` | `24` | MD 尺寸 Stepper 宽度（默认） |
| `Av.Double.NumberInput.Stepper.Width.LG` | `28` | LG 尺寸 Stepper 宽度 |
| `Av.Double.NumberInput.Stepper.IconSize` | `12` | Stepper 内部 Path 尺寸（不随 Size 缩放） |
| `Av.Double.NumberInput.Stepper.LongPressDelay` | `500` | long-press 触发延迟（毫秒） |
| `Av.Double.NumberInput.Stepper.LongPressInterval` | `60` | long-press 连发间隔（毫秒） |
| `Av.Double.NumberInput.Stepper.IconStroke` | `2` | Path 描边粗细（像素） |
| `Av.Double.NumberInput.WheelDebounce` | `80` | 滚轮防抖（毫秒） |
| `Av.Double.NumberInput.WheelStepMultiplier` | `1.0` | 滚轮步进倍率（v1.0 固定为 1.0） |
| `Av.Double.NumberInput.ErrorBorderThickness` | `1.5` | 错误态边框粗细（像素） |

> **Size 缩放规则**：除 `IconSize` / `LongPressDelay` / `LongPressInterval` / `IconStroke` / `WheelDebounce` 外，其余尺寸令牌按 `Size` 分键（`XS` / `SM` / `MD` / `LG`），模板中通过 `Selector.Match` 或代码动态切换。

### 5.3 动画时长令牌（Av.Duration.NumberInput.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.NumberInput.Stepper.Hover` | `0:0:0.100` (100ms) | Stepper 悬停过渡 |
| `Av.Duration.NumberInput.Stepper.Pressed` | `0:0:0.060` (60ms) | Stepper 按下过渡 |
| `Av.Duration.NumberInput.WheelDebounce` | `0:0:0.080` (80ms) | 滚轮防抖（与 `Av.Double.NumberInput.WheelDebounce` 配合） |
| `Av.Duration.NumberInput.ValueCommit` | `0:0:0.140` (140ms) | ValueCommitted 触发延迟（防抖后） |

### 5.4 圆角令牌（Av.Corner.NumberInput.*）

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.NumberInput` | `6` | 整体圆角半径 |
| `Av.Corner.NumberInput.Stepper.XS` | `2` | XS 尺寸 Stepper 圆角 |
| `Av.Corner.NumberInput.Stepper.SM` | `3` | SM 尺寸 Stepper 圆角 |
| `Av.Corner.NumberInput.Stepper.MD` | `4` | MD 尺寸 Stepper 圆角 |
| `Av.Corner.NumberInput.Stepper.LG` | `6` | LG 尺寸 Stepper 圆角 |

### 5.5 主题切换支持

所有画刷令牌使用 `DynamicResource` 引用，主题切换（`RequestedThemeVariant="Dark"`）后自动重新解析：

```xml
<ThemeManager.RequestedThemeVariant>Dark</ThemeManager.RequestedThemeVariant>
<avni:AvNumberInput Value="42" />
```

切换后：
- Stepper 按钮背景从浅灰变深灰
- Path 箭头颜色从深色变浅色
- 整体边框从浅色变深色
- **不需要** 重新创建 `AvNumberInput` 实例

---

## 6. 模板结构

`AvNumberInput` 的控件模板定义在 `NumberInput.Template.axaml`（B5.2 / B5.3 阶段实现），以下为模板各部分的详细说明：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_Root` | 最外层 `Border`，承载整体背景、边框、圆角、内边距 |
| 布局容器 | `Grid` | `PART_LayoutRoot` | 2 列：左 = AvTextBox（`*` 宽），右 = Stepper（`Auto` 宽） |
| 文本输入 | `AvTextBox` | `PART_TextBox` | 宿主 `AvTextBox`，`InputType=Number` 强制锁定；绑定 `Placeholder` / `IsReadOnly` / `IsClearable` / `Text`（仅受控回写） |
| Stepper 容器 | `StackPanel` | `PART_Stepper` | 垂直 `StackPanel`，包含 Up / 分隔线 / Down；`ShowStepper=false` 时 `IsVisible=false` |
| Up 按钮 | `RepeatButton` | `PART_StepperUp` | 含 Path ↑ 几何体；`Click` 触发 `Value += Step` |
| Down 按钮 | `RepeatButton` | `PART_StepperDown` | 含 Path ↓ 几何体；`Click` 触发 `Value -= Step` |
| 分隔线 | `Border` | `PART_StepperSeparator` | 高度 1px 水平线，位于 Up / Down 之间 |

### 6.1 模板伪 XAML 预览

```xml
<Border x:Name="PART_Root"
        Background="{TemplateBinding Background}"
        BorderBrush="{TemplateBinding BorderBrush}"
        BorderThickness="{TemplateBinding BorderThickness}"
        CornerRadius="{TemplateBinding CornerRadius}">
  <Grid x:Name="PART_LayoutRoot">
    <Grid.ColumnDefinitions>
      <ColumnDefinition Width="*" />
      <ColumnDefinition Width="Auto" />
    </Grid.ColumnDefinitions>

    <!-- 内部 AvTextBox -->
    <avtb:AvTextBox x:Name="PART_TextBox"
                    Grid.Column="0"
                    InputType="Number"
                    Placeholder="{TemplateBinding Placeholder}"
                    IsReadOnly="{TemplateBinding IsReadOnly}"
                    IsClearable="{TemplateBinding IsClearable}"
                    HasError="{TemplateBinding HasError}"
                    ErrorMessage="{TemplateBinding ErrorMessage}"
                    DebounceDelay="{TemplateBinding DebounceDelay}" />

    <!-- Stepper 按钮组 -->
    <StackPanel x:Name="PART_Stepper"
                Grid.Column="1"
                Orientation="Vertical"
                IsVisible="{TemplateBinding ShowStepper}">
      <RepeatButton x:Name="PART_StepperUp"
                    Classes="stepper-up"
                    Focusable="False">
        <Path Data="M 0 4 L 4 0 L 8 4"
              Stroke="{DynamicResource Av.Brush.NumberInput.Stepper.Foreground.Default}"
              StrokeThickness="{DynamicResource Av.Double.NumberInput.Stepper.IconStroke}" />
      </RepeatButton>
      <Border x:Name="PART_StepperSeparator"
              Height="1"
              Background="{DynamicResource Av.Brush.NumberInput.Stepper.Separator}" />
      <RepeatButton x:Name="PART_StepperDown"
                    Classes="stepper-down"
                    Focusable="False">
        <Path Data="M 0 0 L 4 4 L 8 0"
              Stroke="{DynamicResource Av.Brush.NumberInput.Stepper.Foreground.Default}"
              StrokeThickness="{DynamicResource Av.Double.NumberInput.Stepper.IconStroke}" />
      </RepeatButton>
    </StackPanel>
  </Grid>
</Border>
```

### 6.2 关键约束

1. **`AvTextBox` 接收 `PointerWheel` 冒泡**：
   - 内部 `AvTextBox` 默认不处理滚轮事件（让系统滚动条处理）
   - `AvNumberInput` 在 `PART_TextBox` 上挂载 `PointerWheel` 监听器，执行 `Value ±= Step`
   - 通过 `Av.Duration.NumberInput.WheelDebounce` 防抖，80ms 内多次滚动合并为一次
   - **不**阻止冒泡到外层 `ScrollViewer`（避免破坏页面滚动）

2. **Stepper 按钮 `Focusable=False`**：
   - Up / Down 按钮不参与 Tab 焦点序列，避免按 Tab 时光标在数字输入和按钮间反复跳动
   - 按钮可被鼠标点击，但 `Enter` 键始终提交到 `AvTextBox`

3. **RTL 布局镜像**：
   - `FlowDirection=RightToLeft` 时，`PART_LayoutRoot` 自动通过 `Grid.ColumnDefinitions` 调整列顺序（B5.2 阶段需在 `OnApplyTemplate` 中动态处理，或依赖 Avalonia 的 `FlowDirection` 自动布局）
   - 简单实现：使用 `DockPanel.Dock` 而非 `Grid.Column` 以获得原生 RTL 镜像

4. **错误态联动**：
   - `HasError` 变化时，模板将 `:error` 伪类应用到 `PART_Root`
   - 同时内部 `AvTextBox` 也接收 `HasError` 绑定，触发自身 `:error` 伪类（边框变红、FocusRing 变红）

---

## 7. 伪类映射

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:size-xs` | XS 尺寸 | `Size=XS` |
| `:size-sm` | SM 尺寸 | `Size=SM` |
| `:size-md` | MD 尺寸 | `Size=MD`（默认） |
| `:size-lg` | LG 尺寸 | `Size=LG` |
| `:variant-outline` | Outline 视觉变体 | `Variant=Outline`（默认） |
| `:variant-filled` | Filled 视觉变体 | `Variant=Filled` |
| `:variant-underline` | Underline 视觉变体 | `Variant=Underline` |
| `:error` | 错误状态 | `HasError=True` |
| `:readonly` | 只读状态 | `IsReadOnly=True` |
| `:disabled` | 禁用状态 | `IsEnabled=False`（继承） |
| `:focus` / `:focus-within` | 聚焦状态 | 内部 `AvTextBox` 触发 |
| `:at-min` | 触底 `Min` | `Value == Min` 且 `Min != null` |
| `:at-max` | 触顶 `Max` | `Value == Max` 且 `Max != null` |
| `:stepper-hidden` | Stepper 隐藏 | `ShowStepper=False` |
| `:stepper-hover` | 鼠标悬停 Stepper | 鼠标进入 `PART_Stepper` 区域 |
| `:stepper-up-hover` | Up 按钮悬停 | 鼠标悬停 `PART_StepperUp` |
| `:stepper-down-hover` | Down 按钮悬停 | 鼠标悬停 `PART_StepperDown` |
| `:stepper-up-pressed` | Up 按钮按下 | 鼠标按下 `PART_StepperUp` |
| `:stepper-down-pressed` | Down 按钮按下 | 鼠标按下 `PART_StepperDown` |
| `:pointerover` | 鼠标悬停整体 | Avalonia 内置伪类 |

> **应用规则**：`:at-min` / `:at-max` 用于让 Up / Down 按钮在触界时变灰（`Opacity=0.4` + 禁用点击），提示用户已达边界。

---

## 8. 键盘交互

`AvNumberInput` 复用 `AvTextBox` 自身的输入键（`0-9` / `.` / `-` / `Backspace` / 方向键移动光标），并扩展以下数字语义键：

| 按键 | 行为 | 修饰键 | 触发事件 |
|------|------|--------|----------|
| `↑` | `Value += Step` | — | `ValueChanged(Source=Keyboard)` |
| `Shift+↑` | `Value += Step * 10` | Shift | `ValueChanged(Source=Keyboard)` |
| `Alt+↑` | `Value += Step * 0.1` | Alt | `ValueChanged(Source=Keyboard)`（v1.0 占位，预留 v1.1） |
| `↓` | `Value -= Step` | — | `ValueChanged(Source=Keyboard)` |
| `Shift+↓` | `Value -= Step * 10` | Shift | `ValueChanged(Source=Keyboard)` |
| `Alt+↓` | `Value -= Step * 0.1` | Alt | `ValueChanged(Source=Keyboard)`（v1.0 占位） |
| `PageUp` | `Value += Step * 10` | — | `ValueChanged(Source=Keyboard)` |
| `PageDown` | `Value -= Step * 10` | — | `ValueChanged(Source=Keyboard)` |
| `Home` | `Value = Min`（`Min==null` 时无操作） | — | `ValueChanged(Source=Keyboard)` + `MinReached` |
| `End` | `Value = Max`（`Max==null` 时无操作） | — | `ValueChanged(Source=Keyboard)` + `MaxReached` |
| `Enter` | 提交当前输入；触发 `ValueCommitted` | — | `ValueChanged(Source=EnterCommit)` + `ValueCommitted` |
| `Escape` | 还原为 `CommittedValue` | — | `ValueChanged(Source=Unknown)`（回退时） |
| `Tab` | 焦点移至下一个可聚焦控件 | — | Avalonia 内置 |
| `Ctrl+A` | 全选内部 AvTextBox 文本 | — | 代理至 AvTextBox |
| `Ctrl+C/V/X/Z/Y` | 复制/粘贴/剪切/撤销/重做 | — | 代理至 AvTextBox |

### 8.1 修饰键优先级

> **Why**: Shift 修饰更常用（"大步进"），Alt 修饰偶尔使用（"微步进"），Shift 优先于 Alt。当 Shift+Alt+↑ 同时按下时，按 Shift 处理（×10），忽略 Alt。

### 8.2 边界处理

- 按 `↑` 时若 `Value == Max`，**不**改变 `Value`，仅触发 `MaxReached` 事件
- 按 `↓` 时若 `Value == Min`，**不**改变 `Value`，仅触发 `MinReached` 事件
- `Home` 在 `Min == null` 时不执行
- `End` 在 `Max == null` 时不执行
- `Shift+↑` / `Shift+↓` / `PageUp` / `PageDown` 同样遵守边界规则

### 8.3 失焦提交

- `AvTextBox` 失焦时，`AvNumberInput` 自动调用 `TryCommitValue()`，将当前 `DisplayText` 解析为数值：
  - 解析成功 → `Value = parsed`（触发 `ValueCommitted`）
  - 解析失败 → `Value = CommittedValue`（不触发 `ValueChanged`，但可能触发 `HasError=true`）

### 8.4 滚轮支持

- 在 `PART_TextBox` 上滚动鼠标滚轮 → `Value += Step * 1`（向上滚增，向下滚减）
- 配 `Av.Duration.NumberInput.WheelDebounce` 防抖，80ms 内多次滚动合并为一次
- `Shift + 滚轮` 暂不放大倍率（v1.0 一律 ×1.0）；`Av.Double.NumberInput.WheelStepMultiplier` 令牌保留供 v1.1 扩展
- **不**阻止事件冒泡到外层 `ScrollViewer`

### 8.5 粘贴校验

- 粘贴板内容进入 `AvTextBox.Text` 时触发过滤：
  1. 移除所有非数字字符
  2. 保留首个 `.`（多个 `.` 时仅保留第一个）
  3. 保留首个 `-`（仅当位于字符串开头时保留）
  4. 解析为 `double`，套用夹紧 + 精度规则
- 解析成功 → `Value` 更新，触发 `ValueChanged(Source=Paste)`
- 解析失败 → `Value` 保持原值，`HasError=true`，`ErrorMessage="无法解析为数字"`（若未自定义）

---

## 9. 数据源支持

`AvNumberInput` 支持受控（双向绑定）和非受控（内部状态）两种使用模式。

### 9.1 受控模式（双向绑定）

通过 `Value` 双向绑定，ViewModel 持有真实数据源：

```xml
<avni:AvNumberInput Value="{Binding Age, Mode=TwoWay}" Min="0" Max="150" />
```

```csharp
// ViewModel
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSave))]
private double _age = 18;

partial void OnAgeChanged(double value)
{
    // 业务逻辑：用户改年龄后自动校验
    ValidateAge();
}
```

**同步链路**：
- 用户键入 → `AvTextBox.Text` 变化 → 解析 → 夹紧 → `Value` 变化 → 触发 `ValueChanged` → 绑定回写到 ViewModel
- ViewModel 修改 `Age` → `Value` 变化 → 重新生成 `DisplayText` → 写回 `AvTextBox.Text`

> **重要**：受控模式下，**不**将 `Value` 反向同步到 `AvTextBox.Text` 后再触发 `TextChanged`（避免无限循环）。`Value → AvTextBox.Text` 是**单向**的"显示同步"，`AvTextBox.Text → Value` 是**单向**的"用户输入解析"。

### 9.2 非受控模式（内部状态）

不绑定 `Value`，控件内部维护 `_value` 字段：

```xml
<avni:AvNumberInput x:Name="Counter" Value="0" Step="1" />
```

```csharp
// 读取当前值
double current = Counter.Value;
```

非受控模式适用场景：
- 简单计数器（如购物车数量调整）
- 临时表单（提交后销毁）
- 内部状态不需要外部持久化

### 9.3 Esc 还原

非受控模式下，按 `Esc` 还原为 `CommittedValue`（上次提交值）。提交时机：
- 失焦（`LostFocus`）
- 按 `Enter`
- 代码调用 `CommitValue()`（B5.2 阶段提供 `internal` 方法）

```xml
<avni:AvNumberInput x:Name="Counter" Value="42" />
<!-- 用户改为 50，按 Esc 后显示回 42 -->
```

受控模式下 `Esc` **不**生效（因为 `Value` 已经被 ViewModel 接管，回滚到旧值会破坏单一数据源原则）。

### 9.4 双向绑定时的循环避免

```xml
<!-- ❌ 错误：导致 ValueChanged 反复触发 -->
<avni:AvNumberInput Value="{Binding Age}" ValueChanged="OnValueChanged" />
<TextBlock Text="{Binding Age, Mode=OneWay}" />

<!-- ✅ 正确：只监听一次 -->
<avni:AvNumberInput Value="{Binding Age, Mode=TwoWay}" />
<TextBlock Text="{Binding Age, Mode=OneWay}" />
```

控件内部已实现"同一值不重复触发 ValueChanged"的去重逻辑（`EqualityComparer<double>.Default.Equals(old, new)`）。

### 9.5 FormItem 自动注入

放在 `AvFormItem` 内部时，FormItem 会自动查找内部 `AvTextBox` 并接管校验：

```xml
<avform:AvFormItem Label="年龄" IsRequired="True" Min="0" Max="150">
  <avni:AvNumberInput Value="{Binding Age}" />
</avform:AvFormItem>
```

FormItem 通过 `OnApplyTemplate` 后的 `PART_TextBox` 访问内部 AvTextBox（详见 §18）。

---

## 10. 验证与夹紧逻辑

`AvNumberInput` 内部维护三个独立的处理阶段：**解析（Parse）** → **夹紧（Clamp）** → **精度（Precision）** → **格式化（Format）**。

### 10.1 解析阶段

`Parser` 函数优先于内置解析。优先级：

1. 用户自定义 `Parser` 函数（`Func<string, double?>`）
2. 内置解析（过滤非法字符 + `double.TryParse` + `CultureInfo.InvariantCulture`）
3. 解析失败返回 `null`

```csharp
// 自定义 Parser 示例
numberInput.Parser = input =>
{
    if (double.TryParse(input, NumberStyles.Any, CultureInfo.CurrentCulture, out var v))
        return v;
    return null;
};
```

> **Why**: 自定义 Parser 可支持本地化（如 `,` 作为小数点）、单位后缀（`"100kg"` → 100）等场景。

### 10.2 夹紧阶段

```
Value = Clamp(parsedValue, Min ?? double.MinValue, Max ?? double.MaxValue)
```

- 若 `parsedValue < Min` → 夹紧到 `Min`，触发 `MinReached`
- 若 `parsedValue > Max` → 夹紧到 `Max`，触发 `MaxReached`
- 若 `Min > Max`（用户配置错误）→ 抛 `ArgumentException` 在控制台警告，B5.2 阶段不阻止设置

### 10.3 精度阶段

```
if (Precision >= 0) Value = Math.Round(Value, Precision, MidpointRounding.AwayFromZero)
```

- `Precision = -1` → 跳过精度处理
- `Precision = 0` → 强制整数（如货币"分"场景）
- `Precision = 2` → 保留 2 位小数（如货币"元"场景）

> **Why**: `MidpointRounding.AwayFromZero`（四舍五入）比 `ToEven`（银行家舍入）更符合用户预期，财务场景常用。

### 10.4 格式化阶段

```
DisplayText = Formatter?.Invoke(Value) ?? Value.ToString(GetFormatString())
```

`GetFormatString()` 由 `Precision` 派生：
- `Precision = -1` → `"G"`（常规格式）
- `Precision = 0` → `"F0"`（无小数）
- `Precision = 2` → `"F2"`（2 位小数）
- `Precision = N` → `"FN"`（N 位小数）

> **注意**：格式化只在 **显示阶段** 使用（写回 `AvTextBox.Text`），不影响 `Value` 数值本身。

### 10.5 解析失败处理

- 解析返回 `null` → `Value` 保持不变，`HasError = true`
- 默认 `ErrorMessage = "无法解析为数字"`
- 若用户已自定义 `ErrorMessage`，**不**覆盖（保留用户语义）
- 触发 `ValueChanged(Source=ParserError, NewValue=OldValue, IsUserInitiated=true)`

### 10.6 验证规则执行顺序图

```
用户输入 "12.3456"
    ↓
[AvTextBox.Text] = "12.3456"
    ↓
Parser("12.3456") → 12.3456
    ↓
Clamp(12.3456, Min=0, Max=100) → 12.3456
    ↓
Round(12.3456, Precision=2) → 12.35
    ↓
Formatter(12.35) → "$12.35"  // 假设 Formatter 是货币
    ↓
[AvTextBox.Text] = "$12.35"  // 重新格式化显示
[Value] = 12.35
    ↓
触发 ValueChanged(Source=Paste)
```

---

## 11. 动画集成

`AvNumberInput` 集成 `Av.Animation` 系统的 `TransitionBehavior` 附加属性，主要用于 Stepper 按钮的悬停 / 按下过渡。

### 11.1 附加属性映射

| 附加属性 | 绑定值 | 触发时机 |
|----------|--------|----------|
| `TransitionBehavior.IsEnabled` | `True` | 启用动画行为 |
| `TransitionBehavior.Scope` | `NumberInput` | 动画作用域标识 |
| `TransitionBehavior.HoverEnterName` | `NumberInput.Stepper.Hover` | 鼠标进入 Stepper 按钮时背景色过渡 |
| `TransitionBehavior.HoverLeaveName` | `NumberInput.Stepper.HoverLeave` | 鼠标离开时恢复 |
| `TransitionBehavior.PressName` | `NumberInput.Stepper.Pressed` | 按下 Stepper 按钮时背景色过渡（60ms） |
| `TransitionBehavior.FocusName` | `NumberInput.Focus` | 内部 AvTextBox 聚焦时边框色过渡（100ms） |
| `TransitionBehavior.BlurName` | `NumberInput.Blur` | 内部 AvTextBox 失焦时恢复 |

### 11.2 long-press 视觉反馈

- 按下 Up / Down 按钮 500ms 内：`Stepper.Up.Hover` / `Stepper.Down.Hover` 颜色
- 500ms 后进入 long-press 模式：每 60ms 切换一次 `:pressed` 伪类，视觉上"闪烁"
- 松开时立即恢复

> **Why**: long-press 视觉闪烁让用户感知"已加速"，与"单击一次"区分开。

### 11.3 减弱动效支持

`ThemeManager.MotionScale == 0` 时禁用所有过渡动画，Stepper 状态切换瞬时完成。

---

## 12. 视觉规格（尺寸）

### 12.1 尺寸对照表

| Size | 整体高度 | 内部 AvTextBox 高度 | Stepper 宽度 | 字号 | Stepper 圆角 |
|------|----------|---------------------|--------------|------|--------------|
| XS   | 26       | 26                  | 18           | 12   | 2            |
| SM   | 30       | 30                  | 20           | 13   | 3            |
| MD   | 34       | 34                  | 24           | 14   | 4            |
| LG   | 42       | 42                  | 28           | 15   | 6            |

### 12.2 Stepper 按钮几何

| Size | Up 高度 | Down 高度 | 箭头尺寸 (W×H) | Path 描边 |
|------|---------|-----------|----------------|-----------|
| XS   | 13      | 12        | 8 × 4          | 2px       |
| SM   | 15      | 14        | 8 × 4          | 2px       |
| MD   | 17      | 16        | 8 × 4          | 2px       |
| LG   | 21      | 20        | 8 × 4          | 2px       |

> **Why**: Up 比 Down 高度多 1px，是为了给中间的 `PART_StepperSeparator`（1px 高度）让出空间。

### 12.3 Path 几何定义

```xml
<!-- ↑ 上箭头：起点左下 → 顶点 → 终点右下 -->
<Path Data="M 0 4 L 4 0 L 8 4" />

<!-- ↓ 下箭头：起点左上 → 底点 → 终点右上 -->
<Path Data="M 0 0 L 4 4 L 8 0" />
```

`StrokeThickness` 统一为 `Av.Double.NumberInput.Stepper.IconStroke`（默认 2px），`StrokeLineJoin="Round"` 让折角圆滑。

### 12.4 错误态视觉

- `HasError=True` 时：
  - 外边框色变为 `Av.Brush.NumberInput.Border.Error`（红色）
  - 边框粗细变为 `Av.Double.NumberInput.ErrorBorderThickness`（1.5px）
  - 内部 `AvTextBox.FocusRing` 跟随变红
  - `:error` 伪类应用到 `PART_Root` 和 `PART_TextBox`

### 12.5 long-press 视觉

- 按下 Up / Down 按钮 500ms 内：按钮背景为 `Stepper.Background.Pressed`
- 500ms 后进入 long-press：每 60ms 切换 `:pressed` 伪类（闪烁效果）
- 松开鼠标 / 移出按钮 / 触界时立即停止闪烁

### 12.6 RTL 视觉调整

- `FlowDirection=RightToLeft` 时：
  - Stepper 容器从 `Grid.Column=1` 移至 `Grid.Column=0`，AvTextBox 移至 `Grid.Column=1`（镜像）
  - Up / Down 视觉**保持不变**（↑ 仍增加，↓ 仍减少）
  - `Home` / `End` 行为**保持不变**（仍为 Min / Max）
  - 占位提示文本方向跟随 `FlowDirection`

---

## 13. 使用示例

### 13.1 场景 1：基础用法（非受控）

最简单的数字输入，初始值 0，步进 1。

```xml
<StackPanel Spacing="8">
  <avni:AvNumberInput Value="0" Step="1" />
</StackPanel>
```

### 13.2 场景 2：范围限制

限定 0 ~ 100，步进 5：

```xml
<avni:AvNumberInput Value="50" Min="0" Max="100" Step="5" />
```

效果：
- 按 `↑` / `↓` 在 0 / 5 / 10 / ... / 100 间循环
- 触界时 Up / Down 按钮变灰（`:at-min` / `:at-max`）
- 触界时 `MinReached` / `MaxReached` 事件触发
- 输入 999 → 自动夹紧到 100

### 13.3 场景 3：精度控制（2 位小数）

价格、重量等场景保留 2 位小数：

```xml
<avni:AvNumberInput Value="3.14" Precision="2" Step="0.01" />
```

效果：
- 输入 1.236 → 内部 `Value = 1.24`（四舍五入）
- 按 `↑` / `↓` 以 0.01 步进
- 显示为 `3.14` 而非 `3.1400000001`

### 13.4 场景 4：自定义格式化（货币）

通过 `Formatter` / `Parser` 实现货币格式：

```csharp
// CurrencyFormatter.cs
public static class CurrencyFormatter
{
    public static string Format(double value) => $"${value:N2}";
    public static double? Parse(string input)
    {
        var cleaned = input.Replace("$", "").Replace(",", "").Trim();
        return double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : (double?)null;
    }
}
```

```xml
<Window xmlns:local="clr-namespace:MyApp.Converters"
        xmlns:sys="clr-namespace:System;assembly=mscorlib">
  <avni:AvNumberInput Value="1234.5"
                     Formatter="{x:Static local:CurrencyFormatter.Format}"
                     Parser="{x:Static local:CurrencyFormatter.Parse}" />
</Window>
```

效果：
- 显示 `$1,234.50`（注意千分位逗号）
- 用户输入 `1234.5` → 解析为 1234.5
- 用户输入 `$1,234.50` → 自动清理 `$` 和 `,` → 解析为 1234.5

### 13.5 场景 5：隐藏步进器（纯键盘输入）

仅保留文本输入区域，用于空间紧凑场景：

```xml
<avni:AvNumberInput Value="0" ShowStepper="False" Width="120" />
```

效果：
- 仅显示 AvTextBox 区域，无右侧 Up / Down 按钮
- 键盘交互（↑↓ / 滚轮）仍可用
- `ShowStepper=False` 时 `:stepper-hidden` 伪类激活

### 13.6 场景 6：禁用态与只读态

```xml
<StackPanel Spacing="8">
  <avni:AvNumberInput Value="42" IsEnabled="False" />
  <avni:AvNumberInput Value="42" IsReadOnly="True" />
</StackPanel>
```

效果：
- `IsEnabled=False` → 全部交互禁用，`:disabled` 伪类激活
- `IsReadOnly=True` → 不可输入但可选中复制，Up / Down 按钮禁用，`:readonly` 伪类激活

### 13.7 场景 7：受控（双向绑定）

ViewModel 持有数值，控件与数据源双向同步：

```xml
<StackPanel Spacing="8">
  <avni:AvNumberInput Value="{Binding Age, Mode=TwoWay}" Min="0" Max="150" />
  <TextBlock Text="{Binding Age, StringFormat='当前年龄：{0:F0} 岁'}" />
</StackPanel>
```

```csharp
// ViewModel
[ObservableProperty]
[NotifyPropertyChangedFor(nameof(CanSave))]
private double _age = 18;
```

### 13.8 场景 8：FormItem 集成 + 校验

与表单校验系统集成，自动双向驱动错误态：

```xml
<avform:AvFormItem Label="年龄" IsRequired="True" Min="0" Max="150">
  <avni:AvNumberInput Value="{Binding Age}" />
</avform:AvFormItem>

<avform:AvFormItem Label="身高（cm）" Min="50" Max="250">
  <avni:AvNumberInput Value="{Binding Height}" Precision="1" Step="0.5" />
</avform:AvFormItem>
```

效果：
- FormItem 自动绑定 `AvNumberInput.Value` 作为字段值
- 失焦时 FormItem 调用 `Validator.Validate(value)`，根据结果设置 `HasError` / `ErrorMessage`
- 范围越界时 FormItem 显示对应错误消息（如 `"不能小于 0"`）

### 13.9 场景 9：异常输入处理

```xml
<avni:AvNumberInput Value="42" Min="0" Max="100" />
```

| 用户操作 | 输入后文本 | `Value` 变化 | 事件 |
|----------|------------|--------------|------|
| 粘贴 "abc123.45xyz" | `123.45` | `42 → 65.45`（夹紧到 100）| `ValueChanged(Source=Paste)` |
| 粘贴 "abc" | `42` | 不变 | `ValueChanged(Source=ParserError)` + `HasError=true` |
| 粘贴 "1." | `1.` | 不变（等待小数位）| 无 |
| 粘贴 "-5"（Min=0）| `0` | `42 → 0`（夹紧）| `ValueChanged(Source=Paste)` + `MinReached` |
| 粘贴 "150"（Max=100）| `100` | `42 → 100`（夹紧）| `ValueChanged(Source=Paste)` + `MaxReached` |
| 输入 "12.34e5" | `1234000` | `42 → 1234000`（夹紧到 100）| `ValueChanged` |
| 输入 ".5" | `0.5` | `42 → 0.5` | `ValueChanged` |
| 输入 "1e" | `1` | 等待科学记数法补全 | 无 |

### 13.10 场景 10：键盘交互详解

**基础键盘**：

```xml
<avni:AvNumberInput Value="42" Min="0" Max="1000" Step="1" />
```

操作序列：

| 步骤 | 操作 | 结果 | 事件 |
|------|------|------|------|
| 1 | 鼠标点击 → 获得焦点 | `HasFocus=true` | `GotFocus` |
| 2 | 输入 "4" "2" | `DisplayText="42"`, `Value=42` | `ValueChanged(Source=Unknown)` ×2 |
| 3 | 按 `↑` | `Value=43` | `ValueChanged(Source=Keyboard)` |
| 4 | 按 `Shift+↑` | `Value=53`（43 + 10）| `ValueChanged(Source=Keyboard)` |
| 5 | 按 `PageUp` | `Value=63`（53 + 10）| `ValueChanged(Source=Keyboard)` |
| 6 | 按 `Home` | `Value=0`（跳到 Min）| `ValueChanged(Source=Keyboard)` + `MinReached` |
| 7 | 按 `End` | `Value=1000`（跳到 Max）| `ValueChanged(Source=Keyboard)` + `MaxReached` |
| 8 | 按 `Esc` | `Value=53`（还原为失焦前的 53）| `ValueChanged(Source=Unknown)` |
| 9 | 按 `Enter` | 提交，`CommittedValue=53` | `ValueChanged(Source=EnterCommit)` + `ValueCommitted` |
| 10 | 失焦 | 若值有变化，触发提交 | `ValueChanged(Source=LostFocusCommit)` + `ValueCommitted` |

**滚轮 + long-press**：

```xml
<avni:AvNumberInput Value="0" Step="1" />
```

| 步骤 | 操作 | 结果 |
|------|------|------|
| 1 | 鼠标悬停 → 滚轮上 | `Value=1`（80ms 防抖） |
| 2 | 滚轮上滚 5 次（80ms 内）| `Value=2`（防抖合并为 1 次） |
| 3 | 鼠标按下 Up 按钮 | `Value=3`，按钮变 Pressed 样式 |
| 4 | 保持按下 500ms | 进入 long-press，闪烁 |
| 5 | 保持 1000ms | 累计 `StepperClick(IsLongPress=true, RepeatCount=10)`，`Value=13` |
| 6 | 松开鼠标 | 停止闪烁，事件停止 |

### 13.11 场景 11：主题切换（深色 / 浅色）

```xml
<Window xmlns:avtheme="clr-namespace:Av.Theme.Controls;assembly=Av.Theme">
  <StackPanel Spacing="8">
    <avtheme:ThemeManager.RequestedThemeVariant>Light</avtheme:ThemeManager.RequestedThemeVariant>
    <avni:AvNumberInput Value="42" />
    <Button Content="切换为深色"
            Click="OnSwitchToDark" />
  </StackPanel>
</Window>
```

```csharp
private void OnSwitchToDark(object sender, RoutedEventArgs e)
{
    avtheme:ThemeManager.RequestedThemeVariant = avtheme:ThemeVariant.Dark;
}
```

效果：
- 切换后所有 `Av.Brush.NumberInput.*` 画刷通过 `DynamicResource` 重新解析
- Stepper 按钮背景从浅灰变深灰
- Path 箭头颜色从深色变浅色
- **不**需要重建控件实例

### 13.12 场景 12：RTL（右到左）

```xml
<StackPanel Spacing="8" FlowDirection="RightToLeft">
  <avni:AvNumberInput Value="42" Min="0" Max="100" />
  <avni:AvNumberInput Value="3.14" Precision="2" ShowStepper="False" />
</StackPanel>
```

效果：
- Stepper 容器从右侧（默认）镜像到左侧
- 内部 `AvTextBox` 从左侧镜像到右侧
- Up / Down 视觉保持不变（↑ 仍增加，↓ 仍减少）
- `Home` / `End` 行为保持不变
- 粘贴 "abc" → 文本方向 RTL

### 13.13 场景 13：所有尺寸一览

```xml
<StackPanel Spacing="12">
  <avni:AvNumberInput Value="42" Size="XS" />
  <avni:AvNumberInput Value="42" Size="SM" />
  <avni:AvNumberInput Value="42" Size="MD" />
  <avni:AvNumberInput Value="42" Size="LG" />
</StackPanel>
```

效果：4 个控件高度分别为 26 / 30 / 34 / 42 px，Stepper 宽度相应缩放。

### 13.14 场景 14：所有视觉变体

```xml
<StackPanel Spacing="12">
  <avni:AvNumberInput Value="42" Variant="Outline" />
  <avni:AvNumberInput Value="42" Variant="Filled" />
  <avni:AvNumberInput Value="42" Variant="Underline" />
</StackPanel>
```

效果：3 种变体的外观差异与 `AvTextBox` 一致；Stepper 区域始终有可见背景。

### 13.15 场景 15：百分比输入

通过 `Formatter` / `Parser` 实现百分比（值 0~1 映射到 0%~100%）：

```csharp
public static class PercentFormatter
{
    public static string Format(double value) => $"{value * 100:F1}%";
    public static double? Parse(string input)
    {
        var cleaned = input.Replace("%", "").Trim();
        if (!double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var v)) return null;
        return v / 100.0;
    }
}
```

```xml
<avni:AvNumberInput Value="0.5" Min="0" Max="1" Step="0.01" Precision="2"
                   Formatter="{x:Static local:PercentFormatter.Format}"
                   Parser="{x:Static local:PercentFormatter.Parse}" />
```

效果：
- 内部 `Value=0.5`，显示 `50.0%`
- 用户输入 `75` → 解析为 0.75 → 显示 `75.0%`

### 13.16 场景 16：长按连续递增 / 递减

```xml
<avni:AvNumberInput Value="0" Step="1" Min="-100" Max="100" />
```

按下 Up 按钮持续 2 秒：

| 时间 | 状态 | Value |
|------|------|-------|
| 0ms | 单击 | 1 |
| 500ms | 进入 long-press | 2（1 步延迟） |
| 560ms | long-press 闪烁 | 3 |
| 620ms | long-press 闪烁 | 4 |
| ... | 每 60ms 一次 | ... |
| 2000ms | 持续按住 | 约 32 |

### 13.17 场景 17：组合使用（前缀 + 步进器）

```xml
<avni:AvNumberInput Value="100" Min="0" Max="10000" Step="100">
  <!-- 内部 AvTextBox 接收 PrefixSlot -->
  <!-- 通过 x:Name 访问内部 AvTextBox 不推荐，v1.0 仅展示基本场景 -->
</avni:AvNumberInput>
```

> **说明**：v1.0 不在 `AvNumberInput` 上直接暴露 `Prefix` 插槽；如需前缀，请使用 `AvNumberInput` + `AvFormItem` 组合，或后续 v1.1 扩展 `PrefixContent` / `SuffixContent` 属性。

### 13.18 场景 18：自定义命令

```xml
<avni:AvNumberInput Value="{Binding Quantity, Mode=TwoWay}"
                   Min="1" Max="99" Step="1"
                   ValueChanged="OnQuantityChanged" />
```

```csharp
private void OnQuantityChanged(object sender, ValueChangedEventArgs e)
{
    if (e.IsUserInitiated)
    {
        // 实时计算小计
        ViewModel.Subtotal = ViewModel.UnitPrice * e.NewValue;
    }
}
```

---

## 14. 资源令牌完整表

下表汇总 `AvNumberInput` 使用的全部令牌，按命名空间分组。

### 14.1 尺寸令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.NumberInput.Stepper.Width.XS` | `18` | XS 尺寸 Stepper 宽度 |
| `Av.Double.NumberInput.Stepper.Width.SM` | `20` | SM 尺寸 Stepper 宽度 |
| `Av.Double.NumberInput.Stepper.Width.MD` | `24` | MD 尺寸 Stepper 宽度（默认） |
| `Av.Double.NumberInput.Stepper.Width.LG` | `28` | LG 尺寸 Stepper 宽度 |
| `Av.Double.NumberInput.Stepper.IconSize` | `12` | Stepper 内部 Path 尺寸 |
| `Av.Double.NumberInput.Stepper.IconStroke` | `2` | Path 描边粗细（像素） |
| `Av.Double.NumberInput.Stepper.LongPressDelay` | `500` | long-press 触发延迟（毫秒） |
| `Av.Double.NumberInput.Stepper.LongPressInterval` | `60` | long-press 连发间隔（毫秒） |
| `Av.Double.NumberInput.WheelDebounce` | `80` | 滚轮防抖（毫秒） |
| `Av.Double.NumberInput.WheelStepMultiplier` | `1.0` | 滚轮步进倍率 |
| `Av.Double.NumberInput.ErrorBorderThickness` | `1.5` | 错误态边框粗细（像素） |

### 14.2 圆角令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.NumberInput` | `6` | 整体圆角半径 |
| `Av.Corner.NumberInput.Stepper.XS` | `2` | XS 尺寸 Stepper 圆角 |
| `Av.Corner.NumberInput.Stepper.SM` | `3` | SM 尺寸 Stepper 圆角 |
| `Av.Corner.NumberInput.Stepper.MD` | `4` | MD 尺寸 Stepper 圆角 |
| `Av.Corner.NumberInput.Stepper.LG` | `6` | LG 尺寸 Stepper 圆角 |

### 14.3 动画时长令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.NumberInput.Stepper.Hover` | `0:0:0.100` (100ms) | Stepper 悬停过渡 |
| `Av.Duration.NumberInput.Stepper.Pressed` | `0:0:0.060` (60ms) | Stepper 按下过渡 |
| `Av.Duration.NumberInput.WheelDebounce` | `0:0:0.080` (80ms) | 滚轮防抖（与 Double 配对） |
| `Av.Duration.NumberInput.ValueCommit` | `0:0:0.140` (140ms) | ValueCommitted 触发延迟 |

### 14.4 画刷令牌

#### 14.4.1 外框 / 文本

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.NumberInput.Background` | 整体背景色（包含 AvTextBox + Stepper） |
| `Av.Brush.NumberInput.Background.Disabled` | 禁用态整体背景色 |
| `Av.Brush.NumberInput.Border` | 外边框色（默认） |
| `Av.Brush.NumberInput.Border.Hover` | 外边框悬停色 |
| `Av.Brush.NumberInput.Border.Focus` | 外边框聚焦色 |
| `Av.Brush.NumberInput.Border.Error` | 外边框错误色 |
| `Av.Brush.NumberInput.Border.Disabled` | 外边框禁用色 |
| `Av.Brush.NumberInput.Foreground` | 文本颜色 |
| `Av.Brush.NumberInput.Foreground.Disabled` | 文本禁用颜色 |
| `Av.Brush.NumberInput.Placeholder` | 占位提示文本颜色（代理至 AvTextBox） |
| `Av.Brush.NumberInput.ErrorBorder` | 错误态边框（与 Border.Error 同义，保留兼容） |

#### 14.4.2 Stepper 专用

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.NumberInput.Stepper.Background.Default` | Stepper 默认背景 |
| `Av.Brush.NumberInput.Stepper.Background.Hover` | Stepper 悬停背景 |
| `Av.Brush.NumberInput.Stepper.Background.Pressed` | Stepper 按下背景 |
| `Av.Brush.NumberInput.Stepper.Background.Disabled` | Stepper 禁用背景 |
| `Av.Brush.NumberInput.Stepper.Foreground.Default` | Stepper 箭头默认颜色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Hover` | Stepper 箭头悬停颜色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Pressed` | Stepper 箭头按下颜色 |
| `Av.Brush.NumberInput.Stepper.Foreground.Disabled` | Stepper 箭头禁用颜色 |
| `Av.Brush.NumberInput.Stepper.Up.Hover` | Up 面板悬停色（区分上下两面） |
| `Av.Brush.NumberInput.Stepper.Down.Hover` | Down 面板悬停色 |
| `Av.Brush.NumberInput.Stepper.Border` | Stepper 外边框（与 AvTextBox 边框连接处） |
| `Av.Brush.NumberInput.Stepper.Separator` | Up / Down 之间分隔线 |

> **主题覆盖示例**：

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceInclude Source="avres://Av.Theme/NumberInput.Light.axaml" />
    </ResourceDictionary.MergedDictionaries>
  </ResourceDictionary>
</Application.Resources>
```

---

## 15. 模板结构（PART 速查）

下表速查所有 `PART_` 名称、控件类型、可见条件。

| 模板部分 | 控件类型 | 名称 | 可见条件 | 关键属性 |
|----------|----------|------|----------|----------|
| 根容器 | `Border` | `PART_Root` | 始终 | 背景 / 边框 / 圆角 / 内边距 |
| 布局容器 | `Grid` | `PART_LayoutRoot` | 始终 | 2 列布局 |
| 文本输入 | `AvTextBox` | `PART_TextBox` | 始终 | InputType=Number，绑定 Text 等 |
| Stepper 容器 | `StackPanel` | `PART_Stepper` | `ShowStepper=True` | 垂直 StackPanel |
| Up 按钮 | `RepeatButton` | `PART_StepperUp` | `ShowStepper=True` | Focusable=False |
| 分隔线 | `Border` | `PART_StepperSeparator` | `ShowStepper=True` | 1px 高度 |
| Down 按钮 | `RepeatButton` | `PART_StepperDown` | `ShowStepper=True` | Focusable=False |

### 15.1 伪类完整映射

参见 §7（与模板结构对应）：

| 模板部分 | 触发伪类 | 来源 |
|----------|----------|------|
| `PART_Root` | `:size-*` / `:variant-*` / `:error` / `:readonly` / `:disabled` / `:pointerover` | Size / Variant / HasError / IsReadOnly / IsEnabled |
| `PART_TextBox` | `:error` / `:focus` / `:focus-within` / `:disabled` / `:readonly` | HasError / 内部 AvTextBox 状态 |
| `PART_Stepper` | `:stepper-hidden` | ShowStepper |
| `PART_StepperUp` | `:stepper-up-hover` / `:stepper-up-pressed` / `:at-max` / `:disabled` | 鼠标事件 / IsAtMax / IsEnabled |
| `PART_StepperDown` | `:stepper-down-hover` / `:stepper-down-pressed` / `:at-min` / `:disabled` | 鼠标事件 / IsAtMin / IsEnabled |

---

## 16. 键盘交互（详细表）

### 16.1 数字编辑键

| 按键 | 行为 | 触发事件 |
|------|------|----------|
| `0` ~ `9` | 插入数字到光标位置 | `ValueChanged`（解析后） |
| `.` | 插入小数点（已存在则忽略）| `ValueChanged` |
| `-` | 切换正负号（仅在光标在 0 位置时）| `ValueChanged` |
| `Backspace` | 删除光标前一个字符 | `ValueChanged` |
| `Delete` | 删除光标后一个字符 | `ValueChanged` |

> **说明**：以上键的内部行为由 `AvTextBox` 处理，`AvNumberInput` 仅在文本变化后重新解析。

### 16.2 光标移动键

| 按键 | 行为 |
|------|------|
| `←` / `→` | 移动光标 |
| `Home` / `End` | 移动光标到行首 / 行尾（**注意**：与数字语义 `Home/End → Min/Max` 冲突时，优先数字语义） |
| `Ctrl+Home` | 移动光标到文本开头 |
| `Ctrl+End` | 移动光标到文本末尾 |

> **冲突说明**：默认情况下 `Home` / `End` 触发数字语义（跳到 Min / Max）。如需编辑语义（移动光标），使用 `Ctrl+Home` / `Ctrl+End`。该行为与 `Av.TextBox` 文档一致。

### 16.3 步进键

参见 §8 表，主要包括：

- `↑` / `↓`：步进 ±Step
- `Shift+↑` / `Shift+↓`：步进 ±Step×10
- `PageUp` / `PageDown`：步进 ±Step×10
- `Home` / `End`：跳到 Min / Max
- `Enter`：提交
- `Escape`：还原

### 16.4 编辑键（代理到 AvTextBox）

| 按键 | 行为 |
|------|------|
| `Ctrl+A` | 全选 |
| `Ctrl+C` | 复制 |
| `Ctrl+V` | 粘贴（触发粘贴过滤） |
| `Ctrl+X` | 剪切 |
| `Ctrl+Z` | 撤销 |
| `Ctrl+Y` / `Ctrl+Shift+Z` | 重做 |

---

## 17. 无障碍（Accessibility）

### 17.1 自动化属性

| 属性 | 默认值 | 优先级 |
|------|--------|--------|
| `AutomationProperties.Name` | `Placeholder` 或外层 `AvFormItem.Label` | FormItem 优先 |
| `AutomationProperties.HelpText` | `ErrorMessage`（错误态时）| 始终 |
| `AutomationProperties.LiveSetting` | `Polite`（Value 变化时通知读屏）| 始终 |
| `AutomationProperties.Role` | `SpinButton`（UIA / AT-SPI 标准角色）| 始终 |
| `AutomationProperties.Value` | `Value.ToString()` | 始终 |
| `AutomationProperties.Minimum` | `Min?.ToString()` | Min 非空时 |
| `AutomationProperties.Maximum` | `Max?.ToString()` | Max 非空时 |
| `AutomationProperties.SmallChange` | `Step.ToString()` | 始终 |
| `AutomationProperties.LargeChange` | `(Step * 10).ToString()` | 始终 |

### 17.2 键盘可达

- 控件可通过 `Tab` 聚焦（`IsTabStop=True`）
- 内部 `AvTextBox` 接收所有键盘输入
- Stepper 按钮 `Focusable=False`（不参与 Tab 序列），但可通过鼠标点击
- 屏幕阅读器可朗读："年龄，SpinButton，42，可调，最小 0，最大 100"

### 17.3 错误状态播报

- `HasError=True` 时，控件通过 `LiveSetting=Polite` 主动通知读屏
- 播报内容：`ErrorMessage`（如"年龄不能小于 0"）
- 边框变红 + 文本颜色变化（不仅依赖颜色，符合 WCAG AA）

### 17.4 Stepper 按钮辅助

| 按钮 | `AutomationProperties.Name` | `AutomationProperties.HelpText` |
|------|----------------------------|----------------------------------|
| `PART_StepperUp` | "增加数值" | "增加当前数值" |
| `PART_StepperDown` | "减少数值" | "减少当前数值" |

### 17.5 减弱动效

`ThemeManager.MotionScale == 0` 时：
- Stepper 悬停 / 按下过渡禁用
- long-press 闪烁禁用（连发行为保留）
- 内部 AvTextBox 聚焦 / 失焦过渡禁用

### 17.6 对比度

- 默认文本 vs 背景对比度 ≥ 4.5:1（WCAG AA）
- 错误态边框 vs 背景对比度 ≥ 3:1（WCAG AA Non-text）
- Stepper 箭头 vs Stepper 背景对比度 ≥ 3:1

---

## 18. 与 FormItem 集成契约

`AvFormItem` 通过下列约定与内嵌 `AvNumberInput` 联动：

1. **值获取**：取 `Value`（`double`），通过 `AvNumberInput` 暴露的 `Value` 属性访问
2. **绑定注入**：FormItem 自动根据字段类型选择目标属性（`double` → `Value`），无需手动绑定
3. **范围校验**：`Min` / `Max` 由 FormItem 的 `Min` / `Max` 属性驱动（双向同步）：
   - FormItem 校验器读取 `Value` + `Min` / `Max`，判断是否越界
   - 越界时设置 `HasError=True` + `ErrorMessage="<字段名>不能小于 <Min>"`
4. **必填校验**：`IsRequired=True` 时若 `Value` 为 `0`（`double` 默认值）则视为未填（**已知问题**：无法区分"用户主动填 0"与"未填"；v1.1 计划引入 `IsNullable` 或 `IsSet` 标志）
5. **错误消息传递**：`FormItem.ValidationErrors` 变更时，首条错误注入到 `AvNumberInput.ErrorMessage`，同时 `HasError=True`
6. **尺寸继承**：`AvFormItem.Size` 变更时，若子 `AvNumberInput.Size` 未显式设置则同步变更
7. **禁用继承**：`AvFormItem.IsEnabled=False` 时，子 `AvNumberInput.IsEnabled` 强制为 `False`
8. **失焦触发校验**：`ValidationTiming.OnBlur` 模式下，`AvNumberInput.LostFocus` 事件驱动 `AvFormItem` 校验（通过内部 `AvTextBox.LostFocus` 转发）
9. **ValueChanged 触发校验**：`ValidationTiming.OnChange` 模式下，`ValueChanged` 事件触发 FormItem 重新校验
10. **回滚支持**：业务回滚 `Value` 旧值时，FormItem 不重新触发校验（避免回滚过程中错误状态闪烁）

```xml
<avform:AvFormItem Label="年龄" IsRequired="True" Min="0" Max="150">
  <avni:AvNumberInput Value="{Binding Age}" />
</avform:AvFormItem>
```

```xml
<!-- 多个数值字段组合 -->
<StackPanel>
  <avform:AvFormItem Label="身高（cm）" Min="50" Max="250">
    <avni:AvNumberInput Value="{Binding Height}" Precision="1" Step="0.5" />
  </avform:AvFormItem>
  <avform:AvFormItem Label="体重（kg）" Min="10" Max="300">
    <avni:AvNumberInput Value="{Binding Weight}" Precision="1" Step="0.1" />
  </avform:AvFormItem>
</StackPanel>
```

---

## 19. 依赖

- `Avalonia` 11.3.6（`TemplatedControl` / `RepeatButton` / `Path` / `DockPanel`）
- `Av.Animation`（`TransitionBehavior` 附加属性）
- `Av.Theme`（`Av.Brush.NumberInput.*` 语义规则由 `NumberInputRule` 提供）
- `Av.TextBox`（内部 `PART_TextBox` 宿主，B1.2 阶段已实现；B5.2 阶段需在 `Av.NumberInput.csproj` 中 `ProjectReference` 引用）

> **依赖关系**：`Av.NumberInput` 依赖 `Av.TextBox`，但 `Av.TextBox` **不**依赖 `Av.NumberInput`（单向依赖）。这保证 B1.2 完成即可推进 B5.2。

---

## 20. 完整 API 速查表

### 20.1 命名空间与类型

| 类型 | 全限定名 |
|------|---------|
| 控件 | `Av.NumberInput.Controls.AvNumberInput` |
| 复用枚举 | `Av.TextBox.Enums.TextBoxSize` |
| 复用枚举 | `Av.TextBox.Enums.TextBoxVariant` |
| 复用枚举 | `Av.TextBox.Enums.TextInputType` |
| 事件参数 | `Av.NumberInput.Events.ValueChangedEventArgs` |
| 事件参数 | `Av.NumberInput.Events.StepperClickEventArgs` |
| 事件参数枚举 | `Av.NumberInput.Enums.ValueChangeSource` |
| 事件参数枚举 | `Av.NumberInput.Enums.StepperDirection` |

### 20.2 StyledProperty 一览

| 属性 | 类型 | 默认值 | 伪类触发 |
|------|------|--------|---------|
| `Value` | `double` | `0` | — |
| `Min` | `double?` | `null` | `:at-min`（当 Value==Min） |
| `Max` | `double?` | `null` | `:at-max`（当 Value==Max） |
| `Step` | `double` | `1` | — |
| `Precision` | `int` | `-1` | — |
| `Formatter` | `Func<double, string>?` | `null` | — |
| `Parser` | `Func<string, double?>?` | `null` | — |
| `ShowStepper` | `bool` | `true` | `:stepper-hidden` |
| `Size` | `TextBoxSize` | `MD` | `:size-{xs,sm,md,lg}` |
| `Variant` | `TextBoxVariant` | `Outline` | `:variant-{outline,filled,underline}` |
| `IsReadOnly` | `bool` | `false` | `:readonly` |
| `IsClearable` | `bool` | `false` | — |
| `Placeholder` | `string?` | `null` | — |
| `HasError` | `bool` | `false` | `:error` |
| `ErrorMessage` | `string?` | `null` | — |
| `DebounceDelay` | `int` | `0` | — |

### 20.3 继承属性（来自 TemplatedControl）

| 属性 | 类型 | 备注 |
|------|------|------|
| `IsEnabled` | `bool` | 默认 `true` |
| `IsTabStop` | `bool` | 默认 `true` |
| `FlowDirection` | `FlowDirection` | 默认 `LeftToRight` |
| `Foreground` | `IBrush?` | 文本颜色 |
| `Background` | `IBrush?` | 整体背景色 |
| `BorderBrush` | `IBrush?` | 外边框色 |
| `BorderThickness` | `Thickness` | 外边框粗细 |
| `CornerRadius` | `CornerRadius` | 整体圆角 |
| `Padding` | `Thickness` | 内边距（仅 AvTextBox 区域） |

### 20.4 DirectProperty 一览

| 属性 | 类型 | 依赖 |
|------|------|------|
| `IsAtMin` | `bool` | `Value` + `Min` |
| `IsAtMax` | `bool` | `Value` + `Max` |
| `IsFocused` | `bool` | 内部 `AvTextBox` |
| `DisplayText` | `string` | `Value` + `Formatter` + `Precision` |
| `CommittedValue` | `double` | 内部 `_committedValue` 字段 |
| `EffectiveIsEnabled` | `bool` | `IsEnabled` + `IsReadOnly` |

### 20.5 路由事件一览

| 事件 | 策略 | EventArgs 类型 | 触发条件 |
|------|------|----------------|----------|
| `ValueChanged` | Direct | `ValueChangedEventArgs` | 任何值变化 |
| `ValueCommitted` | Direct | `ValueChangedEventArgs` | 失焦 / Enter 提交 |
| `MinReached` | Direct | `RoutedEventArgs` | 触底 Min |
| `MaxReached` | Direct | `RoutedEventArgs` | 触顶 Max |
| `StepperClick` | Direct | `StepperClickEventArgs` | Up / Down 按钮点击 / long-press |

### 20.6 模板 PART_ 一览

参见 §6 / §15。

| 名称 | 控件类型 | 用途 |
|------|----------|------|
| `PART_Root` | `Border` | 根容器 |
| `PART_LayoutRoot` | `Grid` | 布局容器 |
| `PART_TextBox` | `AvTextBox` | 文本输入 |
| `PART_Stepper` | `StackPanel` | Stepper 容器 |
| `PART_StepperUp` | `RepeatButton` | Up 按钮 |
| `PART_StepperSeparator` | `Border` | 分隔线 |
| `PART_StepperDown` | `RepeatButton` | Down 按钮 |

### 20.7 资源令牌一览（按命名空间）

#### `Av.Brush.NumberInput.*`（21 个）

- `Background`
- `Border` / `Border.Hover` / `Border.Focus` / `Border.Error` / `Border.Disabled`
- `Foreground` / `Foreground.Disabled`
- `Placeholder`
- `Stepper.Background.Default` / `Stepper.Background.Hover` / `Stepper.Background.Pressed` / `Stepper.Background.Disabled`
- `Stepper.Foreground.Default` / `Stepper.Foreground.Hover` / `Stepper.Foreground.Pressed` / `Stepper.Foreground.Disabled`
- `Stepper.Up.Hover` / `Stepper.Down.Hover`
- `Stepper.Border` / `Stepper.Separator`
- `ErrorBorder`

#### `Av.Double.NumberInput.*`（11 个）

- `Stepper.Width.XS` / `.SM` / `.MD` / `.LG`
- `Stepper.IconSize`
- `Stepper.IconStroke`
- `Stepper.LongPressDelay` / `Stepper.LongPressInterval`
- `WheelDebounce` / `WheelStepMultiplier`
- `ErrorBorderThickness`

#### `Av.Duration.NumberInput.*`（4 个）

- `Stepper.Hover` / `Stepper.Pressed`
- `WheelDebounce` / `ValueCommit`

#### `Av.Corner.NumberInput.*`（5 个）

- 整体圆角
- `Stepper.XS` / `.SM` / `.MD` / `.LG`

**令牌总计**：41 个

### 20.8 默认值速查（初始化清单）

```csharp
var ni = new AvNumberInput
{
    // 核心
    Value = 0,
    Min = null,
    Max = null,
    Step = 1,
    Precision = -1,
    Formatter = null,
    Parser = null,
    ShowStepper = true,

    // 复用枚举
    Size = TextBoxSize.MD,
    Variant = TextBoxVariant.Outline,

    // 代理属性
    IsReadOnly = false,
    IsClearable = false,
    Placeholder = null,
    HasError = false,
    ErrorMessage = null,
    DebounceDelay = 0,

    // 继承
    IsEnabled = true,
    IsTabStop = true,
    FlowDirection = FlowDirection.LeftToRight,
};
```

---

## 21. 与 AvTextBox 的差异

下表汇总 `AvNumberInput` 相对 `AvTextBox` 的所有差异点，便于 B5.2 实施时快速定位。

### 21.1 新增属性

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Value` | `double` | `0` | 数值主体 |
| `Min` / `Max` | `double?` | `null` | 范围约束 |
| `Step` | `double` | `1` | 步进 |
| `Precision` | `int` | `-1` | 精度 |
| `Formatter` / `Parser` | `Func<...>` | `null` | 格式化 |
| `ShowStepper` | `bool` | `true` | Stepper 显隐 |

### 21.2 代理属性（转发至 AvTextBox）

| AvNumberInput 属性 | AvTextBox 属性 | 差异 |
|--------------------|----------------|------|
| `IsReadOnly` | `IsReadOnly` | 完全代理 |
| `IsClearable` | `IsClearable` | 完全代理 |
| `Placeholder` | `Placeholder` | 完全代理 |
| `HasError` | `HasError` | **包装**（同时影响外层伪类） |
| `ErrorMessage` | `ErrorMessage` | **包装**（同时影响外层显示） |
| `DebounceDelay` | `DebounceDelay` | 完全代理 |

### 21.3 不在 AvNumberInput 暴露的 AvTextBox 属性

`AvNumberInput` 不主动暴露以下 `AvTextBox` 属性。如需使用，访问 `PART_TextBox`：

| AvTextBox 属性 | v1.0 处理 | v1.1+ 计划 |
|----------------|-----------|------------|
| `Text` | 仅受控回写（不暴露） | 同左 |
| `InputType` | **强制锁定为 Number** | 可选放开 Password |
| `MaxLength` | 不暴露 | 通过 `MaxDigits` 暴露 |
| `Prefix` / `Suffix` | 不暴露 | 通过 `PrefixContent` / `SuffixContent` 暴露 |
| `PrefixIcon` / `SuffixIcon` | 不暴露 | 同上 |
| `ShowCount` | 不暴露 | 评估是否需要 |
| `AcceptsReturn` | 不暴露 | **不计划**（单行） |
| `TextWrapping` | 不暴露 | **不计划**（单行） |
| `SelectionStart/End/CaretIndex` | 不暴露 | 通过 `PART_TextBox` 访问 |
| `CharCount` / `IsEmpty` | 不暴露 | 通过 `PART_TextBox` 访问 |
| `HasFocus` / `IsFocused` | **代理**为 `IsFocused` | — |

### 21.4 复用 vs 重新定义

| 维度 | AvTextBox | AvNumberInput | 处理 |
|------|-----------|---------------|------|
| `TextBoxSize` 枚举 | 定义 | **复用** | 不重复定义 |
| `TextBoxVariant` 枚举 | 定义 | **复用** | 不重复定义 |
| `TextInputType` 枚举 | 定义 | **复用**（强制 Number） | 不重复定义 |
| `TextBoxRule`（主题） | 定义 | **不**直接复用（由 `NumberInputRule` 包装）| 减少对 TextBox 主题的侵入 |
| `TextChanged` 事件 | 定义 | **不转发**（用 ValueChanged） | 避免双重事件 |
| `TextCommitted` 事件 | 定义 | **不转发**（用 ValueCommitted） | 同上 |
| `Cleared` 事件 | 定义 | **不转发**（IsClearable 内部使用） | — |
| `PressedEnter` 事件 | 定义 | **不转发**（用 Enter 触发 ValueCommitted） | 行为对齐 |

### 21.5 行为差异

| 行为 | AvTextBox | AvNumberInput |
|------|-----------|---------------|
| 字符过滤 | 由 `InputType` 决定 | **强制**仅数字 / `.` / `-` |
| 解析逻辑 | 无（按字符串处理） | **新增** Parser → Clamp → Precision → Formatter 链路 |
| 提交时机 | `Enter` 键 | `Enter` 键 + 失焦 |
| Esc 行为 | 清空（IsClearable） | **还原**为 `CommittedValue` |
| 方向键 | 光标移动 | `↑` / `↓` 步进；`←` / `→` 仍为光标移动 |
| Home / End | 光标到行首 / 行尾 | **跳到 Min / Max**（与 AvTextBox 不同） |
| 滚轮 | 不处理 | **处理**（±Step，防抖） |
| Stepper 按钮 | 无 | **新增**（Up / Down + long-press） |
| 校验错误 | 由 `Email` InputType 触发 | **由 FormItem 注入**或自定义 `ErrorMessage` |

### 21.6 模板结构差异

| 部分 | AvTextBox | AvNumberInput |
|------|-----------|---------------|
| 根容器 | `Border` | `Border`（**新增** Stepper 列） |
| 主输入行 | `DockPanel`（Prefix + Text + Clear + Suffix） | **`Grid` 2 列**（AvTextBox 占据 1 列 + Stepper 占据 1 列） |
| 内部 AvTextBox | 是控件本身 | **作为 PART_TextBox 组合** |
| Stepper 容器 | 无 | **`StackPanel` 垂直布局** |
| Up / Down 按钮 | 无 | **`RepeatButton` × 2** |
| 底部信息行 | `Grid`（ErrorMessage + Count） | **复用 AvTextBox 的底部行**（不再额外添加） |

---

## 22. 已知边界与后续增强

### 22.1 当前不支持

- **`IsNullable` 标记**：v1.0 用 `0` 表示"未填"，无法区分"用户主动填 0"。v1.1 计划引入 `IsNullable` 或 `IsSet` 标志，FormItem 据此判断必填。
- **`Prefix` / `Suffix` 插槽**：v1.0 不暴露，v1.1 计划通过 `PrefixContent` / `SuffixContent` 暴露（与 `AvTextBox` 一致）。
- **科学记数法输入**：粘贴 `1e10` 可解析为 1e10，但编辑模式下键入 `1e` 后用户难以继续输入（光标定位不友好）。
- **多语言 / 本地化小数点**：`Parser` / `Formatter` 默认使用 `CultureInfo.InvariantCulture`，需用户自定义以支持 `,` 作为小数点。
- **`Step` 为 0 或负数**：抛 `ArgumentException` 并阻止设置（B5.2 阶段校验）。
- **`Min > Max` 用户配置错误**：仅控制台警告，不阻止。
- **大数溢出**：超过 `double.MaxValue` 时由 `double.TryParse` 失败并触发 `HasError=true`。
- **不直接提供单位支持**：单位（`kg` / `cm`）需通过 `Formatter` / `Parser` 自定义实现，v1.0 不内置。
- **不提供滑块联动**：v1.0 独立使用，v1.1 计划与 `AvSlider` 联动（点击 Stepper 时显示滑块）。

### 22.2 后续增强候选

- **`AllowDecimals` 属性**：`bool` 类型，`false` 时强制整数（输入 `.` 时自动忽略）
- **`InputType` 多态**：v1.1 允许 `InputType=Password`（密码强度数值）
- **`StepMode` 枚举**：`Linear`（默认）/ `Exponential`（按住时步进×2 增长）
- **`SnapToTick` 模式**：`true` 时 `Value` 始终是 `Step` 的整数倍（v1.0 已经是，但允许关闭）
- **`Increment` / `Decrement` 命令**：`ICommand` 模式替代事件订阅
- **`Tooltip` 集成**：`ShowStepper=False` 时显示 Tooltip 提示快捷键
- **`Rounding` 策略枚举**：`MidpointRounding` 可选 `AwayFromZero`（默认）/ `ToEven` / `Truncate`
- **`AllowWrap` 属性**：`true` 时 `Value > Max` 自动跳回 `Min`（适用于小时 / 分钟等循环场景）
- **`CommitOnFocus` 属性**：`false` 时按 Enter 才提交，失焦不提交（适用于实时计算场景）
- **滑块联动**：与 `AvSlider` 双向数据源（点击 Stepper 弹出 Slider）
- **触摸优化**：触摸模式下 Stepper 区域放大，long-press 阈值降低
- **数字格式化预览**：失焦前显示未格式化数值（如 `0.5`），失焦后格式化（如 `50%`）

### 22.3 与其他组件的协同

- **`AvSelect` 集成**：提供预定义 Step 列表（如 `[1, 5, 10, 50]`），用户可在 `Select` 中选择步进
- **`AvTooltip` 集成**：长按 Stepper 按钮时显示步进历史
- **`AvFormItem` 增强**：支持 `AvNumberInput` 的 `Min` / `Max` 自动从 FormItem 同步（v1.0 阶段需手动同步）
- **`AvSlider` 联动**：v1.1 计划 `AvNumberInput` 与 `AvSlider` 共享数据源

---

**文档结束**。后续 Task B5.2 起将按此文档实现控件骨架，本文档为需求单一来源。

> **下一步行动**：
> 1. B5.2 阶段创建 `d:\Avalonia_Project\Design\Design\Av.NumberInput\Av.NumberInput.csproj`（目标框架 `net10.0` + Avalonia 12.0.5 + `ProjectReference Av.TextBox` + `ProjectReference Av.Animation`）
> 2. 实现 `AvNumberInput.cs`（继承 `TemplatedControl`，组合 `AvTextBox`，定义 20+ 属性 + 5 事件 + 6 PART_）
> 3. 实现 `NumberInput.Template.axaml`（按 §6 模板结构）
> 4. 实现 `NumberInput.Events.cs`（`ValueChangedEventArgs` / `StepperClickEventArgs` / `ValueChangeSource` / `StepperDirection`）
> 5. 实现 `Av.NumberInput.Tests` 项目（参考 `Av.TextBox.Tests` 约定）
> 6. B5.3 阶段实现主题（`Av.Theme.NumberInputRule`）+ Demo（10+ 场景）



