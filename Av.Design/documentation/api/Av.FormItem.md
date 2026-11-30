# Av.FormItem

## `Av.FormItem.Controls.FormItem`

> 类 · 继承自 `Avalonia.Controls.ContentControl`

表单项目控件，提供标准的表单布局和校验功能

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `LabelHorizontalAlignment` | `HorizontalAlignment` | get; set | Label水平对齐方式 |
| `LabelVerticalAlignment` | `VerticalAlignment` | get; set | Label垂直对齐方式 |
| `ContentHorizontalAlignment` | `HorizontalAlignment` | get; set | Content水平对齐方式 |
| `ContentVerticalAlignment` | `VerticalAlignment` | get; set | Content垂直对齐方式 |
| `Label` | `string` | get; set | 表单项目的标签文本 |
| `LabelWidth` | `GridLength` | get; set | 标签宽度 |
| `IsRequired` | `bool` | get; set | 是否必填项 |
| `ActualIsRequired` | `bool` | get | 获取实际的必填状态（考虑绑定值的可空性） |
| `ErrorMessage` | `string` | get; set | 错误消息 |
| `LayoutMode` | `FormItemLayoutMode` | get; set | 布局模式 |
| `ValidationTiming` | `ValidationTiming` | get; set | 校验时机 |
| `EnableValidation` | `bool` | get; set | 是否启用校验 |
| `BindingPath` | `string` | get; set | 绑定路径 |
| `ActualBinding` | `BindingBase` | get | 获取实际的绑定对象 |
| `CustomValidator` | `Func<object, string>` | get; set | 自定义校验函数 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `TriggerValidation()` | `ValueTuple<bool, string>` | 主动触发校验并更新错误状态 |
| `TriggerValidationAsync()` | `Task<ValueTuple<bool, string>>` | 主动触发校验并更新错误状态（FormItem.TriggerValidation 的 Task 形式，便于异步调用点 await）。 实现本身是同步的：内部直接调用 `Validate()`、写回 FormItem.ErrorMessage，再用 `Task.FromResult` 包装返回，不切线程、不产生真实异步等待。 `EnableValidation=false` 时短路返回 `(true, null)`，且不会清空已有 ErrorMessage。 |
| `ClearValidationError()` | `void` | 清除当前的错误状态 |
| `SetValidationError(string errorMessage)` | `void` | 设置自定义错误消息 |
| `Validate()` | `string` | 执行校验 |

**依赖属性字段**（14 个，均与同名属性一一对应）：`LabelProperty`、`LabelWidthProperty`、`IsRequiredProperty`、`ErrorMessageProperty`、`LayoutModeProperty`、`ActualIsRequiredProperty`、`ValidationTimingProperty`、`EnableValidationProperty`、`CustomValidatorProperty`、`LabelHorizontalAlignmentProperty`、`LabelVerticalAlignmentProperty`、`ContentHorizontalAlignmentProperty`、`ContentVerticalAlignmentProperty`、`BindingPathProperty`


## `Av.FormItem.Enums.FormItemLayoutMode`

> 枚举

表单项目布局模式

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 水平布局 - Label和内容在同一行 |
| `Vertical` | 1 | 垂直布局 - Label在上，内容在下 |


## `Av.FormItem.Enums.ValidationTiming`

> 枚举

校验时机

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `OnInput` | 0 | 输入时校验（实时校验） |
| `OnBlur` | 1 | 失去焦点时校验 |


## `Av.FormItem.Services.AdvancedLocalizationService`

> 类

高级本地化服务实现

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `CurrentCulture` | `CultureInfo` | get; set | 当前文化信息 |
| `SupportedCultures` | `CultureInfo[]` | get | 支持的文化列表 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `CultureChanged` | `EventHandler<CultureChangedEventArgs>` | 文化变更事件 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetString(string key)` | `string` | 获取本地化字符串 |
| `GetString(string key, object[] args)` | `string` | 获取格式化的本地化字符串 |
| `IsCultureSupported(CultureInfo culture)` | `bool` | 检查是否支持指定文化 |
| `SetCulture(CultureInfo culture)` | `void` | 设置文化 |


## `Av.FormItem.Services.CultureChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

文化变更事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldCulture` | `CultureInfo` | get | 变更前生效的文化信息（即服务内部记录的当前文化，可为 `null` 仅当实现未做过初始化）。 |
| `NewCulture` | `CultureInfo` | get | 变更后生效的文化信息。不一定是调用方请求的那个：若请求的文化不在 `SupportedCultures` 中，实现会先降级为精确匹配、再降级为同语言匹配（`GetBestMatchCulture`）。 |


## `Av.FormItem.Services.FormItemInitializer`

> 类 · 静态类

FormItem 组件初始化服务

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsInitialized` | `bool` | get | 检查是否已初始化 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(Application application, LocalizationOptions localizationOptions)` | `void` | 初始化 FormItem 组件 |
| `QuickInitialize(Application application)` | `void` | 快速初始化（使用默认配置） |
| `InitializeForChinese(Application application)` | `void` | 配置中文环境 |
| `Reset()` | `void` | 重置初始化状态（主要用于测试） |


## `Av.FormItem.Services.ILocalizationService`

> 接口

本地化服务接口

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `CurrentCulture` | `CultureInfo` | get; set | 当前文化信息 |
| `SupportedCultures` | `CultureInfo[]` | get | 支持的文化列表 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `CultureChanged` | `EventHandler<CultureChangedEventArgs>` | 文化变更事件 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetString(string key)` | `string` | 获取本地化字符串 |
| `GetString(string key, object[] args)` | `string` | 获取格式化的本地化字符串 |
| `IsCultureSupported(CultureInfo culture)` | `bool` | 检查是否支持指定文化 |
| `SetCulture(CultureInfo culture)` | `void` | 设置文化 |


## `Av.FormItem.Services.LocalizationOptions`

> 类

本地化配置选项

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `SupportedCultures` | `CultureInfo[]` | get; set | 支持的文化列表 |
| `DefaultCulture` | `CultureInfo` | get; set | 默认文化 |
| `EnableAutoCultureDetection` | `bool` | get; set | 是否启用自动文化检测 |
| `ResourceBaseName` | `string` | get; set | 资源基础名称 |


## `Av.FormItem.Services.LocalizationService`

> 类 · 静态类

本地化服务，提供多语言支持的静态门面

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Instance` | `ILocalizationService` | get; set | 当前本地化服务实例 |
| `CurrentCulture` | `CultureInfo` | get; set | 获取或设置当前文化信息 |
| `SupportedCultures` | `CultureInfo[]` | get | 支持的文化列表 |
| `Required` | `string` | get | 必填项验证消息 |
| `RegularExpression` | `string` | get | 正则表达式验证消息 |
| `Email` | `string` | get | 邮箱验证消息 |
| `Phone` | `string` | get | 手机号验证消息 |
| `Url` | `string` | get | URL验证消息 |
| `InvalidField` | `string` | get | 无效字段验证消息 |
| `Submit` | `string` | get | 提交按钮文本 |
| `Reset` | `string` | get | 重置按钮文本 |
| `Cancel` | `string` | get | 取消按钮文本 |
| `Loading` | `string` | get | 加载中文本 |
| `Validating` | `string` | get | 校验中文本 |
| `Submitting` | `string` | get | 提交中文本 |
| `SubmitSuccess` | `string` | get | 提交成功文本 |
| `EmailPlaceholder` | `string` | get | 邮箱输入占位符 |
| `PasswordPlaceholder` | `string` | get | 密码输入占位符 |
| `PhonePlaceholder` | `string` | get | 手机号输入占位符 |
| `Clear` | `string` | get | 清空按钮文本 |
| `ShowPassword` | `string` | get | 显示密码按钮文本 |
| `HidePassword` | `string` | get | 隐藏密码按钮文本 |
| `AutoSaved` | `string` | get | 自动保存状态消息 |
| `DraftRestored` | `string` | get | 草稿恢复状态消息 |
| `NoData` | `string` | get | 无数据状态消息 |
| `SubmitShortcut` | `string` | get | 提交快捷键提示 |
| `ResetShortcut` | `string` | get | 重置快捷键提示 |
| `NextErrorShortcut` | `string` | get | 下一个错误快捷键提示 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `CultureChanged` | `EventHandler<CultureChangedEventArgs>` | 文化变更事件 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetString(string key)` | `string` | 获取本地化字符串 |
| `GetString(string key, object[] args)` | `string` | 获取格式化的本地化字符串 |
| `SetService(ILocalizationService service)` | `void` | 设置自定义本地化服务 |
| `Configure(LocalizationOptions options)` | `void` | 配置本地化服务 |
| `IsCultureSupported(CultureInfo culture)` | `bool` | 检查是否支持指定文化 |
| `SetCulture(CultureInfo culture)` | `void` | 设置文化 |
| `StringLength(int minLength, int maxLength)` | `string` | 字符串长度验证消息 |
| `Range(object minimum, object maximum)` | `string` | 范围验证消息 |
| `ErrorSummary(int errorCount)` | `string` | 错误摘要文本 |


## `Av.FormItem.Services.ThemeChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

主题变更事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldTheme` | `ThemeVariant` | get | 变更前的主题变体。首次触发（`Initialize` 里首次 `UpdateCurrentTheme`）时为 `null`，表示此前没有记录。 |
| `NewTheme` | `ThemeVariant` | get | 变更后生效的主题变体。`ThemeService` 内唯一写入点是 `Application.ActualThemeVariant`，故实际不会是 `null`； 保留可空是为与 Avalonia 的 `ThemeVariant?` 约定对齐（`null` = 跟随系统）。 |


## `Av.FormItem.Services.ThemeService`

> 类 · 静态类

主题服务，处理主题变更和自适应 FormItem 语义画刷由 Av.Theme (ThemeManager) 统一注入，本服务只负责跟踪并切换 Avalonia 主题变体。

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `CurrentTheme` | `ThemeVariant` | get; set | 当前主题 |
| `IsDarkTheme` | `bool` | get | 是否为深色主题 |
| `IsLightTheme` | `bool` | get | 是否为浅色主题 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `ThemeChanged` | `EventHandler<ThemeChangedEventArgs>` | 主题变更事件 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Initialize(Application application)` | `void` | 初始化主题服务 |
| `SetTheme(ThemeVariant theme)` | `void` | 设置主题 |
| `ToggleTheme()` | `void` | 切换主题（浅色/深色） |
| `GetThemeResource(string resourceKey)` | `object` | 获取主题特定的资源 |
| `GetThemeResource(string resourceKey)` | `T` | 获取主题特定的资源 |


## `Av.FormItem.Utils.IsNotNullOrEmptyConverter`

> 类

字符串非空检查转换器

| 方法 | 返回 | 说明 |
|---|---|---|
| `Convert(object value, Type targetType, object parameter, CultureInfo culture)` | `object` | 把绑定值转成 System.Boolean：仅当值是 且非 null 非空串 时返回 `true`。 非字符串类型（含数字、集合、`null`）一律返回 `false`——不做 `ToString()` 兜底， 因此绑定目标类型不是 string 时结果可能不符合直觉。`targetType` 与 parameter 被忽略。 |
| `ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)` | `object` | 不支持反向转换，调用即抛 System.NotSupportedException（该转换器只用于单向显示判断）。 |


## `Av.FormItem.Utils.StringConverters`

> 类 · 静态类

字符串转换工具类

| 字段 | 类型 | 说明 |
|---|---|---|
| `IsNotNullOrEmpty` | `IValueConverter` | 检查字符串是否为null或空的转换器 |


