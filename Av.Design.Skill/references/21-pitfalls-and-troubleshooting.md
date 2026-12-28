# 坑与排错（用 Av.Design 写业务代码时踩什么、报错怎么处置）

> 何时看这份：编译/启动就报错、界面不对、组件"点了没反应"、换主题没生效、还原或发布失败——先按症状在下表定位到具体条目。
> 涉及组件：全部（重点 `AvButton`、`Select`、`Form`/`FormItem`、`DataGrid`/`Tree`、各服务类、主题系统、包与模板）。

## 一、按症状定位

| 症状 | 去哪条 |
|---|---|
| 启动抛 `XamlLoadException: No precompiled XAML found for avares://...` | A1 |
| 组件没样式 / 没配色 / 主题不生效 | A2、C4 |
| 编译报 `Unable to resolve type/name`，`<av:类型名>` 找不到 | B1、B2 |
| XAML 里引枚举/事件参数类型报错 | B3 |
| 自定义样式选择器写了但不生效 | B4 |
| 启动直接崩，异常是 `InvalidCastException` | C4 |
| 换主题后颜色闪回旧主题、动效还是旧的 | C1、C2 |
| 自定义主题改了没反应、换版本后丢了 | C3 |
| 按钮点了没反应（加载中 / 触摸屏 / 键盘） | D1 |
| 表格勾选事件不触发、全量刷新时逐行事件缺失 | D4 |
| `DialogService` / `ToastService` / `DrawerService` / `NotificationService` 一调用就抛异常 | D6 |
| `dotnet restore` / `dotnet new install` 失败 | E1、E2 |

## 二、A. 启动 / 构建期

### A1 启动抛 `XamlLoadException: No precompiled XAML found for avares://Av.X/Themes/Generic.axaml`
- **症状**：程序一启动就抛该异常，指向某个 `avares://Av.<组件>/Themes/Generic.axaml`。
- **根因**：多数情况不是 XAML 写错，而是本地 NuGet 缓存里留了**同版本号的旧包**，新组件的 dll 没进输出目录。
- **处置**：`dotnet restore --force`，再重新构建；必要时删除本项目 `obj/` 目录。
- 来源：`Av.Design/README.md` 第四节（常见问题）。

### A2 别照抄组件库仓库里的 `Design/` 工作台初始化方式
- **症状**：按仓库示例手写一串 `<StyleInclude Source="avares://Av.X/Themes/Generic.axaml"/>` 后，组件没有主题配色、动画也不对。
- **根因**：`Design/` 是组件库**作者的工作台**（其 `App.axaml` 里逐条列了 35 条 `avares://Av.X/Themes/Generic.axaml`），走的是内部初始化路径；样式合并、内置主题应用、动画引导三件事在单包形态下都由 `AvDesignHost.Configure()` 收口。
- **处置**：消费方只写一行 `AvDesignHost.Configure();`（`using Av.Design;`），**不写** `<StyleInclude>`，项目里也**不放** `.toml`。
- 来源：`Av.Design/README.md` 第四节；`documentation/index.md` 约定 1；`Gallery/App.axaml`（反面示例）。

### A3 `Configure()` 的位置与幂等
- **症状**：偶发"主题没应用 / 组件样式缺失"，或测试里每用例新建 `Application` 后组件样式消失。
- **根因**：`Configure()` 必须早于窗口创建，且幂等保护是**绑定具体 `Application` 实例**的。
- **处置**：在 `App.axaml.cs` 的 `OnFrameworkInitializationCompleted` 内、**窗口创建之前**、**`base(...)` 之前**调用一次；换新 `Application`（如每个用例新建 App 的测试）需要重新引导。
- 来源：`api/Av.Design.md`；`Av.Design.Templates/content/av-app/App.axaml.cs` 注释。

### A4 目标框架：只能是 `net10.0`
- **症状**：装包报"不支持的目标框架"，或还原/编译期目标框架报错。
- **根因**：`Av.Design` 只提供 `net10.0` 一个 TFM（`Av.Design.csproj` 的 `TargetFramework`），且依赖 **Avalonia 12.0.5**。
- **处置**：消费方项目同样用 `net10.0`，并保持在 Avalonia 12 系（显式引 Avalonia 11.x 会触发包降级冲突 NU1605）。
- 来源：`Av.Design/README.md` 第四节 Q1；`Av.Design/Av.Design.csproj`。

### A5 `RequestedThemeVariant` 别用 `Default`
- **症状**：系统处于深色时，Av 组件还是浅色，而 FluentTheme 控件已转深色——壳层与组件观感不一致。
- **根因**：`AvDesignHost.Configure()` 按 `RequestedThemeVariant` 判定初始明暗；`Default`（跟随系统）会让 Av 主题恒为浅色。
- **处置**：在 `App.axaml` 上显式写 `RequestedThemeVariant="Light"` 或 `"Dark"`（模板与 Gallery 都是这么写的），运行时再用 `AvDesignHost.SetThemeVariant(isDark)` 切换。
- 来源：`Gallery/App.axaml` 顶部注释；`Gallery/README.md`；`Av.Design.Templates/content/av-app/App.axaml`。

## 三、B. XAML 写错

### B1 元素名 ≠ 项目名（最高频）
- **症状**：编译报找不到类型 / `Unable to resolve type`。
- **根因**：`<av:...>` 里要写的是**类型名**，而包/项目名是另一回事。没有 `Av` 前缀的元素：`Select`、`SelectItem`、`Form`、`FormItem`、`DataGrid`、`Tree`、`TreeNode`、`Column`、`SelectionColumn`、`BaseColumn`。
- **处置**：写 `<av:Select/>`、`<av:Form/>`、`<av:FormItem/>`、`<av:DataGrid/>`、`<av:Tree/>`、`<av:Column/>`、`<av:SelectionColumn/>`。**注意**：包根 `README.md` 第三节示例里的 `<av:AvSelect ItemsSource="..."/>` 是**错的**（`Av.Select` 里没有 `AvSelect` 类型），以 `documentation/api/Av.Select.md` 的类名 `Select` 为准。
- 来源：`api/Av.Select.md`、`Av.Select/AvaloniaXmlns.cs`（注册 `Av.Select` 命名空间，元素名即类型名 `Select`）；`Av.Design/README.md` 第三节（上游文档笔误）。

### B2 命名空间只有一个 `https://av.design/ui`
- **症状**：混用命名空间后组件解析失败。
- **根因**：39 个组件的控件都注册在这一个 XML 命名空间下（每个项目 `AvaloniaXmlns.cs` 的 `XmlnsDefinition`）。
- **处置**：`xmlns:av="https://av.design/ui"`；**不要**写 `clr-namespace:Av.X.Controls;assembly=Av.X`，也不要与 `https://github.com/avaloniaui` 混用。
- 来源：`documentation/index.md` 约定 2；各组件 `AvaloniaXmlns.cs`。

### B3 枚举 / 事件参数类型不在 `av:` 里
- **症状**：XAML 里用 `{x:Static ...}`、`{x:Type ...}` 引某个枚举或事件参数类型时报找不到类型。
- **根因**：`AvaloniaXmlns.cs` **只注册 UI 命名空间**（如 `Av.Button.Controls`），`Enums` / `Events` / `Models` / `Services` 等深层命名空间**故意不注册**；少数项目的根命名空间本身就是 UI 命名空间（`Av.Select`、`Av.DataGrid`、`Av.Tree`、`Av.Columns`、`Av.SelectTable`、`Av.SelectTree`），其同名空间下的类型则能直接拿到。
- **处置**：需要显式引用类型时自己加一条，例如 `xmlns:de="clr-namespace:Av.DatePicker.Enums;assembly=Av.DatePicker"`（同类：`Av.Toast.Enums`、`Av.Form.Enums`、`Av.DatePicker.Events`）。**若只是给属性写枚举值**（如 `Variant="Primary"`、`Size="Lg"`）则不必——字符串会被类型转换器解析。
- 来源：`Av.DataGrid/AvaloniaXmlns.cs`、`Av.DatePicker/AvaloniaXmlns.cs`、`Av.Select/AvaloniaXmlns.cs`；`documentation/api/_index.md` 各类型所在命名空间。

### B4 伪类选择器必须带冒号前缀
- **症状**：自定义样式（如 `Selector="av:AvButton:size-lg"`）写了不生效，或想让组件"手动进入某状态"没反应。
- **根因**：伪类名一律带 `:`（`:size-lg`、`:variant-primary`、`:loading`、`:collapsed`…）；且伪类是**控件自身**的，外部不能挂。
- **处置**：样式选择器按要求写 `:xxx`；自己的业务类用**不带冒号**的普通 class（`Classes.Add("my-cls")` + `.my-cls`）；不要让外部去 `Classes.Add(":loading")` 这类组件伪类（会被框架拒绝）。定制外观优先"伪类 + 主题令牌"，不要覆盖组件模板。
- 来源：`documentation/index.md` 约定 5；`Document/组件开发后续计划.md` §7.4.5；各组件 `api/Av.<组件>.md` 的"备注"（伪类清单）。

### B5 绑定的两个易错点
- **症状**：多选结果回不到 VM；或 `ItemsSource` 改不了。
- **根因**：`Select` 的 `ItemsSource` / `SelectedItem` / `SelectedItems` / `SelectedValue` / `SelectedValues` / `FilterText` 都是**双向绑定**属性；`SelectedItems`、`SelectedValues` 是集合，只有传入**可观察集合**（`ObservableCollection<object>`）时，控件内的增删才会同步回视图模型。
- **处置**：VM 侧用 `ObservableCollection<object>` 承载多选结果，并写成 `{Binding SelectedItems}`（默认双向）。
- 来源：`api/Av.Select.md` 属性表。

### B6 Avalonia 12 的 XAML / API 差异（写业务代码会碰到）
- **症状**：从 Avalonia 11 的示例里抄来的写法报 `AVLN2000` / 属性不存在 / `CS` 找不到成员。
- **根因**：Avalonia 12.0.5 已移除或改名了一批成员与语法。
- **处置**（逐条对照改）：

| 旧写法 | 12 里的正确做法 |
|---|---|
| `Popup.StaysOpen` | 已移除，改用 `Popup.IsLightDismissEnabled` |
| 选择器 `/deep/` 组合器 | 已移除，用空格后代组合器（可跨模板匹配） |
| `<Style>` 里 `OpacityTransition` | 不可解析，改用 `<DoubleTransition Property="Opacity" .../>`（`BrushTransition` 不受影响） |
| `Path.StrokeLineJoin` | 不存在，只有 `StrokeLineCap` + `StrokeJoin` |
| 代码里 `control.TryFindResource("Key")` 单参 | 用 `TryFindResource(key, out var value)`；被实例成员遮蔽时报错就写 `ResourceNodeExtensions.TryFindResource(this, key, out var value)` |
| `Animation.RunAsync` 动画 `TranslateTransform` 等非 Visual 目标 | 抛 `InvalidCastException`（常被 catch 吞掉→"动画不生效"）；`RenderTransform` 用 `Transitions` 或直接赋值 |

- 来源：`Document/组件开发后续计划.md` §7.1 表（实测出处逐条标注）；`Av.NavMenu/Themes/NavMenu.States.axaml`（`/deep/` 注释）；`Av.NavMenu/Controls/AvNavMenu.Interaction.cs`（`Popup.IsLightDismissEnabled` 用法）。

## 四、C. 主题与外观

### C1 顺序：先 `Apply` 主题字典，再设 `RequestedThemeVariant`
- **症状**：换主题/切明暗时颜色"闪回旧主题"。
- **根因**：反序会让 Avalonia 重解析 `DynamicResource` 时读到旧值。
- **处置**：`ThemeManager.Instance.Apply(result.Theme);` → 再 `Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;`
- 来源：`documentation/guides/theme-customization.md` 第三节；`Gallery/Services/ThemeService.cs`。

### C2 换主题后动画要重新引导
- **症状**：主题换了，但动效时长/缓动还是旧主题的。
- **根因**：动画时长/缓动也来自令牌。
- **处置**：重建主题后调 `AnimationBootstrap.ReinitializeFromKeys(keysPath, rd)`（未初始化时用 `InitializeFromKeys`，随后 `InitializeFromResources(rd)`）。`AvDesignHost.Configure()` 已经做过一次，只有自己重建主题时才需要重做。
- 来源：`documentation/guides/theme-customization.md` 第三节；`Gallery/README.md`。

### C3 自定义主题写在"工作副本"里，不要写进包缓存
- **症状**：改的主题文件在换包版本后丢失；或写到 `Program Files` 下保存失败。
- **根因**：`AvDesignHost.ThemeKeysPath` / `ThemesDirectory` 指向 `%TEMP%\Av.Design\<包版本>`，该目录**换版本会整体重建**，且 `%TEMP%` 不适合放用户数据。
- **处置**：把包内置主题整树复制到 `%LOCALAPPDATA%\<你的应用>\theme-src` 作为工作副本，所有编辑/`#include` 展开都在副本上；持久化文件同样写可写位置。改完用 `ThemeBuilder.Build(new Options { KeysTomlPath = 副本 keys.toml, Overrides = ... })` + `ThemeManager.Instance.Apply(...)` 生效。`ThemeKeysPath`/`ThemesDirectory` 只当**只读底座**用。
- 来源：`Gallery/README.md` §3；`Gallery/Services/ThemeService.cs`；`documentation/guides/theme-customization.md` 第五节。

### C4 令牌类型不匹配会中断整个主题 Apply（启动崩溃高发点）
- **症状**：程序启动或切换主题时抛 `InvalidCastException`，主题完全没应用。
- **根因**：`DynamicResource` **不做类型转换**；`Av.Thickness.*` 绑到 double 属性（`Width`/`Height`）之类会直接抛。**`<Style>` 级（非 `/template/`）Setter 在主题 Apply 时立即求值**，所以这类错误表现为"启动即崩"；模板内绑定则是惰性的。另外 `Av.Duration.*` 在主题字典里必须是 `TimeSpan`、`Av.Easing.*` 必须是 Easing 对象，字符串直存同样会炸。
- **处置**：引用令牌前核对目标属性类型（`Av.Color.*`→Color、`Av.Brush.*`→IBrush、`Av.Double.*`→double、`Av.Thickness.*`→Thickness、`Av.FontSize.*`→double、`Av.Corner.*`→CornerRadius、`Av.Duration.*`→TimeSpan）；自己写 Style 时不确定就用字面量。组件库曾因把 Double 令牌喂给 `GridLength` 属性（表头/表体行高）导致"任何合并主题的应用布局崩溃"。
- 来源：`Document/组件开发后续计划.md` §7.3.1；`Av.Marker/Controls/AvTag.Appearance.cs`、`AvBadge.Position.cs`（源码注释：`DynamicResource` 无法把 double 隐式转 `Thickness`，Avalonia 12 实测抛 `InvalidCastException`）；`Av.Theme/Tokens/MotionTokens.cs` 注释。

### C5 字体：组件字体不等于壳层字体
- **症状**：Av 组件中文正常，自己写的 `TextBlock` / `TextBox` 却是另一种字体（观感不一致）。
- **根因**：Av 组件自身字体由主题令牌（`Av.FontFamily.*`）驱动，壳内普通控件不在其内。
- **处置**：在 `App.axaml` 里为普通控件加全局 `Style`（模板给的是 `TextBlock` / `TextBox` / `Button` / `ComboBox` 四条）。推荐回退链：`Microsoft YaHei UI, Noto Sans SC, Noto Sans CJK SC, Source Han Sans SC, WenQuanYi Micro Hei, PingFang SC, Segoe UI, Arial, sans-serif`。**不要内嵌字体文件**（`avares://…ttf`）——库内约定为纯系统族名回退链。
- 来源：`Av.Design/README.md` 第二节；`Av.Design.Templates/content/av-app/App.axaml`；`Document/组件开发后续计划.md` §7.3.6。

### C6 外观定制的边界
- **症状**：直接改组件模板后，升级组件库时样式散架。
- **处置**：优先用**伪类 + 主题令牌**（含 `Styles` 里的 `Style Selector="av:AvXxx:pseudo"`），不要覆盖组件模板。自定义控件要跟随换肤，就照 `Av.<类型>.<组件>.<语义>`（如 `Av.Brush.MyCtrl.Header`、`Av.Double.MyCtrl.Gap`）命名，并把令牌文件挂进 `keys.toml` 的 include 链。
- 来源：`documentation/index.md` 约定 5、6；`documentation/guides/theme-customization.md` 第四节。

## 五、D. 运行时行为（文档写明的硬约束）

### D1 按钮与输入类

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| `IsLoading=true` 时点击没反应 | 加载态屏蔽指针交互，**不触发** `Click` 也**不执行** `Command` | 用 `IsLoading` 表达忙碌；需要禁用交互用 `IsEnabled` | `api/Av.Button.md` |
| 命令里没判断 `CanExecute` 也照跑 | 命令执行前**不校验** `ICommand.CanExecute()` | 自行在命令内判断，或设 `IsEnabled` | 同上 |
| 触摸屏 / 键盘"点了没反应" | `Click` 仅在鼠标左键于按钮边界内释放、且非加载态、且已启用时触发；触摸/键盘交互**不会引发** `Click` | 这类场景一律用 `Command`（`NavMenuItem` 同样：`Command` 走 `CanExecute` 校验，为 false 不执行） | `api/Av.Button.md`、`api/Av.NavMenu.md` |
| 绑定的属性"半天不更新"，但 `CharCountChanged` 又是即时的 | `DebounceDelay`（默认 0）只把 **`TextChanged` 事件**推迟到停顿后触发；`Text` 属性本身与 `CharCountChanged` 都是即时的 | 要即时值就绑 `Text` 属性或订阅 `CharCountChanged`；要"输入停稳后再查"才用 `DebounceDelay` | `api/Av.TextBox.md`；`Av.TextBox/Controls/AvTextBox.cs` |
| 输入过程中事件狂发 | `AvNumberInput.ValueChanged` 每次变化都发；`ValueCommitted` 才是**失焦 / Enter** 的提交语义 | 回写 VM/触发查询挂在 `ValueCommitted`；`ValueChangeSource` 可区分键盘/步进/滚轮/粘贴/失焦/Enter/解析失败（`ParserError`） | `api/Av.NumberInput.md` |
| 滑块值"多变化了一次" | `Slider` 的 `ValueChanged` 带 `Source`；`IsSnapToTick` 对齐后会以 `Snap` 来源再发一次修正 | 用 `Source` 过滤，或改用 `ValueCommitted` 一次性处理 | `api/Av.Slider.md` |

### D2 选择类

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| 多选模式下程序化选中没反应 | `SelectSingleItem(item)` 在多选模式**直接返回**；`ToggleItemSelection(item)` 在单选模式**不做任何事** | 按 `IsMultiSelect` 选对应方法（选择器族面板里选中的状态机归 `Select` 外壳） | `api/Av.Select.md` |
| 下拉项之间想加分隔线 | `ItemSeparatorThickness` 默认 0，即不显示分隔线 | 显式设置该值 | 同上 |
| 附加模式下下拉不弹 / 配置不生效 | `AvDropdown` 附加模式要求**宿主控件已挂入视觉树**；未单独暴露的配置（`CloseOnSelect` / `CloseOnEscape` / `IsLightDismissEnabled` / 偏移）沿用实例默认值 | 宿主挂树后再调；需要这些配置就用实例化用法 | `api/Av.Dropdown.md` |
| 点分组头/分隔线时期待事件却没有 | 分组头与分隔线不可激活，**不会触发** `ItemClicked`（`Item` 可能为 `null`）；`IsSeparator=true` 时忽略其他呈现属性；`IsEnabled=false` 项不可高亮/激活、键盘导航跳过 | 只对可激活项挂逻辑 | 同上 |
| `AvSelectTable` 条件筛选没生效 | `FilterMode=Client` 时 `Conditions` 被**忽略**（L2 条件由服务端求值）；`SortAscending` 面板自身不填（列头排序尚未接入下发） | 条件筛选用 `FilterMode=Server`；筛选表单所有权归使用方（自建字段与查询/重置按钮，组装 `AvSelectTableCondition` 列表赋给 `Conditions` 触发重查） | `api/Av.SelectTable.md` |
| 空值条件被丢掉 | `Between`/`In` 等非空值型操作符下 `Value` 为 `null`/空白时，该条件**在下发前被丢弃**（`IsNull`/`IsNotNull` 例外） | 条件组装时给足值 | 同上 |
| 下拉表格"点了没反应 / 多选勾完弹层不关" | 单选是**单击行即选中**（写外壳 + 收起），不桥接的先查裸面板（`Host` 为空）；多选勾选只即时写 Tag，**收起弹层要靠自己放的「确定」按钮**（`CommitSelection()`） | 面板必须放进 `Select.DropDownContent`；多选加「确定」按钮提交；要"边筛边选"就用多选模式 | `api/Av.SelectTable.md`；`Av.SelectTable/AvSelectTable.Commit.cs` |
| 在面板里选一下**筛选下拉**，整个弹层就被关了 | 旧包缺陷：让位面板里再挂出来的弹层（下拉/日期等）选中时焦点进入嵌套弹层的 `PopupRoot`，被外壳失焦判定误判成"面板外失焦"（2026-09 已在外壳 `Select` 修根因：按含嵌套弹层的可视归属判定） | 升级到含 `AvSelectTable.FilterFormSubmitted` 的包（有它即有该修复）；不必把筛选表单挪出弹层 | `Av.Select/Select.Helpers.cs`（`IsInDropDownContent`）；`Av.SelectTable.Tests/SelectTableTopSlotTests.cs` |
| 面板里按**回车**没有执行查询 | 回车要么需要订阅 `FilterFormSubmitted`（推荐复用「查询」按钮的处理器），要么依赖面板的兜底 `Query()`（只按**当前**条件重查，拿不到表单里还没提交的新值）。另外回车只在**面板内部**生效——外壳的关键字输入框不在管辖内；插槽里的下拉正展开时回车归下拉（选中该项） | 订阅 `FilterFormSubmitted` 并复用查询逻辑；把查询/确定按钮放插槽**右上角**（`Grid(*,Auto)`） | `api/Av.SelectTable.md`；`AvSelectTable/AvSelectTable.Keyboard.cs` |
| 想拿"选中行的隐藏列"却只拿到一个值 | `Select.SelectedValue` 只是 `ValueMember` 那一个字段 | 订阅面板 `SelectionSubmitted`（参数 `Rows`/`Row` 是**原始行对象**，未显示的列也在）或读 `SelectedRows` | 同上 |
| 提交后"表单值没变" | `FormItem` 只写它绑的字段（`BindingPath` / `SelectedValue`）；显示值、其它表单项不会自动赋值 | 在 `SelectionSubmitted` 处理器里自己写：`e.DisplayText` → 显示项，`e.Row` 的其它属性 → 其它表单项 | 同上 |
| 多选勾选框"点不动"或"勾任意一行都连带切换首行" | DataGrid 侧两处缺陷（2026-09-19 已修）：命中元素解析取到了勾选框自身模板里的 Border（默认行列 0）→ 误判成首行勾选列；命中勾选框时按下路径与 CheckBox 自身各切换一次 → 相互抵消 | 升级包版本（`Av.DataGrid`）；不要在业务层加绕行逻辑 | `Av.DataGrid/DataGrid.cs`（`FindCellBorder` / `IsInsideCheckBox`）；`Av.DataGrid.Tests/DataGridRowHitResolutionTests.cs` |
| 选中行文字像"带了一块白底"，看不出行高亮 | DataGrid 只读单元格的文本控件曾铺了一层不透明背景（`BodyBackground`），把选中行底色盖住（2026-09-19 已修，改为透明；底色由单元格 Border 承载） | 升级包版本；自定义 `ReadOnlyTemplate` 时也别给内容铺不透明底 | 同上 |

### D3 表单

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| 以为 `TriggerValidationAsync` 是异步的 | 实现本身**同步**：内部直接 `Validate()` + `Task.FromResult`，不切线程 | 当同步调用用即可 | `api/Av.FormItem.md` |
| 关闭校验后错误文案还在 | `EnableValidation=false` 时短路返回 `(true, null)`，且**不会清空**已有 `ErrorMessage` | 自行清空 `ErrorMessage` | 同上 |
| 用 `IsNotNullOrEmptyConverter` 结果反直觉 | 只有值是**字符串且非 null 非空**才返回 `true`，非字符串（数字/集合/null）一律 `false`，不做 `ToString()` 兜底；`ConvertBack` 调用即抛 `NotSupportedException` | 只用于单向显示判断 | 同上 |

### D4 数据展示（DataGrid / Tree / Columns）

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| 点列头排序没效果 | 排序是"组件只提供 UI"的设计：`IsSortable`/`SortDirection`/`SortCommand` 由列承载，**组件不会自动排序数据源** | 在 `SortCommand` 里自己排序/发请求 | `api/Av.Columns.md` |
| 想拖拽重排选择列 | `SelectionColumn.CanUserReorder` 固定为 `false`（选择列不参与拖拽重排） | 不要依赖选择列重排 | 同上 |
| 全选/取消全选时没有逐行事件 | 程序化批量刷新勾选框（全选/取消全选、脏行镜像同步）期间 `ItemCheckStatusChanged` **被抑制**，且事件在 `SelectedItems` 与数据项 `IsSelected` 同步完成后才发 | 批量操作改订阅 `AllItemCheckStatusChanged`（见下一行） | `api/Av.DataGrid.md` |
| 程序化改选择集合，全选事件表现不一致 | `DataGrid` 的 `AllItemCheckStatusChanged` 在**表头勾选框切换**或**调用 `SetAllChecked(bool)`** 时触发；`Tree` 的只在**表头勾选框切换**时触发，程序化改选择集合不触发 | 批量全选用 `SetAllChecked(bool)`（单次遍历、只触发一次事件）；`Tree` 清空用 `ClearAllSelection()` | `api/Av.DataGrid.md`、`api/Av.Tree.md` |
| 被约束拦下的勾选没有回滚痕迹 | `Tree` 里被 `SelectionMode`/`ConstrainedSelectionType` 拦截的勾选**不触发** `ItemCheckStatusChanged`，勾选状态回滚为原值、不产生级联 | 约束模式下不要靠该事件推断失败 | `api/Av.Tree.md` |
| 改 `TreeNode.Data/Id/ParentId` 没通知 | `TreeNode.PropertyChanged` **只在** `IsExpanded`/`IsVisible`/`IsSelected` 真正变化时触发；`Children` 内容变化与普通属性赋值都不触发 | 节点级状态用那三个属性；集合变化另订阅子集合 | 同上 |
| 只读单元格文本不能复制 | `IsTextSelectable` 默认 `true`，开启时只读单元格改用 `SelectableTextBlock`（带 `ReadOnlyTemplate` 的列里纯文本 `TextBlock` 也会被自动升级） | 不需要可复制就显式关掉 | `api/Av.DataGrid.md` |
| 表头字体/背景设了"读不回来" | `HeaderFontSize` 等 getter 返回**生效值**（依次回退控件 `FontSize`→14）；`HeaderBackground` 为 `null` 时**不做回退**，完全由主题决定 | 判断"是否设过"看依赖属性原始值，别用 getter 判定 | `api/Av.DataGrid.md`、`api/Av.Tree.md` |

### D5 导航与容器

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| 面包屑最后一项点了没反应 | `ItemClicked` 不触发场景：最后一项（`LastItemIsLink=false` 或 `IsCurrent=true`，即使有 `Command`）、`IsDisabled=true` 项、`IsClickable=false` | 要最后一项可点，显式设 `LastItemIsLink=true` | `api/Av.Breadcrumb.md` |
| 把 `SelectedKey` 指向禁用项也选中了 | `NavMenuItem.IsDisabled` 只拦用户交互（指针/键盘/命令），**不拦程序化选中** | 程序化选中前自行过滤 | `api/Av.NavMenu.md` |
| 改了菜单项 `Key` 后展开态/选中态乱了 | `Key` 参与 `OpenKeys`/`SelectedKey` 匹配，运行时改动**不会自动迁移** | `Key` 视为不可变；同一菜单内 Key 必须唯一（重复会被扁平化丢弃、以首个为准） | 同上 |
| 折叠态/自定义 `ItemTemplate` 下命令不执行 | Inline 模式下点"有子级的父项"只切换展开/折叠、**不执行命令**；Vertical 模式或折叠态下父项带命令才会在打开飞出面板时选中并执行 | 父级项命令语义按模式区分 | 同上 |
| 分页事件重复触发 | `PageChanged` **只在页码/每页条数真实变化时触发**（冒泡）；`Ellipsis` 条目不可点击 | 无需自己判重 | `api/Av.Pagination.md` |
| 步骤条单步状态不按预期 | 单步 `Status` 有值即**优先于一切全局推导**（忽略位置）；置 `null` 才跟随全局推导 | 想跟随全局就不要给单步赋值 | `api/Av.Steps.md` |
| 卡片折叠属性设了没反应 | `IsCollapsed` **仅在 `IsCollapsible=true` 时生效**；`IsCollapsible=false` 时头部不聚焦、点击无效（影响 `:collapsible`/`:has-chrome` 伪类与头部焦点链） | 先开 `IsCollapsible` | `api/Av.Card.md` |
| XAML 里直接设 `SelectedIndex`/选中值后内容区空白 | 声明式 XAML 下属性先于子元素设置（集合尚空），"越界立即回滚"会让集合就绪后不再自动选中 | 优先绑 VM 属性；遇到此类时序问题按 `Document/组件开发后续计划.md` §7.4.3 的排查模式（程序化测试夹具会掩盖它） | `Document/组件开发后续计划.md` §7.4.3 |

### D6 反馈 / 服务类 / 遮罩

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| 调用 `DialogService`/`DrawerService`/`ToastService` 抛 `InvalidOperationException` | 服务是静态类，**使用前必须** `Initialize(TopLevel)`（异常消息即"XXXService 未初始化。请先调用 XXXService.Initialize(topLevel)。"） | 在 `App.axaml.cs` 或 `MainWindow` 构造时调用一次；`IsInitialized` 可自检 | `api/Av.Dialog.md`、`api/Av.Drawer.md`、`api/Av.Toast.md`；`Av.Dialog/Services/DialogService.cs` 等源码 |
| `NotificationService.Show` 抛异常 | 未初始化时抛 `InvalidOperationException`；容器挂 `OverlayLayer`，窗口未就绪（取不到 OverlayLayer）会延迟到 `TopLevel.Opened` 再建 | 先 `NotificationService.Initialize(topLevel)`；重复传同一 topLevel 立即返回，换宿主会先 `Destroy` 再重建 | `api/Av.Notification.md` |
| `NotificationOptions` 的某些字段设了没效果 | 当前版本**未接入** `Content`/`Closable`/`OnClose`/`OnClick`（`AvNotification` 也没有对应属性/事件）；`DefaultPlacement`/`DefaultShowClose` 标注【当前未生效】 | 要自定义内容或点击行为，直接实例化 `AvNotification` 自行放置处理 | 同上 |
| `AvNotification.Close()` 后控件还在 | `Close()` 只触发 `Closed` 事件（幂等），**不会**把自身移出父容器——移除是 `NotificationService` 挂的处理器做的 | 手动放置的实例要自己在 `Closed` 里移除 | 同上 |
| 用 `IsVisible=false` 关掉 `AvAlert` 后收不到 `Closed` | `Closed` 只表达"用户关闭意图"（点关闭按钮 / `Close()`）；外部改 `IsVisible` **不触发** | 需要感知关闭用事件；隐藏宿主不等价于关事件 | `api/Av.Alert.md` |
| `AvTag`/`AvBadge` 关闭后想自己控制移除 | `Closed` 触发后：设 `e.Handled=true` → **不做**自动移除；否则尝试从逻辑父级移除，失败时兜底 `IsVisible=false` | 需要保留元素就 `Handled=true` | `api/Av.Marker.md` |
| 遮罩没出现 | `AvLoading.IsLoading` 附加属性经 `AdornerLayer` 挂载：目标**未挂入可视树或无 AdornerLayer 时挂起**，挂树后自动补挂 | 正常用法无需处理；不要在未挂树时判定"没生效" | `api/Av.Loading.md` |
| `AvTooltip.IsOpen=true` 没显示 | `IsOpen` **仅在 `TooltipTrigger.Manual` 模式**下生效（`Hover`/`Focus` 下被忽略）；内容为空（`Content` 与 `Tip` 均 `null`）时置 `true` 也不显示 | 手动控制用 `Manual` | `api/Av.Tooltip.md` |
| 悬停延迟设了没用 | `ShowDelay` **仅作用于 `Hover` 悬停路径**（`0`/负值按立即显示）；`Focus` 模式获得焦点即立即显示；`Tip` 只在 `Content` 为 `null` 时作为回退内容生效 | 按模式设预期 | 同上 |

### D7 状态与占位

| 现象 | 为什么会这样 | 怎么做 | 来源 |
|---|---|---|---|
| 进度条数值不动/画错 | `Percent` 单位是**百分比 0–100**（不是 0–1），绘制时 `Math.Clamp` 夹取；`≤0` 只画底环 | 传 `AvProgress.Value`/`Max`，或按 0–100 给 `Percent` | `api/Av.Progress.md` |
| 自定义 `Format` 后文字没变 | 格式串非法（如缺右括号）时回退默认文本，**不会抛异常**——静默失败 | 占位符只有 `{0}`=百分比、`{1}`=当前值、`{2}`=最大值 | 同上 |

## 六、E. 环境与分发

### E1 包源：私服单源 + 必须允许不安全连接
- **症状**：还原失败 / 找不到包 / 提示源无效。
- **根因**：组件库与模板都在团队内网 BaGet（`http://<内网BaGet主机>:9999/v3/index.json`），是 **HTTP 源**，NuGet 6.8+ 需显式允许。
- **处置**：`nuget.config` 里对该源加 `allowInsecureConnections="true"`（样例见 `Av.Design.Templates/README.md` 第一节）。该私服已镜像 Avalonia / ReactiveUI / Tomlyn 等上游依赖，**只需配置这一个源**即可完成还原。
- 来源：`Av.Design.Templates/README.md` 第一节；`Av.Design/README.md` 第一节。

### E2 `dotnet new install` 必须带 `--force`
- **症状**：装模板报"无法安装 Av.Design.Templates，没有配置任何 NuGet 源或这些源无效"。
- **根因**：NuGet 默认**不把 HTTP 源纳入搜索**。
- **处置**：`dotnet new install Av.Design.Templates --force`（私服改用 HTTPS 后可以去掉 `--force`）。卸载：`dotnet new uninstall Av.Design.Templates`。
- 来源：`Av.Design.Templates/README.md` 第二节、卸载节。

### E3 模板名与参数
- **症状**：`dotnet new av-gallery --AvDesignVersion 0.5.2` 不生效/报参数未知。
- **根因**：`--AvDesignVersion` **只有 `av-app` 支持**；`av-gallery` 固定取模板发布时的版本。
- **处置**：新项目用 `dotnet new av-app -o MyApp`（可取旧版本对齐既有项目）；读示例用 `dotnet new av-gallery -o MyGallery`。注意 `-o` 的目录名会成为**命名空间与程序集名**，Gallery 的主题工作副本目录也随之取名——改名请重新生成，别手工重命名目录。
- 来源：`Av.Design.Templates/README.md` 使用节与模板参数节；`content/av-app/.template.config/template.json`（有 `AvDesignVersion`）、`content/av-gallery/.template.config/template.json`（无该 symbol）。

### E4 升级组件库版本
- **症状**：升级后行为/外观不一致，或出现 A1 的预编译 XAML 异常。
- **根因**：每次发布都会 bump 版本号；同版本重打包的包可能被本地缓存拦住。
- **处置**：`dotnet add package Av.Design` 升级即可，**无需**改 XAML 或主题文件（破坏性变更会在该版本 Release Notes 说明）；刷新缓存按 A1 处理（`dotnet restore --force` + 删 `obj/`）。
- 来源：`Av.Design/README.md` 第四节；`Av.Design/Av.Design.csproj`（`Version` / `PackageReleaseNotes`）。

## 七、来源

- `Av.Design/README.md`（安装、引导、明暗、字体、常见问题）
- `Av.Design.Templates/README.md`、`Av.Design.Templates/content/av-app/{App.axaml,App.axaml.cs,.template.config/template.json}`、`content/av-gallery/.template.config/template.json`
- `Av.Design/documentation/index.md`（约定 1/2/5/6）、`guides/theme-customization.md`、`api/*.md`（各组件属性/事件"说明"列与"备注"）
- `Av.Design/Av.Design.csproj`、`Av.Design/EmbeddedThemeSource.cs`、`Av.Design/documentation/api/Av.Design.md`
- `Gallery/README.md`、`Gallery/App.axaml`、`Gallery/Services/ThemeService.cs`
- `Document/组件开发后续计划.md` §7.1（Avalonia 12 API 变更）、§7.3（令牌类型/字体）、§7.4（交互时序）
- 源码核实：各组件 `AvaloniaXmlns.cs`、`Av.Dialog/Services/DialogService.cs`、`Av.Drawer/Services/DrawerService.cs`、`Av.Toast/Services/ToastService.cs`、`Av.NavMenu/Controls/AvNavMenu.Interaction.cs`、`Av.NavMenu/Themes/NavMenu.States.axaml`、`Av.Marker/Controls/AvTag.Appearance.cs`
