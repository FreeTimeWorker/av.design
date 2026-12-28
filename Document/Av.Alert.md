# Av.Alert 组件文档（AvAlert / AvResult）

> **文档版本**: v1.0.0
> **创建日期**: 2026-08-12
> **状态**: 已完成（Task F4.1）
> **相关任务**: `组件开发后续计划.md` § Phase F · 组件 F4 · Task F4.1 ~ F4.2
> **参考蓝本**: [Av.Notification.md](./Av.Notification.md)（反馈类组件结构）/ [Av.Steps.md](./Av.Steps.md)（双控件 + 令牌 + 测试矩阵结构）
> **主题依据**: [主题系统-通用组件规则.md](./主题系统-通用组件规则.md)（GenericComponentBrushRule 命名约定；本文档组件**需要具体 Rule**，理由见 §5.5）

> ⚠️ **本文档为需求文档（先文档后代码）**：`Av.Alert` 组件（AvAlert + AvResult 两个控件）尚未实现，F4.2 将完全按本文档实现控件 + 主题 + Demo。文中所有属性/枚举/事件/令牌/伪类/映射表即为验收标准。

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
10. [主题 token（alert.toml / result.toml）](#10-主题-tokenalerttoml--resulttoml)
11. [Size 规格与布局](#11-size-规格与布局)
12. [无障碍（Accessibility）](#12-无障碍accessibility)
13. [与生态组件对比（Ant Design / Element Plus）](#13-与生态组件对比ant-design--element-plus)
14. [单元测试矩阵](#14-单元测试矩阵)
15. [Demo 区规划](#15-demo-区规划)
16. [迁移指南](#16-迁移指南)
17. [常见问题](#17-常见问题)
18. [已知限制（v1）](#18-已知限制v1)
19. [版本历史](#19-版本历史)

---

## 1. 概述

`Av.Alert` 程序集提供**两个结果反馈控件**（非弹层、非服务驱动，直接放入页面布局），命名空间 `Av.Alert.Controls`：

- **`AvAlert`**：页面内联提示条（Inline Alert）。用于在页面内容流中就地展示某类信息：表单校验错误汇总、页面顶部全局提示、表单成功保存提示等。可关闭（`Closable`）、可带类型图标（`ShowIcon`）、可带右侧操作区（`Action`，如"查看详情"按钮）。
- **`AvResult`**：操作结果页（Result Page）。用于整页/整块区域的操作结果呈现：支付成功页、404 页面、500 错误页、数据提交完成页。居中排版大图标 + 标题 + 描述 + 操作区（`Extra`，如按钮组）。

> **工程组织（F4.2 约定）**：两个控件放入**同一个项目** `Av.Alert`（参考 `Av.Steps` 项目同时含 `AvSteps` + `AvStepItem` 的先例），避免两个微型项目与两份主题文件的重复工程开销。若后续 `AvResult` 需要独立发布，可拆出 `Av.Result` 项目并复制主题文件，v1 不拆。

### 与弹层/浮层反馈组件的定位差异

| 维度 | **AvAlert** | **AvResult** | Av.Notification | Av.Toast | Av.Dialog |
|------|-------------|--------------|-----------------|----------|-----------|
| 呈现位置 | **页面内容流内**（内联） | **页面内容流内**（居中大块） | Overlay 浮层（右上角等） | Overlay 浮层 | 模态弹窗（遮罩） |
| 生命周期 | 随宿主布局存在，可手动关闭 | 随宿主布局存在，不消失 | 自动关闭 / 手动关闭 | 自动消失 | 模态，须用户操作 |
| 使用方式 | XAML 直接声明 / 数据绑定 | XAML 直接声明 / 路由页面 | 服务驱动 `NotificationService.Show(...)` | 服务驱动 `ToastService` | 服务驱动 `DialogService` |
| 信息量 | 标题 + 描述 + 操作区 | 大图标 + 标题 + 描述 + 操作区 | 图标 + 标题 + 正文 | 单行消息 | 自定义内容 |
| 打断性 | 不打断（融入页面） | 不打断（页面一部分） | 轻打扰 | 极轻 | **强打断（模态）** |
| 是否可交互 | 关闭按钮 + 操作区 | 操作区 | 关闭按钮（规划操作按钮组） | 点击关闭 | 按钮组 |
| 适用场景 | 表单错误汇总、页面内提示 | 支付成功页、404/500 页、提交完成页 | 版本公告、审批结果 | 保存成功即时反馈 | 确认、二次确认、流程阻断 |

**一句话定位**：Toast/Notification 是"飘出来的反馈"（转瞬即逝或悬浮），Alert/Result 是"长在页面里的反馈"（随内容布局、常驻）。两者互补：Alert 适合**就地提示**，Result 适合**独立结果页/结果区块**。

### 核心能力

- **`AvAlert` 4 种类型**：`Type(Info/Success/Warning/Error)`，各自成套配色（浅色底 + 深色文字 + 状态色图标/左强调条）与默认图标
- **`AvAlert` 可关闭**：`Closable=true` 显示关闭按钮（可聚焦），点击触发 `Closed` 路由事件并隐藏自身
- **`AvAlert` 图标开关**：`ShowIcon` 控制类型图标显隐（默认显示）
- **`AvAlert` 操作区**：`Action`（object?）渲染在右侧，如"查看详情"/"撤销"按钮
- **`AvResult` 6 种状态**：`Status(Success/Info/Warning/Error/404/500)`，各自默认大图标与配色
- **`AvResult` 图标可覆盖**：`Icon`（Geometry?）非空时替换 Status 默认图标
- **`AvResult` 操作区**：`Extra`（object?）承载按钮组等
- **标题/描述均为 object?**：可传字符串、`TextBlock`、任意控件（经 `ContentPresenter` 呈现），支持富内容
- **主题动态切换**：所有画刷/尺寸经 `DynamicResource` 引用令牌，Light/Dark 热切换（**需要 `AlertRule` / `ResultRule` 具体 Rule，见 §5.5**）
- **ReducedMotion**：过渡动画时长/缓动走令牌，`ThemeManager.MotionScale == 0` 时禁用
- **零依赖**：仅用框架 `Transitions`（`BrushTransition` / `OpacityTransition`），不依赖 `Av.Animation`（与 Notification 一致）

### 视觉概览

```
AvAlert（Info 类型，内联于页面）：
┌──────────────────────────────────────────────────────────────┐
│ ▌ [ⓘ] 系统将于 22:00 升级维护                    [查看详情] [×] │
│ ▌     预计耗时 30 分钟，请提前保存未提交的内容                  │
└──────────────────────────────────────────────────────────────┘
  ▲ 4px 左强调条（Type 色 500）    ▲ 图标      ▲ Action  ▲ 关闭按钮
    背景 = 类型浅色调（Primary:50），边框 = 类型浅边框（Primary:200）

AvResult（Success，居中于页面内容区）：
                ┌──────────────────────────────┐
                │           ◉ ✓                │  ← 64px 大图标（Status 默认几何）
                │                              │
                │       支付成功                │  ← Title（SemiBold 24px）
                │   订单 #20260812001 已确认     │  ← Description（14px 次级色）
                │                              │
                │   [ 返回首页 ]  [ 查看订单 ]   │  ← Extra（按钮组）
                └──────────────────────────────┘
```

### 与计划文档的差异说明

`组件开发后续计划.md` F4.1 的目标属性与本文档完全一致（无新增、无删减），以下为**取舍决定**（F4.2 必须遵守）：

1. `Closable` 默认 **`false`**（与 Ant Design / Element Plus 一致：内联提示默认不可关闭，需要时显式开启）
2. `ShowIcon` 默认 **`true`**（与 Ant/Element 一致）
3. `Result.Status` 默认 **`Success`**（与 Ant Design Result 默认 `success` 一致）
4. 枚举命名：`ResultStatus.NotFound404` / `ResultStatus.ServerError500`（保留数字语义，见 §3.2）
5. 配色方案：**浅色底 + 深色文字**（与 Notification 的类型变体风格一致），因此**必须编写 `AlertRule` / `ResultRule` 具体 Rule**（§5.5 说明原因与备选折衷方案）

---

## 2. 属性列表

### 2.1 AvAlert 控件属性（全部 StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Type` | `AlertType` | `Info` | 提示类型：Info / Success / Warning / Error。决定成套配色（背景/边框/图标/左强调条）与默认图标几何。变化时更新 `:type-*` 伪类并刷新 `PART_Icon.Data` |
| `Title` | `object?` | `null` | 提示标题。经 `ContentPresenter` 呈现（字符串 → 自动 TextBlock，也可传任意控件）。`null` 时不渲染标题行 |
| `Description` | `object?` | `null` | 提示正文（可选）。位于标题下方，自动换行。`null` 时不渲染正文行。与 `Title` 均 `null` 时仅显示图标 + 操作区/关闭按钮 |
| `Closable` | `bool` | `false` | 是否显示关闭按钮。`true` 时渲染 `PART_CloseButton`（可聚焦），点击 → `Close()` → 触发 `Closed` 路由事件。联动 `:closable` 伪类 |
| `ShowIcon` | `bool` | `true` | 是否显示类型图标（`PART_Icon`）。`false` 时隐藏图标，内容整体左移 |
| `Action` | `object?` | `null` | 右侧操作区内容（如"查看详情"按钮、链接文本）。经 `ContentPresenter` 呈现，位于标题行右侧、关闭按钮左侧。`null` 时不渲染操作区。联动 `:has-action` 伪类 |

> **属性联动说明**：
> - `Type` → `:type-*` 伪类（互斥）+ `PART_Icon.Data`（几何常量表 §6.3）
> - `Closable` → `PART_CloseButton.IsVisible` + `:closable` 伪类
> - `ShowIcon` → `PART_Icon.IsVisible`（`TemplateBinding` 直绑，无伪类）
> - `Title` / `Description` / `Action` → 各自 `ContentPresenter` 的 `Content` + `:has-title` / `:has-description` / `:has-action` 伪类

### 2.2 AvResult 控件属性（全部 StyledProperty）

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Status` | `ResultStatus` | `Success` | 结果状态：Success / Info / Warning / Error / 404 / 500。决定默认大图标几何与配色（`:status-*` 伪类）。`Icon == null` 时按状态取默认几何 |
| `Title` | `object?` | `null` | 结果标题（如"支付成功"、"页面不存在"）。`ContentPresenter` 呈现，SemiBold 24px 居中 |
| `Description` | `object?` | `null` | 结果描述（可选）。标题下方，14px 次级色，自动换行（最大宽度 `Av.Double.Result.MaxWidth`） |
| `Icon` | `Geometry?` | `null` | 自定义大图标几何。**非空时覆盖 Status 默认图标**（`EffectiveIcon = Icon ?? StatusDefaultGeometry(Status)`），颜色仍取当前 Status 的图标色（`:has-custom-icon` 伪类标记） |
| `Extra` | `object?` | `null` | 操作区内容（按钮组等），位于描述下方居中。`null` 时不渲染。联动 `:has-extra` 伪类 |

> **属性联动说明**：
> - `Status` → `:status-*` 伪类（互斥，6 个）+ `EffectiveIcon` 几何
> - `Icon` → `EffectiveIcon` + `:has-custom-icon` 伪类（图标几何自定义，颜色仍跟 Status）
> - `Title` / `Description` / `Extra` → 各自 `ContentPresenter` 的 `Content` + `:has-title` / `:has-description` / `:has-extra` 伪类

### 2.3 样式默认值（来自 Template 的 Style Setter，非 StyledProperty 默认值）

**AvAlert**：

| 属性 | 值 | 说明 |
|------|-----|------|
| `Background` | `{DynamicResource Av.Brush.Alert.Type.Info.Background}` | 类型浅色底（`:type-*` 覆盖） |
| `BorderBrush` | `{DynamicResource Av.Brush.Alert.Type.Info.Border}` | 类型浅边框（`:type-*` 覆盖） |
| `BorderThickness` | `{DynamicResource Av.Thickness.Alert.Border}` | 1px 全边框 |
| `CornerRadius` | `{DynamicResource Av.Corner.Alert}` | 8px 圆角 |
| `Padding` | `{DynamicResource Av.Thickness.Alert.Padding}` | 12,8 |
| `MinWidth` | `240`（经 `Av.Double.Alert` 无令牌时模板内合理值） | 最小宽度 |
| `FontSize` | `{DynamicResource Av.Double.Alert.Title.FontSize}` | 基准字号（正文 13px 在模板内单独设置） |

**AvResult**：

| 属性 | 值 | 说明 |
|------|-----|------|
| `HorizontalAlignment` / `VerticalAlignment` | `Center` / `Center` | 默认居中（页面使用时可覆盖） |
| `MaxWidth` | `{DynamicResource Av.Double.Result.MaxWidth}` | 480，正文换行上限 |
| `Padding` | `{DynamicResource Av.Thickness.Result.Padding}` | 16 |

### 2.4 使用示例

```xml
<!-- AvAlert：表单错误汇总（Error） -->
<al:AvAlert Type="Error" Title="提交失败，请检查以下问题" Closable="True"
            ShowIcon="True" Closed="OnAlertClosed">
  <al:AvAlert.Description>
    <StackPanel>
      <TextBlock Text="· 手机号格式不正确"/>
      <TextBlock Text="· 验证码已过期，请重新获取"/>
    </StackPanel>
  </al:AvAlert.Description>
  <al:AvAlert.Action>
    <Button Content="查看详情" Command="{Binding ShowDetailCommand}"/>
  </al:AvAlert.Action>
</al:AvAlert>

<!-- AvResult：支付成功页 -->
<al:AvResult Status="Success" Title="支付成功"
             Description="订单 #20260812001 已确认，预计 2 个工作日内发货">
  <al:AvResult.Extra>
    <StackPanel Orientation="Horizontal" Spacing="12">
      <Button Content="返回首页" Command="{Binding HomeCommand}"/>
      <Button Content="查看订单" Classes="primary" Command="{Binding OrderCommand}"/>
    </StackPanel>
  </al:AvResult.Extra>
</al:AvResult>
```

---

## 3. 枚举类型

### 3.1 AlertType（`Av.Alert.Enums`）

```csharp
/// <summary>
/// 提示条类型，决定成套配色（背景/边框/图标/左强调条）与默认图标几何。
/// </summary>
public enum AlertType
{
    /// <summary>信息（蓝色系，主色 Primary）</summary>
    Info,
    /// <summary>成功（绿色系 Success）</summary>
    Success,
    /// <summary>警告（橙色系 Warning）</summary>
    Warning,
    /// <summary>错误（红色系 Error）</summary>
    Error
}
```

### 3.2 ResultStatus（`Av.Alert.Enums`）

```csharp
/// <summary>
/// 结果页状态，决定默认大图标几何与配色。
/// </summary>
public enum ResultStatus
{
    /// <summary>成功（绿色系 Success）</summary>
    Success,
    /// <summary>信息（蓝色系 Primary）</summary>
    Info,
    /// <summary>警告（橙色系 Warning）</summary>
    Warning,
    /// <summary>错误（红色系 Error）</summary>
    Error,
    /// <summary>404 页面不存在（蓝色系 Primary + 放大镜图标）</summary>
    NotFound404,
    /// <summary>500 服务器错误（红色系 Error + 惊叹号圆圈图标）</summary>
    ServerError500
}
```

> **状态 → 调色板 / 图标对照**（v1 决定）：

| Status | 调色板 | 图标语义 |
|--------|--------|----------|
| Success | Success | 圆圈 + 对勾 |
| Info | Primary | 圆圈 + i |
| Warning | Warning | 三角 + ! |
| Error | Error | 圆圈 + ✕ |
| NotFound404 | Primary | 放大镜（圆圈 + 手柄） |
| ServerError500 | Error | 圆圈 + ! |

> **注意**：库中**没有独立 Info 调色板**，Info/404 状态统一取 **Primary** 主色（与 Notification 的 `IconInfo → palette:Primary:500` 处理一致）。这正是必须写具体 Rule 的原因之一（见 §5.5）。

---

## 4. 路由事件

### AvAlert 路由事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Closed` | Bubble | `RoutedEventArgs` | 关闭后触发（点击关闭按钮 / 调用 `Close()` 均触发）。父级可订阅以感知关闭（如隐藏宿主区块、恢复可再次提示的状态） |

### 关闭契约（Close() 语义，F4.2 按此实现）

1. **触发途径**：点击 `PART_CloseButton` → `Close()`；或外部调用 `AvAlert.Close()`
2. **行为**：`Close()` 将 `IsVisible` 置为 `false`（内联空间塌陷，布局自然回收）并触发 `Closed`（Bubble）
3. **幂等**：同一关闭周期内重复调用 `Close()` 不重复触发 `Closed`（`_isClosed` 防重入；`IsVisible == false` 时 `Close()` 直接返回）
4. **重新显示**：外部将 `IsVisible` 置回 `true` 即重新显示，防重入标志复位，之后再次 `Close()` 可再次触发 `Closed`
5. **不触发 `Closed` 的隐藏**：外部直接设置 `IsVisible = false` 不触发事件（显隐由宿主控制，事件只表达"用户关闭意图"）

### 关闭途径汇总

| 关闭途径 | 触发机制 |
|----------|----------|
| 点击关闭按钮 | `PART_CloseButton.Click` → `Close()` → `IsVisible=false` + `Closed` |
| 外部调用 | `avAlert.Close()` → 同上 |
| 外部隐藏 | `avAlert.IsVisible = false` → **不**触发 `Closed` |

### AvResult 路由事件

**无**。`AvResult` 为纯展示控件（无内部交互、无状态变更），v1 不声明任何路由事件。操作通过 `Extra` 中的按钮等自行绑定。

---

## 5. 主题资源令牌

> ⚠️ **本章为 F4.2 的直接实现依据**：所有键名、Light/Dark 值、分组**不得改名**（`ThemeKeyAuditor` 会按「模板引用 = toml 声明 = Rule 映射」三处一致性审计）。

### 5.1 AvAlert 画刷令牌（Av.Brush.Alert.*，17 个，由 **AlertRule** 映射）

| 令牌键 | Light 默认 | Dark 默认 | 用途 |
|--------|-----------|----------|------|
| `Av.Brush.Alert.Bg` | `#FFFFFF` | `palette:Neutral:800` | 中性回退背景（`:type-*` 覆盖前的默认） |
| `Av.Brush.Alert.Border` | `palette:Neutral:200` | `palette:Neutral:700` | 中性回退边框 |
| `Av.Brush.Alert.Title` | `palette:Neutral:900` | `palette:Neutral:50` | 标题文字（深色文字 on 浅色底） |
| `Av.Brush.Alert.Description` | `palette:Neutral:600` | `palette:Neutral:300` | 正文文字（次级） |
| `Av.Brush.Alert.CloseIcon` | `palette:Neutral:400` | `palette:Neutral:400` | 关闭按钮 × 图标 |
| `Av.Brush.Alert.Type.Info.Background` | `palette:Primary:50` | `palette:Primary:900` | Info 类型浅色底 |
| `Av.Brush.Alert.Type.Info.Border` | `palette:Primary:200` | `palette:Primary:700` | Info 类型边框 |
| `Av.Brush.Alert.Type.Info.Icon` | `palette:Primary:500` | `palette:Primary:400` | Info 图标 + **左强调条**（共用） |
| `Av.Brush.Alert.Type.Success.Background` | `palette:Success:50` | `palette:Success:900` | Success 类型浅色底 |
| `Av.Brush.Alert.Type.Success.Border` | `palette:Success:200` | `palette:Success:700` | Success 类型边框 |
| `Av.Brush.Alert.Type.Success.Icon` | `palette:Success:500` | `palette:Success:400` | Success 图标 + 左强调条 |
| `Av.Brush.Alert.Type.Warning.Background` | `palette:Warning:50` | `palette:Warning:900` | Warning 类型浅色底 |
| `Av.Brush.Alert.Type.Warning.Border` | `palette:Warning:200` | `palette:Warning:700` | Warning 类型边框 |
| `Av.Brush.Alert.Type.Warning.Icon` | `palette:Warning:500` | `palette:Warning:400` | Warning 图标 + 左强调条 |
| `Av.Brush.Alert.Type.Error.Background` | `palette:Error:50` | `palette:Error:900` | Error 类型浅色底 |
| `Av.Brush.Alert.Type.Error.Border` | `palette:Error:200` | `palette:Error:700` | Error 类型边框 |
| `Av.Brush.Alert.Type.Error.Icon` | `palette:Error:500` | `palette:Error:400` | Error 图标 + 左强调条 |

### 5.2 AvResult 画刷令牌（Av.Brush.Result.*，8 个，由 **ResultRule** 映射）

| 令牌键 | Light 默认 | Dark 默认 | 用途 |
|--------|-----------|----------|------|
| `Av.Brush.Result.Title` | `palette:Neutral:900` | `palette:Neutral:50` | 结果标题 |
| `Av.Brush.Result.Description` | `palette:Neutral:500` | `palette:Neutral:400` | 结果描述 |
| `Av.Brush.Result.Icon.Success` | `palette:Success:500` | `palette:Success:400` | Success 大图标 |
| `Av.Brush.Result.Icon.Info` | `palette:Primary:500` | `palette:Primary:400` | Info 大图标 |
| `Av.Brush.Result.Icon.Warning` | `palette:Warning:500` | `palette:Warning:400` | Warning 大图标 |
| `Av.Brush.Result.Icon.Error` | `palette:Error:500` | `palette:Error:400` | Error 大图标 |
| `Av.Brush.Result.Icon.404` | `palette:Primary:500` | `palette:Primary:400` | 404 大图标（Primary 蓝） |
| `Av.Brush.Result.Icon.500` | `palette:Error:500` | `palette:Error:400` | 500 大图标（Error 红） |

### 5.3 AvAlert 尺寸/厚度/圆角/时长令牌

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Alert.Title.FontSize` | double | `14` | 标题字号（SemiBold） |
| `Av.Double.Alert.Description.FontSize` | double | `13` | 正文字号 |
| `Av.Double.Alert.Icon.Size` | double | `18` | 类型图标渲染尺寸（几何按 24 视口 Stretch 缩放） |
| `Av.Double.Alert.Icon.Stroke` | double | `2` | 图标描边厚度（几何为描边型） |
| `Av.Double.Alert.CloseIcon.Size` | double | `12` | 关闭按钮内 × 图标尺寸（按钮命中区 20×20） |
| `Av.Double.Alert.Spacing` | double | `8` | 图标/文字/操作区/关闭按钮之间的间距 |
| `Av.Thickness.Alert.Border` | Thickness | `1` | 全边框厚度 |
| `Av.Thickness.Alert.Accent` | Thickness | `4` | 左强调条宽度（颜色 = 类型 Icon 色） |
| `Av.Thickness.Alert.Padding` | Thickness | `12,8` | 内容内边距（左右 12 / 上下 8） |
| `Av.Corner.Alert` | CornerRadius | `8` | 容器圆角 |
| `Av.Duration.Alert.TypeChange` | Duration | `0:0:0.150` | Type 切换时背景/边框/强调条颜色过渡 |
| `Av.Duration.Alert.Closed` | Duration | `0:0:0.150` | 关闭时透明度淡出动画 |
| `Av.Easing.Alert.TypeChange` | Easing | `CubicOut` | 颜色过渡缓动 |

### 5.4 AvResult 尺寸/厚度/时长令牌

| 令牌键 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Av.Double.Result.Icon.Size` | double | `64` | 大图标渲染尺寸 |
| `Av.Double.Result.Icon.Stroke` | double | `2` | 大图标描边厚度（24 视口缩放后 ≈ 5.3px 实绘） |
| `Av.Double.Result.Title.FontSize` | double | `24` | 标题字号（SemiBold） |
| `Av.Double.Result.Description.FontSize` | double | `14` | 描述字号 |
| `Av.Double.Result.Spacing` | double | `16` | 图标/标题/描述/操作区之间的垂直间距 |
| `Av.Double.Result.MaxWidth` | double | `480` | 内容最大宽度（描述换行上限） |
| `Av.Thickness.Result.Padding` | Thickness | `16` | 内容内边距 |
| `Av.Duration.Result.StatusChange` | Duration | `0:0:0.200` | Status 切换时图标颜色过渡 |
| `Av.Easing.Result.StatusChange` | Easing | `CubicOut` | 颜色过渡缓动 |

### 5.5 ⚠️ Rule 需求结论：**必须编写 `AlertRule` / `ResultRule` 具体 Rule**

**结论**：`AvAlert` 与 `AvResult` **不能走 `GenericComponentBrushRule` 自动推导**，必须编写具体 Rule（`Av.Theme/Semantic/Rules/AlertRule.cs` + `ResultRule.cs`，结构参考 `NotificationRule.cs`），并注册到 `SemanticMapper`（位置：`NotificationRule` 附近，`GenericComponentBrushRule` **之前**）。原因：

1. **浅色底 + 深色文字方案无法推导**：类型底需要 `X:50`（Light）/ `X:900`（Dark）的**浅色调**，而通用规则对含 `Background` 段的键强制映射为**中性容器色**（白/深 800），对含 `Info`/`Success` 等状态段的键映射为**实色 500/400**。两者都不是"浅色底"语义——`Alert.Type.Info.Background` 会被推成 `palette:Info:500`（见下条）或中性白，不是 `Primary:50`。
2. **库中无独立 `Info` 调色板**：通用规则对含 `Info` 段的键映射 `palette:Info:500`，该 Source 不存在 → `ThemeKeyAuditor` 启动报 **[未解析]**。Info 语义必须显式落到 `Primary` 调色板（Rule 中写死）。
3. **文字色与类型色分离**：`Title`（深 900）压在 `Type.X.Background`（浅 50）上，需要 Rule 同时保证 `Title`/`Description` 键取中性文字色阶而非类型色。
4. **生态一致性**：Notification 已建立"类型浅底 + 类型边框 + 类型图标"的 Rule 先例，Alert/Result 沿用同一风格，用户迁移零心智成本。

**AlertRule / ResultRule 映射表（F4.2 直接抄写为 switch case）**：

```csharp
// Av.Theme/Semantic/Rules/AlertRule.cs —— 结构参考 NotificationRule.cs
internal sealed class AlertRule : ISemanticRule
{
    public bool TryMap(ThemeDefinition theme, IContrastAdjuster contrast, string key, string[] segments, out SemanticResource mapped)
    {
        if (segments.Length >= 4 && segments[1] == "Brush" && segments[2] == "Alert")
        {
            var path = string.Join('.', segments.Skip(3));
            bool dark = theme.IsDark;
            mapped = path switch
            {
                // 中性回退
                "Bg"                     => new SemanticResource(key, dark ? "palette:Neutral:800" : "#FFFFFF"),
                "Border"                 => new SemanticResource(key, dark ? "palette:Neutral:700" : "palette:Neutral:200"),
                "Title"                  => new SemanticResource(key, dark ? "palette:Neutral:50"  : "palette:Neutral:900"),
                "Description"            => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:600"),
                "CloseIcon"              => new SemanticResource(key, dark ? "palette:Neutral:400" : "palette:Neutral:400"),
                // 类型配色（浅底 / 浅边框 / 图标+强调条 500）
                "Type.Info.Background"    => new SemanticResource(key, dark ? "palette:Primary:900"  : "palette:Primary:50"),
                "Type.Info.Border"        => new SemanticResource(key, dark ? "palette:Primary:700"  : "palette:Primary:200"),
                "Type.Info.Icon"          => new SemanticResource(key, dark ? "palette:Primary:400"  : "palette:Primary:500"),
                "Type.Success.Background" => new SemanticResource(key, dark ? "palette:Success:900"  : "palette:Success:50"),
                "Type.Success.Border"     => new SemanticResource(key, dark ? "palette:Success:700"  : "palette:Success:200"),
                "Type.Success.Icon"       => new SemanticResource(key, dark ? "palette:Success:400"  : "palette:Success:500"),
                "Type.Warning.Background" => new SemanticResource(key, dark ? "palette:Warning:900"  : "palette:Warning:50"),
                "Type.Warning.Border"     => new SemanticResource(key, dark ? "palette:Warning:700"  : "palette:Warning:200"),
                "Type.Warning.Icon"       => new SemanticResource(key, dark ? "palette:Warning:400"  : "palette:Warning:500"),
                "Type.Error.Background"   => new SemanticResource(key, dark ? "palette:Error:900"    : "palette:Error:50"),
                "Type.Error.Border"       => new SemanticResource(key, dark ? "palette:Error:700"    : "palette:Error:200"),
                "Type.Error.Icon"         => new SemanticResource(key, dark ? "palette:Error:400"    : "palette:Error:500"),
                _ => new SemanticResource(key, dark ? "palette:Neutral:300" : "palette:Neutral:300")
            };
            return true;
        }
        mapped = null!; return false;
    }
}
```

```csharp
// Av.Theme/Semantic/Rules/ResultRule.cs —— 结构同上
// "Title"      => dark ? "palette:Neutral:50"  : "palette:Neutral:900"
// "Description"=> dark ? "palette:Neutral:400" : "palette:Neutral:500"
// "Icon.Success" => dark ? "palette:Success:400" : "palette:Success:500"
// "Icon.Info"    => dark ? "palette:Primary:400"  : "palette:Primary:500"
// "Icon.Warning" => dark ? "palette:Warning:400"  : "palette:Warning:500"
// "Icon.Error"   => dark ? "palette:Error:400"    : "palette:Error:500"
// "Icon.404"     => dark ? "palette:Primary:400"  : "palette:Primary:500"
// "Icon.500"     => dark ? "palette:Error:400"    : "palette:Error:500"
// 默认 case 同上
```

> **备选折衷方案（实色底，仅当 F4.2 明确放弃 Rule 时）**：若开发 Agent 选择"零 Rule"，则退化为**实色底 + 白字**：`Type.X.Background` → `X:500 / X:400`、`Border` → `X:600 / X:300`、`Icon`/`Title`/`Description` 全部 → 白（`Neutral:50`）。此时 `Type.X.Background` 恰好命中通用规则 ②（状态色段）推导为 `X:500/400`，`Title`/`Description` 段命中 ③ 中性文字——**但文字色是深色（900），压在实色底上对比度不足**（Warning:500 上 Neutral:900 对比 ≈ 2:1），必须同时把 `Title`/`Description` 键改名（如 `TitleOnColor`）才能推成浅色。**结论：折衷方案并不比写 Rule 省事，且视觉与 Notification 不一致，本库不推荐**。v1 采用主方案（浅底深字 + Rule）。

> **语义资源 XAML**：主题系统已移除静态语义 axaml（见 `主题系统-通用组件规则.md` §8），Rule 为唯一事实来源。**F4.2 不需要**创建 `Av.Theme/Themes/Semantic/Alert.axaml` 或 `Result.axaml`。

---

## 6. 模板结构

### 6.1 AvAlert 模板（Alert.Template.axaml）

```
AvAlert (TemplatedControl, Focusable=false)
└── PART_Root (Border)                              ← Background=Type.X.Background（:type-* 覆盖）
    │                                                 BorderBrush=Type.X.Border；BorderThickness=Av.Thickness.Alert.Border
    │                                                 CornerRadius=Av.Corner.Alert；Padding=Av.Thickness.Alert.Padding
    └── Grid ColumnDefinitions="Auto,*,Auto"        ← 强调条 | 内容 | 右侧操作区
        ├── PART_Accent (Border, Col 0)             ← 左强调条：Width=Av.Thickness.Alert.Accent（4），
        │                                             Background=Av.Brush.Alert.Type.X.Icon（:type-* 覆盖），
        │                                             CornerRadius=2，VerticalAlignment=Stretch，Margin=0,0,8,0
        ├── Grid.Column=1 → StackPanel Spacing=Av.Double.Alert.Spacing/2
        │   ├── PART_Title (ContentPresenter)       ← Content={TemplateBinding Title}；SemiBold 14px；
        │   │                                         Foreground=Av.Brush.Alert.Title；TextWrapping=Wrap
        │   │                                         IsVisible 由 :has-title 控制
        │   └── PART_Description (ContentPresenter) ← Content={TemplateBinding Description}；13px；
        │                                             Foreground=Av.Brush.Alert.Description；TextWrapping=Wrap
        │                                             IsVisible 由 :has-description 控制
        └── Grid.Column=2 → StackPanel Orientation=Horizontal Spacing=Av.Double.Alert.Spacing
            ├── PART_Action (ContentPresenter)      ← Content={TemplateBinding Action}；VerticalAlignment=Center
            │                                         IsVisible 由 :has-action 控制
            └── PART_CloseButton (Button)           ← 20×20 命中区，Padding=0，Background=Transparent，
                                                      BorderThickness=0，VerticalAlignment=Center；
                                                      IsVisible={TemplateBinding Closable}（直绑，无伪类）
                                                      内含 Viewbox 12×12 + Path（× 图标，
                                                      Stroke=Av.Brush.Alert.CloseIcon，StrokeThickness=1.5）；
                                                      AutomationProperties.Name="关闭"
```

> **强调条实现要点**：`PART_Accent` 位于 Grid 第一列（在 Padding 内、贴近内容左侧），颜色复用类型 `Icon` 色（500）——**不新增 Accent 专用令牌**。若视觉要求强调条贴容器外缘，可用 `Margin` 负值对齐，实现时可微调，不影响令牌。
> **颜色过渡**：`PART_Root` 的 `Background`/`BorderBrush` 与 `PART_Accent.Background` 挂 `BrushTransition`（`Av.Duration.Alert.TypeChange`）；关闭时 `PART_Root` 挂 `OpacityTransition`（`Av.Duration.Alert.Closed`）淡出后再置 `IsVisible=false`。

### 6.2 AvResult 模板（Result.Template.axaml）

```
AvResult (TemplatedControl, Focusable=false)
└── PART_Root (StackPanel)                          ← HorizontalAlignment=Center，VerticalAlignment=Center
    │                                                 Spacing=Av.Double.Result.Spacing
    │                                                 MaxWidth=Av.Double.Result.MaxWidth
    │                                                 Padding=Av.Thickness.Result.Padding
    ├── PART_Icon (Path)                            ← Width/Height=Av.Double.Result.Icon.Size，Stretch=Uniform
    │                                                 Data 由代码维护（EffectiveIcon，§6.3）
    │                                                 Stroke=Av.Brush.Result.Icon.X（:status-* 覆盖）
    │                                                 StrokeThickness=Av.Double.Result.Icon.Stroke
    │                                                 StrokeLineCap=Round，StrokeJoin=Round
    │                                                 HorizontalAlignment=Center
    ├── PART_Title (ContentPresenter)               ← Content={TemplateBinding Title}；SemiBold 24px 居中；
    │                                                 Foreground=Av.Brush.Result.Title；TextWrapping=Wrap
    │                                                 IsVisible 由 :has-title 控制
    ├── PART_Description (ContentPresenter)         ← Content={TemplateBinding Description}；14px 居中；
    │                                                 Foreground=Av.Brush.Result.Description；TextWrapping=Wrap
    │                                                 IsVisible 由 :has-description 控制
    └── PART_Extra (ContentPresenter)               ← Content={TemplateBinding Extra}；HorizontalAlignment=Center
                                                      IsVisible 由 :has-extra 控制
```

> **图标颜色过渡**：`PART_Icon` 的 `Stroke` 挂 `BrushTransition`（`Av.Duration.Result.StatusChange`）。
> **图标几何由代码维护**（区别于 Notification 的纯 XAML 伪类覆盖 Data）：`EffectiveIcon = Icon ?? StatusDefaultGeometry(Status)`，在 `Status` / `Icon` 变化时写入 `PART_Icon.Data`。原因：`Icon` 覆盖逻辑（`??`）在 XAML 中难以表达，代码维护更可测试（测试矩阵 §14 直接断言 `Data`）。

### 6.3 默认图标几何常量表（描边型，24×24 视口，Stretch=Uniform 缩放）

> 以下为 **v1 参考几何**（`Av.Alert.Models` 或 `Av.Alert.Controls` 命名空间下定义 `public static class AvAlertIcons` / `AvResultIcons`，测试引用）。实现时可按视觉微调 Data，但**语义不得变**（Info=圆圈+i、Success=圆圈+对勾、Warning=三角+!、Error=圆圈+✕、404=放大镜、500=圆圈+!）。

| 状态 | 常量名 | 参考 Data（描边型） |
|------|--------|----------------------|
| Info | `AvAlertIcons.Info` | `M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M12,10.5 v4.5 M12,7 v0.5` |
| Success | `AvAlertIcons.Success` | `M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M7.5,12.5 l3,3 L16.5,9` |
| Warning | `AvAlertIcons.Warning` | `M12,3.5 L21.5,18.5 a1.5,1.5 0 0,1 -1.3,2.3 H3.8 a1.5,1.5 0 0,1 -1.3,-2.3 Z M12,9.5 v4.5 M12,16.5 v0.4` |
| Error | `AvAlertIcons.Error` | `M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M8.8,8.8 l6.4,6.4 M15.2,8.8 l-6.4,6.4` |
| 404 | `AvResultIcons.NotFound404` | `M10.5,4 a6.5,6.5 0 1,0 0,13 a6.5,6.5 0 1,0 0,-13 M15.5,15.5 L20,20`（放大镜；内部问号后续增强） |
| 500 | `AvResultIcons.ServerError500` | `M12,2.5 a9.5,9.5 0 1,0 0,19 a9.5,9.5 0 1,0 0,-19 M12,7 v6 M12,16.5 v0.4` |

- `AvAlertIcons` 与 `AvResultIcons` 复用同一套 24 视口几何（Result 仅 404/500 独有），可共享常量或 Result 引用 Alert 常量 + 自身两个新增
- 渲染方式：`Path { Stretch=Uniform, Stroke=图标色, StrokeThickness=令牌, Fill=null }`（描边型，颜色由伪类覆盖）
- 关闭按钮 × 图标（`Alert.CloseIcon`）：`M4,4 l8,8 M12,4 l-8,8`（12 视口，Stroke=CloseIcon 色）

### 6.4 PART 常量定义

```csharp
// Av.Alert/Controls/AlertParts.cs
public static class AlertParts
{
    public const string Root = "PART_Root";
    public const string Accent = "PART_Accent";
    public const string Icon = "PART_Icon";
    public const string Title = "PART_Title";
    public const string Description = "PART_Description";
    public const string Action = "PART_Action";
    public const string CloseButton = "PART_CloseButton";
}

// Av.Alert/Controls/ResultParts.cs
public static class ResultParts
{
    public const string Root = "PART_Root";
    public const string Icon = "PART_Icon";
    public const string Title = "PART_Title";
    public const string Description = "PART_Description";
    public const string Extra = "PART_Extra";
}
```

代码依赖：`AvAlert` 仅对 `PART_CloseButton`（订阅 `Click`）与 `PART_Icon`（写 `Data`）有逻辑依赖；`AvResult` 仅对 `PART_Icon` 有逻辑依赖（写 `Data`），其余 PART 由模板承载样式。

### 6.5 Generic.axaml

```xml
<Styles xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <!-- Alert / Result 主题入口（§10.4）：avares://Av.Alert/Themes/Alert.Base.axaml（Avalonia 12 绝对 URI） -->
  <StyleInclude Source="avares://Av.Alert/Themes/Alert.Base.axaml"/>
</Styles>
```

---

## 7. 伪类映射

> 全部伪类使用**冒号前缀**（与 XAML 选择器语法一致），由代码 `UpdatePseudoClasses()` 维护（构造 + 相关属性变化时刷新）。类型/状态伪类**互斥**（同一时刻仅一个为 true）。

### 7.1 AvAlert 伪类（8 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:type-info` | `Type == Info` | 背景 `Type.Info.Background`、边框 `Type.Info.Border`、图标/强调条 `Type.Info.Icon` |
| `:type-success` | `Type == Success` | 同构，Success 类型令牌 |
| `:type-warning` | `Type == Warning` | 同构，Warning 类型令牌 |
| `:type-error` | `Type == Error` | 同构，Error 类型令牌 |
| `:closable` | `Closable == true` | 关闭按钮可见（`PART_CloseButton` 亦可由 `TemplateBinding` 直绑控制，伪类供容器级样式用） |
| `:has-title` | `Title != null` | 显示 `PART_Title`（隐藏时收缩间距） |
| `:has-description` | `Description != null` | 显示 `PART_Description` |
| `:has-action` | `Action != null` | 显示 `PART_Action` |

### 7.2 AvResult 伪类（10 个）

| 伪类 | 触发条件 | 视觉效果 |
|------|----------|----------|
| `:status-success` | `Status == Success` | 图标色 `Icon.Success` |
| `:status-info` | `Status == Info` | 图标色 `Icon.Info` |
| `:status-warning` | `Status == Warning` | 图标色 `Icon.Warning` |
| `:status-error` | `Status == Error` | 图标色 `Icon.Error` |
| `:status-404` | `Status == NotFound404` | 图标色 `Icon.404` |
| `:status-500` | `Status == ServerError500` | 图标色 `Icon.500` |
| `:has-custom-icon` | `Icon != null` | 标记自定义图标（几何已由代码写入，伪类供样式/测试区分） |
| `:has-title` | `Title != null` | 显示 `PART_Title` |
| `:has-description` | `Description != null` | 显示 `PART_Description` |
| `:has-extra` | `Extra != null` | 显示 `PART_Extra` |

> **`:status-404` / `:status-500` 解析注意**：CSS 标识符允许数字出现在连字符后（`status-404` 以字母开头，属合法标识符），Avalonia 选择器应可解析。**若 F4.2 编译时选择器解析器拒绝**，回退方案：伪类字符串改为 `:status-error404` / `:status-error500`（`PseudoClasses.Set(...)` 与 States.axaml 选择器**同步改名**，枚举与令牌键不变）。

### 7.3 实现要点

- `Type` / `Status` 变化时：先清空本组互斥伪类，再 Set 当前值对应的一个；同时（Alert）刷新 `PART_Icon.Data`、（Result）刷新 `PART_Icon.Data`（EffectiveIcon）
- `Title` / `Description` / `Action` / `Extra` / `Icon` / `Closable` 变化时：Set/Clear 对应 `:has-*` / `:closable` / `:has-custom-icon`
- 无 `:pointerover` / `:pressed` 需求（Alert/Result 本身无悬停态；关闭按钮为独立 Button，其 hover 态走 Button 默认主题）

---

## 8. 键盘交互

| 按键 | 行为 |
|------|------|
| `Tab` / `Shift+Tab` | `Closable=true` 时 `PART_CloseButton`（标准 Button）可聚焦；`Action` / `Extra` 内的按钮等可交互元素正常入焦 |
| `Enter` / `Space` | 关闭按钮获得焦点时触发 `Click` → `Close()`（与标准 Button 一致，无需额外代码） |
| `Esc` | **不**处理（内联提示不抢焦点，与 Notification/Toast 一致） |

**AvResult**：无内置键盘交互。`Extra` 内放置的按钮等由各自控件管理焦点（如 `AvButton` 默认 Tab 可达）。

> 实现要求：不要将 `AvAlert` / `AvResult` 自身设为 `IsTabStop`（默认 `Focusable=false`），避免页面 Tab 链中多出无意义的停靠点。

---

## 9. 焦点链

1. **不抢焦点**：`AvAlert` / `AvResult` 出现/隐藏不自动获得焦点，不打断用户当前操作（与 Notification 原则一致）
2. **关闭按钮**：`Closable=true` 时 `PART_CloseButton` 为可聚焦元素；`Closable=false` 时整体 `IsVisible=false`，不可聚焦、不可 Tab 到达
3. **关闭后焦点归还**：用户通过键盘关闭（焦点在关闭按钮上）时，`Close()` 后应将焦点归还——建议 `Dispatcher.UIThread.Post` 将焦点移到 `Close()` 调用前的 `FocusManager.GetFocusedElement()` 或宿主容器（v1 实现约定：归还给宿主 `Parent` 或保持现状均可，文档不强制，但**不得把焦点留在已隐藏的按钮上**）
4. **无焦点陷阱**：Tab 可自然移入/移出 Alert/Result 区域（内联内容，无模态语义）
5. **Result 页**：整页场景下 `Extra` 按钮为自然焦点入口；无特殊焦点管理

---

## 10. 主题 token（alert.toml / result.toml）

### 10.1 alert.toml 完整结构（`Themes/tokens/alert.toml`，30 令牌，可直接照抄）

```toml
# Themes/tokens/alert.toml
# Alert scoped visual states（Av.Brush.Alert.* / Av.Double.Alert.* / Av.Thickness.Alert.* / Av.Corner.Alert.* / Av.Duration.Alert.* / Av.Easing.Alert.*）

# ---- 画刷（17 个，由 AlertRule 映射） ----
[[tokens]]
name = "Alert"
scoped = true
states = [
  # 中性回退
  "Bg", "Border", "Title", "Description", "CloseIcon",
  # 类型配色（浅底 50/900 · 浅边框 200/700 · 图标+强调条 500/400）
  "Type.Info.Background",    "Type.Info.Border",    "Type.Info.Icon",
  "Type.Success.Background", "Type.Success.Border", "Type.Success.Icon",
  "Type.Warning.Background", "Type.Warning.Border", "Type.Warning.Icon",
  "Type.Error.Background",   "Type.Error.Border",   "Type.Error.Icon"
]

# ---- 尺寸（6 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Alert.Title.FontSize=14",
  "Alert.Description.FontSize=13",
  "Alert.Icon.Size=18",
  "Alert.Icon.Stroke=2",
  "Alert.CloseIcon.Size=12",
  "Alert.Spacing=8"
]

# ---- 厚度（3 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = [
  "Alert.Border=1",
  "Alert.Accent=4",
  "Alert.Padding=12,8"
]

# ---- 圆角（1 个 radius） ----
[[tokens]]
name = "Corner"
kind = "radius"
values = ["Alert=8"]

# ---- 动画时长（2 个 duration） ----
[[tokens]]
name = "Duration"
kind = "duration"
values = ["Alert.TypeChange=0:0:0.150", "Alert.Closed=0:0:0.150"]

# ---- 动画缓动（1 个 easing） ----
[[tokens]]
name = "Easing"
kind = "easing"
values = ["Alert.TypeChange=CubicOut"]
```

### 10.2 result.toml 完整结构（`Themes/tokens/result.toml`，17 令牌，可直接照抄）

```toml
# Themes/tokens/result.toml
# Result scoped visual states（Av.Brush.Result.* / Av.Double.Result.* / Av.Thickness.Result.* / Av.Duration.Result.* / Av.Easing.Result.*）

# ---- 画刷（8 个，由 ResultRule 映射） ----
[[tokens]]
name = "Result"
scoped = true
states = [
  "Title", "Description",
  "Icon.Success", "Icon.Info", "Icon.Warning", "Icon.Error",
  "Icon.404", "Icon.500"
]

# ---- 尺寸（6 个 double） ----
[[tokens]]
name = "Double"
kind = "double"
values = [
  "Result.Icon.Size=64",
  "Result.Icon.Stroke=2",
  "Result.Title.FontSize=24",
  "Result.Description.FontSize=14",
  "Result.Spacing=16",
  "Result.MaxWidth=480"
]

# ---- 厚度（1 个 thickness） ----
[[tokens]]
name = "Thickness"
kind = "thickness"
values = ["Result.Padding=16"]

# ---- 动画时长（1 个 duration） ----
[[tokens]]
name = "Duration"
kind = "duration"
values = ["Result.StatusChange=0:0:0.200"]

# ---- 动画缓动（1 个 easing） ----
[[tokens]]
name = "Easing"
kind = "easing"
values = ["Result.StatusChange=CubicOut"]
```

### 10.3 keys.toml 接入

在 `Themes/keys.toml` 的 include 区追加两行（`alert.toml` 建议插在 `select.toml` 之后；`result.toml` 建议插在 `progress.toml` 与 `skeleton.toml` 之间，保持现有"按阶段分组"风格）：

```toml
#include "tokens/alert.toml"
#include "tokens/result.toml"
```

### 10.4 主题文件分层（F4.2）

| 文件 | 内容 |
|------|------|
| `Themes/Alert.Template.axaml` | `AvAlert` 的 ControlTemplate（§6.1）+ `AvResult` 的 ControlTemplate（§6.2，可拆为 `Result.Template.axaml`） |
| `Themes/Alert.States.axaml` | §7.1 全部伪类选择器（`/template/` 引用 PART 覆盖属性） |
| `Themes/Result.States.axaml` | §7.2 全部伪类选择器 |
| `Themes/Alert.Resources.axaml` | 本组件私有回退资源（如需；v1 可直接省并到 States，模板引用键由 Rule 兜底） |
| `Themes/Alert.Base.axaml` | 整合入口：`StyleInclude` 引用 Template + States（`avares://` 绝对 URI） |
| `Themes/Generic.axaml` | 引用 `Alert.Base.axaml`（§6.5） |

### 10.5 F4.2 主题接入检查清单（对照 `组件开发后续计划.md` §3.6）

- [ ] `Themes/tokens/alert.toml` + `result.toml` 已创建（§10.1 / §10.2 内容）
- [ ] `keys.toml` 已 include 两个文件（§10.3）
- [ ] `Av.Theme/Semantic/Rules/AlertRule.cs` + `ResultRule.cs` 已创建（§5.5 映射表），并在 `SemanticMapper._rules` 中于 `NotificationRule` 附近、`GenericComponentBrushRule` **之前**注册
- [ ] 模板中所有 `DynamicResource Av.Brush.Alert.*` / `Av.Brush.Result.*` 键与 toml 声明、Rule case **三处完全一致**（`ThemeKeyAuditor` 启动审计兜底）
- [ ] Light/Dark 两套分支均实现（`theme.IsDark` 判断）
- [ ] 全部画刷引用走 `DynamicResource`，无 `StaticResource`、无硬编码颜色
- [ ] 动画时长/缓动走 `Av.Duration.*` / `Av.Easing.*` 令牌，无 `Duration="0:0:0.2"` 硬写；`ReducedMotion`（`MotionScale==0`）由框架统一禁用
- [ ] `Gallery/App.axaml` 追加 `StyleInclude` + `Gallery/AvGallery.csproj` 追加 `Av.Alert` ProjectReference（F4.2 实施时）

---

## 11. Size 规格与布局

**v1 决定**：`AvAlert` 与 `AvResult` **均不提供 `Size` 枚举属性**（Ant Design Alert/Result 亦无 size 概念；内容高度自适应）。如需"紧凑/宽松"变体，通过覆盖字体令牌实现（`FontSize` 令牌均已暴露）。

| 规格项 | AvAlert | AvResult |
|--------|---------|----------|
| 宽度 | 默认 `Stretch`（撑满宿主容器宽度） | 内容自适应，最大宽度 480（`Result.MaxWidth`） |
| 行高驱动 | 标题 14px / 正文 13px 令牌 | 图标 64px / 标题 24px / 描述 14px 令牌 |
| 图标 | 18px（24 视口缩放） | 64px（24 视口缩放） |
| 关闭按钮 | 20×20 命中区 + 12px 图标 | — |
| 内边距 | 12,8（左右 12 / 上下 8） | 16 均匀 |
| 圆角 | 8 | 0（内容无容器） |
| 边框 | 1px 全边框 + 4px 左强调条 | 无 |
| 标题字重 | SemiBold | SemiBold |
| 垂直间距 | 图标/文字/操作区 8px（`Alert.Spacing`） | 各区块 16px（`Result.Spacing`） |

---

## 12. 无障碍（Accessibility）

### AvAlert

1. **语义角色**：`AvAlert` 设置 `AutomationProperties.AutomationId = "Alert"`；`PART_Title` / `PART_Description` 为可被自动化树识别的 `ContentPresenter`，标题/正文文字可直接朗读
2. **关闭按钮语义**：`PART_CloseButton` 设置 `AutomationProperties.Name = "关闭"`（v1 中文回退；G6 国际化接入后改走资源，与 FormItem 的 en-US/zh-CN 方案一致）
3. **状态非单通道**：类型同时由 **图标形状 + 颜色 + 左强调条 + 文字** 承载，不依赖单一颜色（符合 §3.5「关键状态不得仅靠颜色区分」）
4. **对比度**：`Title`（Neutral:900 on Primary:50 等浅底）≈ 7:1+、`Description`（Neutral:600 on 浅底）≈ 4.6:1，满足 WCAG AA（正文 4.5:1）；由 `Av.Theme.Contrast.DefaultContrastAdjuster` 兜底保证
5. **键盘可达**：关闭按钮 Tab 可达、Enter/Space 可触发（§8）；关闭后焦点归还（§9）
6. **不打断**：出现/关闭不自动抢焦点（§9）

### AvResult

1. **大图标非唯一状态指示**：`Status` 语义必须同时由 **标题文字 + 图标形状** 承载（如标题"支付成功" + 对勾图标）——图标仅作增强，不承载唯一状态信息（§3.5 强制要求）
2. **图标播报**：`PART_Icon` 设置 `AutomationProperties.Name` 为状态文案（如"成功" / "页面不存在"），读屏用户可感知状态
3. **`Extra` 按钮**：标准 `Button`，Tab 可达、可朗读
4. **对比度**：`Title`（900/50）与 `Description`（500/400）均满足 AA
5. **404/500**：需配合标题文字（如"页面不存在"/"服务器开小差了"）传达，不依赖图标/颜色

---

## 13. 与生态组件对比（Ant Design / Element Plus）

### 13.1 Alert

| 特性 | Ant Design Alert | Element Plus Alert | **AvAlert（v1）** |
|------|------------------|--------------------|-------------------|
| 类型 | `type`: success/info/warning/error | `type`: success/info/warning/error | `Type`（AlertType，同 4 值） |
| 标题 | `message`（必填） | `title` | `Title`（object?，**可空**） |
| 描述 | `description` | `description` | `Description`（object?） |
| 可关闭 | `closable`（默认 false） | `closable`（默认 false） | `Closable`（默认 **false**） |
| 关闭回调 | `onClose` | `close` 事件 | `Closed`（Bubble 路由事件） |
| 图标开关 | `showIcon`（默认 true） | `show-icon`（默认 true） | `ShowIcon`（默认 **true**） |
| 操作区 | `action`（右侧） | 无 | `Action`（object?，右侧，**v1 独有增强**） |
| 自定义图标 | `icon`（替换类型图标） | `icon` | v1 **无**（`ShowIcon` 开关即可；需要时后续扩展） |
| 关闭动画 | 有 | 有 | `Av.Duration.Alert.Closed` 淡出 |
| 关闭后状态 | 组件卸载（受控需自管） | 组件隐藏 | `IsVisible=false` + `Closed` 事件，`IsVisible=true` 可再显示 |

> **差异说明**：① `Title`/`Description` 采用 object? 支持富内容（Ant 为纯文本）；② 增加 `Action` 操作区（Ant 有、Element 无）；③ 关闭语义为"隐藏自身 + 触发事件"（Ant/Element 需业务自管受控状态，本组件内置）。

### 13.2 Result

| 特性 | Ant Design Result | Element Plus Result | **AvResult（v1）** |
|------|-------------------|---------------------|--------------------|
| 状态 | `status`: success/error/info/warning/404/403/500 | `icon`（自定义）+ 文本 | `Status`：Success/Info/Warning/Error/**404/500**（v1 无 403，需要时扩展） |
| 标题 | `title`（必填） | `title` | `Title`（object?，**可空**） |
| 描述 | `subTitle` | `sub-title` | `Description`（object?） |
| 自定义图标 | `icon`（ReactNode 任意内容） | `icon`（组件插槽） | `Icon`（**Geometry?**，仅几何覆盖，颜色跟 Status） |
| 操作区 | `extra` | `extra` | `Extra`（object?） |
| 默认图标 | 内置 SVG（5 套） | Element 图标组件 | 内置几何（§6.3，6 套，描边型） |
| 事件 | 无 | 无 | 无（纯展示，§4） |

> **差异说明**：① `Icon` 限定为 `Geometry?`（本库图标体系为 Geometry 驱动，见 Task X1 规划），Ant/Element 的任意组件插槽能力由 `Title`/`Description`/`Extra` 的 object? 提供；② 状态集 v1 为 6 个（无 403），后续按需扩展枚举 + 令牌 + 几何。

---

## 14. 单元测试矩阵

> F4.2 建立 `Av.Alert.Tests` 项目（参照 `Av.Button.Tests` / `Av.Steps` 测试组织方式），以下 25 用例为验收基线（≥15 强制要求）。

### 14.1 AvAlert 测试（#1-15）

| # | 用例 | 预期 |
|---|------|------|
| 1 | 属性默认值 | `Type=Info` / `Title=null` / `Description=null` / `Closable=false` / `ShowIcon=true` / `Action=null` |
| 2 | Type 默认伪类 | `Type=Info` 时仅 `:type-info` 为 true |
| 3 | Type 切换 | `Info→Success→Warning→Error` 每步仅对应 `:type-*` 为 true（互斥）；模板应用后 `PART_Root.Background` / `PART_Accent.Background` 画刷随之切换 |
| 4 | Title/Description 绑定往返 | `null→"标题"→null` 与描述同理，`PART_Title`/`PART_Description` 内容同步，`Content` 为字符串时经 `ContentPresenter` 生成 TextBlock |
| 5 | ShowIcon 开关 | `ShowIcon=false` → `PART_Icon.IsVisible == false`；置回 `true` → 可见 |
| 6 | Closable 默认隐藏 | `Closable=false` → `PART_CloseButton.IsVisible == false`，无 `:closable` |
| 7 | Closable=true | 关闭按钮可见 + `:closable` 伪类 |
| 8 | 点击关闭 | 模拟点击关闭按钮 → `Closed`（Bubble）触发一次 + `IsVisible == false` |
| 9 | Close() 幂等 | 连续两次 `Close()` → `Closed` 仅触发一次 |
| 10 | 重新显示后再次关闭 | `IsVisible=true` 后再次 `Close()` → 再次触发 `Closed` |
| 11 | Action 呈现 | `Action` 赋值 → `PART_Action.Content == Action` + `:has-action`；置 null → 隐藏 |
| 12 | 空数据不崩溃 | 全部属性为 null/false 渲染无异常 |
| 13 | object 富内容 | `Title`/`Description` 传 `TextBlock`/`StackPanel` → 原样呈现于 `ContentPresenter` |
| 14 | 键盘关闭 | `Closable=true`，Tab 聚焦关闭按钮 + Enter → `Closed` 触发 |
| 15 | 令牌完整性 | Debug 启动 `ThemeKeyAuditor`：17 个 Alert 画刷键无「缺失/未解析」；Light/Dark 两套值可解析 |

### 14.2 AvResult 测试（#16-25）

| # | 用例 | 预期 |
|---|------|------|
| 16 | 属性默认值 | `Status=Success` / `Title=null` / `Description=null` / `Icon=null` / `Extra=null` |
| 17 | Status 伪类互斥 | 6 个状态逐一设置，仅对应 `:status-*` 为 true |
| 18 | 默认图标映射 | `Status=Success` → `PART_Icon.Data == AvResultIcons` 对勾几何（引用常量相等）；`Status=NotFound404` → 放大镜几何 |
| 19 | Icon 覆盖 | 设置 `Icon` → `PART_Icon.Data == 自定义几何` + `:has-custom-icon`；`Icon=null` 恢复 Status 默认 |
| 20 | Status 切换联动 | `Success→Error→500` → `PART_Icon.Data` 与 `PART_Icon.Stroke` 画刷随状态更新 |
| 21 | Title/Description 绑定往返 | 同 §14.1 #4，另验证 `:has-title` / `:has-description` |
| 22 | Extra 呈现 | `Extra` 赋值 → `PART_Extra.Content == Extra` + `:has-extra` |
| 23 | 空数据不崩溃 | 全部属性为 null 渲染无异常 |
| 24 | 404/500 伪类 | `:status-404` / `:status-500` 正常 Set（若按 §7.2 回退方案改名则断言回退名） |
| 25 | 令牌完整性 | `ThemeKeyAuditor`：8 个 Result 画刷键无「缺失/未解析」；Light/Dark 两套值可解析 |

---

## 15. Demo 区规划

Demo 位于 `Gallery/Views/AlertDemo/`（`AlertDemoView.axaml` + `AlertDemoViewModel.cs`，CommunityToolkit.Mvvm），注册路由键 `AlertDemo` + `RouteRegistry` 工厂 + `AppShellView.axaml` 侧边栏入口「Alert / Result」，`Gallery/AvGallery.csproj` 引用 `Av.Alert`，`App.axaml` 引入 `avares://Av.Alert/Themes/Generic.axaml`。

**共 10 区，100% 覆盖全部 11 个公开属性**（Alert 6 + Result 5）：

| 区 | 标题 | 覆盖内容 |
|----|------|----------|
| 1 | Alert · 基础类型 | 4 种 `Type` 并排展示（Info/Success/Warning/Error），观察浅底深字配色、左强调条、默认图标；提供「类型切换」下拉/按钮联动 `Type` 实时切换（观察颜色过渡动画） |
| 2 | Alert · 标题与描述 | `Title` 单独 / `Title+Description` / 仅 `Description` / 富内容（`Description` 内放 `StackPanel`+多行文本）；含 `Title=null` 对照组 |
| 3 | Alert · 可关闭与图标 | `Closable` 开关（开/关对比，关闭后按钮「重新显示」恢复）+ `Closed` 事件日志（触发次数/时间）；`ShowIcon` 开关（false 时图标隐藏、内容左移） |
| 4 | Alert · 操作区 | `Action` 放「查看详情」`AvButton`（点击写日志）、放链接样式文本（`TextBlock`+指针手势）两种形态 |
| 5 | Alert · 场景 | 表单校验错误汇总（Error + 多行描述 + 关闭）、页面顶部全局提示（Info/Warning 各一）、保存成功提示（Success + Action「撤销」） |
| 6 | Result · 状态六连 | 6 种 `Status` 网格（Success/Info/Warning/Error/404/500），观察默认大图标与配色 |
| 7 | Result · 标题与描述 | `Title`/`Description` 自定义（含富内容：描述内嵌链接文本）；`Status` 切换联动标题示例 |
| 8 | Result · 自定义图标 | `Icon`（Geometry）覆盖默认图标（如自定义对勾/星形），与默认图标并排对比；`Icon=null` 恢复默认 |
| 9 | Result · Extra 操作区 | `Extra` 放按钮组（返回/重试）+ `RelayCommand` 日志；`Extra=null` 对照组 |
| 10 | Result · 场景 | 三页模拟：支付成功页（Success + Extra「返回首页/查看订单」）、404 页（`NotFound404` + Extra「返回上一页」）、500 页（`ServerError500` + Extra「重试」） |

> 区 1、3、6、8 为属性联动重点（Type/Closable/ShowIcon/Status/Icon），其余覆盖内容呈现与场景。

---

## 16. 迁移指南

本组件为 v1 新增，无"旧版本库内迁移"负担；以下为从其他生态/同类组件迁移到 `AvAlert` / `AvResult` 的映射：

### 16.1 从 Ant Design / Element Plus 迁移

| Ant Design | Element Plus | **本库** |
|------------|--------------|----------|
| `<Alert type="success" message="..." description="..." closable showIcon action={...} onClose={...} />` | `<el-alert title="..." type="success" description="..." closable show-icon @close="..."/>` | `<al:AvAlert Type="Success" Title="..." Description="..." Closable="True" ShowIcon="True" Action="..." Closed="OnClosed"/>` |
| `<Result status="404" title="..." subTitle="..." extra={...} />` | `<el-result icon="warning" title="..." sub-title="...">` | `<al:AvResult Status="NotFound404" Title="..." Description="..." Extra="..."/>` |

迁移注意点：
1. `message`（Ant）/`title`（Element）→ `Title`；`description` → `Description`；`subTitle` → `Description`
2. Ant/Element 的 `action`/`extra` 为 React/Vue 组件插槽 → 本库为 `object?` 内容属性（XAML 直接放控件）
3. Ant/Element 关闭后需业务自管受控状态 → 本库 `Close()` 内置 `IsVisible=false` + `Closed` 事件，`IsVisible=true` 重新显示
4. `icon`（自定义组件）→ Alert v1 无此属性；Result 的 `Icon` 仅接受 `Geometry?`
5. Element 的 `icon` 属性在 Result 中等价于"自定义图标" → `Icon`

### 16.2 从本库 Toast/Notification 迁移（服务驱动 → 内联）

| 场景 | 原写法 | 迁移为 |
|------|--------|--------|
| 表单校验失败，错误需要**常驻页面** | `NotificationService.Error("提交失败", msg)` | `<al:AvAlert Type="Error" Title="提交失败" Description="{Binding Errors}"/>` |
| 操作结果**独立成页** | 页面代码里堆图标+文字 | `<al:AvResult Status="Success" Title="支付成功" .../>` |
| 仍需悬浮轻反馈 | — | **保留** Toast/Notification（不迁移） |

**选择建议**：需要用户"看到并继续操作页面"→ Alert；需要"完整结果页/空状态页"→ Result；"飘一下就走"→ Toast；"需要标题+正文+可能长留的悬浮通知"→ Notification。

---

## 17. 常见问题

### Q1：Alert 关闭后怎么重新显示？

`Close()` 只做 `IsVisible=false` 并触发 `Closed`，不销毁实例。宿主重新置 `IsVisible=true` 即恢复（防重入标志自动复位，见 §4）。Demo 区 3 提供「重新显示」演示。

### Q2：Closed 事件和 IsVisible 什么关系？

点击关闭按钮或调用 `Close()` → `IsVisible=false` + 触发 `Closed`（Bubble）。外部直接改 `IsVisible=false` **不**触发 `Closed`——事件只表达"用户关闭意图"，显隐是宿主权利。

### Q3：Action/Extra 能放多个按钮吗？

可以。`Action`/`Extra` 为 `object?`，放 `StackPanel`（含多个 `AvButton`）即可（§2.4 示例）。间距由使用者控制（推荐 `Spacing="8"`~`12"`）。

### Q4：Result 的图标大小能自定义吗？

覆盖令牌 `Av.Double.Result.Icon.Size`（默认 64）。几何本身以 24 视口定义 + `Stretch=Uniform` 缩放，改尺寸令牌即可整体缩放（描边随之缩放）。

### Q5：为什么 Alert/Result 必须写 Rule，不能走自动推导？

见 §5.5 三点：浅色底深字无法推导、库中无独立 Info 调色板（会审计报未解析）、文字色需与类型色分离。F4.2 必须实现 `AlertRule` + `ResultRule`（参考 `NotificationRule.cs`），映射表已给出可直接抄写。

### Q6：Alert 和 Notification 怎么选？

- **Alert**：错误要**常驻在页面里**（表单校验汇总、全局提示区），或需要用户就地操作（`Action`）
- **Notification**：悬浮出现、可自动关闭、需要标题+详情的"提醒"，不改变页面布局
- 两者视觉风格统一（同一套类型配色），可混用：页面内常驻错误用 Alert，操作成功瞬间用 Notification/Toast

### Q7：`:status-404` 伪类能用吗？

`status-404` 为合法 CSS 标识符（字母开头，数字在连字符后），Avalonia 选择器应可解析；若 F4.2 编译期确认不支持，按 §7.2 回退方案改名为 `:status-error404`/`:status-error500`（枚举与令牌键不变）。

### Q8：对比度达标吗？

标题 `Neutral:900` on 类型浅底（50 阶）≈ 7:1+；正文 `Neutral:600` on 浅底 ≈ 4.6:1，均满足 WCAG AA。实色底折衷方案（§5.5）不达标，故 v1 弃用。

### Q9：Result 的 404/500 图标能换成自己的吗？

可以：`Icon`（Geometry?）非空即覆盖默认几何（§2.2），颜色仍跟随 `Status`。

---

## 18. 已知限制（v1）

| # | 限制 | 说明 / 后续 |
|---|------|-------------|
| 1 | Alert 无自定义类型图标属性 | Ant 的 `icon` 属性未实现；`ShowIcon` 仅开关。需要时扩展 `Icon`（Geometry?）属性并同步 `:has-custom-icon` 逻辑 |
| 2 | Result 无 403 状态 | 枚举可扩展 `Forbidden403` + 令牌 `Icon.403` + 几何常量（Rule 已按路径 switch，天然可扩展） |
| 3 | 404 图标为简化放大镜 | 内部问号细节后续增强（§6.3），语义（"未找到"）由标题文字承载 |
| 4 | 无 Size 枚举 | 内容自适应 + 字体令牌覆盖（§11） |
| 5 | 关闭按钮 AutomationProperties.Name 硬编码"关闭" | G6 国际化接入后迁移到资源（§12） |
| 6 | 关闭淡出后焦点归还策略宽松 | §9 只约定"不得留在已隐藏按钮"，宿主场景可自定义 |
| 7 | `Action`/`Extra` 内部控件间距由使用者控制 | 组件不预设间距策略（内容自治） |

---

## 19. 版本历史

| 版本 | 日期 | 变更 |
|------|------|------|
| v1.0.0 | 2026-08-12 | 初始文档（Task F4.1）：AvAlert（6 属性）+ AvResult（5 属性）双控件需求；枚举 AlertType/ResultStatus；Closed 关闭契约；47 令牌（Alert 30 + Result 17，含完整 alert.toml/result.toml）；**Rule 需求结论（§5.5：必须 AlertRule/ResultRule）**；模板结构/伪类映射（Alert 8 + Result 10）；25 条测试用例规划；10 区 Demo 规划 |
