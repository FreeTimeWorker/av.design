# Av.Dialog 组件文档

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-27
> **状态**: 已完成（Task D3.1）
> **相关任务**: `组件开发后续计划.md` § Phase D · 组件 D3 · Task D3.1 ~ D3.3
> **参考蓝本**: [Av.Toast.md](./Av.Toast.md) / [Av.Tooltip.md](./Av.Tooltip.md) / [Av.Switch.md](./Av.Switch.md)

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
11. [Size / Type / Position](#11-size--type--position)
12. [DialogService API 设计](#12-dialogservice-api-设计)
13. [DialogHost 容器与遮罩](#13-dialoghost-容器与遮罩)
14. [焦点陷阱与 ESC 关闭](#14-焦点陷阱与-esc-关闭)
15. [与 MessageBox 的差异](#15-与-messagebox-的差异)
16. [无障碍（Accessibility）](#16-无障碍accessibility)
17. [与 FormItem 集成契约](#17-与-formitem-集成契约)
18. [单元测试矩阵](#18-单元测试矩阵)
19. [Demo 11 区规划](#19-demo-11-区规划)
20. [迁移指南](#20-迁移指南)
21. [常见问题](#21-常见问题)
22. [版本历史](#22-版本历史)

---

## 1. 概述

`Av.Dialog` 程序集提供**模态对话框**系统，包含 4 个核心类型：

- **`AvDialog`**：自定义内容对话框控件，继承自 `ContentControl`，命名空间 `Av.Dialog.Controls`。承载用户自定义内容（表单/确认/详情等），由 `DialogService` 自动创建和管理。
- **`AvMessageBox`**：消息对话框控件，继承自 `AvDialog`，命名空间 `Av.Dialog.Controls`。提供预设模板（Info/Warning/Error/Question）+ 按钮组（OK/Cancel/Yes/No），简化常见确认/提示场景。
- **`DialogService`**：静态服务类，命名空间 `Av.Dialog.Services`。提供 `ShowAsync` / `ShowMessageAsync` / `ConfirmAsync` / `AlertAsync` 等异步方法，返回 `Task<DialogResult>`。
- **`DialogOverlay`**：对话框遮罩层控件，继承自 `Canvas`，命名空间 `Av.Dialog.Controls`。挂载到 Window 的 Overlay 层，负责遮罩、焦点陷阱、ESC 关闭调度。

组件提供自定义内容、4 种消息类型（Info/Warning/Error/Question）、可配置按钮组、遮罩层、焦点陷阱、ESC 关闭、异步等待结果、动画（Scale + Opacity）。所有样式均通过 `DynamicResource` 引用，支持主题动态切换。

> **与 Toast 的关键差异**：
> 1. **模态**：Dialog 阻塞用户操作，必须响应（确认/取消）后才能继续；Toast 轻量提示，不阻塞
> 2. **异步等待**：Dialog 返回 `Task<DialogResult>`，可等待用户响应；Toast 立即返回
> 3. **自定义内容**：Dialog 支持任意内容（表单/详情/确认框）；Toast 仅消息文字
> 4. **按钮组**：MessageBox 提供预设按钮（OK/Cancel/Yes/No）；Toast 无按钮
> 5. **遮罩层**：Dialog 有半透明遮罩，点击遮罩可关闭（可配置）；Toast 无遮罩

### 核心能力

- **自定义内容**：`AvDialog` 承载任意 `Content`（表单/确认框/详情）
- **4 种消息类型**：Info / Warning / Error / Question（MessageBox 专属）
- **预设按钮组**：OK / OKCancel / YesNo / YesNoCancel
- **异步等待**：`await DialogService.ShowAsync()` 返回用户选择
- **遮罩层**：半透明黑色遮罩，点击可关闭（`MaskClosable`）
- **焦点陷阱**：Tab 循环在 Dialog 内，不跳出遮罩层
- **ESC 关闭**：按 ESC 等同于 Cancel
- **动画**：Scale + Opacity 入场，时长/缓动走令牌
- **ReducedMotion**：`ThemeManager.MotionScale == 0` 时禁用动画
- **主题动态切换**：所有画刷/尺寸/动画通过 `DynamicResource` 引用

### 视觉概览

```
┌─────────────────────────────────────────────────────────────┐
│                       DialogOverlay                          │
│  ┌───────────────────────────────────────────────────────┐  │
│  │                       Mask                             │  │ ← 半透明黑色遮罩（点击可关闭）
│  │   ┌───────────────────────────────────────────────┐   │  │
│  │   │                   Title                        │   │  │ ← PART_Title
│  │   │                                              [×]│   │  │ ← PART_CloseButton
│  │   ├───────────────────────────────────────────────┤   │  │
│  │   │                   Content                      │   │  │ ← PART_ContentPresenter
│  │   │                                               │   │  │
│  │   ├───────────────────────────────────────────────┤   │  │
│  │   │  [确定]  [取消]                               │   │  │ ← PART_ButtonPanel
│  │   └───────────────────────────────────────────────┘   │  │
│  └───────────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────┘
```

---

## 2. 属性列表

### 2.1 AvDialog 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Title` | `string?` | `null` | 对话框标题 |
| `Content` | `object?` (继承) | `null` | 对话框内容（自定义控件/文字等） |
| `ShowCloseButton` | `bool` | `true` | 是否显示关闭按钮 |
| `CloseOnMask` | `bool` | `true` | 点击遮罩是否关闭 |
| `CloseOnEscape` | `bool` | `true` | 按 ESC 是否关闭 |
| `Size` | `DialogSize` | `MD` | 尺寸变体：SM / MD / LG / FullWidth |
| `Width` | `double` | `-1` | 对话框宽度；-1 使用尺寸默认值 |
| `MaxWidth` | `double` | `-1` | 最大宽度；-1 使用尺寸默认值 |
| `Buttons` | `IList<DialogButton>?` | `null` | 按钮集合（手动配置按钮） |
| `DefaultButton` | `DialogResult?` | `null` | 默认聚焦按钮（回车触发） |
| `CancelButton` | `DialogResult?` | `Cancel` | ESC 触发的按钮（默认 Cancel） |
| `IsOpen` | `bool` | `false` | 是否打开（由 DialogService 控制） |
| `DialogId` | `string?` | `null` | 唯一标识，由 DialogService 自动生成 |
| `Background` | `IBrush?` (继承) | `Av.Brush.Dialog.Background` | 对话框背景色 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.Dialog.Foreground` | 对话框文字颜色 |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.Dialog.Border` | 对话框边框色 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.Dialog` | 对话框圆角 |
| `BorderThickness` | `Thickness` (继承) | `Av.Thickness.Dialog.Border` | 对话框边框厚度 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `HasTitle` | `bool` | `Title` 不为空 |
| `HasButtons` | `bool` | `Buttons` 不为空且有元素 |

### 2.2 AvMessageBox 控件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Message` | `string?` | `null` | 消息文字（替代 Content，简化使用） |
| `Type` | `MessageBoxType` | `Info` | 消息类型：Info / Warning / Error / Question |
| `Icon` | `object?` | `null` | 自定义图标，覆盖默认类型图标 |
| `ShowIcon` | `bool` | `true` | 是否显示图标 |
| `Buttons` | `MessageBoxButtons` | `OK` | 按钮组：OK / OKCancel / YesNo / YesNoCancel |
| `Title` | `string?` (继承) | `null` | 对话框标题；为空时使用类型默认标题 |

### 只读派生属性（DirectProperty）

| 属性名 | 类型 | 说明 |
|--------|------|------|
| `EffectiveIcon` | `object?` | 实际显示图标 |
| `EffectiveTitle` | `string?` | 实际显示标题 |
| `EffectiveButtons` | `IList<DialogButton>` | 实际按钮集合 |

### 2.3 DialogOverlay 容器属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `MaskBrush` | `IBrush?` | `Av.Brush.Dialog.Mask` | 遮罩画刷 |
| `MaskClosable` | `bool` | `true` | 点击遮罩是否关闭对话框 |
| `CurrentDialog` | `AvDialog?` | `null` | 当前显示的对话框（只读） |

### 2.4 DialogService 配置属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `DefaultSize` | `DialogSize` | `MD` | 全局默认尺寸 |
| `DefaultCloseOnMask` | `bool` | `true` | 全局默认点击遮罩关闭 |
| `DefaultCloseOnEscape` | `bool` | `true` | 全局默认 ESC 关闭 |
| `IsInitialized` | `bool` | `false` | 服务是否已初始化 |

---

## 3. 枚举类型

### 3.1 DialogSize

```csharp
/// <summary>
/// Dialog 尺寸变体。
/// </summary>
public enum DialogSize
{
    /// <summary>小尺寸：宽度 320px</summary>
    SM,
    /// <summary>中尺寸：宽度 480px（默认）</summary>
    MD,
    /// <summary>大尺寸：宽度 640px</summary>
    LG,
    /// <summary>全宽：宽度 90% 最大 800px</summary>
    FullWidth
}
```

### 3.2 MessageBoxType

```csharp
/// <summary>
/// MessageBox 消息类型，决定图标与颜色方案。
/// </summary>
public enum MessageBoxType
{
    /// <summary>信息提示（蓝色图标）</summary>
    Info,
    /// <summary>警告提示（橙色图标）</summary>
    Warning,
    /// <summary>错误提示（红色图标）</summary>
    Error,
    /// <summary>询问确认（蓝色问号图标）</summary>
    Question
}
```

### 3.3 MessageBoxButtons

```csharp
/// <summary>
/// MessageBox 按钮组配置。
/// </summary>
public enum MessageBoxButtons
{
    /// <summary>仅确定按钮</summary>
    OK,
    /// <summary>确定 + 取消</summary>
    OKCancel,
    /// <summary>是 + 否</summary>
    YesNo,
    /// <summary>是 + 否 + 取消</summary>
    YesNoCancel
}
```

### 3.4 DialogResult

```csharp
/// <summary>
/// Dialog 关闭结果。
/// </summary>
[Flags]
public enum DialogResult
{
    /// <summary>无结果（未响应）</summary>
    None = 0,
    /// <summary>确定</summary>
    OK = 1,
    /// <summary>取消</summary>
    Cancel = 2,
    /// <summary>是</summary>
    Yes = 4,
    /// <summary>否</summary>
    No = 8,
    /// <summary>关闭（点击 X / ESC / 遮罩）</summary>
    Close = 16
}
```

---

## 4. 路由事件

### AvDialog 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Opened` | Bubble | `RoutedEventArgs` | 对话框打开后触发 |
| `Closed` | Bubble | `DialogClosedEventArgs` | 对话框关闭后触发 |
| `Closing` | Bubble | `DialogClosingEventArgs` | 对话框即将关闭时触发（可取消） |

### DialogClosedEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `DialogId` | `string?` | 关闭的 Dialog 唯一标识 |
| `Result` | `DialogResult` | 用户响应结果 |
| `CloseReason` | `DialogCloseReason` | 关闭原因 |

### DialogClosingEventArgs 数据

| 字段 | 类型 | 说明 |
|------|------|------|
| `Result` | `DialogResult` | 拟定的响应结果 |
| `Cancel` | `bool` | 是否取消关闭 |

### DialogCloseReason 枚举

```csharp
/// <summary>
/// Dialog 关闭原因。
/// </summary>
public enum DialogCloseReason
{
    /// <summary>用户点击按钮</summary>
    Button,
    /// <summary>用户点击关闭按钮</summary>
    CloseButton,
    /// <summary>用户点击遮罩</summary>
    Mask,
    /// <summary>用户按 ESC</summary>
    Escape,
    /// <summary>通过 DialogRef.Close() 手动关闭</summary>
    Manual,
    /// <summary>DialogService.Clear() 清空</summary>
    Clear
}
```

---

## 5. 主题资源令牌

### 5.1 画刷令牌（Av.Brush.Dialog.*）

| 令牌键 | 类型 | Light 默认 | Dark 默认 | 说明 |
|--------|------|-----------|----------|------|
| `Av.Brush.Dialog.Background` | SolidColorBrush | `palette:Neutral:0` | `palette:Neutral:800` | 对话框背景色 |
| `Av.Brush.Dialog.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 对话框文字颜色 |
| `Av.Brush.Dialog.Border` | SolidColorBrush | `palette:Neutral:200` | `palette:Neutral:600` | 对话框边框色 |
| `Av.Brush.Dialog.Mask` | SolidColorBrush | `#80000000` | `#80000000` | 遮罩层颜色 |
| `Av.Brush.Dialog.Shadow` | SolidColorBrush | `#1A000000` | `#1A000000` | 阴影色 |
| `Av.Brush.Dialog.Title.Foreground` | SolidColorBrush | `palette:Neutral:900` | `palette:Neutral:50` | 标题文字颜色 |
| `Av.Brush.Dialog.CloseButton.Foreground` | SolidColorBrush | `palette:Neutral:400` | `palette:Neutral:500` | 关闭按钮颜色 |
| `Av.Brush.Dialog.CloseButton.Foreground.Hover` | SolidColorBrush | `palette:Neutral:600` | `palette:Neutral:300` | 关闭按钮悬停颜色 |
| `Av.Brush.Dialog.Button.Primary.Background` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | 主按钮背景色 |
| `Av.Brush.Dialog.Button.Primary.Foreground` | SolidColorBrush | `palette:Neutral:0` | `palette:Neutral:900` | 主按钮文字颜色 |
| `Av.Brush.Dialog.Button.Secondary.Background` | SolidColorBrush | `palette:Neutral:100` | `palette:Neutral:700` | 次按钮背景色 |
| `Av.Brush.Dialog.Button.Secondary.Foreground` | SolidColorBrush | `palette:Neutral:700` | `palette:Neutral:100` | 次按钮文字颜色 |
| `Av.Brush.Dialog.MessageBox.Icon.Info` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | Info 图标颜色 |
| `Av.Brush.Dialog.MessageBox.Icon.Warning` | SolidColorBrush | `palette:Warning:500` | `palette:Warning:400` | Warning 图标颜色 |
| `Av.Brush.Dialog.MessageBox.Icon.Error` | SolidColorBrush | `palette:Error:500` | `palette:Error:400` | Error 图标颜色 |
| `Av.Brush.Dialog.MessageBox.Icon.Question` | SolidColorBrush | `palette:Primary:500` | `palette:Primary:400` | Question 图标颜色 |

### 5.2 尺寸令牌（Av.Double.Dialog.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Dialog.Width.SM` | double | 320 | SM 尺寸宽度 |
| `Av.Double.Dialog.Width.MD` | double | 480 | MD 尺寸宽度 |
| `Av.Double.Dialog.Width.LG` | double | 640 | LG 尺寸宽度 |
| `Av.Double.Dialog.MaxWidth.FullWidth` | double | 800 | FullWidth 最大宽度 |
| `Av.Double.Dialog.MinHeight` | double | 120 | 最小高度 |
| `Av.Double.Dialog.Title.FontSize` | double | 16 | 标题字号 |
| `Av.Double.Dialog.CloseButtonSize` | double | 24 | 关闭按钮尺寸 |
| `Av.Double.Dialog.Button.Height` | double | 36 | 按钮高度 |
| `Av.Double.Dialog.Spacing` | double | 16 | 内容间距 |

### 5.3 厚度令牌（Av.Thickness.Dialog.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Thickness.Dialog.Padding` | Thickness | 24,16,24,24 | 对话框内边距 |
| `Av.Thickness.Dialog.Border` | Thickness | 1,1,1,1 | 边框厚度 |
| `Av.Thickness.Dialog.Shadow` | Thickness | 0,8,32,0 | 阴影偏移 |
| `Av.Thickness.Dialog.Title.Margin` | Thickness | 0,0,0,12 | 标题下边距 |
| `Av.Thickness.Dialog.Content.Margin` | Thickness | 0,0,16,0 | 内容下边距 |
| `Av.Thickness.Dialog.Button.Spacing` | Thickness | 8,0,0,0 | 按钮间距 |

### 5.4 圆角令牌（Av.Corner.Dialog.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Corner.Dialog` | CornerRadius | 8 | 对话框圆角 |
| `Av.Corner.Dialog.Button` | CornerRadius | 4 | 按钮圆角 |

### 5.5 动画令牌（Av.Duration.Dialog.* / Av.Easing.Dialog.*）

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Duration.Dialog.Show` | Duration | 0:0:0.200 | 入场动画时长 |
| `Av.Duration.Dialog.Hide` | Duration | 0:0:0.150 | 出场动画时长 |
| `Av.Easing.Dialog.Show` | Easing | CubicEaseOut | 入场缓动 |
| `Av.Easing.Dialog.Hide` | Easing | CubicEaseIn | 出场缓动 |

---

## 6. 模板结构

### 6.1 AvDialog 模板

```
AvDialog (ContentControl)
└── PART_Root (Border)                          ← 背景/边框/圆角/阴影
    └── Grid RowDefinitions="Auto,*,Auto"
        ├── PART_TitleRow (Grid)                ← Row 0；标题 + 关闭按钮
        │   ├── PART_Title (TextBlock)
        │   └── PART_CloseButton (Button)        ← ShowCloseButton=true 时可见
        ├── PART_ContentPresenter (ContentPresenter)  ← Row 1
        └── PART_ButtonPanel (StackPanel)        ← Row 2；按钮组（水平排列）
            └── Button (×N)                      ← DialogButton
```

### 6.2 AvMessageBox 模板

```
AvMessageBox (AvDialog)
└── PART_Root (Border)
    └── Grid RowDefinitions="Auto,*,Auto"
        ├── PART_TitleRow (Grid)
        ├── Grid Row 1
        │   ├── PART_Icon (Viewbox / Path)      ← 类型图标
        │   └── PART_Message (TextBlock)
        └── PART_ButtonPanel (StackPanel)
```

### 6.3 DialogOverlay 模板

```
DialogOverlay (Canvas)
└── PART_Mask (Border)                          ← 遮罩层，全屏覆盖
    └── PART_DialogContainer (Canvas)           ← 对话框定位容器
        └── AvDialog / AvMessageBox              ← 当前对话框
```

### 6.4 PART 常量定义

```csharp
// AvDialog / AvMessageBox
public static class DialogParts
{
    public const string Root = "PART_Root";
    public const string TitleRow = "PART_TitleRow";
    public const string Title = "PART_Title";
    public const string CloseButton = "PART_CloseButton";
    public const string ContentPresenter = "PART_ContentPresenter";
    public const string ButtonPanel = "PART_ButtonPanel";
    public const string Icon = "PART_Icon";          // MessageBox 专属
    public const string Message = "PART_Message";    // MessageBox 专属
}

// DialogOverlay
public static class DialogOverlayParts
{
    public const string Mask = "PART_Mask";
    public const string DialogContainer = "PART_DialogContainer";
}
```

---

## 7. 伪类映射

### 7.1 AvDialog 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:size-sm` | `Size == SM` | SM 尺寸宽度 |
| `:size-md` | `Size == MD` | MD 尺寸宽度（默认） |
| `:size-lg` | `Size == LG` | LG 尺寸宽度 |
| `:size-fullwidth` | `Size == FullWidth` | 全宽模式 |
| `:has-title` | `Title` 不为空 | 显示标题行 |
| `:no-title` | `Title` 为空 | 隐藏标题行 |
| `:has-buttons` | `Buttons` 有元素 | 显示按钮面板 |
| `:no-buttons` | `Buttons` 为空 | 隐藏按钮面板 |
| `:closable` | `ShowCloseButton == true` | 显示关闭按钮 |
| `:entering` | 入场动画进行中 | Scale 0.9→1 + Opacity 0→1 |
| `:leaving` | 出场动画进行中 | Scale 1→0.9 + Opacity 1→0 |

### 7.2 AvMessageBox 伪类

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:info` | `Type == Info` | Info 图标色 |
| `:warning` | `Type == Warning` | Warning 图标色 |
| `:error` | `Type == Error` | Error 图标色 |
| `:question` | `Type == Question` | Question 图标色 |
| `:has-icon` | `ShowIcon && EffectiveIcon != null` | 显示图标 |
| `:buttons-ok` | `Buttons == OK` | 仅确定按钮 |
| `:buttons-okcancel` | `Buttons == OKCancel` | 确定 + 取消 |
| `:buttons-yesno` | `Buttons == YesNo` | 是 + 否 |
| `:buttons-yesnocancel` | `Buttons == YesNoCancel` | 是 + 否 + 取消 |

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Tab` | 在对话框内容 + 按钮之间循环导航（焦点陷阱） |
| `Shift+Tab` | 反向循环导航 |
| `Enter` | 触发 `DefaultButton`（若设置）或第一个按钮 |
| `Esc` | 触发 `CancelButton`（默认 Cancel），关闭对话框 |
| `Space` | 激活聚焦的按钮 |

---

## 9. 焦点链

对话框打开时：

1. 焦点自动移动到对话框内第一个可聚焦控件
2. `Tab` 循环在对话框内，不跳出遮罩层（焦点陷阱）
3. 关闭后焦点恢复到打开前的元素

---

## 10. 主题 token

### dialog.toml 完整结构

```toml
# Themes/tokens/dialog.toml

# ── 画刷令牌 ──

[[tokens]]
name = "Dialog.Background"
kind = "brush"
values = ["Light=palette:Neutral:0", "Dark=palette:Neutral:800"]

[[tokens]]
name = "Dialog.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:900", "Dark=palette:Neutral:50"]

[[tokens]]
name = "Dialog.Border"
kind = "brush"
values = ["Light=palette:Neutral:200", "Dark=palette:Neutral:600"]

[[tokens]]
name = "Dialog.Mask"
kind = "brush"
values = ["Light=#80000000", "Dark=#80000000"]

[[tokens]]
name = "Dialog.Shadow"
kind = "brush"
values = ["Light=#1A000000", "Dark=#1A000000"]

[[tokens]]
name = "Dialog.Title.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:900", "Dark=palette:Neutral:50"]

[[tokens]]
name = "Dialog.CloseButton.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:400", "Dark=palette:Neutral:500"]

[[tokens]]
name = "Dialog.CloseButton.Foreground.Hover"
kind = "brush"
values = ["Light=palette:Neutral:600", "Dark=palette:Neutral:300"]

[[tokens]]
name = "Dialog.Button.Primary.Background"
kind = "brush"
values = ["Light=palette:Primary:500", "Dark=palette:Primary:400"]

[[tokens]]
name = "Dialog.Button.Primary.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:0", "Dark=palette:Neutral:900"]

[[tokens]]
name = "Dialog.Button.Secondary.Background"
kind = "brush"
values = ["Light=palette:Neutral:100", "Dark=palette:Neutral:700"]

[[tokens]]
name = "Dialog.Button.Secondary.Foreground"
kind = "brush"
values = ["Light=palette:Neutral:700", "Dark=palette:Neutral:100"]

[[tokens]]
name = "Dialog.MessageBox.Icon.Info"
kind = "brush"
values = ["Light=palette:Primary:500", "Dark=palette:Primary:400"]

[[tokens]]
name = "Dialog.MessageBox.Icon.Warning"
kind = "brush"
values = ["Light=palette:Warning:500", "Dark=palette:Warning:400"]

[[tokens]]
name = "Dialog.MessageBox.Icon.Error"
kind = "brush"
values = ["Light=palette:Error:500", "Dark=palette:Error:400"]

[[tokens]]
name = "Dialog.MessageBox.Icon.Question"
kind = "brush"
values = ["Light=palette:Primary:500", "Dark=palette:Primary:400"]

# ── 尺寸令牌 ──

[[tokens]]
name = "Dialog.Width"
kind = "double"
values = ["SM=320", "MD=480", "LG=640"]

[[tokens]]
name = "Dialog.MaxWidth.FullWidth"
kind = "double"
values = ["800"]

[[tokens]]
name = "Dialog.MinHeight"
kind = "double"
values = ["120"]

[[tokens]]
name = "Dialog.Title.FontSize"
kind = "double"
values = ["16"]

[[tokens]]
name = "Dialog.CloseButtonSize"
kind = "double"
values = ["24"]

[[tokens]]
name = "Dialog.Button.Height"
kind = "double"
values = ["36"]

[[tokens]]
name = "Dialog.Spacing"
kind = "double"
values = ["16"]

# ── 厚度令牌 ──

[[tokens]]
name = "Dialog.Padding"
kind = "thickness"
values = ["24,16,24,24"]

[[tokens]]
name = "Dialog.Border"
kind = "thickness"
values = ["1,1,1,1"]

[[tokens]]
name = "Dialog.Shadow"
kind = "thickness"
values = ["0,8,32,0"]

[[tokens]]
name = "Dialog.Title.Margin"
kind = "thickness"
values = ["0,0,0,12"]

[[tokens]]
name = "Dialog.Content.Margin"
kind = "thickness"
values = ["0,0,16,0"]

[[tokens]]
name = "Dialog.Button.Spacing"
kind = "thickness"
values = ["8,0,0,0"]

# ── 圆角令牌 ──

[[tokens]]
name = "Dialog"
kind = "corner"
values = ["8"]

[[tokens]]
name = "Dialog.Button"
kind = "corner"
values = ["4"]

# ── 动画时长令牌 ──

[[tokens]]
name = "Dialog.Duration.Show"
kind = "duration"
values = ["0:0:0.200"]

[[tokens]]
name = "Dialog.Duration.Hide"
kind = "duration"
values = ["0:0:0.150"]

# ── 动画缓动令牌 ──

[[tokens]]
name = "Dialog.Easing.Show"
kind = "easing"
values = ["CubicEaseOut"]

[[tokens]]
name = "Dialog.Easing.Hide"
kind = "easing"
values = ["CubicEaseIn"]
```

---

## 11. Size / Type / Position

### 11.1 Size 规格

| Size | Width | MaxWidth | MinHeight | 圆角 |
|------|-------|----------|-----------|------|
| SM | 320 | - | 120 | 8 |
| MD | 480 | - | 120 | 8 |
| LG | 640 | - | 120 | 8 |
| FullWidth | 90% | 800 | 120 | 8 |

### 11.2 MessageBox Type 视觉方案

| Type | 图标 | 图标色 | 默认标题 |
|------|------|--------|----------|
| Info | ℹ (info circle) | Primary | "提示" |
| Warning | ⚠ (exclamation triangle) | Warning | "警告" |
| Error | ✕ (close circle) | Error | "错误" |
| Question | ? (question circle) | Primary | "确认" |

### 11.3 Position

对话框始终在窗口中央显示（水平和垂直居中），不支持自定义位置。

---

## 12. DialogService API 设计

### 12.1 初始化

```csharp
// 在 App.axaml.cs 或 MainWindow 构造时调用一次
DialogService.Initialize(topLevel);
```

### 12.2 Show 方法族

```csharp
// 自定义内容对话框
Task<DialogResult> ShowAsync(object content, string? title = null, DialogSize? size = null, bool? closeOnMask = null, bool? closeOnEscape = null);

// 消息对话框
Task<DialogResult> ShowMessageAsync(string message, MessageBoxType type = MessageBoxType.Info, MessageBoxButtons buttons = MessageBoxButtons.OK, string? title = null);

// 便捷方法
Task<DialogResult> AlertAsync(string message, string? title = null);
Task<bool> ConfirmAsync(string message, string? title = null);
Task<DialogResult> WarnAsync(string message, string? title = null);
Task<DialogResult> ErrorAsync(string message, string? title = null);

// 配置式方法
Task<DialogResult> ShowAsync(DialogOptions options);
Task<DialogResult> ShowMessageAsync(MessageBoxOptions options);
```

### 12.3 DialogOptions 配置类

```csharp
public class DialogOptions
{
    public object? Content { get; set; }
    public string? Title { get; set; }
    public DialogSize? Size { get; set; }
    public bool? CloseOnMask { get; set; }
    public bool? CloseOnEscape { get; set; }
    public IList<DialogButton>? Buttons { get; set; }
    public DialogResult? DefaultButton { get; set; }
    public DialogResult? CancelButton { get; set; }
}
```

### 12.4 MessageBoxOptions 配置类

```csharp
public class MessageBoxOptions
{
    public string Message { get; set; } = string.Empty;
    public MessageBoxType Type { get; set; } = MessageBoxType.Info;
    public MessageBoxButtons Buttons { get; set; } = MessageBoxButtons.OK;
    public string? Title { get; set; }
    public object? Icon { get; set; }
    public bool? ShowIcon { get; set; }
}
```

### 12.5 DialogButton 类

```csharp
public class DialogButton
{
    public string Text { get; set; } = string.Empty;
    public DialogResult Result { get; set; }
    public bool IsPrimary { get; set; }
    public ICommand? Command { get; set; }
}
```

---

## 13. DialogHost 容器与遮罩

`DialogOverlay` 挂载到 `OverlayLayer`，负责：

1. 渲染半透明遮罩（`MaskBrush`）
2. 点击遮罩关闭对话框（`MaskClosable`）
3. 管理焦点陷阱（Tab 循环在对话框内）
4. ESC 关闭
5. 对话框居中定位

---

## 14. 焦点陷阱与 ESC 关闭

### 焦点陷阱实现

```csharp
// DialogOverlay 订阅 KeyDown 事件
protected override void OnKeyDown(KeyEventArgs e)
{
    if (e.Key == Key.Tab)
    {
        // 查找对话框内所有可聚焦控件
        // 循环导航，阻止焦点跳出对话框
        e.Handled = true;
    }
    base.OnKeyDown(e);
}
```

### ESC 关闭

```csharp
protected override void OnKeyDown(KeyEventArgs e)
{
    if (e.Key == Key.Escape && CloseOnEscape)
    {
        Close(CancelButton ?? DialogResult.Cancel);
        e.Handled = true;
    }
}
```

---

## 15. 与 MessageBox 的差异

| 特性 | AvDialog | AvMessageBox |
|------|----------|--------------|
| 用途 | 自定义内容对话框 | 预设消息对话框 |
| 内容 | 任意 `Content` | `Message` 字符串 + 图标 |
| 按钮 | 手动配置 `Buttons` | 预设 `MessageBoxButtons` |
| 图标 | 无 | 4 种类型图标 |
| 标题 | 手动设置 | 可用类型默认标题 |
| 继承 | ContentControl | AvDialog |

---

## 16. 无障碍（Accessibility）

1. **ARIA 角色**：对话框设置 `AutomationProperties.AutomationId = "Dialog"`；`Role = "dialog"`
2. **屏幕阅读器**：对话框打开时触发 `AutomationPeer.RaiseAutomationEvent`，播报标题 + 内容
3. **焦点管理**：打开时焦点自动移入，关闭时恢复到打开前的元素
4. **键盘可达**：Tab / Shift+Tab 循环，Enter / Esc 可操作
5. **高对比度**：前景/背景对比度符合 WCAG AA

---

## 17. 与 FormItem 集成契约

对话框常用于表单确认/删除确认等场景：

```csharp
private async void OnDeleteClick()
{
    var result = await DialogService.ConfirmAsync("确定要删除此项吗？", "删除确认");
    if (result)
    {
        await _service.DeleteAsync(item);
        ToastService.Success("删除成功");
    }
}
```

---

## 18. 单元测试矩阵

| # | 用例 | 预期 |
|---|------|------|
| 1 | `ShowAsync(content)` 返回 `DialogResult.OK` | 点击确定按钮后返回 |
| 2 | `ConfirmAsync` 返回 `true` | 点击是按钮 |
| 3 | `ConfirmAsync` 返回 `false` | 点击否按钮 |
| 4 | ESC 关闭返回 `Cancel` | CancelButton 默认值 |
| 5 | 点击遮罩关闭 | `CloseOnMask=true` 时关闭 |
| 6 | 点击遮罩不关闭 | `CloseOnMask=false` 时不关闭 |
| 7 | 焦点陷阱 | Tab 不跳出对话框 |
| 8 | 焦点恢复 | 关闭后焦点恢复到打开前元素 |
| 9 | `AlertAsync` 返回 `OK` | 只有一个确定按钮 |
| 10 | `ErrorAsync` 类型为 Error | 图标为错误图标 |
| 11 | 尺寸 SM/MD/LG | 宽度正确 |
| 12 | 自定义按钮 | 按钮数量和文本正确 |

---

## 19. Demo 11 区规划

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | 基础用法 | `AlertAsync` / `ConfirmAsync` |
| 2 | 消息类型 | Info / Warning / Error / Question |
| 3 | 按钮组 | OK / OKCancel / YesNo / YesNoCancel |
| 4 | 尺寸 | SM / MD / LG / FullWidth |
| 5 | 自定义内容 | 表单对话框 |
| 6 | 自定义按钮 | 配置多个按钮 + 回调 |
| 7 | 遮罩关闭 | `CloseOnMask` 开关 |
| 8 | ESC 关闭 | `CloseOnEscape` 开关 |
| 9 | 无标题 | `Title=null` |
| 10 | 无关闭按钮 | `ShowCloseButton=false` |
| 11 | 异步等待 | `await ShowAsync()` 返回结果 |

---

## 20. 迁移指南

### 从 ContentDialog 迁移

```csharp
// ❌ 旧代码
var dialog = new ContentDialog { Content = new MyForm() };
var result = await dialog.ShowAsync();

// ✅ 新代码
var result = await DialogService.ShowAsync(new MyForm(), "表单标题");
```

---

## 21. 常见问题

### Q1：如何获取用户输入？

通过自定义 Content 传递 ViewModel，对话框关闭后读取 ViewModel 属性：

```csharp
var vm = new FormViewModel();
var result = await DialogService.ShowAsync(new FormView { DataContext = vm }, "表单");
if (result == DialogResult.OK)
{
    var data = vm.GetData();
}
```

### Q2：如何阻止关闭？

订阅 `Closing` 事件，设置 `e.Cancel = true`。

### Q3：多个对话框嵌套？

支持。每次 `ShowAsync` 创建新的 `DialogOverlay` 层。

---

## 22. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-07-27 | 初始文档：AvDialog / AvMessageBox / DialogService / DialogOverlay / 4 类型 / 4 按钮组 / 焦点陷阱 / ESC 关闭 / 异步等待 |