# Av.Design

Avalonia UI 政企业务组件库

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-brightgreen.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.x-brightgreen.svg)](https://avaloniaui.net/)

Av.Design 是一个基于 Avalonia UI 框架的政企业务组件库，以**单个 NuGet 包**分发 39 个组件程序集与内置默认主题（TOML 设计令牌驱动），适用于构建企业级桌面应用。消费方无需自己准备主题文件、无需手工注册组件样式，一行 `AvDesignHost.Configure()` 全库可用。

**在线示例（Web 版）**：<https://freetimeworker.github.io/av.design/> —— 41 个组件演示页，支持明暗主题切换。

## 特性

- **39 个组件程序集**：覆盖表单、表格、导航、反馈、日期时间等常见业务场景
- **声明式动画**：基于令牌系统的声明式过渡动画
- **主题定制**：内置明 / 暗两套主题，支持切换主题变体、主色定制与 `*.user.toml` 增量覆盖
- **无障碍与键盘**：基础语义与键盘交互，持续补齐中
- **AI 使用指南**：随包附带文本化文档与 Qwen Code skill

## 组件列表（39）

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

## 快速开始

### 最快路径：用模板一键生成骨架

```bash
dotnet new install Av.Design.Templates
dotnet new av-app -o MyApp
cd MyApp
dotnet run
```

生成的项目已接好组件样式、默认主题与明暗切换，含导航壳与两页示例。下面的 1/2/3 步是**手工接入既有项目**的做法。

### 1. 安装 NuGet 包

```bash
dotnet add package Av.Design
```

> 消费方项目必须是 `net10.0`。包与模板由团队内网 BaGet 私服分发（同时镜像 Avalonia、ReactiveUI、Tomlyn 等上游依赖），包源配置见 [Av.Design/README.md](Av.Design/README.md)。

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

`Configure()` 幂等，且必须在 `base` 之前、窗口创建之前调用。`App.axaml` 不需要再 `<StyleInclude>` 组件样式，默认主题随包分发；只需按需声明 `RequestedThemeVariant`（如 `Light` / `Dark`）。

### 3. 使用组件（`MainWindow.axaml`）

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:av="https://av.design/ui"
        Title="Av.Design 示例">
    <StackPanel Margin="20" Spacing="12">
        <av:AvButton Content="提交" Variant="Primary" Size="Lg" />
        <av:AvTextBox Watermark="请输入名称" />
        <av:AvSelect ItemsSource="{Binding Items}" />
    </StackPanel>
</Window>
```

`Av.Design` 下所有组件的 XAML 命名空间统一为 `https://av.design/ui`（不要与 `https://github.com/avaloniaui` 混用）。

## 项目结构

```
av-design/
├── Av.Design/              # 单包入口（AvDesignHost）、包内文档与 API 参考
├── Av.*/                   # 39 个组件程序集工程（如 Av.Button、Av.Select、Av.DataGrid）
├── Av.*.Tests/             # 各组件单元测试
├── Av.Design.Skill/        # AI 编码助手使用指南（Qwen Code skill）
├── Av.Design.Templates/    # dotnet new 项目模板（av-app / av-gallery）
├── Gallery/                # 完整示例工程（41 个演示页 + 主题编辑器）
├── Themes/                 # 默认主题 TOML 设计令牌
├── scripts/                # 一键校验脚本
└── README.md
```

## 动画系统

Av.Animation 提供声明式过渡动画：

```xml
<Button classes.ripple="Av.Transition.press"
         classes.scale="Av.Transition.hover">
  Hover Me
</Button>
```

可用过渡类型：
- `press` / `release` - 按下/释放
- `hover` / `hover-out` - 悬停
- `ripple` - 波纹效果
- `wave` - 波动效果
- `pulsate` - 脉冲效果

## 主题定制

### 切换明暗主题

```csharp
// 切换到深色主题
AvDesignHost.SetThemeVariant(isDark: true);

// 切换到浅色主题
AvDesignHost.SetThemeVariant(isDark: false);
```

### 使用自定义主题

在 `av-gallery` 的「主题编辑器」里调好主题并导出 `*.user.toml`，放进项目的 `Themes/` 目录，启动时一行接入：

```csharp
AvDesignHost.Configure();

var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
var userTheme = Directory.Exists(themeDir)
    ? Directory.EnumerateFiles(themeDir, "*.user.toml").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault()
    : null;
if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
```

之后 `AvDesignHost.SetThemeVariant(isDark)` 切明暗会自动带上这份覆盖。完整说明见包内 [`documentation/guides/user-theme.md`](Av.Design/documentation/guides/user-theme.md) 与 [`documentation/guides/theme-customization.md`](Av.Design/documentation/guides/theme-customization.md)。

## 文档

详细文档见 [Av.Design/README.md](Av.Design/README.md) 与 [documentation/index.md](Av.Design/documentation/index.md)，组件使用速查见 [Av.Design.Skill](Av.Design.Skill/) 目录：

- [组件速查指南](Av.Design.Skill/references/00-type-inventory.md)
- [接入与全局约定](Av.Design.Skill/references/01-setup-and-conventions.md)
- [输入类控件](Av.Design.Skill/references/02-input-controls.md)
- [日期时间控件](Av.Design.Skill/references/03-date-controls.md)
- [数据选择控件](Av.Design.Skill/references/04-select-and-dropdown.md)
- [表单与校验](Av.Design.Skill/references/05-form.md)
- [数据展示](Av.Design.Skill/references/06-data-display.md)
- [导航控件](Av.Design.Skill/references/07-navigation.md)
- [反馈组件](Av.Design.Skill/references/08-feedback.md)
- [状态与布局](Av.Design.Skill/references/09-status-and-layout.md)
- [主题定制](Av.Design.Skill/references/10-theme.md)
- [动画系统](Av.Design.Skill/references/11-animation.md)

## 开发模板

使用 Av.Design 模板快速创建项目：

```bash
dotnet new install Av.Design.Templates
dotnet new av-app -o MyApp
```

## 开发校验

提交前可运行一键校验（还原/构建 → 全量测试 → 文档注释门禁 → 打包并检查 nupkg）：

```bash
bash scripts/verify.sh
```

Windows（PowerShell 7+）：

```powershell
pwsh scripts/verify.ps1
```

CI 配置位于 `.github/workflows/ci.yml`（GitHub Actions）与 `.workflows/verify.yml`（Gitee Go），均调用同一份 `scripts/verify.sh`。

## 系统要求

- .NET 10.0+
- Avalonia UI 12.x

## 许可证

MIT License

## 相关链接

- [在线示例（Web 版）](https://freetimeworker.github.io/av.design/)
- [官方文档](https://av.design)
- [Avalonia UI](https://avaloniaui.net/)
- [Gitee 仓库](https://gitee.com/zzf_1/av.-design)
