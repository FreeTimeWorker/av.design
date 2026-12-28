# AvButton 圆润度 & Loading 修复计划

版本: 0.1
来源: 用户反馈 (2026-07-02)
关联: `Button.Plan.md` / `Button.DevSteps.md` / `Av.Button.md`

---

## 项目基本约定 (Copy)
- 文档优先：所有开发任务必须先有对应的计划文档
- 子任务粒度：每个子任务在单个 AI 对话回合内可完成
- 状态标记：`[ ]` 未开始 / `[~]` 进行中 / `[x]` 完成 / `[!]` 阻塞
- 每次修改代码前先读对应子任务文档

---

## 反馈原文
> 关于按钮 AvButton, 我感觉实现的不够好，就是效果不够圆润。而且 demo 中的 loading 按钮一直在闪烁。

## 问题定位
| # | 现象 | 根因 | 定位 |
|---|------|------|------|
| P1 | Loading 按钮全体闪烁 | Pulsate 让整个按钮 Opacity 在 1↔0.65 无限循环 | `Av.Button/Controls/AvButton.cs:109-126` `ApplyLoadingAnimation` |
| P2 | 圆润度不够 | CornerRadius=6，无阴影/无微抬升 | `Button.Resources.axaml:39` / `Button.Template.axaml` |
| P3 | Primary/Danger 前景色不对 | ButtonRule 将 Content 映射为 Neutral:900(黑) 而非白色 | `Av.Theme/Semantic/Rules/ButtonRule.cs:45-47` |
| P4 | 缺 spinner / 只有 "..." 文本 | 模板中 LoaderOverlay 内容为 `TextBlock "..."` | `Button.Template.axaml:33` |
| P5 | Hover/Pressed 无层次感 | 无 BoxShadow 过渡 | `Button.States.axaml` |

---

## 用户决策 (2026-07-02)
- Spinner: **旋转圆环 Arc**
- 圆角: **8px 适度圆润**
- 阴影: **加轻微 elevation**（Primary/Danger 有，其他 variant 保持平）
- 范围: **一次性做完 T1–T6**

---

## 前置条件
- Av.Button 项目可编译
- Av.Animation 提供 `TransitionKind` 及 InMemoryTransitionRegistry
- Av.Theme 主题资源正常注入

---

## 涉及文件清单
### 修改
- `Av.Button/Controls/AvButton.cs` — 去掉 Pulsate 应用，改为管理 spinner 旋转
- `Av.Button/Themes/Button.Resources.axaml` — 圆角 6→8；新增阴影资源
- `Av.Button/Themes/Button.Template.axaml` — LoaderOverlay 改为 Arc spinner；加 BoxShadow 支持
- `Av.Button/Themes/Button.States.axaml` — Hover/Pressed 添加 BoxShadow 过渡
- `Av.Theme/Semantic/Rules/ButtonRule.cs` — Primary/Danger Content 改为白色
- `Gallery/Views/ButtonDemo/ButtonDemoView.axaml` — 展示新效果

### 新建
- 无（在既有文件内扩展）

---

## 子任务清单

### T1. 修复 Loading 闪烁 — 移除整按钮 Pulsate
- **前置条件**: 已理解 `AvButton.cs:74, 109-126` 逻辑
- **涉及文件**:
  - 修改: `Av.Button/Controls/AvButton.cs`
- **实现目标**:
  1. 删除 `ApplyLoadingAnimation()` 内的 `TransitionKind.Pulsate` 调用
  2. 删除 `IsLoadingProperty.Changed` 中 `ApplyLoadingAnimation` 挂钩
  3. Loading 时只由模板 spinner + 半透明 overlay 表达
- **验收标准**:
  - 点 "Toggle Loading" 按钮进入 loading 后：**按钮整体不再闪烁**，只有内部 spinner 在转
  - 静态 `IsLoading=True` 的按钮也不闪
- **状态**: [x]

### T2. 圆角 6→8 + 新增 elevation 阴影资源
- **前置条件**: T1 完成
- **涉及文件**:
  - 修改: `Av.Button/Themes/Button.Resources.axaml`
- **实现目标**:
  1. `Av.Corner.Button` 从 `6` 改为 `8`
  2. 新增 BoxShadows 资源：
     - `Av.BoxShadows.Button.Base` = `0 1 2 0 #26000000`（轻微投影）
     - `Av.BoxShadows.Button.Hover` = `0 2 6 0 #33000000`
     - `Av.BoxShadows.Button.Pressed` = `0 1 1 0 #1F000000`
     - `Av.BoxShadows.Button.None` = 空（用于 Text/Ghost/Outline）
  3. 新增 loading spinner 尺寸 token: `Av.Double.Button.Spinner.Size` = 14
- **验收标准**:
  - 视觉圆润度提升，Primary 按钮下沉一点点看起来"有重量"
- **状态**: [x]

### T3. Template 增加 spinner Arc + BoxShadow 绑定
- **前置条件**: T2 完成
- **涉及文件**:
  - 修改: `Av.Button/Themes/Button.Template.axaml`
- **实现目标**:
  1. Root Border 添加 `BoxShadow="{DynamicResource Av.BoxShadows.Button.Base}"`
  2. `PART_LoaderOverlay` 内 `TextBlock "..."` 替换为一个 Arc `Path` (270° 圆弧)：
     - `<Path x:Name="PART_Spinner" Stroke="{TemplateBinding Foreground}" StrokeThickness="2" Width="14" Height="14" .../>`
     - 使用 SVG 路径绘制 3/4 圆环
     - 添加 `RotateTransform` 作为 `RenderTransform`，`RenderTransformOrigin="0.5,0.5"`
  3. `PART_LoaderOverlay` 默认 `IsVisible="False"`；Loading 时通过样式打开
  4. Spinner 旋转动画：使用 Avalonia 内置 `Animation` (从 0 转到 360°，Duration 1s，IterationCount Infinite)。在 `local|AvButton:loading /template/ Path#PART_Spinner` 样式中挂 Style Animation
- **验收标准**:
  - Loading 时 spinner 平滑旋转不闪烁；关闭 loading 后停止
  - 阴影出现在 Primary/Danger 按钮上
- **状态**: [x]

### T4. Variants 阴影控制 + 白色前景
- **前置条件**: T3 完成
- **涉及文件**:
  - 修改: `Av.Button/Themes/Button.States.axaml`
  - 修改: `Av.Theme/Semantic/Rules/ButtonRule.cs`
- **实现目标**:
  1. ButtonRule 增加 `Content.OnPrimary` = 白 (Neutral:0)；`Foreground.OnPrimary` 同上
  2. States 中：
     - Primary/Danger 使用白色 Content（新增两条 variant selector 覆盖 PART_Content）
     - Text/Outline/Ghost/Secondary → BoxShadow = None
     - Primary/Danger → 保留 Base 阴影
     - `:pointerover` → Hover 阴影；`:pressed` → Pressed 阴影
- **验收标准**:
  - Primary "Primary" 文字为白色，可读
  - Text/Ghost 无阴影，Primary 有阴影，Hover 时阴影加深
- **状态**: [x]

### T5. C# 端处理 spinner 关联（若需要）
- **前置条件**: T3 完成
- **涉及文件**:
  - 修改: `Av.Button/Controls/AvButton.cs`
- **实现目标**:
  1. 保留 `UpdateLoadingState()`，只控制 overlay `IsHitTestVisible`
  2. 无需 C# 控制 spinner 动画（由 XAML 样式 Animation 完成）
- **验收标准**:
  - 编译通过，无遗留 Pulsate 引用
- **状态**: [x]

### T6. Demo 与手工验证
- **前置条件**: T1–T5 完成
- **涉及文件**:
  - 保持 `Gallery/Views/ButtonDemo/ButtonDemoView.axaml`（已包含 Loading/Variant/Size 场景）
- **实现目标**:
  1. `dotnet build` 编译通过
  2. 手工核对 Demo：
     - 静态 loading 按钮不闪，spinner 转动
     - Toggle loading 按钮切换正常
     - Primary/Danger 白字
     - 圆角 8px 观感更圆润
     - Hover 阴影变化
- **验收标准**:
  - Build succeeded
  - 无警告新增（除既有）
- **状态**: [x]

---

## 总体验收
- [x] Loading 按钮不再闪烁
- [x] 圆角与阴影提升观感
- [x] Primary/Danger 白字可读
- [x] Spinner 平滑旋转
- [x] 编译通过

---

## 第二轮反馈 (2026-07-02, 追加)

### 反馈原文
> 那个 loading 状态看着还是太丑，而且，你怎么把禁用的按钮样式改成灰色了，这个需要跟着我 Av.Theme 中的主题样式走。

### 用户决策
- 禁用态：跟随主题 disabled 语义色（保留现有 `Av.Brush.Button.Content.Disabled` / `Background.Disabled` 走 palette:Neutral:300/600，视觉上是浅灰但由主题决定）
- Loading 样式：改为**三点跳动**（更符合现代 UI）
- Loading 时保留文字，spinner 放在文字**左侧**（不使用覆盖层）
- Primary/Danger 前景色改为**主题语义色** `Content.OnPrimary` / `Content.OnDanger`（避免硬编码 `White`）

### T7. 三点跳动 spinner 模板改造
- **涉及文件**: `Av.Button/Themes/Button.Template.axaml`, `Av.Button/Themes/Button.Resources.axaml`
- **实现要点**:
  1. 移除覆盖 overlay Grid，spinner 嵌入 PART_InnerStack 内容左侧
  2. 三个 Ellipse（PART_Dot1/2/3），Fill 绑定 Foreground
  3. Style Animation：Duration 1s，Opacity 0.3→1.0→0.3，三个点 delay 0 / 0.16s / 0.32s
  4. 非 loading 时 StackPanel `IsVisible=False`，loading 伪类打开
  5. 新增 token `Av.Double.Button.SpinnerDot.Size = 6`
- **验收**: Loading 时文字与三点跳动动画共存，不闪烁
- **状态**: [x]

### T8. Primary/Danger 前景色走主题语义
- **涉及文件**: `Av.Button/Themes/Button.States.axaml`, `Av.Theme/Semantic/Rules/ButtonRule.cs`
- **实现要点**:
  1. ButtonRule 新增 `Content.OnPrimary` / `Content.OnDanger` → `palette:Neutral:50`
  2. States 中 `variant-primary` / `variant-danger` 的 `Foreground` 与 `PART_Content TextElement.Foreground` 改为 `{DynamicResource Av.Brush.Button.Content.OnPrimary/OnDanger}`
- **验收**: Primary/Danger 前景色由主题控制，不含硬编码颜色
- **状态**: [x]

### 第二轮总体验收
- [x] Loading 三点跳动、保留文字、不闪烁
- [x] 禁用态样式沿用主题语义（`Av.Brush.Button.*.Disabled`）
- [x] Primary/Danger 前景色由主题语义提供，无硬编码 `White`
- [x] `Av.Button` / `Design` 编译通过

