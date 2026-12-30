# Av.Theme 主题系统

## 1. 概述

Av.Theme 是一套基于 OKLCH 色彩空间和设计 Token 体系的完整主题系统，用于为 Avalonia UI 应用提供一致的设计语言和主题管理能力。系统支持从 TOML 配置文件出发，经过调色板生成、语义映射、资源发射等阶段，最终生成 Avalonia 可识别的运行时资源。

**命名空间:** `Av.Theme`
**程序集:** Av.Theme

### 核心设计理念

- **感知均匀的色彩空间**：使用 OKLCH 替代 RGB 进行调色板生成，确保视觉一致性
- **Token 驱动**：通过 TOML 文件定义设计 Token，实现设计与代码的解耦
- **语义映射**：Token 通过规则管道映射到具体的语义资源键
- **运行时主题切换**：ThemeManager 支持热切换主题
- **多主题支持**：内置 Light / Dark 模式
- **TOML 序列化**：主题可序列化为 TOML 文件便于版本管理

---

## 2. 核心架构

### 构建管道

```
keys.toml (配置文件)
    ↓
KeysTomlPreprocessor (#include 展开)
    ↓
KeysTomlParser (TOML 解析器)
    ↓
TokenGraph (中间表示)
    ↓
PaletteGenerator (调色板生成)
    ↓
SemanticMapper (语义映射 - 规则管道)
    ↓
ThemeDefinition (主题定义)
    ↓
ThemeManager.Apply() → Application.Resources (运行时资源)
```

### 核心组件

| 组件 | 命名空间 | 文件 | 职责 |
|------|---------|------|------|
| `ThemeBuilder` | `Av.Theme.Runtime` | `Runtime/ThemeBuilder.cs` | 构建入口，串联完整管道 |
| `ThemeManager` | `Av.Theme.Runtime` | `Runtime/ThemeManager.cs` | 单例，管理主题应用与切换 |
| `ThemeDefinition` | `Av.Theme.Runtime` | `Runtime/ThemeDefinition.cs` | 主题定义（调色板 + 语义资源） |
| `SemanticResource` | `Av.Theme.Runtime` | `Runtime/SemanticResource.cs` | 语义资源映射条目（Key + Source + Alpha） |
| `SemanticMapper` | `Av.Theme.Semantic` | `Semantic/SemanticMapper.cs` | 规则管道，将 Token 映射为语义资源 |
| `PaletteGenerator` | `Av.Theme.Palettes` | `Palette/PaletteGenerator.cs` | 10 阶 OKLCH 调色板生成器 |
| `KeysTomlParser` | `Av.Theme.Tokens` | `Tokens/KeysTomlParser.cs` | TOML 配置文件解析 |
| `KeysTomlPreprocessor` | `Av.Theme.Tokens` | `Tokens/KeysTomlPreprocessor.cs` | `#include` 指令预处理 |
| `ThemeTomlSerializer` | `Av.Theme.Serialization` | `Serialization/ThemeTomlSerializer.cs` | 主题序列化/反序列化 |
| `ITokenSource` | `Av.Theme.Tokens` | `Tokens/ITokenSource.cs` | keys.toml 内容提供抽象 |
| `DefaultContrastAdjuster` | `Av.Theme.Contrast` | `Contrast/DefaultContrastAdjuster.cs` | 文本对比度调整策略 |
| `IThemeLogger` | `Av.Theme.Runtime` | `Runtime/IThemeLogger.cs` | 主题日志接口 + NullThemeLogger |

---

## 3. 色彩系统

### OklchColor 结构

```csharp
public readonly struct OklchColor : IEquatable<OklchColor>
{
    public double L { get; }  // 明度 [0,1]
    public double C { get; }  // 色度 >= 0
    public double H { get; }  // 色相 [0,360) 度
}
```

**核心方法：**
- `ToRgb()` — 转换为 Avalonia `Color` (sRGB)
- `FromRgb(byte r, byte g, byte b)` — 由 RGB 构造
- `FromRgb(Color color)` — 由 Avalonia Color 构造
- `Equals(other)` — 带浮点容差 (1e-9) 的值相等比较
- `Hue 归一化` — 构造函数内部自动归一化到 [0,360)

### ColorConverter (`Av.Theme.Coloring`)

提供 OKLCH <-> sRGB 完整色彩转换管线（基于 Bjorn Ottosson 公共领域实现）：

| 方法 | 管线 |
|------|------|
| `OklchToRgb(OklchColor)` | OKLCH -> OKLab(L,a,b) -> 线性RGB -> sRGB (clip) |
| `RgbToOklch(Color)` | sRGB -> 线性RGB -> LMS -> OKLab(L,a,b) -> OKLCH(L,C,H) |
| `SrgbToLinear(double)` | sRGB 分量线性化 |
| `LinearToSrgb(double)` | 线性值转 sRGB |

**色域处理：** `ColorConverter` 输出采用裁剪；`PaletteGenerator` 在生成各阶颜色时对越界 OKLCH 做「保持 L/H、二分收缩 C」的色域映射，避免出现裁切荧光色。

---

## 4. 调色板生成

### PaletteGenerator

根据基准 OKLCH 颜色生成 10 阶调色板（50 ~ 900），支持 Light / Dark 两套固定明度分布。

**明度分布：**

| 阶位 | Light L | Dark L |
|------|---------|--------|
| 50 | 0.97 | 0.82 |
| 100 | 0.94 | 0.74 |
| 200 | 0.89 | 0.66 |
| 300 | 0.82 | 0.58 |
| 400 | 0.74 | 0.50 |
| 500 | 0.65 | 0.44 |
| 600 | 0.55 | 0.38 |
| 700 | 0.46 | 0.32 |
| 800 | 0.39 | 0.27 |
| 900 | 0.32 | 0.22 |

**色度调整策略：** 正弦对称收束，中段最鲜明、两端平滑降低饱和度；越界时对该阶 C 二分收缩至 sRGB 色域内。
- 公式: `factor = 0.25 + 0.75 * sin(pi * progress)`，`C = Cb * factor`
- Hue 在所有阶位保持不变

### PaletteConfig

可选配置，支持自定义 Light / Dark 明度分布数组（长度必须为 10）。

### 标准调色板

ThemeBuilder 的 `ResolveBaseColors()` 自动构建 7 个标准调色板：

| 名称 | 基准 Hue | Chroma 策略 | 说明 |
|------|----------|------------|------|
| Primary | 由用户指定（默认 259.8°，#3B82F6） | 用户指定 | 主色 |
| Secondary | Primary + 40° | 同 Primary | 次级色 |
| Neutral | Primary Hue | 0.012 (极低) | 中性色 |
| Info | 210° | clamp(Primary.C, 0.12) | 信息蓝 |
| Success | 145° | clamp(Primary.C, 0.14) | 成功绿 |
| Warning | 75° | clamp(Primary.C, 0.14) | 警告琥珀 |
| Error | 25° | clamp(Primary.C, 0.15) | 错误红 |

**额外调色板：** 如果 TokenGraph 中存在带 variants 的 TokenGroup（如自定义调色板），会自动从角色或名称派生 Hue（+60°步进扩散）。

---

## 5. 语义映射

### SemanticMapper

位于 `Av.Theme/Semantic/SemanticMapper.cs`，通过可组合的规则管道将 `Av.*` 资源键映射到具体的语义来源表达式。

**规则链顺序（当前 11 条规则）：**

| 顺序 | 规则类 | 匹配前缀 | 职责 |
|------|--------|---------|------|
| 1 | `DirectColorVariantRule` | `Av.Color.{Palette}.{Step}` | 色阶数值直接映射 → `palette:Palette:Step` |
| 2 | `DirectBrushVariantRule` | `Av.Brush.{Palette}.{Step}` | 色阶数值直接映射 → `color:Av.Color.Palette.Step` |
| 3 | `SurfaceRule` | `Av.Brush.Surface.*` / `Av.Color.Surface.*` | Base/Container/Raised 三层背景映射 |
| 4 | `TextBrushRule` | `Av.Brush.Text.*` | 委托 `IContrastAdjuster` 生成文本颜色 |
| 5 | `SelectRule` | `Av.Brush.Select.*` | Select 组件语义键映射 |
| 6 | `DataGridRule` | `Av.Brush.DataGrid.*` | DataGrid 组件语义键映射 |
| 7 | `ButtonRule` | `Av.Brush.Button.*` | Button 组件语义键映射 |
| 8 | `GenericBackgroundForegroundRule` | `Av.Brush.*.Background` / `.Foreground` | 通用 Background/Foreground 回退 |
| 9 | `ColorFallbackRule` | `Av.Color.*` | Color 通用回退 → `palette:Name:500` |
| 10 | `BrushFallbackRule` | `Av.Brush.*` | Brush 通用回退 → 同名 Color |
| 11 | `GlobalFallbackRule` | 所有键 | 全局兜底 → `palette:Primary:500` |

### 各组件规则覆盖度评估

| 组件 | 规则文件 | Token 定义中的状态数 | 规则覆盖的子键数 | 覆盖率 |
|------|---------|---------------------|-----------------|--------|
| Button | `ButtonRule.cs` | 30 | 23 | 完整 |
| DataGrid | `DataGridRule.cs` | 23 | 18 | 较完整 |
| Select | `SelectRule.cs` | 16 | 8~20 | 不完整（已修复中） |
| Tree | **无** | 无 token 定义 | 0 | 缺失 |
| Form/FormItem | **无** | 无 token 定义 | 0 | 缺失 |

### SemanticResource 模型

```csharp
public sealed class SemanticResource
{
    public string Key { get; }       // 目标资源键 (Av.Color.* / Av.Brush.* / Av.FontSize.* 等)
    public string Source { get; }    // 来源表达式
    public double? Alpha { get; }    // 可选透明度 [0,1]
}
```

**Source 语法：**
- `palette:Name:Step` — 引用调色板色阶
- `color:ExistingColorKey` — 引用已有颜色资源
- `brush:ExistingBrushKey` — 引用已有画刷资源
- `oklch:L:C:H` — 内联 OKLCH 值
- `literal:value` — 字面量值（非颜色类 Token）

---

## 6. 对比度调整

### IContrastAdjuster

接口定义文本对比度调整策略：

```csharp
public interface IContrastAdjuster
{
    SemanticResource MapTextBrush(ThemeDefinition theme, string fullKey, string state);
}
```

### DefaultContrastAdjuster

默认实现策略：

1. 取 `Neutral` 调色板的 `700`（暗模式）或 `50`（亮模式）L 值作为背景亮度参考
2. 以 `L > 0.55` 为浅底/深底分界
3. 浅底 → 深色文本 (Primary≈0.18 / Secondary≈0.32)
4. 深底 → 浅色文本 (Primary≈0.87 / Secondary≈0.74)
5. Inverse 与 Primary 对调；Disabled 在 Secondary 基础上加 alpha=0.7（0.45 时浅底上仅 ~2.4:1）
6. Chroma 固定 0.02（近中性灰），Hue 复用主题 PrimaryHue

**输出格式：** `oklch:L:C:H` + 可选 Alpha

---

## 7. 主题管理器

### ThemeManager (单例)

位于 `Av.Theme/Runtime/ThemeManager.cs`，506 行代码。

**核心方法：**

| 方法 | 说明 |
|------|------|
| `Apply(ThemeDefinition?)` | 应用主题（null 则清空） |
| `SetLogger(IThemeLogger)` | 设置日志实现 |
| `SetMotionScale(double)` | 设置动效缩放（0=禁用, 1=正常, 上限2） |

**属性：**
- `Current` — 当前主题定义
- `ThemeChanged` — 主题变更事件

### 资源发射流程（Apply 内部）

**阶段 0 — 字面量 Token 处理：**
遍历 `theme.Semantic` 中 `source` 以 `literal:` 开头的条目：

| Key 前缀 | 解析逻辑 | 运行时类型 |
|----------|---------|-----------|
| `Av.FontSize.*` | `double.Parse` | `double` |
| `Av.Double.*` | `double.Parse` | `double` |
| `Av.Thickness.*` | 拆分 1/2/4 值 | `Thickness` |
| `Av.Corner.*` | 拆分 1/4 值 | `CornerRadius` |
| `Av.FontFamily.*` | 路径解析 + fallback | `FontFamily` |
| `Av.Duration.*` | **保留原始字符串** (标记为已迁移) | `string` |
| `Av.Easing.*` / `Av.Transition.*` | **延迟到 motionLiteral 列表** | **未处理** |

> **已知问题：** `motionLiteral` 列表收集后**从未被处理**——变量声明但后续无使用代码。

**阶段 1 — 调色板发射：**
遍历 `theme.Palettes`，为每个 Palette 的每个 Step 生成：
- `Av.Color.{Palette}.{Step}` -> `Avalonia.Media.Color`
- `Av.Brush.{Palette}.{Step}` -> `SolidColorBrush`

**阶段 2 — 语义解析（两轮）：**
- 第一轮：按 Source 语法解析所有 `Av.Color.*` 和 `Av.Brush.*` 语义资源
- 第二轮：重试第一轮未解析成功的（处理前后依赖关系）
- 仍未解析的键记录 Warn 日志

**阶段 3 — 注入资源字典：**
在 `Application.Resources.MergedDictionaries` 中查找 `Tag=="AvTheme"` 的字典，找到则替换，否则新增。

### 运动 Token 断裂问题

```csharp
// ThemeManager.cs 第 122 行
var motionLiteral = new List<(string key,string raw)>();

// 第 134-137 行：收集 Easing 和 Transition Token
if (key.StartsWith("Av.Easing.") || key.StartsWith("Av.Transition."))
{
    motionLiteral.Add((key, raw));
    continue;
}

// 后续代码中 motionLiteral 变量从未被消费
```

**现状：** `Av.Duration.*` Token 保留原始字符串写入资源字典，但注释说"已迁移到 Av.Animation"。`Av.Easing.*` 和 `Av.Transition.*` Token 被收集到延迟列表但**从未处理**。

**实际效果：** 动画类 Token 完全由 `AnimationBootstrap` 和 `AnimationResourceBuilder` 独立管理，与 ThemeManager 无关联。

---

## 8. TOML 配置系统

### Token 类型（18 种）

`KeysTomlParser` 的 `KindCategoryMap` 定义了 kind 到资源类别的映射：

| kind | 资源类别前缀 | 说明 | 示例值 |
|------|------------|------|--------|
| (无) + variants | `Av.Color/Brush` | 调色板 Token | `name="Primary", variants=["50"..900"]` |
| (无) + states | `Av.Brush` | 语义 Token | `name="Button", states=["Background","Hover"]` |
| (无) + modes | `Av.Color/Brush` | 模式 Token | `name="Surface", modes=["Base","Container"]` |
| font | `Av.FontFamily` | 字体族 | `"Base=Fonts/Example.ttf#Example, Segoe UI"` |
| size | `Av.FontSize` | 字号 | `"XS=10","SM=12","MD=14"` |
| radius | `Av.Corner` | 圆角 | `"SM=2","MD=4","LG=8"` |
| double | `Av.Double` | 浮点数值 | `"XS=24","SM=28","MD=32"` |
| thickness | `Av.Thickness` | 内边距 | `"XS=4,0,4,0","SM=6,0,6,0"` |
| duration | `Av.Duration` | 时长（毫秒） | `"Instant=0","XS=80","SM=120"` |
| easing | `Av.Easing` | 缓动函数名 | `"Standard=CubicInOut"` |
| transition | `Av.Transition` | 过渡动画 DSL | `"FadeIn=Opacity:MD:Standard"` |
| delay | `Av.Delay` | 延迟（毫秒） | `"Button.Delay=50"` |
| repeat | `Av.Repeat` | 重复次数 | `"Button.Repeat=3"` |
| keyframe | `Av.Keyframe` | 关键帧 DSL | `"Flash=Opacity:MD:Linear{0=1,0.5=0,1=1}"` |
| curve | `Av.Curve` | 曲线定义 | `"CustomCurve=Bezier(0.42,0,0.58,1)"` |
| stagger | `Av.Stagger` | 交错延迟（毫秒） | `"List.ItemStagger=30"` |
| group | `Av.Group` | 动画组 | `"Button.Group=Button.Hover,Button.Press"` |

### Token 键生成规则

**颜色类 Token（有 variants/modes/states）：**
- variants: `Av.Color.{Name}.{variant}` + `Av.Brush.{Name}.{variant}` + states 扩展
- modes: `Av.Color.{Name}.{mode}` + `Av.Brush.{Name}.{mode}` + states 扩展
- 仅 states: `Av.Brush.{Name}.{state}` (不生成 Color 键)
- 无变体/模式/状态: `Av.Color.{Name}` + `Av.Brush.{Name}`

**非颜色类 Token（有 kind + values）：**
- 键格式: `Av.{Category}.{Name}.{ValueKey}` (或 `Av.{Category}.{ValueKey}` 如果组名与类别同名)
- Source 设为 `literal:{rawValue}`

### #include 指令

```toml
#include "tokens/select.toml"
#include "tokens/button.toml"
```

`KeysTomlPreprocessor` 负责：
- 递归展开 `#include` 引用
- 防循环检测（栈跟踪）
- 同 Name + Kind 的 TokenGroup 合并（variants/modes/states 去重合并，values 后覆盖前）

### 当前 Token 文件结构

```
Themes/
  keys.toml           # 根文件，定义 Primary/Neutral/Error/Warning/Surface/Text 等
  tokens/
    button.toml       # Button 语义状态 + 尺寸 + 运动覆盖
    select.toml       # Select 语义状态
    datagrid.toml     # DataGrid 语义状态
```

---

## 9. 主题构建器

### ThemeBuilder.Options

| 属性 | 类型 | 默认值 | 说明 |
|------|------|--------|------|
| `Name` | string | "Generated" | 主题名称 |
| `IsDark` | bool | false | 暗色模式 |
| `PrimaryBase` | OklchColor | (0.6231, 0.1880, 259.8) | 主色基准（#3B82F6） |
| `SecondaryBase` | OklchColor? | null (自动偏移 Hue+40°) | 次级色基准 |
| `NeutralBase` | OklchColor? | null | 中性色基准 |
| `InfoBase` | OklchColor? | null (Hue=210) | 信息色基准 |
| `SuccessBase` | OklchColor? | null (Hue=145) | 成功绿基准 |
| `WarningBase` | OklchColor? | null (Hue=75) | 警告色基准 |
| `ErrorBase` | OklchColor? | null (Hue=25) | 错误色基准 |
| `KeysToml` | string | "" | TOML 原始内容 |
| `KeysTomlPath` | string? | null | TOML 文件路径（覆盖 KeysToml） |
| `Contrast` | IContrastAdjuster? | null | 对比度策略 |
| `ProduceToml` | bool | false | 是否输出序列化 TOML |
| `Logger` | IThemeLogger? | null | 构建期日志 |

### 构建流程（10 步）

```csharp
var result = ThemeBuilder.Build(new ThemeBuilder.Options { ... });
```

1. 若提供 `KeysTomlPath`，执行 `#include` 预处理
2. `KeysTomlParser.Parse()` -> `TokenGraph`
3. `ResolveBaseColors()` 构建 7 个标准调色板基准色
4. `PaletteGenerator.Generate()` 为每个基准色生成 10 阶调色板
5. 遍历 TokenGraph，为有 variants 但未声明基准色的 Group 自动派生 Hue
6. 创建临时 `ThemeDefinition`（含调色板）
7. `SemanticMapper.Map()` 执行规则管道 -> `Dictionary<string, SemanticResource>`
8. 创建最终 `ThemeDefinition`（含调色板 + 语义映射）
9. 若 `ProduceToml=true`，`ThemeTomlSerializer.Serialize()`
10. 返回 `Result(ThemeDefinition, string?)`

### 辅助方法

- `FromHex(string hex)` — 解析 `#RRGGBB` 或 `#AARRGGBB` 为 OklchColor

---

## 10. 资源键命名规范

| 前缀 | 资源类别 | 示例 | 运行时类型 | 来源 |
|------|---------|------|-----------|------|
| `Av.Color.*` | 颜色 | `Av.Color.Primary.500` | `Avalonia.Media.Color` | 调色板 / 语义 |
| `Av.Brush.*` | 画刷 | `Av.Brush.Primary.500` | `SolidColorBrush` | 调色板 / 语义 |
| `Av.FontSize.*` | 字号 | `Av.FontSize.MD` | `double` | literal |
| `Av.FontFamily.*` | 字体族 | `Av.FontFamily.Base` | `FontFamily` | literal |
| `Av.Double.*` | 浮点数 | `Av.Double.ButtonSize.MD` | `double` | literal |
| `Av.Thickness.*` | 内边距 | `Av.Thickness.ButtonPadding.MD` | `Thickness` | literal |
| `Av.Corner.*` | 圆角 | `Av.Corner.Button` | `CornerRadius` | literal |
| `Av.Duration.*` | 时长 | `Av.Duration.Button.Press` | `string` (raw) | literal（已断裂） |
| `Av.Easing.*` | 缓动 | `Av.Easing.Standard` | **未处理** | literal（已断裂） |
| `Av.Transition.*` | 过渡 | `Av.Transition.FadeIn` | **未处理** | literal（已断裂） |

---

## 11. 主题序列化

### ThemeTomlSerializer

将 `ThemeDefinition` 序列化为 TOML 格式（`*.theme.toml`），支持往返序列化/反序列化。

**TOML 结构：**

```toml
[theme]
name = "MyTheme"
dark = false
primary = { l = 0.6231, c = 0.1880, h = 259.8 }

[palette.Primary]
50 = { l = 0.97, c = 0.04, h = 220.0 }
...

[semantic]
"Av.Brush.Button.Background" = { from = "palette:Primary:500" }
"Av.Brush.Text.Primary" = { from = "oklch:0.1800:0.0200:220.0" }
"Av.Brush.Select.Tag.Background" = { from = "palette:Primary:100" }
```

**方法：**
- `Serialize(ThemeDefinition)` -> string
- `Deserialize(string)` -> `ThemeDefinition`
- `SerializeToFile(ThemeDefinition, string path)`
- `DeserializeFile(string path)` -> `ThemeDefinition`

---

## 12. 当前已知问题与差距

### 12.1 语义规则不完整

- **SelectRule**：原只覆盖 8 个子键，遗漏大量 Select 组件实际使用的资源键（如 Dropdown.*、Watermark、Foreground、Tag.Border 等）
- **Tree 组件**：完全没有对应的语义规则，Tree 使用的资源键全部回退到 `GlobalFallbackRule`（`palette:Primary:500`）
- **Form/FormItem 组件**：无 Token 定义，无语义规则，资源键命名不规范（使用 `FormItem*` 前缀而非 `Av.Brush.Form.*`）

### 12.2 运动 Token 处理断裂

`ThemeManager.Apply()` 中：
- `Av.Duration.*` Token 保留原始字符串，注释说"已迁移到 Av.Animation"
- `Av.Easing.*` / `Av.Transition.*` Token 收集到 `motionLiteral` 列表但**从未被处理**
- `AnimationBootstrap` 和 `AnimationResourceBuilder` 独立解析 keys.toml，与 ThemeManager 无关联
- **结果：** 主题切换时不会刷新动画配置，动画系统不知道 `_motionScale` 的值

### 12.3 组件资源引用不统一

各组件使用主题资源的方式不一致：

| 组件 | 资源引用方式 | 与主题系统集成度 |
|------|------------|----------------|
| Button | `Button.Resources.axaml` 定义标量 fallback，Brush 资源依赖 `ThemeManager` 注入的 `Av.Brush.Button.*` | 高（最佳实践） |
| Select | `Select.Resources.axaml` 硬编码颜色值，**不引用** `Av.Brush.Select.*` 主题资源 | 低 |
| DataGrid | `DataGrid.Resources.axaml` 仅定义字体 fallback，颜色使用 Avalonia 系统资源键 | 低 |
| Tree | 使用 `SystemControlBackgroundAltHighBrush` 等 Avalonia 系统资源键 | 无 |
| FormItem | 使用 `FormItem*` 自定义前缀，与 `Av.*` 命名规范无关 | 无 |

### 12.4 主题系统缺少运动/动画维度输出

当前主题系统只输出 Color/Brush/FontSize/Double/Thickness 等静态资源，不输出与动画相关的资源。`SetMotionScale()` 方法存在但不影响任何资源。

### 12.5 暗模式资源键映射不一致

部分规则在暗/亮模式下的色阶映射不够精确。例如：
- `SelectRule` 中 `Option.Hover` 亮模式用 `palette:Primary:100`（非常淡），暗模式未区分
- `DataGridRule` 中多个 Border 键暗亮模式使用相同色阶 `Neutral:300`，暗模式下对比度不足

---

## 13. 使用示例

### 示例 1：编程方式构建并应用主题

```csharp
var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name = "MyTheme",
    IsDark = false,
    PrimaryBase = new OklchColor(0.66, 0.14, 220),
    KeysTomlPath = Path.Combine(AppContext.BaseDirectory, "Themes/keys.toml"),
    ProduceToml = true,
});

ThemeManager.Instance.Apply(result.Theme);
File.WriteAllText("my-theme.toml", result.Toml);
```

### 示例 2：自定义主色

```csharp
var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name = "RedTheme",
    IsDark = false,
    PrimaryBase = ThemeBuilder.FromHex("#E53E3E"), // 红色
    KeysTomlPath = "Themes/keys.toml",
});

ThemeManager.Instance.Apply(result.Theme);
```

### 示例 3：暗色主题

```csharp
var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name = "DarkTheme",
    IsDark = true,
    PrimaryBase = new OklchColor(0.66, 0.14, 220),
    KeysTomlPath = "Themes/keys.toml",
});

ThemeManager.Instance.Apply(result.Theme);
```

### 示例 4：切换主题

```csharp
ThemeManager.Instance.Apply(newTheme);  // 应用新主题
ThemeManager.Instance.Apply(null);      // 清空主题
```

### 示例 5：监听主题变更

```csharp
ThemeManager.Instance.ThemeChanged += (sender, theme) =>
{
    if (theme != null)
    {
        Debug.WriteLine($"Applied theme: {theme.Name} (Dark: {theme.IsDark})");
    }
};
```

### 示例 6：设置动效缩放

```csharp
ThemeManager.Instance.SetMotionScale(0.5);  // 减少动效
ThemeManager.Instance.SetMotionScale(0);    // 禁用动效
ThemeManager.Instance.SetMotionScale(1);    // 恢复正常
```

---

## 附录 A：文件清单

```
Av.Theme/
  Color/
    OklchColor.cs              - OKLCH 颜色结构体
    ColorConverter.cs          - OKLCH <-> sRGB 转换器
  Contrast/
    IContrastAdjuster.cs       - 文本对比度接口
    DefaultContrastAdjuster.cs - 默认实现
  Palette/
    PaletteConfig.cs           - 调色板配置
    PaletteGenerator.cs        - 10 阶调色板生成器
  Runtime/
    IThemeLogger.cs            - 日志接口 + NullThemeLogger
    SemanticResource.cs        - 语义资源模型
    ThemeDefinition.cs         - 主题定义模型
    ThemeBuilder.cs            - 主题构建管道
    ThemeManager.cs            - 主题应用管理器
  Semantic/
    SemanticMapper.cs          - 规则管道入口
    Rules/
      ISemanticRule.cs         - 规则接口
      DirectColorVariantRule.cs
      DirectBrushVariantRule.cs
      SurfaceRule.cs
      TextBrushRule.cs
      SelectRule.cs
      DataGridRule.cs
      ButtonRule.cs
      GenericBackgroundForegroundRule.cs
      ColorFallbackRule.cs
      BrushFallbackRule.cs
      GlobalFallbackRule.cs
  Serialization/
    ThemeTomlSerializer.cs     - TOML 序列化/反序列化
  Tokens/
    ITokenSource.cs            - Token 内容提供接口
    KeysTomlParser.cs          - TOML 解析器
    KeysTomlPreprocessor.cs    - #include 预处理
    TokenModels.cs             - TokenGroup / TokenGraph 模型
```

## 附录 B：与 Av.Animation 的关系

Av.Animation 是独立的动画引擎模块，与 Av.Theme 共享 `KeysTomlParser`（复用 TOML 解析能力）。两个模块当前的交互点：

1. **共享解析器：** `AnimationBootstrap.BuildFromKeys()` 调用 `KeysTomlParser.Parse()` 解析同一份 keys.toml
2. **AnimationResourceBuilder：** 将运动类 Token（Duration/Easing/Curve/Transition 等）发射到资源字典
3. **无主题联动：** `AnimationBootstrap` 不订阅 `ThemeManager.ThemeChanged` 事件
4. **无 MotionScale 传递：** `ThemeManager._motionScale` 不影响 `AnimationRunner`

详细文档请参阅 `Document/Av.Animation.md`。
