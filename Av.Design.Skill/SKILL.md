---
name: av-design
description: 用 Av.Design（Av 组件库）写 Avalonia 桌面业务界面/业务系统 UI 的唯一使用指南——接入引导一行、XAML 元素名与 C# 命名空间对照（Select/Form/FormItem/DataGrid/Tree/Column 没有 Av 前缀）、40 个组件的属性/枚举/伪类精编参考、表单与校验、表格与树与列系统、弹窗/抽屉/Toast/通知、业务页面配方（列表页、弹窗编辑、抽屉、主壳导航）、主题定制换主色、坑与排错。当任务涉及 Av.Design 包、xmlns https://av.design/ui、<av:...> 元素、Av* 控件（AvButton/AvTextBox/AvDataGrid/AvNavMenu 等），或要为 .NET 10 Avalonia 政企业务系统搭界面、改界面、排查界面问题时使用。
---

# 用 Av.Design 组件库写 Avalonia 业务界面

Av.Design 是一套**单 NuGet 包分发**的 Avalonia 组件库（39 个组件 + 内置 TOML 设计令牌主题）。
本 skill 是它的**完整使用手册**：按下面的索引读对应分册，再动手写代码。

> 组件来自包，**不是**本仓库源码；写界面时站在"消费方"角度（装包 + 一行引导 + 用组件），不要去改组件内部实现。

---

## 一、先看哪份（按任务索引）

| 你要做的事 | 读这份 |
|---|---|
| 起项目 / 接入 / 取名 / 确认约定（**每次先看**） | `references/01-setup-and-conventions.md` |
| 按钮、文本框、数字、多选、单选、开关、滑块 | `references/02-input-controls.md` |
| 日期、日期范围、日期时间、时间 | `references/03-date-controls.md` |
| 下拉选择、下拉表格、下拉树、下拉菜单 | `references/04-select-and-dropdown.md` |
| 表单、标签、必填、校验、自适应布局 | `references/05-form.md` |
| 数据表格、树、列定义、卡片（业务系统核心） | `references/06-data-display.md` |
| 侧导航、顶导航、页签、面包屑、步骤条、分页 | `references/07-navigation.md` |
| 弹窗、确认框、抽屉、Toast、通知、气泡、提示条、加载遮罩 | `references/08-feedback.md` |
| 进度、骨架屏、空状态、标签/角标/头像、分隔线、间距 | `references/09-status-and-layout.md` |
| 换主色、改令牌、明暗切换、主题编辑器 | `references/10-theme.md` |
| 给自定义布局加动效 | `references/11-animation.md` |
| 开发期可视树调试 | `references/12-inspector.md` |
| **组合成完整业务页面**（列表页/弹窗编辑/抽屉/主壳…） | `references/20-recipes.md` |
| 报错、行为不符预期、踩坑 | `references/21-pitfalls-and-troubleshooting.md` |
| 确认"某类型/类名是否存在、在哪个命名空间" | `references/00-type-inventory.md` |

---

## 二、30 秒上手（照抄这四处就能跑）

```xml
<!-- 项目文件：TFM 必须 net10.0 -->
<PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
<ItemGroup><PackageReference Include="Av.Design" Version="0.5.0" /></ItemGroup>
```

```xml
<!-- App.axaml：显式声明初始明暗；不要再写组件 <StyleInclude> -->
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="MyApp.App" RequestedThemeVariant="Light" />
```

```csharp
// App.axaml.cs：唯一必写的一行
using Av.Design;

public override void OnFrameworkInitializationCompleted()
{
    AvDesignHost.Configure();                 // 组件样式 + 内置主题 + 动画；幂等
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        desktop.MainWindow = new MainWindow();
    base.OnFrameworkInitializationCompleted();  // base 必须在 Configure 之后
}
```

```xml
<!-- MainWindow.axaml：命名空间只有一个 -->
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:av="https://av.design/ui">
  <StackPanel Margin="20" Spacing="12">
    <av:AvButton Content="提交" Variant="Primary" Command="{Binding SubmitCommand}" />
    <av:AvTextBox Watermark="请输入名称" Text="{Binding Name}" />
    <av:Select ItemsSource="{Binding Items}" SelectedItem="{Binding Current}" />
  </StackPanel>
</Window>
```

一步到位生成骨架（含顶栏 + 侧导航 + 两页示例）：

```bat
dotnet new install Av.Design.Templates --force
dotnet new av-app -o MyApp
cd MyApp && dotnet run
```

---

## 三、十条硬规则（违反必出问题）

1. **TFM 必须 `net10.0`**；只引 `Av.Design` 单包。包源是团队内网 BaGet（`http://<内网BaGet主机>:9999/v3/index.json`，HTTP 源必须 `allowInsecureConnections="true"`，且**只需这一个源**）。
2. **引导只有一行** `AvDesignHost.Configure()`，放在 `base.OnFrameworkInitializationCompleted()` **之前**。不要手写 `<StyleInclude>`、不要在项目里放 `.toml`、不要照抄组件库作者的内部工作台初始化。
3. **XAML 命名空间只有一个**：`xmlns:av="https://av.design/ui"`。不要写 `clr-namespace:Av.X.Controls;assembly=Av.X`。枚举/事件参数等深层命名空间**故意没注册**，需要时自己加 `clr-namespace:Av.X.Enums;assembly=Av.X`。
4. **元素名陷阱**：`Select`、`Form`、`FormItem`、`DataGrid`、`Tree`、`TreeNode`、`Column`、`SelectionColumn` **没有 `Av` 前缀**（其余组件有）。写错就是"找不到类型"。⚠️ 包 README 里的 `<av:AvSelect/>` 是错的，正确是 `<av:Select/>`。
5. **属性/枚举/事件名以文档为准**：本 skill 分册是按包内生成式 API 文档精编的；拿不准的成员，去 `documentation/api/Av.<组件>.md` 或 `references/00-type-inventory.md` 核对，**不要凭印象编**。
6. **外观定制 = 语义伪类 + 主题令牌**（如 `:variant-primary`、`:size-lg`、`:loading`），不要覆盖组件模板、不要到处塞硬编码颜色。伪类必须带冒号前缀。
7. **交互用 `Command`，别依赖 `Click`**：`AvButton.Click` 只在鼠标左键、非加载态、已启用时触发（触摸/键盘不会引发）；且执行 `Command` 前**不校验 `CanExecute()`**——需要禁用就设 `IsEnabled` 或在命令内判断。
8. **服务型组件（Dialog / Drawer / Toast / Notification）必须先初始化**：在主窗口 `Opened` 里调 `DialogService/DrawerService/ToastService/NotificationService.Initialize(this)`（参数是 `TopLevel`），否则调用服务会抛 `InvalidOperationException`。容器（弹层/Toast 面板）由服务**自己创建**并挂到窗口 `OverlayLayer`，**不需要**在 XAML 里声明任何宿主。
9. **异步一律成对处理**：加载态（`AvLoading` 附加属性 / 按钮 `IsLoading`）+ 失败反馈（`ToastService`/`NotificationService`/`AvAlert`）；列表页必须有"加载中 / 有数据 / 空数据"三态（空态用 `AvEmpty`）。
10. **自己重建主题时守两条时序**：先 `ThemeManager.Instance.Apply(theme)` 再设 `RequestedThemeVariant`；换完主题调 `AnimationBootstrap.ReinitializeFromKeys(...)` 重引导动画。

---

## 四、组件速查（元素名 → 干什么）

| 分类 | 元素名（`<av:…>`） | 一句话 |
|---|---|---|
| 基础输入 | `AvButton` `AvTextBox` `AvNumberInput` `AvCheckBox` `AvCheckBoxGroup` `AvRadioButton` `AvRadioGroup` `AvSwitch` `AvSlider` `AvRangeSlider` | 6 变体/4 尺寸按钮、带字数统计的输入框、数字步进、勾选/单选（含 Group 形态）、开关、单/双滑块 |
| 日期时间 | `AvDatePicker` `AvDateRangePicker` `AvDateTimePicker` `AvTimePicker` | 日期/范围/日期时间/纯时间，含快捷选项与禁选日期 |
| 数据选择 | `Select` `AvSelectTable` `AvSelectTree` `AvDropdown` | 下拉选值（可搜索/多选）、下拉表格（远程加载）、下拉树、动作菜单 |
| 表单 | `Form` `FormItem` | 标签/必填/校验/错误提示/自适应断点布局 |
| 数据展示 | `DataGrid` `Tree` `Column` `SelectionColumn` `AvCard` | 声明式列表格（含选择列/排序/模板列）、树（含勾选级联）、卡片 |
| 导航 | `AvNavMenu` `AvTopMenu` `AvTabs` `AvBreadcrumb` `AvSteps` `AvPagination` | 侧/顶导航、页签、面包屑、步骤条、分页 |
| 反馈 | `AvDialog` `AvMessageBox` `AvDrawer` `AvToastHost` `AvNotification` `AvTooltip` `AvAlert` `AvResult` `AvLoading` | 自定义弹窗、确认框、抽屉、轻提示、通知、气泡、页内提示条、结果页、加载遮罩 |
| 状态占位 | `AvProgress` `AvSkeleton` `AvEmpty` `AvTag` `AvBadge` `AvAvatar` | 进度、骨架屏、空状态、标签、角标、头像 |
| 布局装饰 | `AvDivider` `AvSpace` | 分隔线（可带文字）、间距容器 |

---

## 五、权威事实来源（优先本地，别反编译）

1. **包内文档（最权威，随 NuGet 包分发）**：消费项目装包后位于
   `%USERPROFILE%\.nuget\packages\av.design\<版本>\documentation\` —— `index.md`（约定入口）、`api/Av.<组件>.md`（全部公开成员的属性表/枚举/伪类/官方示例）、`guides/theme-customization.md`。
   **不要反编译 `Av.Design` 引用的程序集**，文档已含完整公开 API 的语义说明。
2. **可运行参考工程**：`dotnet new av-gallery -o Gal`（41 个组件演示页 + 主题编辑器）——想看某组件怎么用就打开 `Views/<组件>Demo/`。注意其部分页面仍是旧的 `clr-namespace:…;assembly=…` 写法并混用原生控件，**照抄属性用法，不照抄 xmlns 与配色**。
3. **本 skill 的 `references/`**：已把上述内容按"写代码要用"的粒度精编（属性 + 默认值 + 枚举 + 伪类 + 可照抄示例 + 坑）。
4. **类型总清单**：`references/00-type-inventory.md`（40 个程序集 / 399 个公开类型）。

---

## 六、最常见的 8 个错误（速查处置）

| 症状 | 根因 | 处置 |
|---|---|---|
| `XamlLoadException: No precompiled XAML found for avares://Av.X/Themes/Generic.axaml` | 本地缓存了**同版本号**的旧包，新组件 dll 没进输出 | `dotnet restore --force`，必要时删本项目 `obj/` |
| 启动报无法解析 `Av...` 类型 / 找不到 `AvSelect` | 元素名错（多写了 `Av` 前缀或漏了） | 按第三节第 4 条对照，`Select`/`Form`/`FormItem`/`DataGrid`/`Tree`/`Column` 无前缀 |
| `dotnet new install Av.Design.Templates` 报"没有配置任何 NuGet 源" | HTTP 源默认不参与按 ID 搜索 | 加 `--force` |
| 还原失败 | 少了 `allowInsecureConnections="true"` 或多配了源 | 只留内网 BaGet 一个源并允许不安全连接 |
| 调 `ToastService`/`DialogService` 抛 `InvalidOperationException`（含"未初始化"） | 没在主窗口 `Opened` 里 `Initialize(topLevel)` | 四行 `Initialize(this)`；容器由服务自建，XAML 不用写宿主（`08-feedback.md`） |
| 改了主题颜色"闪回旧主题" | 先设了 `RequestedThemeVariant` 再 `Apply` | 顺序反过来（`10-theme.md` 第五节） |
| 自定义令牌一加上就抛 `InvalidCastException`，整个主题不生效 | 令牌类型与属性类型不匹配（如 `Av.Thickness.*` 绑到 `double` 属性） | 换成同类型令牌（`Av.Double.*` ↔ double） |
| 按钮点不动 / 命令不执行 | 用了 `Click` 但交互来自触摸/键盘；或 `CanExecute=false` 却不设 `IsEnabled` | 改用 `Command`；禁用态显式设 `IsEnabled` |

---

## 七、交付前自检

- [ ] 走一遍 `01-setup-and-conventions.md` 第六节的 12 条自检清单
- [ ] 界面涉及的组件，其属性/枚举/伪类都能在对应分册或包内 api 文档里找到出处
- [ ] 交互路径有加载态与失败反馈；列表页有三态
- [ ] 没有硬编码颜色/尺寸来"修"观感（除非业务明确要求），没有覆盖组件模板
