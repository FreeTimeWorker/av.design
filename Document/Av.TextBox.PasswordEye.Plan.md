# Av.TextBox 密码眼睛图标 & 文字拖选 修改计划

> **文档版本**: v1.0.0
> **创建日期**: 2026-07-02
> **状态**: 进行中
> **相关组件**: `Av.TextBox`
> **上级文档**: [Av.TextBox.md](./Av.TextBox.md)

---

## 1. 修改背景

用户反馈：
1. 密码框右侧"眼睛"图标目前只有一种形态（睁开），切换密码可见性时视觉上无区分。需要改为「闭合眼」+「睁开眼」两种图标，通过 `ToggleButton.IsChecked` 切换显示。
2. 图标本身需要是**方形**外框，眼睛几何形状在图标水平/垂直方向都要严格居中。
3. `AvTextBox` 中的文本目前无法可靠地进行「拖动选择」，需要修复为可拖选。

## 2. 项目基本约定（复制引用）

- **文档优先**: 任务开始前先写计划文档，子任务拆分为单回合可完成的单元
- **UI 库**: Avalonia，控件模板位于 `Av.TextBox/Themes/TextBox.Template.axaml`
- **对齐规则**: 参考 `feedback_textbox_alignment.md`——垂直居中需三管齐下（父容器有高度 + 元素自身 `VerticalAlignment=Center` + 容器型元素额外 `VerticalContentAlignment=Center`）

## 3. 涉及文件

| 文件 | 类型 |
|------|------|
| `Av.TextBox/Themes/TextBox.Template.axaml` | 修改（模板：PasswordToggle 结构 + TextPresenter 对齐） |
| `Av.TextBox/Themes/TextBox.States.axaml` | 修改（新增 `:checked` 时切换两个图标的显隐） |

## 4. 子任务清单

### T1. 眼睛图标：改为闭合/睁开双图标（方形 + 几何居中） `[x]`

- **前置条件**: 已阅读 `TextBox.Template.axaml` L86-106 中的 `PART_PasswordToggle`
- **涉及文件**: `TextBox.Template.axaml`
- **实现目标**:
  - `PART_PasswordToggle` 内容由 单个 `Path` 改为 一个 `Grid`（作为方形容器），内部放置两个 `Path`：
    - `PART_EyeClosed`（默认可见，密码遮蔽状态：`IsChecked=False`）
    - `PART_EyeOpen`（默认隐藏，明文状态：`IsChecked=True` 时显示）
  - 图标外框为 16×16 方形（`Width=Height=16`），Path 用 `Stretch="Uniform"` 保证眼睛几何在方形内水平垂直居中
  - 两个 Path 都设置 `HorizontalAlignment="Center" VerticalAlignment="Center"`
  - 关键 SVG 路径设计（16×16 视口，几何位于 (1,4)-(15,12) 区域，中心为 (8,8)）：
    - 闭合眼：一条弧线 + 三条小睫毛线（表示眯眼状态）
    - 睁开眼：椭圆外框 + 内圆瞳孔
- **验收标准**:
  - 密码框默认显示「闭合眼」
  - 点击图标后切换为「睁开眼」，同时文本明文显示
  - 图标外框看起来是正方形，眼睛几何在方形内明显居中，不偏移

### T2. States 样式：`:checked` 切换双图标显隐 `[x]`

- **前置条件**: T1 已完成
- **涉及文件**: `TextBox.States.axaml`
- **实现目标**:
  - 默认状态 `PART_EyeClosed.IsVisible=True`、`PART_EyeOpen.IsVisible=False`
  - `ToggleButton#PART_PasswordToggle:checked` 状态下反转：EyeClosed 隐藏、EyeOpen 显示
- **验收标准**: 切换时两个图标严格互斥；无过渡闪烁

### T3. 文本拖选修复 `[x]`

- **前置条件**: 已阅读 `TextBox.Template.axaml` L141-165 中的 TextPresenter Grid 结构
- **涉及文件**: `TextBox.Template.axaml`
- **实现目标**:
  - `PART_TextPresenter` 由 `VerticalAlignment="Center"` 改为 `VerticalAlignment="Stretch"`，让其充满整个输入行的可用区域，保证鼠标点击到输入行任意 y 坐标都命中 TextPresenter，从而正确产生 caret 定位和拖动选区
  - 保持 `VerticalContentAlignment="Center"`（由 `TextBox.Base.axaml` 提供），让文本行仍视觉居中
- **验收标准**:
  - 单击输入框任意位置能定位光标
  - 从任意位置按下鼠标拖动，能连续选中文本（不因光标未初次落在文字上而失效）
  - 双击选词、三击选行仍正常

## 5. 全局验收

- Demo 页面（`TextBoxDemo`）中 `InputType=Password` 与 FormItem 中的「密码」两个密码框：
  - 默认呈现闭合眼图标
  - 点击后眼睛切换为睁开状态且文本可见
  - 图标视觉方正、眼睛部分严格居中
- 所有 `AvTextBox` 输入框：单行/多行/密码/邮箱下均可通过鼠标拖动选择文字

## 6. 完成情况

- T1 [x] 眼睛图标改双 Path（闭眼默认 + 睁眼 `:checked`），16×16 方形容器 + `Stretch=Uniform` 保证几何居中
- T2 [x] `TextBox.States.axaml` 新增 `:checked` 状态下互斥显隐规则（后代选择器直接选中 Path，不用第二次 `/template/`）
- T3 [x] `TextPresenter` `VerticalAlignment` 由 Center 改为 Stretch，撑满输入行以修复拖选失效
- 编译 [x] Av.TextBox / Design 主项目 0 错误

### 遇到的坑
- `TextPresenter` 上没有 `VerticalContentAlignment` 属性（AVLN2000 编译报错），去掉该 setter；视觉居中由 `TextBox.Base.axaml` 中控件级 `VerticalContentAlignment=Center` 继承生效

