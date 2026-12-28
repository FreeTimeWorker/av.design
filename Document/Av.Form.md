# Av.Form 与 Av.FormItem 组件文档

## 1. 概述

Av.Form 和 Av.FormItem 是 Avalonia UI 框架下的一套完整的表单控件系统，提供响应式布局、表单验证、自动绑定、本地化和主题支持等核心功能。

**架构设计：**

- **Av.Form** 继承自 `TemplatedControl`，作为响应式网格容器管理所有 `Av.FormItem` 子元素。命名空间：`Av.Form.Controls`
- **Av.FormItem** 继承自 `ContentControl`，负责单个表单项的渲染与验证。命名空间：`Av.FormItem.Controls`

Form 通过 `Grid` 布局引擎动态调整列数和布局模式，根据窗口宽度自动切换断点，实现完整的响应式表单体验。

---

## 2. Form 组件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `LabelWidth` | `GridLength` | `120` | 统一标签宽度，所有子项继承此值 |
| `LayoutMode` | `FormItemLayoutMode` | `Horizontal` | 布局模式：水平或垂直 |
| `ValidationTiming` | `ValidationTiming` | `OnInput` | 验证触发时机 |
| `LabelHorizontalAlignment` | `HorizontalAlignment` | `Left` | 标签水平对齐方式 |
| `LabelVerticalAlignment` | `VerticalAlignment` | `Center` | 标签垂直对齐方式 |
| `ContentHorizontalAlignment` | `HorizontalAlignment` | `Stretch` | 内容区域水平对齐方式 |
| `ContentVerticalAlignment` | `VerticalAlignment` | `Stretch` | 内容区域垂直对齐方式 |
| `Columns` | `int` | `1` | 基础列数，取值范围 1-24 |
| `ResponsiveColumns` | `string` | `"XS=1,SM=2,MD=3,LG=4,XL=6"` | 响应式列数配置 |
| `CurrentBreakpoint` | `ResponsiveBreakpoint` | `MD` | 只读 DirectProperty，当前断点 |
| `CurrentColumns` | `int` | — | 只读 DirectProperty，当前列数 |
| `Items` | `AvaloniaList<Control>` | — | `[Content]` 属性，包含所有子控件 |

### Form 事件

| 事件名 | 参数类型 | 说明 |
|--------|----------|------|
| `LayoutChanged` | `LayoutChangedEventArgs` | 布局变化时触发。参数：`OldColumns`, `NewColumns`, `OldBreakpoint`, `NewBreakpoint`, `WindowWidth` |
| `ValidationCompleted` | `ValidationCompletedEventArgs` | 验证完成时触发。参数：`Result` |

### Form 方法

| 方法名 | 返回值 | 说明 |
|--------|--------|------|
| `ValidateAsync()` | `Task<ValidationResult>` | 异步验证所有 FormItem，返回完整验证结果 |
| `Validate()` | `ValidationResult` | 同步验证所有 FormItem |
| `GetFormItems()` | `IEnumerable<FormItem>` | 获取所有 FormItem 子元素 |
| `GetFormItem(string name)` | `FormItem?` | 按名称查找指定 FormItem |
| `InvalidateLayout()` | `void` | 强制重新计算布局 |

---

## 3. FormItem 组件属性

| 属性名 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| `Label` | `string` | — | 标签文本 |
| `LabelWidth` | `GridLength` | `Auto` | 标签宽度，`Auto` 时继承 Form 的设置 |
| `IsRequired` | `bool` | `false` | 是否必填 |
| `ActualIsRequired` | `bool` (readonly) | — | 直接属性，综合 `IsRequired` 和类型可空性推断的结果 |
| `ErrorMessage` | `string` | — | 验证错误信息 |
| `LayoutMode` | `FormItemLayoutMode` | `Horizontal` | 布局模式，继承 Form 设置 |
| `ValidationTiming` | `ValidationTiming` | `OnInput` | 验证时机，继承 Form 设置 |
| `EnableValidation` | `bool` | `true` | 是否启用验证 |
| `CustomValidator` | `Func<object?, string?>` | — | 自定义验证器函数 |
| `LabelHorizontalAlignment` | `HorizontalAlignment` | `Left` | 标签水平对齐方式 |
| `LabelVerticalAlignment` | `VerticalAlignment` | `Center` | 标签垂直对齐方式 |
| `ContentHorizontalAlignment` | `HorizontalAlignment` | `Stretch` | 内容水平对齐方式 |
| `ContentVerticalAlignment` | `VerticalAlignment` | `Stretch` | 内容垂直对齐���式 |
| `BindingPath` | `string?` | — | 绑定路径，设置后自动绑定到内部控件的 Value 属性 |

### FormItem 方法

| 方法名 | 返回值 | 说明 |
|--------|--------|------|
| `TriggerValidation()` | `(bool isValid, string? errorMessage)` | 触发表单验证，返回验证状态和错误信息 |
| `TriggerValidationAsync()` | `Task<(bool, string?)>` | 异步触发表单验证 |
| `Validate()` | `string?` | 执行验证，返回错误信息或 null |
| `ClearValidationError()` | `void` | 清除验证错误状态 |
| `SetValidationError(string)` | `void` | 手动设置验证错误信息 |

---

## 4. 枚举类型

### FormItemLayoutMode

| 值 | 说明 |
|----|------|
| `Horizontal` | 水平布局，标签在左侧，内容在右侧 |
| `Vertical` | 垂直布局，标签在内容上方 |

### ValidationTiming

| 值 | 说明 |
|----|------|
| `OnInput` | 输入时实时验证 |
| `OnBlur` | 失去焦点时验证 |

### ResponsiveBreakpoint

| 值 | 断点 | 说明 |
|----|------|------|
| `XS` | 0px+ | 超小屏 |
| `SM` | 576px+ | 小屏 |
| `MD` | 768px+ | 中屏 |
| `LG` | 992px+ | 大屏 |
| `XL` | 1200px+ | 超大屏 |

### FormValidationStatus

| 值 | 说明 |
|----|------|
| `Valid` | 验证通过 |
| `Invalid` | 验证失败 |
| `Pending` | 验证中 |
| `NotValidated` | 未验证 |

---

## 5. 响应式布局

Form 组件内置响应式网格系统，根据窗口宽度自动调整列数。

### 断点定义

| 断点 | 最小宽度 | 典型设备 |
|------|----------|----------|
| `XS` | 0px | 手机竖屏 |
| `SM` | 576px | 手机横屏 |
| `MD` | 768px | 平板 |
| `LG` | 992px | 小笔记本/桌面 |
| `XL` | 1200px | 大桌面显示器 |

### 配置响应式列数

通过 `ResponsiveColumns` 属性配置各断点下的列数，格式为 `断点=列数` 的逗号分隔字符串：

```xaml
<Av.Form ResponsiveColumns="XS=1,SM=1,MD=2,LG=3,XL=4">
    <!-- 超小屏: 1列, 小屏: 1列, 中屏: 2列, 大屏: 3列, 超大屏: 4列 -->
</Av.Form>
```

默认配置为 `XS=1,SM=2,MD=3,LG=4,XL=6`。

### 运行时断点切换

Form 在运行时监听窗口大小变化，自动切换断点和列数。每次切换触发 `LayoutChanged` 事件，携带旧/新断点和列数信息以及当前窗口宽度。

---

## 6. 属性继承机制

Form 组件的以下属性会自动级联到所有子 FormItem：

| 继承属性 | 继承规则 |
|----------|----------|
| `LabelWidth` | FormItem 的 `LabelWidth` 为 `Auto` 时，自动继承 Form ���值 |
| `LayoutMode` | FormItem 未显式设置时，继承 Form 的布局模式 |
| `ValidationTiming` | FormItem 未显式设置时，继承 Form 的验证时机 |
| `LabelHorizontalAlignment` | 继承 Form 的标签水平对齐 |
| `LabelVerticalAlignment` | 继承 Form 的标签垂直对齐 |
| `ContentHorizontalAlignment` | 继承 Form 的内容水平对齐 |
| `ContentVerticalAlignment` | 继承 Form 的内容垂直对齐 |

FormItem 可显式覆盖任何继承属性，优先级为：**FormItem 显式值 > Form 继承值 > 默认值**。

---

## 7. 表单验证系统

### 验证管道

验证执行按以下优先级顺序进行：

1. **CustomValidator**（最高优先级） — FormItem 设置的自定义验证函数优先执行，返回非空字符串表示验证失败
2. **DataAnnotations 验证** — 通过反射读取绑定属性的验证特性
3. **可空性检测** — 通过 `NullabilityInfoContext` 分析类型可空性，推断必填要求

### 支持的 DataAnnotations 特性

| 特性 | 说明 |
|------|------|
| `Required` | 必填验证 |
| `StringLength(int)` | 字符串长度限制 |
| `Range(min, max)` | 数值范围验证 |
| `RegularExpression(pattern)` | 正则表达式验证 |
| `EmailAddress` | 邮箱格式验证 |
| `Phone` | 电话��码格式验证 |
| `Url` | URL 格式验证 |
| `MinLength(int)` | 最小长度验证 |
| `MaxLength(int)` | 最大长度验证 |
| `CreditCard` | 信用卡号格式验证 |
| `Compare(propertyName)` | 与其他属性比较验证 |

### 验证结果模型

**ValidationResult**

| 字段 | 类型 | 说明 |
|------|------|------|
| `IsValid` | `bool` | 整体是否通过验证 |
| `Errors` | `List<ValidationError>` | 所有验证错误列表 |
| `ValidatedItemsCount` | `int` | 已验证的表单项数量 |
| `ElapsedMilliseconds` | `long` | 验证耗时（毫秒） |

**ValidationError**

| 字段 | 类型 | 说明 |
|------|------|------|
| `FieldName` | `string` | 字段名称 |
| `ErrorMessage` | `string` | 错误信息 |
| `FieldValue` | `object?` | 字段当前值 |
| `ErrorCode` | `string` | 错误代码 |

### 验证触发方式

- **OnInput 模式**：内容变更时实时触发验证
- **OnBlur 模式**：控件失去焦点时触发验证
- **手动触发**：调用 `Validate()`、`ValidateAsync()`、`TriggerValidation()` 方法
- **语言切换**：文化变更自动触发重新验证

---

## 8. 自动绑定

### BindingPath 机制

设置 `BindingPath` 属性后，FormItem 会自动将内部识别到的控件的 Value 属性绑定到指定路径：

| 内部控件 | 自动绑定的属性 |
|----------|----------------|
| `TextBox` / `AvTextBox` | `Text` |
| `ComboBox` | `SelectedItem` |
| `CheckBox` | `IsChecked` |
| `RadioButton` | `IsChecked` |
| `ToggleButton`（含 `AvSwitch`） | `IsChecked` |
| `DatePicker` / `AvDatePicker` | `SelectedDate` |
| `TimePicker` | `SelectedTime` |
| `NumericUpDown` / `AvNumberInput` | `Value` |
| `Slider` | `Value` |
| `AvDateRangePicker` | `StartDate` |
| `AvDateTimePicker` | `SelectedDateTime` |
| `AvTimePicker` | `SelectedTime` |
| `AvSelect` | 单选 `SelectedValue` / 多选 `SelectedValues` |

> `AvSelectTree` 是纯下拉面板，本身没有值属性；放在 `AvSelect` 的 `DropDownContent` 中时，由 `AvSelect` 行自动绑定（单选 `SelectedValue` / 多选 `SelectedValues`）。

### 使用方式

```xaml
<Av.FormItem Label="用户名" BindingPath="UserName">
    <TextBox />
</Av.FormItem>
```

等效于手动绑定 `Text="{Binding UserName}"`。

---

## 9. 本地化

### 本地化服务

系统提供两级本地化服务：

- **LocalizationService** — 基础本地化服务，基于 `ResourceManager` 实现
- **AdvancedLocalizationService** — 高级本地化服务，支持动态加载

### 支持的语言

| 语言代码 | 语言名称 |
|----------|----------|
| `en-US` | 美式英语 |
| `zh-CN` | 简体中文 |

### 验证消息本地化

所有验证错误消息均经过本地化处理，包括：

- 必填提示（"此字段为必填项" / "This field is required"）
- 长度限制提示
- 格式验证提示
- 自定义 DataAnnotations 错误消息

### 运行时语言切换

切换当前文化（`Culture`）后，所有 FormItem 自动重新验证并更新显示的错误消息，���需手动刷新。

---

## 10. 主题支持

### 三种内置主题

| 主题 | 说明 |
|------|------|
| **Light**（默认） | 浅色主题 |
| **Dark** | 深色主题 |
| **High Contrast** | 高对比度主题 |

### ThemeService

ThemeService 为单例服务，负责管理主题切换：

- 通过 `AvaloniaXamlLoader` 从 URI 加载对应资源字典
- 主题切换后自动应用全局样式变更

### FormItem 主题资源

| 资源键 | 说明 |
|--------|------|
| `LabelForeground` | 标签前景色 |
| `RequiredIndicatorForeground` | 必填指示器颜色 |
| `ErrorMessageForeground` | 错误信息颜色 |

### 输入框边框状态

| 状态 | 说明 |
|------|------|
| **normal** | 默认边框 |
| **disabled** | 禁用状态边框 |
| **focused** | 获得焦点边框 |
| **error** | 验证失败边框 |
| **success** | 验证通过边框 |
| **warning** | 警告状态边框 |

---

## 11. Grid 扩展属性

FormItem 支持通过附加属性控制网格布局行为：

| 附加属性 | 类型 | 默认值 | 说明 |
|----------|------|--------|------|
| `Grid.ColumnSpan` | `int` | `1` | 跨越列数 |
| `Grid.RowSpan` | `int` | `1` | 跨越行数 |
| `Grid.Column` | `int` | `0` | 指定起始列 |
| `Grid.Row` | `int` | `0` | 指定起始行 |

### 使用示例

```xaml
<Av.FormItem Grid.ColumnSpan="2" Label="备注">
    <TextBox TextWrapping="Wrap" AcceptsReturn="True" />
</Av.FormItem>
```

---

## 12. Form 修饰类

Form 组件提供三个内置 CSS 修饰类，用于快速切换布局风格：

### .compact

紧凑布局模式：

- `LabelWidth` 缩减至 `80`
- 内边距缩小
- 整体布局更紧凑

### .relaxed

宽松布局模式：

- `LabelWidth` 扩展至 `150`
- 内边距增大
- 整体布局更宽松

### .vertical

垂直布局模式：

- `LayoutMode` 切换为 `Vertical`
- 标签宽度占满整行
- 内容区域在标签下方

---

## 13. 使用示例

### 基础表单

```xaml
<Av.Form>
    <Av.FormItem Label="用户名">
        <TextBox />
    </Av.FormItem>
    <Av.FormItem Label="邮箱">
        <TextBox />
    </Av.FormItem>
    <Av.FormItem Label="密码">
        <PasswordBox />
    </Av.FormItem>
</Av.Form>
```

### 带验证的表单

```xaml
<Av.Form x:Name="MyForm"
         ValidationTiming="OnBlur"
         ValidationCompleted="OnValidationCompleted">
    <Av.FormItem Label="用户名" IsRequired="True">
        <TextBox BindingContext="{Binding UserName}"
                 Text="{Binding Text, UpdateSourceTrigger=LostFocus}" />
    </Av.FormItem>

    <Av.FormItem Label="邮箱" IsRequired="True">
        <TextBox Text="{Binding Email, UpdateSourceTrigger=LostFocus}" />
    </Av.FormItem>

    <Av.FormItem Label="年龄"
                 CustomValidator="{Binding AgeValidator}">
        <NumericUpDown Value="{Binding Age}" />
    </Av.FormItem>
</Av.Form>
```

代码中验证：

```csharp
var result = await MyForm.ValidateAsync();
if (!result.IsValid)
{
    foreach (var error in result.Errors)
    {
        Console.WriteLine($"{error.FieldName}: {error.ErrorMessage}");
    }
}
```

### 响应式表单

```xaml
<Av.Form Columns="2"
         ResponsiveColumns="XS=1,SM=1,MD=2,LG=4"
         LayoutChanged="OnLayoutChanged">
    <Av.FormItem Label="姓">
        <TextBox />
    </Av.FormItem>
    <Av.FormItem Label="名">
        <TextBox />
    </Av.FormItem>
    <Av.FormItem Label="邮箱">
        <TextBox />
    </Av.FormItem>
    <Av.FormItem Label="电话">
        <TextBox />
    </Av.FormItem>
</Av.Form>
```

### 多列布局

```xaml
<Av.Form Columns="3">
    <Av.FormItem Label="省份">
        <ComboBox ItemsSource="{Binding Provinces}" />
    </Av.FormItem>
    <Av.FormItem Label="城市">
        <ComboBox ItemsSource="{Binding Cities}" />
    </Av.FormItem>
    <Av.FormItem Label="区县">
        <ComboBox ItemsSource="{Binding Districts}" />
    </Av.FormItem>

    <!-- 跨越全部 3 列 -->
    <Av.FormItem Grid.ColumnSpan="3" Label="详细地址">
        <TextBox TextWrapping="Wrap" AcceptsReturn="True" />
    </Av.FormItem>
</Av.Form>
```

### 自定义验证器

```xaml
<Av.Form x:Name="RegisterForm">
    <Av.FormItem Label="用户名"
                 IsRequired="True"
                 CustomValidator="{Binding UsernameValidator}">
        <TextBox Text="{Binding UserName}" />
    </Av.FormItem>

    <Av.FormItem Label="密码" IsRequired="True">
        <PasswordBox Password="{Binding Password}" />
    </Av.FormItem>

    <Av.FormItem Label="确认密码"
                 IsRequired="True"
                 CustomValidator="{Binding PasswordConfirmValidator}">
        <PasswordBox Password="{Binding ConfirmPassword}" />
    </Av.FormItem>
</Av.Form>
```

```csharp
// ViewModel 中的自定义验证器
public Func<object?, string?> UsernameValidator
{
    get
    {
        return (value) =>
        {
            var input = value?.ToString();
            if (string.IsNullOrEmpty(input))
                return "用户名不能为空";
            if (input.Length < 3)
                return "用户名至少需要 3 个字符";
            if (input.Length > 20)
                return "用户名不能超过 20 个字符";
            if (!Regex.IsMatch(input, @"^[a-zA-Z0-9_]+$"))
                return "用户名只能包含字母、数字和下划线";
            return null; // 验证通过
        };
    }
}

public Func<object?, string?> PasswordConfirmValidator
{
    get
    {
        return (value) =>
        {
            if (value?.ToString() != Password)
                return "两次输入的密码不一致";
            return null;
        };
    }
}
```
