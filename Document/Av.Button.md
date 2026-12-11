# Av.Button 组件文档

## 1. 概述

`AvButton` 是 Av UI 设计系统的按钮组件，继承自 Avalonia 的 `ContentControl`，命名空间为 `Av.Button.Controls`，程序集为 `Av.Button`。

该组件提供 6 种视觉样式变体（Primary、Secondary、Text、Danger、Outline、Ghost）和 4 种尺寸（XS、SM、MD、LG），支持 Glyph 字符图标、Geometry 矢量图标、Bitmap 位图图标三种图标通道，并具备完善的加载状态、命令绑定和动画系统集成能力。所有样式均通过 `DynamicResource` 实现，支持主题动态切换。

---

## 2. 属性列表

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Variant` | `ButtonVariant` | `Primary` | 按钮的视觉样式变体 |
| `Size` | `ButtonSize` | `MD` | 按钮的尺寸 |
| `IsLoading` | `bool` | `false` | 是否处于加载状态，加载时禁用交互 |
| `Glyph` | `string?` | `null` | Glyph 字符图标的文本内容 |
| `GlyphFontFamily` | `FontFamily?` | `null` | Glyph 图标使用的字体族 |
| `GlyphFontSize` | `double` | `14` | Glyph 图标的字体大小 |
| `GeometryIcon` | `Geometry?` | `null` | 矢量图标路径数据 |
| `ImageIcon` | `IImage?` | `null` | 位图图标图像源 |
| `IconPlacement` | `IconPlacement` | `Left` | 图标相对于文本的位置 |
| `IconType` | `IconType` | `Auto` | 图标类型选择模式 |
| `Command` | `ICommand?` | `null` | 点击时执行的命令 |
| `CommandParameter` | `object?` | `null` | 传递给命令的参数 |
| `Content` | `object?` (继承) | `null` | 按钮的主文本内容 |
| `Background` | `IBrush?` (继承) | `Av.Brush.Button.Background` | 按钮背景色 |
| `Foreground` | `IBrush?` (继承) | `Av.Brush.Button.Content` | 按钮前景色（文本/图标颜色） |
| `BorderBrush` | `IBrush?` (继承) | `Av.Brush.Button.Border` | 按钮边框颜色 |
| `BorderThickness` | `Thickness` (继承) | `1` | 按钮边框粗细 |
| `CornerRadius` | `CornerRadius` (继承) | `Av.Corner.Button (6)` | 按钮圆角半径 |
| `Padding` | `Thickness` (继承) | 随尺寸动态变化 | 按钮内边距 |

---

## 3. 枚举类型

### ButtonVariant — 视觉样式

| 值 | 说明 |
|----|------|
| `Primary` | 主按钮，实心填充背景与边框，用于主要操作 |
| `Secondary` | 次级按钮，视觉上次于 Primary |
| `Text` | 纯文本按钮，无边框，悬停时显示半透明背景 |
| `Danger` | 危险按钮，使用红色调主题色，用于删除等危险操作 |
| `Outline` | 描边按钮，透明背景 + 边框线，悬停时填充半透明背景 |
| `Ghost` | 幽灵按钮，完全透明无边框，悬停时显示半透明背景 |

### ButtonSize — 尺寸

| 值 | 高度 | 内边距 | 字号 | 图标间距 |
|----|------|--------|------|----------|
| `XS` | 28 | 6,2,6,2 | 13 | 4 |
| `SM` | 32 | 8,4,8,4 | 14 | 5 |
| `MD` | 36 | 10,6,10,6 | 14 | 6 |
| `LG` | 44 | 14,8,14,8 | 15 | 8 |

### IconPlacement — 图标位置

| 值 | 说明 |
|----|------|
| `Left` | 图标在文本左侧（默认） |
| `Right` | 图标在文本右侧 |
| `Only` | 仅显示图标，隐藏文本内容 |

### IconType — 图标类型选择模式

| 值 | 说明 |
|----|------|
| `Auto` | 自动检测，优先级：GeometryIcon > ImageIcon > Glyph（默认） |
| `Glyph` | 强制使用 Glyph 字符图标 |
| `Geometry` | 强制使用 Geometry 矢量图标 |
| `Bitmap` | 强制使用 Bitmap 位图图标 |

---

## 4. 事件

| 事件名 | 路由策略 | 事件数据类型 | 说明 |
|--------|----------|--------------|------|
| `Click` | Bubble（冒泡） | `RoutedEventArgs` | 按钮被点击时触发。触发条件：左键释放、指针位置在按钮边界内、可执行（非加载且启用） |

### 点击触发条件

点击事件不会无条件触发，需同时满足以下条件：
1. 按下并释放的是鼠标左键
2. 释放时指针位置仍在按钮边界范围内（防拖拽误触）
3. `CanExecuteMain` 为 `true`（即 `!IsLoading && IsEnabled`）

---

## 5. 样式变体

### Primary（主按钮）

默认变体。使用主题色实心填充背景与边框，文本颜色为按钮内容色。适用于页面中最重要的操作。

```xml
<avbutton:AvButton Content="保存" Variant="Primary" />
```

### Text（文本按钮）

无背景色、无边框，仅显示文本。悬停时显示半透明背景。适用于次要操作或紧凑布局。

```xml
<avbutton:AvButton Content="取消" Variant="Text" />
```

### Danger（危险按钮）

使用红色调主题色，适用于删除、移除等不可逆操作。

```xml
<avbutton:AvButton Content="删除" Variant="Danger" />
```

### Outline（描边按钮）

透明背景 + 边框线，悬停时填充半透明背景。视觉上弱于 Primary，适用于表单中的次级操作。

```xml
<avbutton:AvButton Content="查看详情" Variant="Outline" />
```

### Ghost（幽灵按钮）

完全透明，无背景无边框，悬停时显示半透明背景。视觉层级最低，适用于导航或辅助功能。

```xml
<avbutton:AvButton Content="更多" Variant="Ghost" />
```

### Secondary（次级按钮）

与 Primary 类似但使用次级色，适用于需要区分主次要的场景。

---

## 6. 尺寸变体

### XS（超小，28px）

用于工具栏、紧凑数据表格内联操作等空间受限场景。

```xml
<avbutton:AvButton Content="操作" Size="XS" />
```

### SM（小，32px）

用于表单内嵌按钮、标签组等中等紧凑场景。

```xml
<avbutton:AvButton Content="提交" Size="SM" />
```

### MD（中，36px）

默认尺寸，适用于大多数常规场景。

```xml
<avbutton:AvButton Content="确认" Size="MD" />
```

### LG（大，44px）

用于卡片主操作、对话框确认按钮等需要醒目引导的场景。

```xml
<avbutton:AvButton Content="立即开始" Size="LG" />
```

---

## 7. 图标支持

AvButton 提供三种图标通道，支持独立使用或组合使用。

### Glyph 字符图标

使用字体字符作为图标，适合使用图标字体的场景。

```xml
<avbutton:AvButton Glyph="★" Content="收藏" Variant="Primary" />
<avbutton:AvButton Glyph="★" GlyphFontFamily="{StaticResource MyIconFont}" GlyphFontSize="16" Content="收藏" />
```

### Geometry 矢量图标

使用 Avalonia `Geometry` 对象作为矢量图标，可任意缩放不失真。

```xml
<avbutton:AvButton GeometryIcon="M10,0 L20,20 0,20 Z" Content="菜单" Variant="Primary" />
```

### Bitmap 位图图标

使用 `IImage` 对象作为位图图标。

```xml
<avbutton:AvButton ImageIcon="{StaticResource SaveIcon}" Content="保存" Variant="Primary" />
```

### 图标位置

```xml
<!-- 图标在左侧（默认） -->
<avbutton:AvButton Glyph="★" Content="收藏" IconPlacement="Left" />

<!-- 图标在右侧 -->
<avbutton:AvButton Glyph="→" Content="下一步" IconPlacement="Right" />

<!-- 仅显示图标，隐藏文本 -->
<avbutton:AvButton Glyph="★" IconPlacement="Only" />
```

### 自动图标检测（IconType=Auto）

当 `IconType` 为 `Auto` 时，组件按以下优先级自动选择图标类型：

1. `GeometryIcon` 不为 null → 显示矢量图标
2. `ImageIcon` 不为 null → 显示位图图标
3. `Glyph` 不为空 → 显示字符图标

---

## 8. 状态支持

### 加载状态（IsLoading）

设置 `IsLoading="True"` 后：
- 按钮表面叠加加载遮罩层（`PART_LoaderOverlay`）
- 遮罩层使用 Pulsate（脉冲）动画效果，不透明度在资源定义的值之间循环
- 用户交互被完全禁用（即使 `IsEnabled` 为 `true`）
- 底层内容保持可见但半透明

```xml
<avbutton:AvButton Content="提交中..." Variant="Primary" IsLoading="True" />
```

### 禁用状态（IsEnabled=False）

按钮禁用时应用全局不透明度（默认 0.45），同时切换背景色、边框色、文本颜色为禁用态主题色。

```xml
<avbutton:AvButton Content="不可用" Variant="Primary" IsEnabled="False" />
```

### 可执行条件

内部 `CanExecuteMain` 属性定义为 `!IsLoading && IsEnabled`。仅在同时满足非加载且启用时，按钮才会响应点击操作。

---

## 9. 动画集成

AvButton 通过 `Av.Animation.Behaviors.TransitionBehavior` 附加属性集成动画系统，所有动画配置均在 XAML 样式中通过 Setter 声明。

### 动画配置

| 附加属性 | 值 | 触发时机 |
|----------|------|----------|
| `TransitionBehavior.IsEnabled` | `True` | 启用动画行为 |
| `TransitionBehavior.Scope` | `Button` | 动画作用域标识 |
| `TransitionBehavior.PressName` | `Button.Press` | 按下时执行 ScaleTransform 缩放至 0.94 |
| `TransitionBehavior.ReleaseName` | `Button.Release` | 释放时还原缩放至 1 |
| `TransitionBehavior.HoverEnterName` | `Button.Hover` | 鼠标进入时执行悬停动画（100ms） |
| `TransitionBehavior.HoverLeaveName` | `Button.HoverLeave` | 鼠标离开时执行退出悬停动画 |
| `TransitionBehavior.RippleName` | `Button.Ripple` | 按下时触发表面波纹扩散效果 |
| `TransitionBehavior.WaveName` | `Button.Wave` | 按下时触发表面水波纹效果 |

### 加载脉冲动画

当 `IsLoading` 切换时，组件通过 `AnimationBootstrap.Service` 播放或取消 Pulsate 动画：

- **开启加载**：播放 `Button.LoadingPulsate`，使用 `AccelerateDecelerate` 缓动，无限循环
- **关闭加载**：取消 Pulsate，播放 `Button.LoadingPulsateRestore` 恢复不透明度至 1

---

## 10. 使用示例

### 基础用法

```xml
<avbutton:AvButton Content="点击我" Click="OnButtonClicked" />
```

### 所有样式变体

```xml
<StackPanel Orientation="Horizontal" Spacing="8">
  <avbutton:AvButton Content="Primary" Variant="Primary" />
  <avbutton:AvButton Content="Secondary" Variant="Secondary" />
  <avbutton:AvButton Content="Text" Variant="Text" />
  <avbutton:AvButton Content="Danger" Variant="Danger" />
  <avbutton:AvButton Content="Outline" Variant="Outline" />
  <avbutton:AvButton Content="Ghost" Variant="Ghost" />
</StackPanel>
```

### 所有尺寸

```xml
<StackPanel Orientation="Horizontal" Spacing="8">
  <avbutton:AvButton Content="XS" Size="XS" />
  <avbutton:AvButton Content="SM" Size="SM" />
  <avbutton:AvButton Content="MD" Size="MD" />
  <avbutton:AvButton Content="LG" Size="LG" />
</StackPanel>
```

### 图标按钮

```xml
<StackPanel Orientation="Horizontal" Spacing="8">
  <!-- Glyph 字符图标 -->
  <avbutton:AvButton Glyph="★" Content="收藏" Variant="Primary" />

  <!-- 仅图标的按钮 -->
  <avbutton:AvButton Glyph="★" Variant="Primary" IconPlacement="Only" />

  <!-- Geometry 矢量图标 -->
  <avbutton:AvButton GeometryIcon="M10,0 L20,20 0,20 Z" Content="菜单" Variant="Primary" />
</StackPanel>
```

### 加载状态

```xml
<!-- 静态加载状态 -->
<avbutton:AvButton Content="提交中..." Variant="Primary" IsLoading="True" />

<!-- 绑定加载状态 -->
<avbutton:AvButton
    Content="提交"
    Variant="Primary"
    Command="{Binding SubmitCommand}"
    IsLoading="{Binding IsSubmitting}" />
```

### 命令绑定

```xml
<avbutton:AvButton
    Content="保存"
    Variant="Primary"
    Command="{Binding SaveCommand}"
    CommandParameter="{Binding CurrentItem}" />
```

### 组合使用 — 危险加载按钮

```xml
<avbutton:AvButton
    Content="删除中..."
    Variant="Danger"
    Size="LG"
    Glyph="🗑"
    IsLoading="True" />
```

---

## 11. 资源令牌

以下为组件使用的全部资源令牌，均可在主题资源字典中覆盖以自定义外观。

### 尺寸令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.ButtonSize.XS` | `28` | 超小按钮高度 |
| `Av.Double.ButtonSize.SM` | `32` | 小按钮高度 |
| `Av.Double.ButtonSize.MD` | `36` | 中按钮高度（默认） |
| `Av.Double.ButtonSize.LG` | `44` | 大按钮高度 |

### 内边距令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Thickness.ButtonPadding.XS` | `6,2,6,2` | 超小按钮内边距 |
| `Av.Thickness.ButtonPadding.SM` | `8,4,8,4` | 小按钮内边距 |
| `Av.Thickness.ButtonPadding.MD` | `10,6,10,6` | 中按钮内边距 |
| `Av.Thickness.ButtonPadding.LG` | `14,8,14,8` | 大按钮内边距 |

### 字号令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.ButtonFontSize.XS` | `13` | 超小按钮字号 |
| `Av.Double.ButtonFontSize.SM` | `14` | 小按钮字号 |
| `Av.Double.ButtonFontSize.MD` | `14` | 中按钮字号 |
| `Av.Double.ButtonFontSize.LG` | `15` | 大按钮字号 |

### 图标间距令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.ButtonIconGap.XS` | `4` | 超小按钮图标间距 |
| `Av.Double.ButtonIconGap.SM` | `5` | 小按钮图标间距 |
| `Av.Double.ButtonIconGap.MD` | `6` | 中按钮图标间距 |
| `Av.Double.ButtonIconGap.LG` | `8` | 大按钮图标间距 |

### 外观令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Corner.Button` | `6` | 按钮圆角半径 |
| `Av.Double.Button.PressScale` | `0.94` | 按下时缩放比例 |

### 不透明度令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.Opacity.Button.Loading` | `0.65` | 加载遮罩不透明度 |

> 禁用态不设整体不透明度：由 `Av.Brush.Button.Background.Disabled` / `Border.Disabled` / `Content.Disabled`
> 实色画刷表达（取值口径见 `DisabledTone`）。

### 阴影层级令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Double.Elevation.Button.Base` | `2` | 默认态阴影层级 |
| `Av.Double.Elevation.Button.Hover` | `3` | 悬停态阴影层级 |
| `Av.Double.Elevation.Button.Pressed` | `1` | 按下态阴影层级 |
| `Av.Double.Elevation.Button.Focus` | `3` | 聚焦态阴影层级 |

### 动画时长令牌

| 资源 Key | 默认值 | 说明 |
|----------|--------|------|
| `Av.Duration.Button.Hover` | `0:0:0.100` (100ms) | 悬停动画持续时间 |
| `Av.Duration.Button.Press` | `0:0:0.080` (80ms) | 按下动画持续时间 |

### 主题画刷令牌

以下画刷通过 `DynamicResource` 引用，由主题系统（ThemeManager）注入：

| 资源 Key | 用途 |
|----------|------|
| `Av.Brush.Button.Background` | 默认背景色 |
| `Av.Brush.Button.Background.Hover` | 悬停背景色 |
| `Av.Brush.Button.Background.Pressed` | 按下背景色 |
| `Av.Brush.Button.Background.Disabled` | 禁用背景色 |
| `Av.Brush.Button.Background.Text` | Text 变体背景色 |
| `Av.Brush.Button.Background.Text.Hover` | Text 变体悬停背景色 |
| `Av.Brush.Button.Background.Danger` | Danger 变体背景色 |
| `Av.Brush.Button.Background.Danger.Hover` | Danger 变体悬停背景色 |
| `Av.Brush.Button.Border` | 默认边框色 |
| `Av.Brush.Button.Border.Hover` | 悬停边框色 |
| `Av.Brush.Button.Border.Pressed` | 按下边框色 |
| `Av.Brush.Button.Border.Disabled` | 禁用边框色 |
| `Av.Brush.Button.Border.Danger` | Danger 变体边框色 |
| `Av.Brush.Button.Content` | 默认内容色（文本/图标） |
| `Av.Brush.Button.Content.Hover` | 悬停内容色 |
| `Av.Brush.Button.Content.Pressed` | 按下内容色 |
| `Av.Brush.Button.Content.Disabled` | 禁用内容色 |
| `Av.Brush.Button.Content.Danger` | Danger 变体内容色 |

---

## 12. 模板结构

AvButton 的控件模板定义在 `Button.Template.axaml`，以下为模板各部分的详细说明：

| 模板部分 | 控件类型 | 名称 | 说明 |
|----------|----------|------|------|
| 根容器 | `Border` | `PART_Root` | 最外层容器，承载背景色、边框、圆角、内边距、外边距 |
| 变换容器 | `Grid` | `PART_TransformHost` | 承载 `ScaleTransform`，原点设为 `(0.5, 0.5)`，用于按下/悬停缩放动画 |
| 内容容器 | `StackPanel` | `PART_InnerStack` | 水平排列的图标与文本容器，图标间距使用 `Av.Double.ButtonIconGap.MD` 动态资源 |
| 矢量图标 | `Path` | `PART_GeometryIcon` | 显示 Geometry 矢量图标，固定 16×16，支持 `Stretch="Uniform"` |
| 位图图标 | `Image` | `PART_ImageIcon` | 显示 Bitmap 位图图标，固定 16×16，支持 `Stretch="Uniform"` |
| 字符图标 | `TextBlock` | `PART_Glyph` | 显示 Glyph 字符图标，绑定 Glyph/GlyphFontFamily/GlyphFontSize |
| 文本内容 | `TextBlock` | `PART_Content` | 显示按钮主文本内容，绑定 Content 属性。`IconPlacement=Only` 时隐藏 |
| 加载遮罩 | `Grid` | `PART_LoaderOverlay` | 加载状态遮罩层，ZIndex=10 覆盖在内容之上。默认隐藏，`:loading` 伪类时显示 |

### 伪类映射

| 伪类 | 说明 | 来源 |
|------|------|------|
| `:variant-primary` | Primary 样式变体 | Variant 属性变更 |
| `:variant-secondary` | Secondary 样式变体 | Variant 属性变更 |
| `:variant-text` | Text 样式变体 | Variant 属性变更 |
| `:variant-danger` | Danger 样式变体 | Variant 属性变更 |
| `:variant-outline` | Outline 样式变体 | Variant 属性变更 |
| `:variant-ghost` | Ghost 样式变体 | Variant 属性变更 |
| `:size-xs` | XS 尺寸 | Size 属性变更 |
| `:size-sm` | SM 尺寸 | Size 属性变更 |
| `:size-md` | MD 尺寸 | Size 属性变更 |
| `:size-lg` | LG 尺寸 | Size 属性变更 |
| `:loading` | 加载状态 | IsLoading 属性变更 |
| `:disabled` | 禁用状态 | Avalonia 内置伪类 |
| `:pointerover` | 悬停状态 | Avalonia 内置伪类 |
| `:pressed` | 按下状态 | Avalonia 内置伪类 |
| `:expanded` | 展开状态 | Avalonia 内置伪类 |
