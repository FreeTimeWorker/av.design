# Av.Form

## `Av.Form.Controls.Form`

> 类 · 继承自 `Avalonia.Controls.Primitives.TemplatedControl`

NewForm 控件 - 专注于响应式栅格和 FormItem 容器的布局与校验 特性概览： - 继承自 TemplatedControl，支持完全自定义的控件模板 - 不限定任何 UI 子元素（标签、内容、按钮等均可） - 侧重 FormItem 与响应式栅格布局 - 提供统一的属性继承与校验 API

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `LabelWidth` | `GridLength` | get; set | 获取/设置 Form 统一的标签宽度 |
| `LayoutMode` | `FormItemLayoutMode` | get; set | 获取/设置 Form 统一的布局模式 |
| `ValidationTiming` | `ValidationTiming` | get; set | 获取/设置 Form 统一的校验时机 |
| `LabelHorizontalAlignment` | `HorizontalAlignment` | get; set | 获取/设置 Form 统一的 Label 水平对齐 |
| `LabelVerticalAlignment` | `VerticalAlignment` | get; set | 获取/设置 Form 统一的 Label 垂直对齐 |
| `ContentHorizontalAlignment` | `HorizontalAlignment` | get; set | 获取/设置 Form 统一的 Content 水平对齐 |
| `ContentVerticalAlignment` | `VerticalAlignment` | get; set | 获取/设置 Form 统一的 Content 垂直对齐 |
| `Columns` | `int` | get; set | 获取/设置默认列数 |
| `ResponsiveColumns` | `string` | get; set | 获取/设置响应式列配置 |
| `CurrentBreakpoint` | `ResponsiveBreakpoint` | get | 获取当前断点 |
| `CurrentColumns` | `int` | get | 获取当前列数 |
| `Items` | `AvaloniaList<Control>` | get; set | 获取/设置 FormItem 子项集合 |

| 事件 | 类型 | 说明 |
|---|---|---|
| `LayoutChanged` | `EventHandler<LayoutChangedEventArgs>` | 布局变更事件 |
| `ValidationCompleted` | `EventHandler<ValidationCompletedEventArgs>` | 校验完成事件 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `ValidateAsync()` | `Task<ValidationResult>` | 异步校验所有 FormItem - 聚合结果 |
| `Validate()` | `ValidationResult` | 同步校验所有 FormItem |
| `GetFormItems()` | `IEnumerable<FormItem>` | 获取所有 FormItem - 便捷方法 |
| `GetFormItem(string name)` | `FormItem` | 根据名称获取 FormItem |
| `GetCurrentBreakpointDisplayName()` | `string` | 获取当前断点的显示名称 |
| `GetCurrentBreakpointRange()` | `string` | 获取当前断点的宽度范围描述 |
| `InvalidateLayout()` | `void` | 强制重新布局 |

**依赖属性字段**（12 个，均与同名属性一一对应）：`LabelWidthProperty`、`LayoutModeProperty`、`ValidationTimingProperty`、`LabelHorizontalAlignmentProperty`、`LabelVerticalAlignmentProperty`、`ContentHorizontalAlignmentProperty`、`ContentVerticalAlignmentProperty`、`ColumnsProperty`、`ResponsiveColumnsProperty`、`CurrentBreakpointProperty`、`CurrentColumnsProperty`、`ItemsProperty`


## `Av.Form.Enums.FormLayoutDirection`

> 枚举

布局方向枚举

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `Horizontal` | 0 | 水平方向 |
| `Vertical` | 1 | 垂直方向 |


## `Av.Form.Enums.FormValidationStatus`

> 枚举

表单验证结果状态

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `NotValidated` | 0 | 尚未验证 |
| `Validating` | 1 | 验证中 |
| `Valid` | 2 | 验证通过 |
| `Invalid` | 3 | 验证失败 |


## `Av.Form.Enums.ResponsiveBreakpoint`

> 枚举

响应式断点枚举 基于常见的Web响应式设计断点标准

| 枚举值 | 数值 | 说明 |
|---|---|---|
| `XS` | 0 | 超小屏幕 (0px+) - 手机竖屏 |
| `SM` | 1 | 小屏幕 (576px+) - 手机横屏/小平板 |
| `MD` | 2 | 中等屏幕 (768px+) - 平板 |
| `LG` | 3 | 大屏幕 (992px+) - 小屏桌面 |
| `XL` | 4 | 超大屏幕 (1200px+) - 大屏桌面 |


## `Av.Form.Extensions.FormItemGridExtensions`

> 类 · 静态类

FormItem网格扩展附加属性 用于支持FormItem的跨行跨列功能

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetColumnSpan(Control element)` | `int` | 获取FormItem的列跨度 |
| `SetColumnSpan(Control element, int value)` | `void` | 设置FormItem的列跨度 |
| `GetRowSpan(Control element)` | `int` | 获取FormItem的行跨度 |
| `SetRowSpan(Control element, int value)` | `void` | 设置FormItem的行跨度 |
| `GetColumn(Control element)` | `int` | 获取FormItem的列索引 |
| `SetColumn(Control element, int value)` | `void` | 设置FormItem的列索引 |
| `GetRow(Control element)` | `int` | 获取FormItem的行索引 |
| `SetRow(Control element, int value)` | `void` | 设置FormItem的行索引 |
| `HasColumnSpan(Control element)` | `bool` | 检查FormItem是否有跨列设置 |
| `HasRowSpan(Control element)` | `bool` | 检查FormItem是否有跨行设置 |
| `ResetGridProperties(Control element)` | `void` | 重置FormItem的网格属性为默认值 |
| `CopyGridProperties(Control source, Control target)` | `void` | 复制网格属性从一个控件到另一个控件 |

**依赖属性字段**（4 个，均与同名属性一一对应）：`ColumnSpanProperty`、`RowSpanProperty`、`ColumnProperty`、`RowProperty`


## `Av.Form.Interfaces.FormItemInheritanceExtensions`

> 类 · 静态类

FormItem继承扩展方法

| 方法 | 返回 | 说明 |
|---|---|---|
| `SupportsInheritance(FormItem formItem)` | `bool` | 检查FormItem是否支持属性继承 |
| `TryApplyInheritedProperty(FormItem formItem, AvaloniaProperty property, object value)` | `bool` | 尝试应用继承属性 |


## `Av.Form.Interfaces.IFormItemInheritance`

> 接口

FormItem属性继承接口 用于支持NewForm向子FormItem传播属性

| 方法 | 返回 | 说明 |
|---|---|---|
| `NotifyFormPropertyChanged(AvaloniaProperty property, object value)` | `void` | 通知FormItem父Form的属性发生变化 |


## `Av.Form.Models.BreakpointConfig`

> 类

断点配置模型

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Name` | `string` | get; set | 断点名称 |
| `MinWidth` | `double` | get; set | 最小宽度 (px) |
| `MaxWidth` | `double?` | get; set | 最大宽度 (px)，null表示无上限 |
| `DefaultColumns` | `int` | get; set | 该断点下的默认列数 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `Matches(double width)` | `bool` | 检查给定宽度是否匹配此断点 |


## `Av.Form.Models.FormItemPosition`

> 类

FormItem位置信息

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Row` | `int` | get; set | 网格行索引 |
| `Column` | `int` | get; set | 网格列索引 |
| `ColumnSpan` | `int` | get; set | 跨越的列数 |
| `RowSpan` | `int` | get; set | 跨越的行数 |
| `FormItemRef` | `WeakReference` | get; set | FormItem实例的弱引用 |


## `Av.Form.Models.LayoutChangedEventArgs`

> 类 · 继承自 `System.EventArgs`

布局变化事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `OldColumns` | `int` | get | 旧列数 |
| `NewColumns` | `int` | get | 新列数 |
| `OldBreakpoint` | `ResponsiveBreakpoint` | get | 旧断点 |
| `NewBreakpoint` | `ResponsiveBreakpoint` | get | 新断点 |
| `WindowWidth` | `double` | get | 当前窗口宽度 |
| `ChangeTime` | `DateTime` | get | 布局变化时间 |


## `Av.Form.Models.ResponsiveConfig`

> 类

响应式配置模型

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `BreakpointColumns` | `Dictionary<string, int>` | get; set | 响应式断点配置字典 Key: 断点名称 (XS, SM, MD, LG, XL) Value: 列数 |
| `DefaultColumns` | `int` | get; set | 默认列数（当没有匹配的断点时使用） |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetColumnsForBreakpoint(string breakpoint)` | `int` | 根据断点获取列数 使用更灵活的断点降级策略 |
| `Parse(string configString)` | `ResponsiveConfig` | 解析响应式配置字符串 格式: "XS=1,SM=2,MD=3,LG=4,XL=6" |


## `Av.Form.Models.ValidationCompletedEventArgs`

> 类 · 继承自 `System.EventArgs`

验证完成事件参数

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `Result` | `ValidationResult` | get | 验证结果 |
| `CompletedTime` | `DateTime` | get | 验证完成时间 |
| `IsAsyncValidation` | `bool` | get | 是否为异步验证 |


## `Av.Form.Models.ValidationError`

> 类

验证错误模型

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `FieldName` | `string` | get; set | 字段名称 |
| `ErrorMessage` | `string` | get; set | 错误消息 |
| `FieldValue` | `object` | get; set | 字段值 |
| `ErrorCode` | `string` | get; set | 错误码（可选） |
| `ErrorTime` | `DateTime` | get; set | 错误发生时间 |


## `Av.Form.Models.ValidationResult`

> 类

表单验证结果模型

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `IsValid` | `bool` | get; set | 验证是否通过 |
| `Errors` | `List<ValidationError>` | get; set | 验证错误列表 |
| `ValidationTime` | `DateTime` | get; set | 验证开始时间 |
| `ElapsedMilliseconds` | `double` | get; set | 验证耗时(毫秒) |
| `ValidatedItemsCount` | `int` | get; set | 参与验证的FormItem数量 |
| `FirstErrorMessage` | `string` | get | 获取第一个错误消息 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `GetErrorMessage(string fieldName)` | `string` | 获取指定字段的错误消息 |
| `HasError(string fieldName)` | `bool` | 检查指定字段是否有错误 |


## `Av.Form.Services.FormValidationService`

> 类

表单验证服务 提供统一的表单验证API，不涉及UI展示

| 方法 | 返回 | 说明 |
|---|---|---|
| `ValidateAsync(IEnumerable<FormItem> formItems)` | `Task<ValidationResult>` | 异步验证FormItem集合 |
| `Validate(IEnumerable<FormItem> formItems)` | `ValidationResult` | 同步验证FormItem集合（兼容性方法） |
| `ValidateSingleItem(FormItem formItem)` | `ValidationError` | 验证单个FormItem |
| `GroupErrorsByField(ValidationResult result)` | `Dictionary<string, List<ValidationError>>` | 按字段分组验证错误 |
| `GetValidationSummary(ValidationResult result)` | `ValidationSummary` | 获取验证摘要信息 |


## `Av.Form.Services.ResponsiveLayoutService`

> 类

响应式布局服务 负责断点检测和布局计算

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `CurrentBreakpoint` | `ResponsiveBreakpoint` | get | 当前断点 |
| `LastWidth` | `double` | get | 上次计算的宽度 |

| 方法 | 返回 | 说明 |
|---|---|---|
| `DetermineBreakpoint(double width)` | `ResponsiveBreakpoint` | 根据宽度确定当前断点 |
| `HasBreakpointChanged(double width)` | `bool` | 检查断点是否发生变化 |
| `ParseResponsiveColumns(string configString)` | `ResponsiveConfig` | 解析响应式列数配置字符串 格式: "XS=1,SM=2,MD=3,LG=4,XL=6" |
| `CalculateColumns(ResponsiveBreakpoint breakpoint, ResponsiveConfig config)` | `int` | 根据宽度和响应式配置计算列数 |
| `CalculateColumns(double width, ResponsiveConfig config)` | `int` | 根据宽度和响应式配置计算列数 |
| `GetBreakpointDisplayName(ResponsiveBreakpoint breakpoint)` | `string` | 获取断点的显示名称 |
| `GetBreakpointRange(ResponsiveBreakpoint breakpoint)` | `string` | 获取断点的宽度范围描述 |
| `CreateDefaultResponsiveConfig()` | `ResponsiveConfig` | 创建默认的响应式配置 |
| `ParseBreakpointName(string name)` | `ResponsiveBreakpoint?` | 从断点名称解析断点枚举 |
| `IsMobileBreakpoint(ResponsiveBreakpoint breakpoint)` | `bool` | 检查断点是否为移动设备断点 |
| `IsDesktopBreakpoint(ResponsiveBreakpoint breakpoint)` | `bool` | 检查断点是否为桌面设备断点 |

| 字段 | 类型 | 说明 |
|---|---|---|
| `DefaultBreakpoints` | `Dictionary<ResponsiveBreakpoint, double>` | 默认断点配置 基于常见的Web响应式设计标准 |
| `BreakpointNameMapping` | `Dictionary<string, ResponsiveBreakpoint>` | 断点名称映射 |


## `Av.Form.Services.ValidationSummary`

> 类

验证摘要信息

| 属性 | 类型 | 访问 | 说明 |
|---|---|---|---|
| `TotalFields` | `int` | get; set | Gets or sets the total number of validated fields. |
| `ValidFields` | `int` | get; set | Gets or sets the number of valid fields. |
| `InvalidFields` | `int` | get; set | Gets or sets the number of invalid fields. |
| `ValidationTime` | `DateTime` | get; set | Gets or sets the validation time. |
| `ElapsedMilliseconds` | `double` | get; set | Gets or sets the elapsed milliseconds for the validation. |
| `IsValid` | `bool` | get; set | Gets or sets whether the validation passed. |
| `SuccessRate` | `double` | get | Gets the success rate of the validation. |


