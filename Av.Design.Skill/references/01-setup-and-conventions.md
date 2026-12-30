# 接入与全局约定（写任何 Av.Design 界面之前先看这份）

> 何时看这份：**每一次**用 Av.Design 写界面/写 ViewModel 的任务都从这份开始。它决定"能不能跑起来"和"取名对不对"。
> 涉及：包接入、引导、XAML 命名空间与元素名、C# 命名空间、全局约定、自检清单。

---

## 一、环境前提（先确认，错了后面全白写）

| 项 | 值 | 说明 |
|---|---|---|
| 包 ID | `Av.Design` | **单包**，一行引入全库（39 个组件程序集 + 内置主题 + 注册） |
| 目标框架 | **`net10.0`** | 组件库只提供这一个 TFM；消费方项目必须也是 `net10.0` |
| 包源 | 团队内网 BaGet：`http://<内网BaGet主机>:9999/v3/index.json` | 该源已镜像 Avalonia/ReactiveUI/Tomlyn 等上游依赖，**只配这一个源即可还原** |
| 源要求 | HTTP 源必须 `allowInsecureConnections="true"` | NuGet 6.8+；否则还原报错 |
| 主题 | 内置随包分发（明/暗两套） | 项目里**不要**放任何 `.toml`；缓存物化在 `%TEMP%\Av.Design\<包版本>` |
| XAML 命名空间 | `https://av.design/ui` | 只有一个，见第三节 |

`nuget.config`（放在项目根，一次性）：

```xml
<configuration>
  <packageSources>
    <add key="AvBaGet" value="http://<内网BaGet主机>:9999/v3/index.json"
         allowInsecureConnections="true" protocolVersion="3" />
  </packageSources>
</configuration>
```

**两种开局方式**

```bat
:: A. 从零开始（推荐）：生成"顶栏 + 侧导航壳 + 两页示例"的最小可运行工程
dotnet new install Av.Design.Templates --force
dotnet new av-app -o MyApp --AvDesignVersion 0.6.0
cd MyApp && dotnet run

:: B. 既有项目手工接入：见下面第二节
:: C. 要一份组件用法参考书（41 个演示页 + 主题编辑器，可直接改造）
dotnet new av-gallery -o MyGallery
```

> `--force` 是必须的：NuGet 默认不把 HTTP 源纳入搜索，按包 ID 安装会报"没有配置任何 NuGet 源或这些源无效"。
> `av-gallery` 是**参考书**：想看某组件怎么用就打开 `Views/<组件>Demo/`。注意它的页面是作者工作台写法（部分仍用旧的 `clr-namespace:…;assembly=…` 声明、混用原生 `Button`），**消费代码按本 skill 的约定写**。

---

## 二、接入 = 三处改动

### 1. 项目文件

```xml
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Av.Design" Version="0.6.0" />
</ItemGroup>
```

### 2. `App.axaml`：显式声明初始明暗

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="MyApp.App"
             RequestedThemeVariant="Light">
  <!-- 不要再写 <Application.Styles><StyleInclude .../> —— 组件样式已由 AvDesignHost.Configure() 合并 -->
</Application>
```

显式写 `Light` 或 `Dark`，**不要用 `Default`（跟随系统）**：会让 Av 主题停留在浅色、而 FluentTheme 已随系统转深色，观感不一致。

### 3. `App.axaml.cs`：唯一必写的一行

```csharp
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Av.Design;                      // ← AvDesignHost

namespace MyApp;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        AvDesignHost.Configure();     // ← 合并全部组件样式 + 应用内置主题 + 初始化动画；幂等

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();

        base.OnFrameworkInitializationCompleted();   // base 必须在 Configure 之后
    }
}
```

`AvDesignHost` 的公开面（`Av.Design` 命名空间）：

| 成员 | 类型 | 用途 |
|---|---|---|
| `Configure()` / `Configure(Application app)` | void | 引导入口；对同一 Application 幂等 |
| `SetThemeVariant(bool isDark)` | void | 明暗切换（重建主题字典 + 设请求变体 + 重同步动画） |
| `IsConfigured` | bool | 已引导完成 |
| `ThemeKeysPath` | string | 内置主题 `keys.toml` 物化路径（自定义主题的底座，见 `10-theme.md`） |
| `ThemesDirectory` | string | 内置主题目录（`keys.toml` + `tokens/*.toml`） |
| `ComponentStyles` | `IReadOnlyList<string>` | 组件样式清单（诊断用） |
| `DefaultThemeName` | string | 默认主题名 |
| `UseUserTheme(string userThemePath, bool? isDark = null)` | void | 应用 `*.user.toml` 主题覆盖；宿主**记住**这份覆盖，之后 `SetThemeVariant()` 切明暗会自动带上它重建（不会被悄悄打回默认主题）。`isDark` 不传 = 沿用当前变体，显式传值则同时切变体 |
| `ClearUserTheme(bool? isDark = null)` | void | 移除用户主题覆盖，回到包内置默认主题 |
| `UserThemePath` | `string?` | 当前生效的用户主题文件绝对路径（`UseUserTheme` 设置、`ClearUserTheme` 清空；未应用时为 `null`） |
| `HasUserTheme` | bool | 当前是否已应用用户主题覆盖 |

> 消费方**只需要这一行引导**（+ 可选的 `UseUserTheme`）。不要照抄组件库仓库里工作台（`Design/`）的内部初始化路径。

---

## 三、XAML 命名空间与元素名（最易错的环节）

### 1. 只有一个命名空间

```xml
xmlns:av="https://av.design/ui"
```

全库 39 个组件的控件都在这一个 URI 下。**不要**写 `clr-namespace:Av.X.Controls;assembly=Av.X`（那是旧写法，且会因同名类型产生歧义）。

### 2. 元素名 ≠ 组件项目名 —— 没有 `Av` 前缀的例外必须先记住

| 组件项目 | `<av:…>` 元素名 | 备注 |
|---|---|---|
| **Av.Select** | **`Select`** | ⚠️ 不存在 `AvSelect`（包 README 里出现过 `<av:AvSelect/>` 的错误示例） |
| **Av.Form** | **`Form`** | |
| **Av.FormItem** | **`FormItem`** | |
| **Av.DataGrid** | **`DataGrid`** | |
| **Av.Tree** | **`Tree`**、`TreeNode` | |
| **Av.Columns** | **`Column`**、`SelectionColumn`、`BaseColumn`、`ColumnHeaderExtend` | 是 DataGrid/Tree 共用的列系统，不是控件 |

其余组件元素名与项目名一致：

| 分类 | 元素名 |
|---|---|
| 基础输入 | `AvButton`、`AvTextBox`、`AvNumberInput`、`AvCheckBox`、`AvCheckBoxGroup`、`AvRadioButton`、`AvRadioGroup`、`AvSwitch`、`AvSlider`、`AvRangeSlider` |
| 日期时间 | `AvDatePicker`、`AvDateRangePicker`、`AvDateTimePicker`、`AvTimePicker` |
| 数据选择 | `AvSelectTable`、`AvSelectTree`、`AvDropdown`、`AvMenuItem`、`AvSubMenu`、`AvMenuSeparator` |
| 数据展示 | `AvCard` |
| 导航 | `AvNavMenu`、`AvNavMenuItem`、`AvTopMenu`、`AvTopMenuItem`、`AvTabs`、`AvTabItem`、`AvBreadcrumb`、`AvBreadcrumbItem`、`AvSteps`、`AvStepItem`、`AvPagination` |
| 反馈 | `AvDialog`、`AvMessageBox`、`DialogOverlay`、`AvDrawer`、`DrawerOverlay`、`AvToastHost`、`AvToastItem`、`AvNotification`、`AvTooltipPopup`、`AvAlert`、`AvResult`、`AvLoading`、`AvLoadingOverlay` |
| 状态与占位 | `AvProgress`、`AvSkeleton`、`AvEmpty`、`AvTag`、`AvBadge`、`AvAvatar` |
| 布局装饰 | `AvDivider`、`AvSpace` |

### 3. `Enums`/`Events`/`Models`/`Services` 子命名空间**故意没注册**

注册进 `https://av.design/ui` 的只是各组件的"UI 命名空间"——多为 `Av.<组件>.Controls`；少数组件的**根命名空间本身就是 UI 命名空间**：`Av.DataGrid`、`Av.Tree`、`Av.Columns`、`Av.Select`、`Av.SelectTable`、`Av.SelectTree`（所以 `Av.DataGrid.AllItemCheckStatusChangedEventArgs`、`Av.Tree.TreeNode` 这类**根命名空间下**的类型可以直接用 `av:` 前缀）。而 `Enums`/`Events`/`Models`/`Services` 这类子命名空间一律没注册（为避免跨组件同名类型歧义）。

因此：

- 普通属性值走字符串转换即可（`Variant="Primary"`、`Size="Lg"`），**不需要**任何额外声明；
- 用 `x:Static` 显式引用枚举值（或显式引用未注册命名空间里的类型）时，必须自己声明 `clr-namespace:`：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:avde="clr-namespace:Av.DatePicker.Enums;assembly=Av.DatePicker">
```

### 4. C# 侧要 using 什么（ViewModel / code-behind）

| 要用到 | 命名空间（程序集同名） |
|---|---|
| `Select` / `SelectItem` | `Av.Select` |
| `Form` | `Av.Form.Controls`；`Av.Form.Enums`、`Av.Form.Models`、`Av.Form.Services` 视需要 |
| `FormItem` | `Av.FormItem.Controls`、`Av.FormItem.Enums` |
| `DataGrid` | `Av.DataGrid` |
| `Tree` / `TreeNode` | `Av.Tree` |
| `Column` / `SelectionColumn` | `Av.Columns` |
| 各组件控件与枚举 | `Av.<组件>.Controls` / `Av.<组件>.Enums` |
| 对话框、抽屉、Toast、通知服务 | `Av.Dialog.Services`/`Models`、`Av.Drawer.Services`、`Av.Toast.Services`、`Av.Notification.Services` |
| 主题 | `Av.Theme.Runtime`、`Av.Theme.Tokens` |
| 图标键转换器 | `Av.Theme.Icons` |
| 动画 | `Av.Animation`、`Av.Animation.Behaviors` |
| 引导 | `Av.Design` |

> 想知道"某个类型到底在不在、叫什么、在哪个命名空间"→ 查同目录的 `00-type-inventory.md`（40 个程序集 399 个公开类型的完整清单）。

---

## 四、按用途选组件（决策表）

| 你要做的事 | 用什么 | 详细分册 |
|---|---|---|
| 按钮 / 单行文本 / 数字 / 多选 / 单选 / 开关 / 滑块 | `AvButton` `AvTextBox` `AvNumberInput` `AvCheckBox` `AvRadioButton` `AvSwitch` `AvSlider` | `02-input-controls.md` |
| 选日期 / 日期范围 / 日期时间 / 纯时间 | `AvDatePicker` `AvDateRangePicker` `AvDateTimePicker` `AvTimePicker` | `03-date-controls.md` |
| 下拉选值（可搜索/多选） / 下拉表格 / 下拉树 / 动作菜单 | `Select` `AvSelectTable` `AvSelectTree` `AvDropdown` | `04-select-and-dropdown.md` |
| 表单、标签、必填、校验、自适应列布局 | `Form` + `FormItem` | `05-form.md` |
| 数据表格 / 树 / 列定义 / 卡片 | `DataGrid`、`Tree`、`Column`、`AvCard` | `06-data-display.md` |
| 侧导航 / 顶导航 / 页签 / 面包屑 / 步骤条 / 分页 | `AvNavMenu` `AvTopMenu` `AvTabs` `AvBreadcrumb` `AvSteps` `AvPagination` | `07-navigation.md` |
| 弹窗 / 确认框 / 抽屉 / 轻提示 / 通知 / 气泡 / 提示条 / 加载遮罩 | `AvDialog` `AvMessageBox` `AvDrawer` `AvToastHost` `AvNotification` `AvTooltip` `AvAlert` `AvLoading` | `08-feedback.md` |
| 进度 / 骨架屏 / 空状态 / 标签角标头像 / 分隔线 / 间距 | `AvProgress` `AvSkeleton` `AvEmpty` `AvTag` `AvBadge` `AvAvatar` `AvDivider` `AvSpace` | `09-status-and-layout.md` |
| 换主色 / 自定义令牌 / 主题编辑器 | `ThemeBuilder` `ThemeManager` `ThemeOverrides` | `10-theme.md` |
| 给自定义布局加动效 | `TransitionBehavior` 等附加行为、`AnimationService` | `11-animation.md` |
| 组合成完整业务页面（列表页、弹窗编辑、抽屉、主壳…） | 上述多个组件 | `20-recipes.md` |
| 报错 / 行为不符预期 | — | `21-pitfalls-and-troubleshooting.md` |

---

## 五、全局约定（一致性的来源）

1. **外观定制 = 语义伪类 + 主题令牌，不要覆盖组件模板。** 每个组件都暴露伪类（如 `:variant-primary`、`:size-lg`、`:loading`、`:disabled`），各组件的伪类清单见对应分册；伪类必须带冒号前缀（Avalonia 语法）。要改颜色/尺寸优先改令牌，而不是塞 `Background="Red"`。
2. **令牌命名规则**（在自定义主题或样式里引用）：

   | 形态 | 例子 | 用途 |
   |---|---|---|
   | `Av.Color.<语义>.<档>` | `Av.Color.Primary.500` | 语义色（50~900 十档） |
   | `Av.Brush.<语义>.<档>` / `Av.Brush.<组件>.<语义>` | `Av.Brush.Primary.500`、`Av.Brush.Empty.Icon` | 画刷 |
   | `Av.Double.<组件>.<语义>` | `Av.Double.ButtonIconGap.MD` | 尺寸/间距 |
   | `Av.FontFamily.<语义>` / `Av.FontSize.*` | `Av.FontFamily.Base` | 字体 |
   | `Av.Transition.<名称>` | `Av.Transition.Button.Press` | 过渡（`Kind:Duration:Easing`） |

   引用一律用 `{DynamicResource 键全名}`（动态才能换肤即时生效）。
3. **字体**：Av 组件自身字体由 `Av.FontFamily.*` 令牌驱动；**壳内普通 `TextBlock`/`TextBox` 不会自动跟**，要在 `App.axaml` 加一条全局 `Style` 统一（推荐回退链 `Microsoft YaHei UI, Noto Sans SC, Segoe UI, Arial, sans-serif`）。
4. **明暗切换**：`AvDesignHost.SetThemeVariant(isDark)` 一行即可；自己重建主题时要遵守顺序（见 `10-theme.md` 第三节）。
5. **动效可降级**：`ThemeManager.Instance.MotionScale`（0 = 禁用动画，1 = 正常）供无障碍/低配降级；`SetMotionScale` 后需重新 `Apply` 才立即生效。
6. **图标**：组件图标的三个通道 `GeometryIcon`（矢量几何）/ `ImageIcon`（位图）/ `Glyph`（字形）。数据层只存图标名时，用 `Av.Theme.Icons.IconKeyConverter.Instance` 映射到主题几何键 `Av.Geometry.Icon.{首字母大写图标名}`（`"lock"` → `Av.Geometry.Icon.Lock`）；键不存在时转换器返回 `null`（不抛异常，图标静默不显示）。

   ```xml
   xmlns:icons="clr-namespace:Av.Theme.Icons;assembly=Av.Theme"
   <av:AvButton Content="锁定" GeometryIcon="{Binding IconName, Converter={x:Static icons:IconKeyConverter.Instance}}" />
   ```
7. **服务型组件（Toast / Notification / Dialog / Drawer）必须先初始化**：在主窗口 `Opened` 里调 `XxxService.Initialize(this)`（`TopLevel`），否则调用服务会抛 `InvalidOperationException`。弹层容器由服务自建并挂到窗口 `OverlayLayer`，**不需要**也不应该在 XAML 里再声明宿主；调用方式见 `08-feedback.md`。
8. **不要自己搭弹层/加载遮罩**：库已提供 `AvDialog`/`AvDrawer`/`AvLoading`（附加属性可给任意控件叠加载态），用它们而不是手写 `Popup`/`ZIndex` 覆盖层。

---

## 六、交付前自检清单

写完后逐条过一遍：

- [ ] `TargetFramework` 是 `net10.0`，且引用了 `Av.Design` 单包
- [ ] `App.axaml.cs` 里有且只有一处 `AvDesignHost.Configure()`，位于 `base.OnFrameworkInitializationCompleted()` 之前
- [ ] `App.axaml` 里没有残留的组件 `<StyleInclude>`，且 `RequestedThemeVariant` 是显式 `Light`/`Dark`
- [ ] XAML 里只有 `xmlns:av="https://av.design/ui"`，没有 `clr-namespace:…;assembly=Av.X` 形式的 UI 命名空间
- [ ] 每个 `<av:…>` 元素名都在第三节对照表里；特别是 `Select`/`Form`/`FormItem`/`DataGrid`/`Tree`/`Column` **没有** `Av` 前缀
- [ ] 用 `x:Static` 引用的枚举/未注册类型，都补了对应的 `clr-namespace:` 声明（根命名空间即 UI 命名空间的组件除外）
- [ ] 用到的属性名都能在 `documentation/api/Av.<组件>.md`（或本 skill 分册）里查到
- [ ] 外观定制走伪类/令牌，没有靠覆盖模板或硬编码颜色来"修"观感
- [ ] 命令绑定用 `Command`（不是 `Click`），并说明 VM 侧 `ICommand` 的来源；需要禁用态时用 `IsEnabled` 或命令内部判断
- [ ] 异步操作有加载态（`AvLoading` 附加属性 / 按钮 `IsLoading`）与失败反馈（`ToastService`/`NotificationService`/`AvAlert`）
- [ ] 四个服务（Dialog/Drawer/Toast/Notification）已在主窗口 `Opened` 里 `Initialize(topLevel)`
- [ ] 列表页有"加载中 / 有数据 / 空数据"三态，空态用 `AvEmpty`

---

## 来源

`Av.Design/README.md`、`Av.Design/documentation/index.md`、`Av.Design.Templates/README.md`、`Gallery/README.md`、`documentation/api/Av.Design.md`、`documentation/api/Av.Theme.md`、各组件 `AvaloniaXmlns.cs`（元素名与命名空间注册的核实依据）。
