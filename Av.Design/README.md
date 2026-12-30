# Av.Design —— Avalonia 企业应用组件库

一套面向桌面业务系统的 Avalonia 组件库，以**单个 NuGet 包**分发：39 个组件程序集 + 内置默认主题（TOML 设计令牌驱动），无需自己准备主题文件、无需手工注册组件样式。

| 项 | 值 |
|---|---|
| 包 ID | `Av.Design` |
| 目标框架 | **net10.0**（消费方项目也必须是 `net10.0`） |
| 主题 | 内置，随包分发（明 / 暗两套） |
| XAML 命名空间 | `https://av.design/ui` |
| 在线示例 | <https://freetimeworker.github.io/av.design/>（Web 版，41 个组件演示页） |

> **给编码助手（AI）**：本包内含**完整的文本化文档，不需要反编译**。
> 先读 [`documentation/index.md`](documentation/index.md)（使用约定 + 导航），再按需读
> `documentation/api/Av.<组件>.md`（该组件全部公开类型、成员、签名与说明）。
>
> **Qwen Code skill**：本包内置 `skill/` 目录（Av.Design 组件库完整使用指南，供 AI 编码助手调用）。
> 安装到 Qwen Code：消费项目 `dotnet add package Av.Design` 后，一行 PowerShell 即可：
> ```powershell
> $p = Get-ChildItem "$env:USERPROFILE\.nuget\packages\av.design" -Directory | Sort-Object Name -Descending | Select-Object -First 1; $s = Join-Path $p.FullName "skill"; if (Test-Path $s) { Copy-Item $s "$env:USERPROFILE\.qwen\skills\av-design" -Recurse -Force; Write-Host "✅ av-design skill $($p.Name) installed" } else { Write-Host "❌ skill/ not found in package $($p.Name)" }
> ```

---

## 一、5 分钟上手

### 最快路径：用模板一条命令生成骨架

```bat
dotnet new install Av.Design.Templates
dotnet new av-app -o MyApp
cd MyApp
dotnet run
```

生成的项目已接好组件样式、默认主题与明暗切换，含导航壳与两页示例，可直接在其上开发。
下面的 1/2/3 步是**手工接入既有项目**的做法（模板生成的项目已省略这些步骤）。

### 1. 添加包

```bat
dotnet add package Av.Design
```

> 包来自团队内网 BaGet 私服。该私服同时镜像了 Avalonia、ReactiveUI、Tomlyn 等上游依赖（已实测），因此**只需配置这一个源**就能完成还原。
> 私服是 HTTP 源，需在 `nuget.config` 里对该源设置 `allowInsecureConnections="true"`（NuGet 6.8+）。地址与配置样例见团队内部文档 / 私服首页。

### 2. 一行引导（`App.axaml.cs`）

```csharp
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Av.Design;                      // ← 加这行

namespace MyApp;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        AvDesignHost.Configure();     // ← 唯一必写的一行：合并全部组件样式 + 应用默认主题 + 初始化动画

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();

        base.OnFrameworkInitializationCompleted();
    }
}
```

`Configure()` 幂等，且必须在上面的位置调用（`base` 之前、窗口创建之前）。

### 3. 用组件（`MainWindow.axaml`）

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:av="https://av.design/ui">
    <StackPanel Margin="20" Spacing="12">
        <av:AvButton Content="提交" Variant="Primary" Size="Lg" />
        <av:AvTextBox Watermark="请输入名称" />
        <av:AvSelect ItemsSource="{Binding Items}" />
    </StackPanel>
</Window>
```

`Av.Design` 下所有组件的 XAML 命名空间统一为 `https://av.design/ui`（不要与 `https://github.com/avaloniaui` 混用）。

---

## 二、主题与深色模式

默认主题随包分发，**不需要**在应用里放任何 `.toml` 文件。运行时主题从包内嵌入资源物化到 `%TEMP%\Av.Design\<包版本>`，不会写入应用目录（Program Files 只读部署也正常）。

- **跟随应用声明**：在 `App.axaml` 里设 `RequestedThemeVariant="Dark"`，`Configure()` 会读取并应用对应变体。
- **代码切换**：

```csharp
AvDesignHost.SetThemeVariant(isDark: true);
```

会按新变体重建整套主题字典并重同步动画。

- **字体**：Av 组件自身的字体由主题令牌（`Av.FontFamily.*`）驱动。壳内普通 `TextBlock` / `TextBox` 等需自行为应用统一字体，例如在 `App.axaml` 里加一条全局 `Style`（推荐回退链：`Microsoft YaHei UI, Noto Sans SC, Segoe UI, Arial, sans-serif`）。

### 用自己调好的主题（主题编辑器导出）

在 `av-gallery` 的「主题编辑器」里调好后导出 `*.user.toml`，放进项目的 `Themes/` 目录，启动时接一行即可：

```csharp
AvDesignHost.Configure();

var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
var userTheme = Directory.Exists(themeDir)
    ? Directory.EnumerateFiles(themeDir, "*.user.toml").OrderBy(f => f).FirstOrDefault()
    : null;
if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);   // 宿主记住覆盖，SetThemeVariant 切明暗自动保留
```

别忘在 csproj 里让主题文件跟随输出：`<None Update="Themes\**\*.user.toml" CopyToOutputDirectory="PreserveNewest" />`。
完整步骤（目录约定、手写格式、常见问题）见包内 [`documentation/guides/user-theme.md`](documentation/guides/user-theme.md)。

---

## 三、组件清单（39）

| 分类 | 组件 |
|---|---|
| 基础输入 | `AvButton` `AvTextBox` `AvNumberInput` `AvCheckBox` `AvRadioButton` `AvSwitch` `AvSlider` |
| 日期 | `AvDatePicker` |
| 数据选择 | `AvSelect` `AvSelectTable` `AvSelectTree` `AvDropdown` |
| 表单 | `AvForm` `AvFormItem` |
| 数据展示 | `AvDataGrid` `AvTree` `Columns`（列系统） `AvCard` |
| 导航 | `AvNavMenu` `AvTopMenu` `AvTabs` `AvBreadcrumb` `AvSteps` |
| 反馈 | `AvDialog` `AvDrawer` `AvToast` `AvNotification` `AvTooltip` `AvAlert` `AvLoading` |
| 状态与占位 | `AvProgress` `AvSkeleton` `AvEmpty` `AvMarker` |
| 布局装饰 | `AvDivider` |
| 分页 | `AvPagination` |
| 基础设施 | `Av.Theme`（主题系统） `Av.Animation`（声明式动画） |
| 开发工具 | `Av.Inspector`（可视树调试，环境变量 `AV_INSPECT_PORT` 触发，发布版不启动） |

---

## 四、常见问题

**Q：装包报"不支持的目标框架"。**
消费方项目必须是 `net10.0`。`Av.Design` 只提供这一个 TFM。

**Q：要不要自己建 `Themes/` 目录、自己 `<StyleInclude>` 各组件？**
不用。主题与样式注册都已收进 `AvDesignHost.Configure()`。仓库里的完整示例见 `Gallery/`（`av-gallery` 模板同源）。

**Q：启动报 `XamlLoadException: No precompiled XAML found for avares://Av.X/Themes/Generic.axaml`。**
多数情况不是 XAML 写错，而是本地缓存了同版本号的旧包，新组件的 dll 没进输出目录。执行：

```bat
dotnet restore --force
```

然后重新构建（必要时删除本项目 `obj/` 目录）。

**Q：升级组件库版本后要怎么处理？**
每次发布都会 bump 版本号，直接 `dotnet add package Av.Design` 升级即可，**无需**改 XAML 或主题文件。破坏性变更是极少数，会在该版本的 Release Notes 里说明。

**Q：想做成移动端 / 平板界面。**
组件库同一套代码支持自适应布局，壳与导航自行搭建。

---

## 五、反馈与获取帮助

- 组件缺失、行为异常、需要新属性：联系组件库维护者（软件部），或在团队仓库提 issue。
- 附带这几样信息能大幅加快定位：包版本号、`dotnet --version`、报错全文、最小复现 XAML。
