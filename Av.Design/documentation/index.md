# Av.Design 文档索引

本目录随 `Av.Design` NuGet 包一起分发。**面向两类读者**：使用组件库的开发者，以及替你写代码的 AI 编码助手。

> **给 AI 编码助手**：不要反编译 `Av.Design` 引用的程序集。本目录已包含全部公开 API 的类型、成员、签名与语义说明——
> 先读本页，再按需读 `api/<组件>.md`，就能准确使用这套组件库。

---

## 一、目录结构

| 路径 | 内容 | 怎么用 |
|---|---|---|
| `api/_index.md` | 40 个组件程序集的索引（类型数 / 文档条目数） | 定位组件对应哪份文档 |
| `api/Av.<组件>.md` | 该组件的**全部公开类型与成员**：属性表（名称/类型/访问/说明）、事件、方法、字段、依赖属性字段、枚举值 | 写代码前查准确成员名与签名 |
| `guides/theme-customization.md` | 自定义主题 / 换主色 / 主题编辑器怎么做（底层机制与各种写法） | 需要改主题、动态换肤时读 |
| `guides/user-theme.md` | **把主题编辑器导出的 `*.user.toml` 用到项目里**：目录约定、csproj、启动一行接入、明暗切换、常见问题 | 已经调好主题、要落到业务项目时读 |

包的入口 README 在包根目录（`README.md`），讲的是安装与 5 分钟上手。

---

## 二、这套组件库的约定（写代码前先记住）

1. **引导只写一行**：`App.axaml.cs` 的 `OnFrameworkInitializationCompleted` 里调用 `AvDesignHost.Configure()`（`base` 之前）。
   它合并全部组件样式、应用随包内置的默认主题、初始化动画。**不需要**自己写 `<StyleInclude>`，也**不需要**在项目里放 `.toml` 主题文件。
2. **命名空间只有一个**：XAML 里 `xmlns:av="https://av.design/ui"`，39 个组件的控件都在这一个命名空间下（`<av:AvButton/>`、`<av:Form/>`、`<av:DataGrid/>`…）。不要写 `clr-namespace:Av.X.Controls;assembly=Av.X`。
3. **目标框架必须是 `net10.0`**——本包只提供这一个 TFM。
4. **明暗切换**：`AvDesignHost.SetThemeVariant(bool isDark)`。
5. **样式定制走伪类**：每个组件都暴露语义化伪类（如 `:variant-primary`、`:size-lg`、`:loading`），各组件文档的"备注"里列全了。定制外观优先用伪类 + 主题令牌，不要覆盖组件模板。
6. **主题令牌命名**：`Av.<类型>.<组件>.<语义>`，例如 `Av.Brush.Primary.500`、`Av.Double.ButtonIconGap.MD`、`Av.FontFamily.Base`。

---

## 三、常见任务 → 读哪里

| 想做的事 | 读 |
|---|---|
| 用某个组件（属性、事件、默认值） | `api/Av.<组件>.md` |
| 查某个组件有什么视觉变体/尺寸/状态 | 该组件文档里**类的"备注"**（伪类清单） |
| 找某个组件的完整 XAML 用法 | 该组件文档的**"示例"**；更完整的见 `av-gallery` 示例工程（见下） |
| 换主题色 / 做主题切换 / 主题编辑器 | `guides/theme-customization.md` |
| **把编辑器调好的主题用到自己的项目**（`*.user.toml` 放哪、怎么接） | `guides/user-theme.md` |
| 表单校验、Form/FormItem 组合 | `api/Av.Form.md` + `api/Av.FormItem.md` |
| 表格/树的列定义 | `api/Av.Columns.md`（`DataGrid` 与 `Tree` 共用列系统） |
| 加载遮罩（给任意控件叠 loading） | `api/Av.Loading.md`（`AvLoading.IsLoading` 附加属性） |
| 通知/弹窗/抽屉/Toast | `api/Av.Notification.md`、`api/Av.Dialog.md`、`api/Av.Drawer.md`、`api/Av.Toast.md` |

---

## 四、想要能跑的完整示例

装模板包 `Av.Design.Templates` 后：

```bat
dotnet new av-gallery -o MyGallery   :: 40+ 个组件演示页 + 主题编辑器的完整可运行工程
dotnet new av-app -o MyApp           :: 最小应用骨架（导航壳 + 两页示例）
```

`av-gallery` 是**真实可运行的示例工程源码**：每个组件一个页面，把该组件的主要属性/变体/交互都摆出来了，可以直接照抄或改造成业务页面。要看效果也可以直接 `dotnet run`。

---

## 五、已知缺口（诚实标注）

- 生成式 API 参考中，**少数成员的"说明"列可能为空**——它们是没有 XML 摘要的公开成员（主要是 `Av.Animation` 的扩展机制内部类型，以及个别未补注释的方法）。这些成员是面向二次开发的扩展点，日常使用不会碰到。
- 使用文档目前集中在**约定与主题**（本页 + `guides/`），没有为 40 个组件各写一篇"教程"：每个组件文档里的**示例**与**备注（伪类）**已覆盖用法要点，更完整的用法以 `av-gallery` 示例工程为准。
