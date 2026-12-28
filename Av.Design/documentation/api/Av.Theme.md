# Av.Theme

## `Av.Theme.Coloring.OklchColor`

> 结构

OKLCH 颜色结构（感知均匀）：L=明度[0,1]、C=色度(>=0)、H=色相(0-360)。 提供与 sRGB (Avalonia Color) 的互转辅助方法。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `L` | `double` | get | 明度 Lightness，范围 [0,1]。 |
| `C` | `double` | get | 色度 Chroma，非负。 |
| `H` | `double` | get | 色相 Hue，单位度，规范化到 [0,360)。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ToRgb()` | `Color` | 转换为 Avalonia Color (sRGB)。 |
| `FromRgb(byte r, byte g, byte b)` | `OklchColor` | 由 8bit RGB 构造 OKLCH。 |
| `FromRgb(Color color)` | `OklchColor` | 由 Avalonia Color 构造 OKLCH。 |
| `Equals(OklchColor other)` | `bool` | 判断指定对象是否为与之分量相等的 OklchColor。 |


## `Av.Theme.Contrast.DefaultContrastAdjuster`

> 类

Phase 6 默认文本对比策略实现。 策略说明： 1. 以 Neutral 调色板中 (Light=50 / Dark=700) 的 L 作为代表背景亮度 backgroundL。 2. 若 backgroundL > 0.55 视为“浅底”→ 采用深色文字基准 (Primary≈0.18 / Secondary≈0.32)。 否则视为“深底”→ 采用浅色文字基准 (Primary≈0.87 / Secondary≈0.74)。 3. Inverse 取与 Primary 相反的明度端；Disabled 在 Secondary 基础上附加 alpha=0.7 衰减（仍保持 ≥3:1 可读）。 4. Chroma 固定 0.02（近中性灰，保证可读），Hue 复用主题 PrimaryHue 保持协调。 5. 结果以 source 表达式 oklch:L:C:H + Alpha 输出，由 ThemeManager 解析生成颜色 / Brush。

| 方法 | 返回 | 说明 |
|---|---|---|
| `MapTextBrush(ThemeDefinition theme, string fullKey, string state)` | `SemanticResource` | 根据状态 (Primary / Secondary / Inverse / Disabled) 生成对应 OKLCH 语义资源映射。 |


## `Av.Theme.Contrast.IContrastAdjuster`

> 接口

Phase 6: Provide mapping logic for Text.* semantic brushes based on background / theme mode. 文本对比策略接口：负责根据主题与状态生成 Av.Brush.Text.* 的语义颜色映射。

| 方法 | 返回 | 说明 |
|---|---|---|
| `MapTextBrush(ThemeDefinition theme, string fullKey, string state)` | `SemanticResource` | 生成指定文本状态的语义资源（OKLCH 或引用表达式）。 |


## `Av.Theme.Icons.IconKeyConverter`

> 类

数据图标键 → 主题几何资源 的转换器（统一图标语言的"数据表达"通道）。 

 约定：数据层只存图标名（如 "lock"、"check"），本转换器映射到主题键 

`Av.Geometry.Icon.{首字母大写图标名}`

（keys.toml tokens/icons.toml 注册、ThemeManager 物化为 Geometry， 组件/主题/页面资源均可提供兜底并整体覆盖）。 由此用户内容与字体完全解耦：emoji/iconfont 等字形方案在字体缺失环境下会裂，几何方案不受字体影响。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Instance` | `IconKeyConverter` | get | 无状态单例，供 XAML `{x:Static icons:IconKeyConverter.Instance}` 直接复用（无需在资源里声明实例）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Convert(object value, Type targetType, object parameter, CultureInfo culture)` | `object` | 图标名 → 主题几何：value 取字符串图标名（如 `"lock"`），返回资源字典中 `Av.Geometry.Icon.{首字母大写图标名}`（`"lock"` → `Av.Geometry.Icon.Lock`）对应的 Geometry 对象， 无 `Geometry` 的宿主要用 `Path.Data` 之类的目标属性承接。 以下情况一律返回 null（不抛异常）：value 不是 string 或为空串、`Application.Current` 为 null、资源键不存在。 targetType / parameter / culture 均被忽略。 |
| `ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)` | `object` | 反向转换不支持：几何资源是共享的注册表对象，"几何 → 图标名"无法唯一还原，因此始终抛 System.NotSupportedException。 需要双向绑定图标名的场景请直接绑定字符串本身。 |


## `Av.Theme.Palettes.PaletteConfig`

> 类

调色板生成配置（可选扩展点）。 可自定义 Light / Dark 模式下的 10 阶明度分布（对应 50..900）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `LightDistribution` | `double[]` | get; set | Light 模式自定义 L 分布（长度必须=10，对应 50..900)。为 null 则使用默认数组。 |
| `DarkDistribution` | `double[]` | get; set | Dark 模式自定义 L 分布（长度必须=10）。为 null 则使用默认数组。 |


## `Av.Theme.Palettes.PaletteGenerator`

> 类 · 静态类

生成 10 阶（50..900）OKLCH 调色板，支持 Light / Dark 两套固定明度分布。 Chroma 按中心偏置增强，中段更鲜明，两端降低饱和度以提升层次。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Generate(OklchColor baseColor, bool isDark, PaletteConfig config)` | `Dictionary<string, OklchColor>` | 生成调色板：返回 变体(50..900) -> OklchColor。 |


## `Av.Theme.Runtime.IThemeLogger`

> 接口

主题日志接口。用于向宿主输出调试 / 信息 / 警告 / 错误日志。 可由应用侧实现接入任意日志框架（Serilog / NLog / ILogger 等）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Debug(string message)` | `void` | 调试级别日志（高频细节）。 |
| `Info(string message)` | `void` | 普通信息日志。 |
| `Warn(string message)` | `void` | 警告日志（非致命问题，如资源未解析）。 |
| `Error(string message)` | `void` | 错误日志（会影响功能的异常）。 |


## `Av.Theme.Runtime.SemanticImpact`

> 类 · 静态类

语义影响面反查（可解释性基础设施，G4.3 编辑器的「改动影响面」数据源）。 规则链是唯一推导源，本工具只读 ThemeDefinition.Semantic 的 Source 表达式，零额外映射表。

| 方法 | 返回 | 说明 |
|---|---|---|
| `FindByPalette(ThemeDefinition theme, string palette, string step)` | `IReadOnlyList<string>` | 反查引用指定调色板色阶的所有语义键。 覆盖三种引用形态：palette:Role:step 直接引用 / color:Av.Color.Role.step / brush:Av.Brush.Role.step 间接引用。 |
| `FindUsers(ThemeDefinition theme, string sourceFragment)` | `IReadOnlyList<string>` | 反查 Source 包含指定片段的所有语义键（宽松匹配，供搜索/过滤）。 |
| `DescribeSource(string source)` | `string` | 把来源表达式转可读描述（UI 徽标/说明文案用）。 |


## `Av.Theme.Runtime.SemanticResource`

> 类

语义资源映射条目：记录目标 Key 与其来源表达式 Source（以及可选 Alpha）。 Source 语法示例：palette:Primary:500 / color:Av.Color.Primary.500 / brush:Av.Brush.Primary.500 / oklch:L:C:H / literal:value。 Alpha 若存在在最终发射阶段覆盖 A 通道。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Key` | `string` | get | 目标资源键（Av.Color.* / Av.Brush.* / Av.FontSize.* 等）。 |
| `Source` | `string` | get | 来源表达式（解析逻辑由 ThemeManager 负责）。 |
| `Alpha` | `double?` | get | 可选透明度（0~1）。 |


## `Av.Theme.Runtime.SourceEntry`

> 结构

覆盖来源条目：语义资源键的覆盖值（D6——与 SemanticResource.Source 同一语法）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `From` | `string` | get; set | 来源表达式，语法与 SemanticResource.Source 完全一致： `palette:Primary:500` / `color:Av.Color.Primary.500` / `brush:Av.Brush.Primary.500` / `oklch:L:C:H` / `literal:值`。 不允许为空（用户文件缺 `from` 会在解析期抛 FormatException）。 |
| `Alpha` | `double?` | get; set | 可选透明度（0~1）；非 null 时在发射阶段用它**替换**结果色的 A 通道（`A = round(Alpha × 255)`，RGB 取来源色），null 表示沿用来源自身的 alpha。 越界值（<0 或 >1）在解析用户文件时被拒。 |


## `Av.Theme.Runtime.ThemeBuilder`

> 类 · 静态类

Build a ThemeDefinition from keys.toml + base colors (Phase 1-7 pipeline helper). Now supports multiple semantic palettes: Primary / Secondary / Neutral / Info / Success / Warning / Error. 主题构建器：根据 keys.toml 与基准 OKLCH 颜色生成完整 ThemeDefinition（含调色板与语义映射）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Build(Options opt)` | `Result` | 执行主题构建主流程：解析 tokens → 生成/补全调色板 → 语义映射 → 生成 ThemeDefinition（可选序列化）。 兼容入口：内部 = Compose(ParseGraph)。新增 Overrides 覆盖集后此入口行为对旧调用点零变化。 |
| `ParseGraph(Options opt)` | `TokenGraph` | 三段拆分第 1 段（Parse）：预处理 include + 解析 keys.toml → TokenGraph。 含文件 IO，编辑器会话应缓存其结果，仅在打开文件/手动重载时调用。 |
| `Compose(Options opt, TokenGraph graph)` | `Result` | 三段拆分第 2+3 段（Palette + Map）：由已解析 TokenGraph 合成最终 ThemeDefinition。 纯内存运算（毫秒级），编辑器每次改动直接调用即可做到即时生效。 Overrides（L1 角色基准色 + L3 逐键覆盖）在此段生效。 |
| `FromHex(string hex)` | `OklchColor` | Parse #RRGGBB or #AARRGGBB string into OklchColor (alpha ignored). 解析十六进制颜色（忽略 Alpha）并转换为 OKLCH。 |


## `Av.Theme.Runtime.ThemeBuilder.Options`

> 类

构建选项。用于指定主题名字 / 暗色模式 / 基础色 / keys.toml 文本 / 对比策略等。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Name` | `string` | get; set | 主题名称（输出到 theme.toml 的 [theme.name]）。 |
| `IsDark` | `bool` | get; set | 是否为暗色模式（影响调色板 L 分布与部分规则）。 |
| `PrimaryBase` | `OklchColor` | get; set | 主色基准（只主要使用其 C/H 值；L 被调色板分布覆盖）。 |
| `SecondaryBase` | `OklchColor?` | get; set | 可选次级色基准；未提供时自动从 Primary 偏移 Hue +40°。 |
| `NeutralBase` | `OklchColor?` | get; set | 可选中性色基准；未提供时按明暗模式给出默认 L / 低 Chroma。 |
| `InfoBase` | `OklchColor?` | get; set | 信息色基准（默认蓝 Hue=210）。 |
| `SuccessBase` | `OklchColor?` | get; set | 成功色基准（默认绿 Hue=145）。 |
| `WarningBase` | `OklchColor?` | get; set | 警告色基准（默认琥珀 Hue=75）。 |
| `ErrorBase` | `OklchColor?` | get; set | 错误色基准（默认红 Hue=25）。 |
| `KeysToml` | `string` | get; set | keys.toml 原始内容（必须）。 |
| `KeysTomlPath` | `string` | get; set | 可选文件路径，指向一个可能包含 #include 指令的 keys.toml 根文件。如果提供，将覆盖 KeysToml。 |
| `Contrast` | `IContrastAdjuster` | get; set | 文本对比策略，可自定义；默认 DefaultContrastAdjuster。 |
| `ProduceToml` | `bool` | get; set | 是否同时生成序列化后的 TOML 字符串。 |
| `Overrides` | `ThemeOverrides` | get; set | 用户覆盖集（D1/D2）。为 null 表示不覆盖（行为与旧版完全一致）。 |
| `Logger` | `IThemeLogger` | get; set | 可选记录器，在预处理/解析期间使用。 |


## `Av.Theme.Runtime.ThemeBuilder.Result`

> 类

构建结果：包含 ThemeDefinition 以及可选的 TOML 文本。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Theme` | `ThemeDefinition` | get | 构建出的主题对象。 |
| `Toml` | `string` | get | 若 ProduceToml=true，包含序列化 TOML；否则为 null。 |


## `Av.Theme.Runtime.ThemeDefinition`

> 类

主题定义（内存模型）：包含调色板集合与语义资源映射。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Name` | `string` | get | 主题名称。 |
| `IsDark` | `bool` | get | 是否暗色模式。 |
| `PrimaryBase` | `OklchColor` | get | 主色基准（仅作记录，调色板生成时已展开）。 |
| `Palettes` | `Dictionary<string, Dictionary<string, OklchColor>>` | get | 调色板字典：PaletteName -> (Step -> OklchColor)。 |
| `Semantic` | `Dictionary<string, SemanticResource>` | get | 语义资源映射：Key -> SemanticResource（延迟解析到实际 Color/Brush）。 |


## `Av.Theme.Runtime.ThemeKeyAuditor`

> 类 · 静态类

主题键完整性审计：扫描仓库内组件 axaml 引用的 Av.* 资源键，与主题语义映射比对， 报告"模板引用了但主题未生成"的缺失键，以及映射 Source 不可解析的条目， 把静默失败（DynamicResource 找不到键不报错）变成启动可见的输出。 由 ThemeService 在 Debug 构建下自动调用，也可作为独立工具使用。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Audit(ThemeDefinition theme, string repoRoot)` | `Report` | 审计指定仓库根目录下的全部 axaml 资源引用。 |
| `Print(Report report)` | `void` | 把审计结果输出到控制台（Debug 模式）。 |


## `Av.Theme.Runtime.ThemeKeyAuditor.Report`

> 类

审计报告：一次 ThemeKeyAuditor.Audit(Av.Theme.Runtime.ThemeDefinition,System.String) 的统计与问题清单（构造函数不填充任何内容，由审计过程写入）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `ScannedFiles` | `int` | get; set | 本次实际扫描的 .axaml 文件数（bin / obj / .git / .vs / .qwen 目录被跳过，不计入）。 |
| `ReferencedKeys` | `List<string>` | get | 扫描到的全部引用键：去重（忽略大小写，按名排序）后的 `Av.*` 资源键，已剥离 XML 注释、已排除 `Av.Converter.*`（那是代码注册的转换器资源，不是主题令牌）。 |
| `MissingKeys` | `List<string>` | get | "模板引用了、但当前主题没有这个键"的键（模板 ↔ 主题 之间缺映射）。 这类键在运行时 DynamicResource 解析失败且**不报错**，表现为透明/回退到默认色，因此需要审计显式暴露。 |
| `UnresolvableSources` | `List<string>` | get | 与 ThemeKeyAuditor.Report.MissingKeys 相反的一侧：键存在映射，但映射的 Source 表达式无效—— `palette:Role:Step` 指向不存在的角色或档位、`color:`/`brush:` 指向不存在的语义键。 每条格式为 `"目标键 -> 来源表达式"`。即：前者"键缺映射"，这里"映射的取值来源坏了"。 |
| `HasIssues` | `bool` | get | 是否存在任意问题（ThemeKeyAuditor.Report.MissingKeys 或 ThemeKeyAuditor.Report.UnresolvableSources 非空）；ThemeKeyAuditor.Print(Av.Theme.Runtime.ThemeKeyAuditor.Report) 据此决定输出"发现问题"还是"通过"。 |


## `Av.Theme.Runtime.ThemeManager`

> 类

ThemeManager simplified for new key prefixes (Av.Double.*, Av.Thickness.*). 主题管理器：负责把 ThemeDefinition 中的调色板、语义映射、字面料等资源转换成 Avalonia 运行时 ResourceDictionary。 支持的语义前缀示例：Av.Color.*, Av.Brush.*, Av.FontSize.*, Av.Double.*, Av.Thickness.*, Av.Corner.*, Av.Duration.* 等。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Instance` | `ThemeManager` | get | 单例实例。// Singleton instance |
| `Current` | `ThemeDefinition` | get | 当前主题（可能为 null 表示未加载）。 |
| `MotionScale` | `double` | get | 当前动效缩放（0=禁用动画，1=正常）。组件据此判断 ReducedMotion 降级。 Current motion scale (0 disables animations, 1 normal). Components use it for ReducedMotion fallback. |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ThemeChanged` | `EventHandler<ThemeDefinition>` | 主题变更事件：当调用 Apply() 后（包括清空）触发。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `SetLogger(IThemeLogger logger)` | `void` | 设置日志实现。 |
| `SetMotionScale(double scale)` | `void` | 设置动效缩放 (0=禁用动画, 1=正常)。在下次 Apply 时生效；如需立即刷新，可手动重新调用 Apply(Current)。 Set motion / animation scale (0 disables, 1 normal). Re-apply current theme to make it effective immediately. |
| `Apply(ThemeDefinition theme)` | `void` | 应用主题（可为 null 表示清空）。重复调用同一个实例时，如果仅仅是动效缩放变化也会重新发射；因此不直接 return。 Apply a theme. If theme is null clears existing tagged dictionary. Re-applying same reference is idempotent except motion scale refresh. |


## `Av.Theme.Runtime.ThemeOverrides`

> 类

用户主题覆盖集（增量模型，D1/D2 + G4.3 L2 档级通道）。 只记录「用户改了什么」：L1 角色基准色覆盖 + L2 色阶逐档覆盖 + L3 逐键覆盖（键 → 来源表达式）。 合成语义：先按库默认 keys.toml 完整推导，再以本覆盖集改写（未涉及的键保持推导值）。 该对象同时充当编辑器会话的可变状态：UI 改动只写本集合，重算由 ThemeBuilder.Compose 完成。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Name` | `string` | get; set | 主题名（导出为 [meta].name，进 ThemeDefinition.Name）。 |
| `BaseColors` | `Dictionary<string, string>` | get | L1 角色基准色覆盖：角色名（Primary/Secondary/Neutral/Info/Success/Warning/Error）→ #RRGGBB。 |
| `PaletteSteps` | `Dictionary<string, Dictionary<string, string>>` | get | L2 色阶逐档覆盖：角色名 → 档位（50..900）→ #RRGGBB。 直接改写该档颜色（色板微调器落点），引用 palette:Role:Step 的键随档位变化自动联动。 |
| `Overrides` | `Dictionary<string, SourceEntry>` | get | L3 逐键覆盖：资源键全名（Av.*）→ 来源表达式。 |
| `IsEmpty` | `bool` | get | 是否无任何改动（导出时可为空文件提示用户）。 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ClearAll()` | `void` | 清空全部覆盖（保留 Name）。 |


## `Av.Theme.Runtime.ThemeUserFile`

> 类 · 静态类

用户主题覆盖文件（*.user.toml）的加载/保存（D2 + G4.3，schema 见需求文档 §4.2 / v0.2 档级通道）。 格式： [meta] name = "主题名" [base] Primary = "#3F65F5" # L1 角色基准色覆盖（可选） [palette] "Primary.500" = "#3F65F5" # L2 色阶逐档覆盖（可选） [override] "Av.Brush.Select.Background" = { from = "palette:Neutral:100", alpha = 0.9 } 只存改动；from 语法与 SemanticResource.Source 一致（D6，四处同一语言）。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Load(string path)` | `ThemeOverrides` | 从 *.user.toml 解析覆盖集。文件缺失抛 FileNotFoundException；格式/值非法抛 FormatException。 |
| `Parse(string toml, string sourceName)` | `ThemeOverrides` | 从 TOML 文本解析覆盖集（内存态，供测试/粘贴导入）。 |
| `Save(string path, ThemeOverrides overrides)` | `void` | 序列化并写入 *.user.toml（幂等：Load(Save(x)) == x）。 |
| `Serialize(ThemeOverrides overrides)` | `string` | 序列化为 TOML 文本。 |


## `Av.Theme.Semantic.SemanticMapper`

> 类 · 静态类

Semantic resource mapping entry point using a composable rule pipeline. 语义资源映射入口：通过一组可组合的规则（按顺序）将 Av.* 资源键映射到具体的语义来源表达式。 规则顺序很关键：越具体的规则应放在前面，最后由全局回退规则保证不会出现未解析键。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Map(ThemeDefinition theme, TokenGraph graph, IContrastAdjuster contrast)` | `Dictionary<string, SemanticResource>` | 构建所有资源键的语义映射。 |


## `Av.Theme.Serialization.ThemeTomlSerializer`

> 类 · 静态类

Phase 5: Serialize/Deserialize ThemeDefinition to/from TOML (*.theme.toml). 主题序列化工具：负责 ThemeDefinition 与 TOML 文本 (*.theme.toml) 之间的互相转换。 格式结构： [theme] 基础信息 name / dark / primary(l,c,h) [palette.*] 各调色板下 50..900 的 OKLCH 值 (l,c,h) [semantic] 语义键 -> { from = sourceExpression, alpha = optional }

| 方法 | 返回 | 说明 |
|---|---|---|
| `Serialize(ThemeDefinition theme)` | `string` | 将 ThemeDefinition 序列化为 TOML 字符串。 |
| `Deserialize(string toml)` | `ThemeDefinition` | 从 TOML 字符串反序列化为 ThemeDefinition。 |
| `SerializeToFile(ThemeDefinition theme, string path)` | `void` | 序列化并写入文件。 |
| `DeserializeFile(string path)` | `ThemeDefinition` | 从文件读取并反序列化。 |


## `Av.Theme.Tokens.FileTokenSource`

> 类

从磁盘文件加载 keys.toml 内容的实现。

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetContent()` | `string` | 读取构造时传入路径的 keys.toml 全文（按 UTF-8 读取、自动识别 BOM）。 每次调用都重新读盘、不做缓存，因此外部改文件后再调用即可拿到新内容； 文件缺失或不可读时直接抛 System.IO.File.ReadAllText(System.String) 的异常（FileNotFoundException / IOException 等），本类不兜底。 |


## `Av.Theme.Tokens.ITokenSource`

> 接口

Abstraction for providing keys.toml content (file, embedded resource, string etc.). keys.toml 内容提供抽象：可来自文件、内嵌资源、内存字符串等。

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetContent()` | `string` | 获取 keys.toml 原始文本内容。 |


## `Av.Theme.Tokens.KeysTomlParser`

> 类 · 静态类

keys.toml 解析器：将 keys.toml 文本解析为 TokenGraph，并派生颜色/画刷及字面量令牌资源键。

| 方法 | 返回 | 说明 |
|---|---|---|
| `Parse(string tomlContent, string sourceName, IThemeLogger logger)` | `TokenGraph` | 把 keys.toml 文本解析为 TokenGraph（词法图表）：读取 `[meta].version`，逐条解析 `[[tokens]]` 分组， 并按 variants/modes/states 规则派生全部 `Av.{Color\|Brush}.{组名}[.{变体\|模式}][.{状态...}]` 资源键（非颜色类 Kind 的 values= 进入 literal 值字典）。 |


## `Av.Theme.Tokens.MotionTokens`

> 类 · 静态类

运动类令牌（Duration / Easing）的统一物化助手。 主题字典与动画资源发射器必须产出**同类型**的值：Duration → TimeSpan、Easing → Easing 对象， 否则 XAML 中强类型属性的 DynamicResource 绑定会因拿到字符串而抛 InvalidCastException。

| 方法 | 返回 | 说明 |
|---|---|---|
| `MaterializeEasing(string raw)` | `object` | 把主题缓动名解析为 Avalonia Easing 对象。先试 Avalonia.Animation.Easings.Easing.Parse(System.String)， 失败再按主题系统常用名映射（CubicOut → CubicEaseOut 等），最后回退 CubicEaseInOut。 |


## `Av.Theme.Tokens.TokenGraph`

> 类

解析后的 tokens 语法图：包含所有组、生成的资源键集合以及 literal 值字典。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Version` | `int` | get | 文件 meta.version。 |
| `Groups` | `IReadOnlyList<TokenGroup>` | get | 所有 TokenGroup 列表。 |
| `ResourceKeys` | `HashSet<string>` | get | 生成的 Av.* 资源键集合（不含 literal-only 键）。 |
| `LiteralValues` | `Dictionary<string, string>` | get | literal 键值字典（Av.Double.* / Av.FontSize.* 等）。key -> 原始值字符串。 |


## `Av.Theme.Tokens.TokenGroup`

> 类

Phase 3: In-memory token declaration models parsed from keys.toml. 代表 keys.toml 中一个 [[tokens]] 分组的声明信息（语义分组）。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Name` | `string` | get | 组名称（如 Primary / Neutral / Text）。 |
| `Variants` | `string[]` | get | 色阶或变体集合（50..900 等）。为空表示不按色阶派生。 |
| `Modes` | `string[]` | get | 模式集合（如 Surface 的 Base / Container / Raised）。 |
| `States` | `string[]` | get | 状态集合（如 Text 的 Primary / Secondary / Disabled）。支持点分层级。 |
| `Scoped` | `bool` | get | 是否为组件作用域（scoped=true），只影响语义层级组织。 |
| `Role` | `string` | get | 角色（accent / neutral / info / success / warning / error 等，用于派生 Hue）。 |
| `Kind` | `string` | get | 非颜色类 Kind：font / size / thickness / radius / double 等。 |
| `Values` | `IReadOnlyDictionary<string, string>` | get | 当 Kind 存在并提供 values= 语法时，记录键值对（literal 原始内容）。 |
| `HasExplicitValues` | `bool` | get | 是否包含显式非颜色 literal 值集合。 |


