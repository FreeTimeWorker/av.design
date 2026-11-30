# Av.Design

 Avalonia UI 政企业务组件库

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-brightgreen.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.x-brightgreen.svg)](https://avaloniaui.net/)

Av.Design 是一个基于 Avalonia UI 框架的政企业务组件库，提供 40+ 高质量业务组件，适用于构建企业级桌面应用。

## 特性

- **40+ 业务组件**：覆盖表单、表格、导航、反馈、日期时间等常见业务场景
- **声明式动画**：基于令牌系统的声明式过渡动画
- **主题定制**：支持明暗主题切换、主色定制
- **完善的无障碍支持**：内置屏幕阅读器支持
- **TypeScript 风格技能文档**：组件使用速查指南

## 组件列表

### 表单控件

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| AvButton | Av.Button | 按钮，支持变体、尺寸、图标、加载状态 |
| AvTextBox | Av.TextBox | 文本输入框 |
| AvNumberInput | Av.NumberInput | 数字输入 |
| AvCheckBox / AvCheckBoxGroup | Av.CheckBox | 单选/复选框及组 |
| AvRadioButton / AvRadioGroup | Av.RadioButton | 单选按钮及组 |
| AvSwitch | Av.Switch | 开关 |
| AvSlider / AvRangeSlider | Av.Slider | 滑块 |

### 日期时间

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| AvDatePicker | Av.DatePicker | 日期选择器 |
| AvDateRangePicker | Av.DatePicker | 日期范围选择器 |
| AvDateTimePicker | Av.DatePicker | 日期时间选择器 |
| AvTimePicker | Av.TimePicker | 时间选择器 |
| AvCalendarPanel | Av.DatePicker | 日历面板 |
| AvTimePanel | Av.DatePicker | 时间选择面板 |

### 数据展示

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| AvDataGrid | Av.DataGrid | 数据表格，支持虚拟化、排序、选择 |
| AvTree | Av.Tree | 树形控件 |
| Column / SelectionColumn | Av.Columns | 表格列定义 |
| AvCard | Av.Card | 卡片，支持折叠动画 |
| AvBreadcrumb | Av.Breadcrumb | 面包屑导航 |

### 选择控件

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| Select | Av.Select | 下拉选择 |
| AvSelectTable | Av.SelectTable | 下拉表格选择 |
| AvSelectTree | Av.SelectTree | 下拉树选择 |
| AvDropdown | Av.Dropdown | 下拉菜单 |

### 表单布局

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| Form | Av.Form | 表单容器 |
| FormItem | Av.FormItem | 表单项 |

### 导航

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| AvNavMenu | Av.NavMenu | 侧边导航 |
| AvTopMenu | Av.TopMenu | 顶部导航 |
| AvTabs | Av.Tabs | 标签页 |
| AvSteps | Av.Steps | 步骤条 |
| AvPagination | Av.Pagination | 分页 |

### 反馈

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| AvDialog | Av.Dialog | 对话框 |
| AvDrawer | Av.Drawer | 抽屉 |
| AvAlert | Av.Alert | 警告提示 |
| AvNotification | Av.Notification | 通知 |
| AvToast | Av.Toast | 轻提示 |
| AvLoading | Av.Loading | 加载遮罩 |

### 状态与占位

| 组件 | 命名空间 | 说明 |
|------|----------|------|
| AvProgress | Av.Progress | 进度条 |
| AvSkeleton | Av.Skeleton | 骨架屏 |
| AvEmpty | Av.Empty | 空状态 |
| AvTag | Av.Marker | 标签 |
| AvBadge | Av.Marker | 徽标 |
| AvAvatar | Av.Marker | 头像 |
| AvDivider | Av.Divider | 分割线 |

## 快速开始

### 1. 安装 NuGet 包

```bash
dotnet add package Av.Design
```

### 2. 配置 App.axaml

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="YourApp.App"
             RequestedThemeVariant="Default">
  <Application.Styles>
    <StyleInclude Source="avares://Av.Design/Themes/Generic.axaml"/>
  </Application.Styles>
</Application>
```

### 3. 初始化 App.axaml.cs

```csharp
public override void OnFrameworkInitializationCompleted()
{
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
        desktop.MainWindow = new MainWindow();
    }
    base.OnFrameworkInitializationCompleted();
}
```

### 4. 使用组件

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:av="https://av.design/ui"
        Title="Av.Design 示例">
  <StackPanel Margin="20">
    <av:AvButton Content="点击我" Variant="Primary" />
    <av:AvTextBox Placeholder="请输入内容" />
    <av:AvDatePicker />
  </StackPanel>
</Window>
```

## 项目结构

```
av-design/
├── Av.Alert/              # 警告提示组件
├── Av.Animation/          # 动画系统
├── Av.Breadcrumb/         # 面包屑导航
├── Av.Button/             # 按钮组件
├── Av.Card/               # 卡片组件
├── Av.CheckBox/           # 复选框组件
├── Av.Columns/            # 表格列系统
├── Av.DataGrid/           # 数据表格
├── Av.DatePicker/         # 日期时间选择器
├── Av.Design/             # 主库入口
├── Av.Design.Skill/       # 使用指南技能
├── Av.Design.Templates/   # 项目模板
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
Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;

// 切换到浅色主题
Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
```

### 自定义主题

在 `App.axaml` 中引入自定义主题文件：

```xml
<Application.Styles>
  <StyleInclude Source="avares://YourApp/Themes/Custom.axaml"/>
</Application.Styles>
```

## 文档

详细使用文档请参考 [Av.Design.Skill](Av.Design.Skill/) 目录：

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

## 系统要求

- .NET 10.0+
- Avalonia UI 12.x

## 许可证

MIT License

## 相关链接

- [官方文档](https://av.design)
- [Avalonia UI](https://avaloniaui.net/)
- [Gitee 仓库](https://gitee.com/zzf_1/av.-design)