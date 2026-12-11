# 主题定制（明暗切换 / 换主色 / 改令牌 / 主题编辑器）

> 何时看这份：`AvDesignHost.SetThemeVariant()` 的明暗切换**不够用**的时候——要换主色、按业务改设计令牌、或做"主题编辑器"这类界面。
> 前提：默认主题**随包内置**，项目里不需要放任何 `.toml`；只有要定制时才需要下面这些。

---

## 一、按层级选做法（先用最低层级，别一上来就全量覆盖）

| 层级 | 目标 | 做法 |
|---|---|---|
| L0 | 明暗切换 | `AvDesignHost.SetThemeVariant(isDark)` |
| L0+ | 明暗切换 + 用户主题覆盖 | `AvDesignHost.UseUserTheme(path)` → 之后 `SetThemeVariant()` 自动带上覆盖（**推荐，见第二节**） |
| L1 | 换主色（保留整套令牌语义） | `ThemeBuilder.Build(new Options { KeysTomlPath = AvDesignHost.ThemeKeysPath, PrimaryBase = ThemeBuilder.FromHex("#1677FF") })` → `Apply` |
| L1+ | 换多个角色基准色 | 同上，另给 `SecondaryBase`/`NeutralBase`/`InfoBase`/`SuccessBase`/`WarningBase`/`ErrorBase` |
| L2 | 只微调某语义色的某一档 | `ThemeOverrides.PaletteSteps`（`角色名 → 档位 → #RRGGBB`） |
| L3 | 改具体某个资源键 | `ThemeOverrides.Overrides`（`键全名 → 来源表达式`） |

### 拿到底座路径

```csharp
using Av.Design;

string keysPath  = AvDesignHost.ThemeKeysPath;     // %TEMP%\Av.Design\<包版本>\keys.toml
string themesDir = AvDesignHost.ThemesDirectory;   // keys.toml 与 tokens/*.toml 所在目录
```

两个属性首次访问会触发主题物化（幂等，同版本只写一次）；`Configure()` 用的就是同一个源，所以**路径与运行时实际生效的主题必然一致**。要保留 `#include` 相对引用时，以 `ThemesDirectory` 为基准解析。

---

## 二、L0+：用户主题落地（`UseUserTheme`——最推荐的做法）

**要点**：如果你只要"换主色/微调几个令牌"且要支持明暗切换，这是**最简路径**——不需要自己调 `ThemeBuilder.Build`/`ThemeManager.Apply`/`AnimationBootstrap`，宿主全包了。

### 三步落地

**第 1 步**：在 `av-gallery` 主题编辑器里调好主题 → 点顶栏「保存 .user.toml」导出增量覆盖文件。

**第 2 步**：把 `*.user.toml` 放进项目的 `Themes/` 目录，csproj 加一行确保随构建输出：

```xml
<ItemGroup>
  <None Update="Themes\**\*.user.toml" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

**第 3 步**：`App.axaml.cs` 的 `OnFrameworkInitializationCompleted` 里，紧跟 `Configure()` 之后调 `UseUserTheme`：

```csharp
AvDesignHost.Configure();

// 应用用户主题覆盖（Themes/ 下的 *.user.toml）
var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
var userTheme = Directory.Exists(themeDir)
    ? Directory.EnumerateFiles(themeDir, "*.user.toml").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault()
    : null;
if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
```

写死文件名也可以：

```csharp
AvDesignHost.UseUserTheme(Path.Combine(AppContext.BaseDirectory, "Themes", "MyTheme.user.toml"));
```

### 宿主 API

| 成员 | 说明 |
|---|---|
| `UseUserTheme(string userThemePath, bool? isDark = null)` | 应用 `*.user.toml` 覆盖；宿主**记住**这份覆盖，之后 `SetThemeVariant()` 切明暗会自动带上它重建。`isDark` 不传 = 沿用当前变体，显式传值则同时切变体 |
| `ClearUserTheme(bool? isDark = null)` | 移除用户主题覆盖，回到包内置默认主题 |
| `UserThemePath` | `string?`，当前生效的用户主题文件绝对路径（未应用时为 `null`） |
| `HasUserTheme` | `bool`，当前是否已应用用户主题覆盖 |

### 明暗切换自动保留覆盖（这是重点）

`UseUserTheme` 后，切明暗照旧一行——用户覆盖会自动在新变体下重新套用：

```csharp
AvDesignHost.SetThemeVariant(isDark: true);   // 用户覆盖自动在暗色下重建
```

**不需要**自己 `Build`+`Apply`+重引导动画。L1 手工写法的全部代价（每次切明暗都得重做）`UseUserTheme` 已收进库里。

### `*.user.toml` 文件格式

**只写改动项**，三层可选：

```toml
[meta]
name = "我的主题"                # 主题名

[base]                          # L1 角色基准色（只换主色就这一行）
Primary = "#0FA968"

[palette]                       # L2 色阶逐档覆盖（可选）
"Primary.600" = "#0B8A55"

[override]                      # L3 任意令牌逐键覆盖（可选）
"Av.Brush.Select.Background" = { from = "palette:Neutral:100", alpha = 0.9 }
```

换主色用 `UseUserTheme` 就够了：只写 `[base] Primary`，整套主题跟着换。

### 坑（UseUserTheme）

- **`UseUserTheme` 必须在 `Configure()` 之后调用**（宿主此时已就绪）。
- **文件不存在或 TOML 格式非法会直接抛异常**，启动即暴露——这是刻意的，避免主题悄悄不生效。
- **`Themes/` 目录里多个 `*.user.toml` 时取文件名最小的那个**（按序号比较）。
- **不要把 `*.user.toml` 放进 `%TEMP%\Av.Design\<版本>`**（那是包内置主题缓存，换包版本会被重建，用户改动会丢）。
- **确认文件在输出目录**（`bin\Debug\net10.0\Themes\`，不是只在源码目录）——排查时用 `AvDesignHost.UserThemePath` 打印实际加载路径。

---

## 三、L1：换主色（手工写法，需要明暗切换时推荐改用 L0+ `UseUserTheme`）

```csharp
using Av.Theme.Runtime;   // ThemeBuilder, ThemeManager

var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name         = "AppTheme",
    IsDark       = isDark,
    KeysTomlPath = AvDesignHost.ThemeKeysPath,       // 以包内置主题为底座
    PrimaryBase  = ThemeBuilder.FromHex("#1677FF"),  // 只换主色基准
});

ThemeManager.Instance.Apply(result.Theme);
```

`ThemeBuilder.Options` 的可用字段（全部可选，除 keys 来源外都有库默认）：

| 字段 | 类型 | 说明 |
|---|---|---|
| `Name` | string | 主题名（导出 `[theme.name]` 用） |
| `IsDark` | bool | 暗色模式（影响调色板明度分布与部分规则） |
| `PrimaryBase` | `OklchColor` | 主色基准（只用其 C/H，明度被调色板分布覆盖） |
| `SecondaryBase` / `NeutralBase` / `InfoBase` / `SuccessBase` / `WarningBase` / `ErrorBase` | `OklchColor?` | 可选角色基准色；不提供时按默认（Secondary 从 Primary 偏移 Hue +40°，Info 蓝 210 / Success 绿 145 / Warning 琥珀 75 / Error 红 25） |
| `KeysToml` | string | keys.toml **原始文本**（二选一） |
| `KeysTomlPath` | string | keys.toml 文件路径（可含 `#include`）；提供则覆盖 `KeysToml` |
| `Overrides` | `ThemeOverrides` | 用户覆盖集（L1 基准色 / L2 档级 / L3 逐键），为 null 即不覆盖 |
| `Contrast` | `IContrastAdjuster` | 文本对比策略，默认 `DefaultContrastAdjuster` |
| `ProduceToml` | bool | 是否同时产出序列化 TOML 文本（`Result.Toml`） |
| `Logger` | `IThemeLogger` | 解析期日志 |

返回值 `ThemeBuilder.Result`：`Theme`（`ThemeDefinition`，交给 `Apply` 的那个）、`Toml`（可选文本）。

辅助：`ThemeBuilder.FromHex("#RRGGBB")` / `FromHex("#AARRGGBB")`（忽略 Alpha）→ `OklchColor`。

---

## 三、L2/L3：精细覆盖（主题编辑器与业务定制走这条）

```csharp
using Av.Theme.Runtime;
using Av.Theme.Tokens;

var overrides = new ThemeOverrides { Name = "AppTheme" };

// L2：把 Primary 的 500 档直接改写（引用 palette:Primary:500 的键会自动联动）
overrides.PaletteSteps["Primary"]["500"] = "#3F65F5";

// L3：单独改某个资源键（来源表达式语法与 tokens 一致）
overrides.Overrides["Av.Brush.Select.Background"] =
    new SourceEntry { From = "palette:Neutral:100", Alpha = 0.9 };

var result = ThemeBuilder.Build(new ThemeBuilder.Options
{
    Name = overrides.Name, IsDark = isDark,
    KeysTomlPath = AvDesignHost.ThemeKeysPath,
    Overrides = overrides,
});
ThemeManager.Instance.Apply(result.Theme);
```

`ThemeOverrides` 的形状：

| 成员 | 类型 | 说明 |
|---|---|---|
| `Name` | string | 主题名 |
| `BaseColors` | `Dictionary<string,string>` | L1 角色基准色覆盖（`Primary`/`Secondary`/`Neutral`/`Info`/`Success`/`Warning`/`Error` → `#RRGGBB`） |
| `PaletteSteps` | `Dictionary<string, Dictionary<string,string>>` | L2 档级覆盖：角色 → 档位(50..900) → `#RRGGBB` |
| `Overrides` | `Dictionary<string, SourceEntry>` | L3 逐键覆盖：资源键全名(`Av.*`) → 来源表达式 |
| `IsEmpty` | bool | 是否无改动 |
| `ClearAll()` | void | 清空全部覆盖（保留 Name） |

`SourceEntry`（L3 覆盖值的载体，与 `ThemeOverrides.Overrides` 配套）：

| 成员 | 类型 | 说明 |
|---|---|---|
| `From` | string | **来源表达式（不允许为空**，用户文件缺 `from` 会在解析期抛 `FormatException`）。语法与 `SemanticResource.Source` 完全一致：`palette:Primary:500` / `color:Av.Color.Primary.500` / `brush:Av.Brush.Primary.500` / `oklch:L:C:H` / `literal:值` |
| `Alpha` | `double?` | 可选透明度（0~1）；非 null 时用它**替换**结果色的 A 通道（`A = round(Alpha × 255)`，RGB 取来源色）；null 沿用来源自身 alpha；越界值在解析用户文件时被拒 |

**合成语义**：先按库默认 keys.toml 完整推导，再用覆盖集改写——未涉及的键保持推导值，所以覆盖是增量的，不必抄全量令牌。

### 编辑器性能：三段式 API

| 方法 | 什么时候用 |
|---|---|
| `ThemeBuilder.ParseGraph(Options)` → `TokenGraph` | 有文件 IO，**会话内缓存**，只在打开文件/手动重载时调 |
| `ThemeBuilder.Compose(Options, graph)` → `Result` | 纯内存（毫秒级），每次改覆盖集后直接调，可做到即时预览 |
| `ThemeBuilder.Build(Options)` | 等于 Parse + Compose 的兼容入口（`Compose(ParseGraph)`） |

---

## 四、持久化：`*.user.toml`（只存改动）

```csharp
using Av.Theme.Runtime;

ThemeUserFile.Save(path, overrides);      // 写 *.user.toml（幂等：Load(Save(x)) == x）
var loaded = ThemeUserFile.Load(path);    // 文件缺失抛 FileNotFoundException；格式非法抛 FormatException
var parsed = ThemeUserFile.Parse(tomlText, "clipboard");   // 从文本解析（粘贴导入/测试）
```

文件格式（schema）：

```toml
[meta]
name = "AppTheme"

[base]
Primary = "#3F65F5"            # L1 角色基准色覆盖
[palette]
"Primary.500" = "#3F65F5"      # L2 档级覆盖
[override]
"Av.Brush.Select.Background" = { from = "palette:Neutral:100", alpha = 0.9 }   # L3 逐键覆盖
```

**存哪**：`%LOCALAPPDATA%\<你的应用>\` 之类可写位置。**绝不要**写 `%TEMP%\Av.Design\<包版本>\`（那是包的物化缓存，换包版本会整体重建，用户改动会丢）。

**工作副本模式（推荐做法）**：把包内置主题整树从 `AvDesignHost.ThemesDirectory` 复制到 `%LOCALAPPDATA%\<你的应用>\theme-src`，之后所有解析/构建/编辑都在副本上做（这样可以直接用文件路径 `KeysTomlPath`，并保留 include 结构）。`av-gallery` 的 `Services/ThemeService.cs` 就是这套做法的范例。

---

## 五、两个必须遵守的时序（否则"改了没生效/闪回旧主题"）

**1. 先 `Apply` 主题字典，再设 `RequestedThemeVariant`。**

```csharp
ThemeManager.Instance.Apply(result.Theme);                                  // 先让字典是新值
Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
```

反过来时 Avalonia 触发 `DynamicResource` 重解析可能读到旧值，表现为**颜色闪回旧主题**。

**2. 自己重建主题后，动画要重新引导。** 时长/缓动也来自令牌：

```csharp
using Av.Animation;

if (Application.Current?.Resources is Avalonia.Controls.ResourceDictionary rd)
{
    if (!AnimationBootstrap.IsInitialized) AnimationBootstrap.InitializeFromKeys(keysPath, rd);
    else                                   AnimationBootstrap.ReinitializeFromKeys(keysPath, rd);
    AnimationBootstrap.InitializeFromResources(rd);
}
```

（`AvDesignHost.Configure()` 已做过一次、`SetThemeVariant` 内部也会同步；只有你自己 `Build`+`Apply` 时才需要手动重做。）

---

## 六、令牌体系速查

| 形态 | 例子 | 含义 |
|---|---|---|
| `Av.Color.<Semantic>.<Step>` | `Av.Color.Primary.500` | 语义色某一档（50~900） |
| `Av.Brush.<Semantic>.<Step>` | `Av.Brush.Primary.500` | 画刷 |
| `Av.Brush.<组件>.<语义>` | `Av.Brush.Empty.Icon` | 组件专用色 |
| `Av.Double.<组件>.<语义>` | `Av.Double.ButtonIconGap.MD`、`Av.Double.NavMenu.Width` | 尺寸/间距数值 |
| `Av.FontFamily.<语义>` / `Av.FontSize.*` | `Av.FontFamily.Base` | 字体 |
| `Av.Transition.<名称>` | `Av.Transition.Button.Press` | 过渡声明（`Kind:Duration:Easing`） |

组件模板一律用 `DynamicResource` 引用 → 换主题即时生效、不必重建控件。自定义控件想跟随主题，也照这套命名（`Av.Brush.<你的组件>.<语义>`）并在 keys.toml 的 include 链里补上你的令牌文件。

### 禁用态契约（自定义主题时别踩）

禁用外观只由**实色画刷**表达，模板层（以及外层容器）**不得**再设置 `Opacity`：

- 统一取值口径在 `Av.Theme/Semantic/Rules/DisabledTone.cs`：前景 `Neutral:600`（暗色 `Neutral:200`）、填充 `Neutral:100`（暗 `Neutral:700`）、边框 `Neutral:300`（暗 `Neutral:400`）——全部不带 alpha。
- 目标：禁用文字对其禁用底色的对比度 **≈3.5:1**（正常文字 ≈10:1），既一眼看出"不可用"、又能读清内容。
- 反面教材：早期是"浅色阶 + alpha 0.6，再叠控件 `Opacity 0.45`（FormItem 再 ×0.6）"，三层相乘后浅色主题只剩 **1.2:1**，肉眼无法分辨——这也是 0.5.1 修的问题。
- 自定义主题覆盖 `Av.Brush.<组件>.*Disabled` 时请保持"实色、不透明"，别再用低 alpha 表达禁用。

有用的运行时开关：

| 成员 | 用途 |
|---|---|
| `ThemeManager.Instance.MotionScale` | 动效缩放（0 = 禁用动画，1 = 正常），供低配/无障碍降级 |
| `ThemeManager.Instance.SetMotionScale(scale)` | 设置；**下次 Apply 生效**，要立即生效就再 `Apply(ThemeManager.Instance.Current)` |
| `ThemeManager.Instance.Current` | 当前 `ThemeDefinition`（可能为 null） |
| `ThemeManager.Instance.ThemeChanged` | 主题变更事件（`Apply` 后触发） |

---

## 七、做主题编辑器的思路

1. 启动 `AvDesignHost.Configure()`，用 `AvDesignHost.ThemeKeysPath` / `ThemesDirectory` 准备**工作副本**；
2. `ThemeBuilder.ParseGraph` 解析出 `TokenGraph`（`Groups`、`ResourceKeys`、`LiteralValues`），供 UI 列出可编辑项；
3. 用户改动只写进 `ThemeOverrides`（L1 `BaseColors` / L2 `PaletteSteps` / L3 `Overrides`）；
4. 每次改动 `ThemeBuilder.Compose` + `ThemeManager.Apply` 即时预览；
5. 需要保留时 `ThemeUserFile.Save` 到 `%LOCALAPPDATA%`，下次启动 `Load` 回来再构建。

可运行实现见 `av-gallery` 模板的 `Views/ThemeEditor/` 与 `Views/ThemeDemo/`。

---

## 八、坑

1. **写文件位置**：`%TEMP%\Av.Design\<版本>` 是包的物化目录，换版本重建 → 用户主题一定丢。用 `%LOCALAPPDATA%`。
2. **`Apply` 与 `RequestedThemeVariant` 的顺序**：见第五节，顺序错的症状是"颜色闪回旧主题"。
3. **令牌类型不匹配会抛 `InvalidCastException` 并中断整个主题 Apply**：`DynamicResource` 不做类型转换——例如把 `Av.Thickness.*` 令牌绑到 `double` 属性（`Width`/`Height`）就会炸。自定义令牌时先确认目标属性的类型（`Av.Double.*` ↔ double，`Av.Thickness.*` ↔ Thickness）。
4. **换主题后忘了重引导动画**：颜色变了、动效还是旧时长/缓动。
5. **`OklchColor` 的 L 会被调色板分布覆盖**：`PrimaryBase` 只取 C/H，想控制具体档位用 L2 `PaletteSteps`。
6. **`ThemeUserFile.Load` 的异常语义**：文件缺失 → `FileNotFoundException`；格式/值非法 → `FormatException`，要自行兜底（回退默认主题）。

---

## 来源

`Av.Design/documentation/guides/theme-customization.md`、`Av.Design/documentation/api/Av.Theme.md`（`ThemeBuilder`/`Options`/`Result`/`ThemeManager`/`ThemeOverrides`/`ThemeUserFile`/`KeysTomlParser`/`TokenGraph`/`PaletteGenerator`/`IconKeyConverter`）、`Gallery/README.md`、`Gallery/Services/ThemeService.cs`、`Av.Design/documentation/api/Av.Animation.md`（`AnimationBootstrap`）。
