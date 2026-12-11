# 表单与校验（Form + FormItem）

> 何时看这份：要写录入/编辑/详情表单，或要接 DataAnnotations 校验、做多列与断点自适应布局、拿整表校验结果时。
> 涉及元素：`<av:Form>`（元素名 `Form`）、`<av:FormItem>`（元素名 `FormItem`）；附加属性 `av:FormItemGridExtensions.*`。
> 命名空间：`Av.Form.Controls`、`Av.Form.Extensions`、`Av.FormItem.Controls`（都已在 `xmlns:av="https://av.design/ui"` 内）；枚举/模型/服务命名空间**未注册**，需要时自己写 `xmlns:fx="clr-namespace:Av.Form.Enums;assembly=Av.Form"` 之类。

## 一、怎么选 + 类型地图

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 多个字段的录入/编辑表单（标签+控件+错误提示） | `Form` + `FormItem` | Form 管栅格与统一设置，FormItem 管单个字段的标签、布局、校验 |
| 只有一个字段，不想套 Form | 只用 `FormItem` | 可用，但拿不到 Form 的统一属性继承，也不会被 `Form.Validate()` 聚合 |
| 整表校验/提交前校验 | `Form.ValidateAsync()`（或 `Validate()`） | 逐项写 `ErrorMessage` 并返回聚合 `ValidationResult` |
| 只要校验结果、不要 UI 副作用 | `FormValidationService` | "不涉及 UI 展示"的纯计算服务 |
| 详情/查看页的只读展示 | `Form` + `FormItem` + `TextBlock` | 标签对齐、多列、断点自适应都能白拿；纯展示不要用输入控件 |
| 表格单元格内校验 | 不适用 | 不是 FormItem 的职责（`DataGrid` 有自己的编辑体系） |

**类型地图（Av.Form，17 个）**

| 类型 | 一句话 |
|---|---|
| `Controls.Form` | 表单容器（`TemplatedControl`），栅格布局 + 统一属性 + 整表校验 |
| `Extensions.FormItemGridExtensions` | 附加属性 `ColumnSpan`/`RowSpan`/`Column`/`Row`（Form 内只有前两个有效） |
| `Interfaces.IFormItemInheritance` / `Interfaces.FormItemInheritanceExtensions` | Form→FormItem 属性继承的内部契约与扩展方法（消费方不用） |
| `Enums.ResponsiveBreakpoint` | `XS/SM/MD/LG/XL`（0px/576/768/992/1200 起） |
| `Enums.FormValidationStatus` | `NotValidated/Validating/Valid/Invalid` —— **已定义但当前无任何公开成员使用**（源码中无引用），别指望它 |
| `Enums.FormLayoutDirection` | `Horizontal/Vertical` —— 同上，**未被公开成员使用**；布局方向由 `FormItemLayoutMode` 控制 |
| `Models.ValidationResult` | 整表结果（`IsValid`/`Errors`/`FirstErrorMessage`/`GetErrorMessage`/`HasError`） |
| `Models.ValidationError` | 单条错误（`FieldName`/`ErrorMessage`/`FieldValue`/`ErrorCode`/`ErrorTime`） |
| `Models.ValidationCompletedEventArgs` | `ValidationCompleted` 事件参数（`Result`/`CompletedTime`/`IsAsyncValidation`） |
| `Models.LayoutChangedEventArgs` | `LayoutChanged` 事件参数（新旧列数/新旧断点/`WindowWidth`/`ChangeTime`） |
| `Models.ResponsiveConfig` | 响应式列配置（`BreakpointColumns` 字典 + `DefaultColumns`，`Parse("XS=1,SM=2,…")`） |
| `Models.BreakpointConfig` | 断点数据模型（`Name`/`MinWidth`/`MaxWidth`/`DefaultColumns`/`Matches`）——Form 内部不用它，自定义断点表时才用得上 |
| `Models.FormItemPosition` | 位置信息模型（`Row`/`Column`/`ColumnSpan=1`/`RowSpan=1`/`FormItemRef`）——Form 不返回它，位置请读附加属性 |
| `Services.FormValidationService` | 纯校验服务（`Validate(Async)`/`ValidateSingleItem`/`GroupErrorsByField`/`GetValidationSummary`） |
| `Services.ResponsiveLayoutService` | 断点检测与列数计算（`DetermineBreakpoint`/`CalculateColumns`/`GetBreakpointRange`…） |
| `Services.ValidationSummary` | 摘要（`TotalFields`/`ValidFields`/`InvalidFields`/`SuccessRate`/`ElapsedMilliseconds`） |

**类型地图（Av.FormItem，13 个）**

| 类型 | 一句话 |
|---|---|
| `Controls.FormItem` | 单个表单项（`ContentControl`）：Label + 内容 + 错误文本 |
| `Enums.FormItemLayoutMode` | `Horizontal`(0) / `Vertical`(1) |
| `Enums.ValidationTiming` | `OnInput`(0) / `OnBlur`(1) |
| `Services.LocalizationService` | 本地化静态门面（当前文化、校验文案、按钮文案） |
| `Services.ILocalizationService` / `Services.AdvancedLocalizationService` | 接口与默认实现（资源文件 + 文化降级匹配） |
| `Services.LocalizationOptions` | 本地化配置（`SupportedCultures`/`DefaultCulture`/`EnableAutoCultureDetection`/`ResourceBaseName`） |
| `Services.CultureChangedEventArgs` | `OldCulture`/`NewCulture`（`NewCulture` 可能是降级后的文化） |
| `Services.FormItemInitializer` | FormItem 组件初始化（`Initialize`/`QuickInitialize`/`InitializeForChinese`/`Reset`） |
| `Services.ThemeService`（**Av.FormItem 的**） | 只跟踪 Avalonia 主题变体（见 §八，别和主题系统混淆） |
| `Services.ThemeChangedEventArgs` | `OldTheme`/`NewTheme` |
| `Utils.StringConverters` / `Utils.IsNotNullOrEmptyConverter` | `IsNotNullOrEmpty` 值转换器：仅"非 null 非空 **string**"返回 true，非 string 一类恒 false；`ConvertBack` 抛 `NotSupportedException` |

## 二、主线：一个业务表单从声明到校验通过

1. **声明结构**：`Form` 直接子级写 `FormItem`（`Items` 是 Form 的内容属性，无需 `<av:Form.Items>` 包裹）；每个 `FormItem` 里放**一个**输入控件。
2. **绑定**：控件上写 `{Binding Xxx, Mode=TwoWay}`，同时把字段名写给 `FormItem.BindingPath="Xxx"`。`BindingPath` 是校验/取值/失焦回写的锚点（表单里的选项集合等也在同一 DataContext 上解析）。
3. **规则从哪来**：规则写**在 DataContext 那个模型类的公开属性上**——DataAnnotations 特性（`[Required]`/`[StringLength]`/`[Range]`/`[RegularExpression]`/`[EmailAddress]`/`[Phone]`/`[Url]`/`[MinLength]`/`[MaxLength]`/`[CreditCard]`）。**FormItem 自己不带规则属性**；`IsRequired="True"` 只负责显示 `*`。没有 DataAnnotations 时，另有两条兜底：① 非可空类型视为必填；② `CustomValidator` 自定义委托。
4. **触发时机**：`FormItem.ValidationTiming`——`OnInput`（默认，值变化即校验，失焦也校验）/ `OnBlur`（只在内容控件失焦时校验）。`Form.ValidationTiming` 会继承给没显式设置的 FormItem。
5. **拿结果**：提交按钮里 `await form.ValidateAsync()`（或同步 `form.Validate()`），看 `result.IsValid` / `result.Errors` / `result.FirstErrorMessage`；也可订阅 `Form.ValidationCompleted`。
6. **展示错误**：无需手动绑定——校验会把消息写进 `FormItem.ErrorMessage`，模板在内容下方渲染错误文本、给 FormItem 加 `error` 样式类，并把错误态同步给内部 `Av` 输入控件（`HasError`）。

（下文所有片段都默认已声明 `xmlns:av="https://av.design/ui"`；完整可编译文件见 §九。）

```xml
<av:Form x:Name="EditForm" Columns="2" LabelWidth="90" ValidationTiming="OnInput">
  <av:FormItem Label="用户名" BindingPath="UserName" IsRequired="True">
    <av:AvTextBox Text="{Binding UserName, Mode=TwoWay}" Placeholder="3-20 个字符"/>
  </av:FormItem>
</av:Form>
```
```csharp
// 模型属性（DataContext 上）：规则来自 DataAnnotations，消息里的 {0} 取 FormItem.Label
[Required(ErrorMessage = "用户名不能为空")]
[StringLength(20, MinimumLength = 3, ErrorMessage = "用户名长度为 3-20 个字符")]
public string UserName { get => _userName; set => SetProperty(ref _userName, value); }
```

## 三、`Form`（元素名 `Form`）

**要点**：`TemplatedControl`，模板里只有一个栅格容器（由主题提供，`Background=Transparent`、`Padding=0`），把所有 `FormItem` 按"行内顺排 + 跨列"摆放；只管布局、统一设置与整表校验，不存任何字段值。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Items` | `AvaloniaList<Control>` | 空集合 | 内容属性，直接写子元素即可；非 `FormItem` 的子控件也会被摆进栅格（但不继承属性、不参与校验） |
| `Columns` | `int` | `1` | 固定列数，取值须在 **1~24**（越界会抛异常）；`ResponsiveColumns` 为"非空白字符串"时它只作兜底 |
| `ResponsiveColumns` | `string` | `""` | 断点列数配置，如 `"XS=1,SM=2,MD=3,LG=4,XL=6"`；**非空白即进入响应式模式，与 `Columns` 互斥**（纯空白串 `"   "` 按未设置处理，仍走固定列数） |
| `CurrentBreakpoint` | `ResponsiveBreakpoint` | 只读 | 当前断点（初始 `MD`，`OnApplyTemplate` 后按宽度重算） |
| `CurrentColumns` | `int` | 只读 | 当前列数 |
| `LabelWidth` | `GridLength` | 属性默认 `Auto`，**内置主题把 Form 设为 `120`** | 继承给未显式设置的 FormItem（`Vertical` 布局常用 `Auto` 或 `*`） |
| `LayoutMode` | `FormItemLayoutMode` | `Horizontal` | 统一布局模式（继承） |
| `ValidationTiming` | `ValidationTiming` | `OnInput` | 统一校验时机（继承） |
| `LabelHorizontalAlignment` / `LabelVerticalAlignment` | `HorizontalAlignment` / `VerticalAlignment` | `Left` / `Center` | 统一标签对齐（继承） |
| `ContentHorizontalAlignment` / `ContentVerticalAlignment` | `HorizontalAlignment` / `VerticalAlignment` | `Stretch` / `Stretch` | 统一内容对齐（继承） |

**方法**

| 方法 | 返回 | 说明 |
|---|---|---|
| `ValidateAsync()` | `Task<ValidationResult>` | 逐项 `TriggerValidationAsync()`（内部同步实现），写 `ErrorMessage` 并聚合结果；**`ElapsedMilliseconds` 不会写回（恒 0）** |
| `Validate()` | `ValidationResult` | 同步版（`TriggerValidation()`），同样会把错误写到每个 FormItem |
| `GetFormItems()` | `IEnumerable<FormItem>` | 只取 `Items` 里 **直接子级** 的 `FormItem`（装在 `StackPanel` 里再放进来会取不到） |
| `GetFormItem(string name)` | `FormItem?` | 按 `Control.Name`（即 `x:Name`）查找，忽略大小写 |
| `GetCurrentBreakpointDisplayName()` | `string` | 断点中文名：超小屏/小屏/中屏/大屏/超大屏 |
| `GetCurrentBreakpointRange()` | `string` | 断点宽度区间描述，如 `"768px - 991px"` |
| `InvalidateLayout()` | `void` | 强制重新布局（UI 线程 Post） |

**事件**

| 事件 | 参数 | 说明 |
|---|---|---|
| `ValidationCompleted` | `ValidationCompletedEventArgs` | `Validate()` 与 `ValidateAsync()` 都会触发；`IsAsyncValidation` 区分来源 |
| `LayoutChanged` | `LayoutChangedEventArgs` | **仅当"断点变化 且 列数变化"** 才触发（只变断点不变列数时静默） |

**样式类（没有自定义伪类）**：`new-form` 由控件构造时自带；内置主题另外提供 `compact`（`LabelWidth=80`）、`relaxed`（`150`）、`vertical`（`LabelWidth=*` + `LayoutMode=Vertical`）三个类，消费方写 `Classes="compact"` 即生效，也可用同名选择器覆盖。

**示例（两列 + 跨列）**
```xml
<av:Form x:Name="GridForm" Columns="2" LabelWidth="90" LayoutMode="Horizontal">
  <av:FormItem Label="姓名" BindingPath="Name" IsRequired="True">
    <av:AvTextBox Text="{Binding Name, Mode=TwoWay}"/>
  </av:FormItem>
  <av:FormItem Label="分类" BindingPath="Category">
    <av:Select ItemsSource="{Binding Categories}"
               SelectedValue="{Binding Category, Mode=TwoWay}" Placeholder="请选择"/>
  </av:FormItem>
  <av:FormItem Label="备注" BindingPath="Remark"
               av:FormItemGridExtensions.ColumnSpan="2">
    <av:AvTextBox Text="{Binding Remark, Mode=TwoWay}" AcceptsReturn="True" Height="72"/>
  </av:FormItem>
</av:Form>
```

## 四、`FormItem`（元素名 `FormItem`）

**要点**：`ContentControl`，一个标签 + 一个内容控件 + 一行错误文本。它是校验的**执行者**：反射读 `DataContext` 上 `BindingPath` 指向的属性特性来决定规则。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Label` | `string` | `null` | 标签文本；同时是校验消息里字段名 `{0}` 的**首选**来源（优先级：`Label` > `[Display(Name=…)]` > 属性名） |
| `LabelWidth` | `GridLength` | `Auto` | 水平布局下的标签列宽（`Vertical` 时无意义） |
| `Content` | （内容） | — | 放一个输入控件；FormItem 会按控件类型给它的"值属性"注入绑定（见下） |
| `BindingPath` | `string?` | `null` | 指向 DataContext 上的属性名。**校验、失焦回写、`ValidationResult.FieldValue` 全靠它；不设它就只能靠 `CustomValidator`** |
| `ActualBinding` | `BindingBase?` | 只读 | 由 `BindingPath` 生成的 `TwoWay` 绑定对象；`BindingPath` 为空时为 `null` |
| `IsRequired` | `bool` | `false` | **只影响 `*` 必填标记的显示，不产生任何校验规则** |
| `ActualIsRequired` | `bool` | 只读 | `IsRequired=true` → `true`；否则由绑定属性的可空性推导（`string?`/`int?` → `true`；非可空类型或带 `[Required]` → `false`） |
| `ErrorMessage` | `string` | `null` | 错误文本；非空即加 `error` 样式类并把 `HasError=true` 同步给内部 Av 输入控件（`EnableValidation=False` 时也可手动设它来显示静态错误） |
| `LayoutMode` | `FormItemLayoutMode` | `Horizontal` | 水平（标签左、内容右）/ 垂直（标签上、内容下） |
| `ValidationTiming` | `ValidationTiming` | `OnInput` | 见 §六 |
| `EnableValidation` | `bool` | `true` | `false` 时 `Validate()`/`TriggerValidation()` 直接返回通过，**且不会清空已有 `ErrorMessage`** |
| `CustomValidator` | `Func<object, string>` | `null` | 自定义校验；返回非空字符串=失败。**参数是 `DataContext`（整个模型），不是字段值**（源码与单测一致） |
| `LabelHorizontalAlignment` / `LabelVerticalAlignment` | `HorizontalAlignment` / `VerticalAlignment` | `Left` / `Center` | 标签对齐 |
| `ContentHorizontalAlignment` / `ContentVerticalAlignment` | `HorizontalAlignment` / `VerticalAlignment` | `Stretch` / `Stretch` | 内容对齐 |

**方法**

| 方法 | 返回 | 说明 |
|---|---|---|
| `Validate()` | `string?` | 只算消息，**不写 `ErrorMessage`、不改 UI** |
| `TriggerValidation()` | `(bool Result, string? ErrorMsg)` | 校验并把结果写入 `ErrorMessage`（即触发错误视觉）；`EnableValidation=False` 时短路返回 `(true, null)` |
| `TriggerValidationAsync()` | `Task<(bool, string?)>` | 同上，Task 形式；**实现是同步的**（`Task.FromResult`，不切线程、无真实异步等待） |
| `ClearValidationError()` | `void` | 清 `ErrorMessage`（= 清掉 `error` 类与内部 `HasError`） |
| `SetValidationError(string)` | `void` | 手工写一条错误消息（走与校验相同的显示链路） |

**校验规则的实际来源（按优先级）**
1. `CustomValidator`：接收 `DataContext`，返回非空即失败，**最高优先级**（即使 DataAnnotations 通过也会用它）。
2. DataAnnotations：对 `BindingPath` 指向的属性读 `ValidationAttribute`（`Required`/`StringLength`/`Range`/`RegularExpression`/`EmailAddress`/`Phone`/`Url`/`MinLength`/`MaxLength`/`CreditCard`…），`IsValid(value)` 不过即失败。显式设了 `ErrorMessage` 就用它，否则用内置本地化模板。
3. 必填兜底：属性带 `[Required]` **或** 被判定为"不可空"（非可空值类型／非可空引用类型注解）时，`null`/空串算失败。
4. 都没有 → 通过（返回 `null`）。

**注入绑定与失焦回写识别的控件类型**（源码清单）：`AvTextBox`、Avalonia `TextBox`、`ComboBox`、`CheckBox`、`RadioButton`、任意 `ToggleButton`（含 `AvSwitch`）、`Slider`、`NumericUpDown`、Avalonia `DatePicker`/`TimePicker`、`AvNumberInput`、`AvDatePicker`、`av:Select`（单选绑 `SelectedValue`，多选绑 `SelectedValues`）。**不在清单里的（如 `AvSlider`、`AvDateRangePicker`、`AvSelectTable`、`AvSelectTree`、`AvRadioGroup`）必须自己写 `{Binding X}`**。

```csharp
// 最小 C#：自定义校验器 + 手工触发
var item = form.GetFormItem("ProductCode");           // x:Name="ProductCode"
item!.CustomValidator = dataContext =>                 // 参数是整个 DataContext
{
    var code = (dataContext as ProductEditViewModel)?.ProductCode ?? "";
    return code.StartsWith("AV-") ? null! : "编码必须以 AV- 开头";
};
var (ok, msg) = item.TriggerValidation();              // 立刻显示错误/清除错误
```

## 五、布局与自适应

- **`FormItemLayoutMode`**：`Horizontal`(0) 标签与内容同行（标签列宽由 `LabelWidth` 决定）；`Vertical`(1) 标签在上、内容在下（`LabelWidth` 用 `Auto`/`*` 更自然）。
- **继承优先级**：`FormItem 显式值 > Form 继承值 > 默认值`。判定"是否显式"看的是"当前值是否仍等于属性默认值"或"该值是否由本 Form 写入过"，所以**把 FormItem 属性显式设成与默认值相同的值不会阻止 Form 覆盖它**。
- **`FormItemGridExtensions`（附加属性）**：Form 内**只读 `ColumnSpan`/`RowSpan`**（默认 1，取值 1~24），自动按当前列数顺排、行不足换行、`ColumnSpan` 超过当前列数会被截到当前列数。`Column`/`Row` 是 Form 摆放后**写出来给外部读**的，自己在 XAML 里写不会生效（这与旧设计文档里写 `Grid.ColumnSpan` 的说法不同，以本页写法为准）。
  ```xml
  <av:FormItem Label="备注" av:FormItemGridExtensions.ColumnSpan="2"> … </av:FormItem>
  ```
- **`ResponsiveBreakpoint`**：`XS`(0px+) / `SM`(576+) / `MD`(768+) / `LG`(992+) / `XL`(1200+)，对应 `ResponsiveLayoutService.DefaultBreakpoints`。
- **`ResponsiveColumns` 解析**：`"XS=1,SM=2,MD=3,LG=4,XL=6"`（键不区分大小写、列数下限被夹到 1）；**缺失的断点向更小断点回退**（只写 `XS=1,SM=2` 时 MD/LG/XL 都取 2），全都没配则用 `DefaultColumns=1`。
- **`ResponsiveLayoutService`**：`DetermineBreakpoint(width)`、`HasBreakpointChanged(width)`、`ParseResponsiveColumns(str)`、`CalculateColumns(width|breakpoint, config)`、`GetBreakpointDisplayName/Range`、`ParseBreakpointName(name)`、`IsMobileBreakpoint`(XS/SM)、`IsDesktopBreakpoint`(LG/XL)、`CreateDefaultResponsiveConfig()`（=`"XS=1,SM=2,MD=3,LG=4,XL=6"`）。Form 内部自建实例，消费方一般只读 `Form.CurrentBreakpoint` / `CurrentColumns`。
- **断点变化通知**：只有"断点变化且列数变化"才刷新 `CurrentBreakpoint`/`CurrentColumns` 通知并触发 `LayoutChanged`；改 `Columns`/`ResponsiveColumns` 只通知 `CurrentColumns`。要显示断点信息，初始值请自己读一次（Gallery 在 `Loaded` 里同步一次）。
- **标签宽度**：`LabelWidth` 是 `GridLength` —— 代码里给 VM 属性就用 `GridLength`（`new GridLength(100)` / `GridLength.Auto`），`double` 不会隐式转换。
- **必填标记**：模板在标签后渲染 `*`（主题资源 `FormItemRequiredIndicatorText`，默认 `"*"`，全局改这个键即可换标记），可见性绑 `ActualIsRequired`（见 §四）。
- **帮助文本**：**没有**内置 HelpText 属性。用 Tooltip 附加属性给内容控件挂一个：`<av:AvTextBox av:AvTooltip.Content="3-20 个字符"/>`，或在表单外另放说明文字。

## 六、校验与结果

**`ValidationTiming`（只有两个值）**

| 值 | 含义 |
|---|---|
| `OnInput`(0) | 内容控件的"值属性"变化时即时校验（延迟到 UI 线程输入优先级执行），**失焦时也校验** |
| `OnBlur`(1) | 只在内容控件失焦时校验（先回写值再校验）；输入过程中不校验 |

**`FormValidationService`**（`Av.Form.Services`）：`Validate(IEnumerable<FormItem>)` / `ValidateAsync(...)`（把每项丢到线程池执行，内部只调 `FormItem.Validate()`，**不写 `ErrorMessage`、不做任何 UI 更新**）、`ValidateSingleItem(item)`、`GroupErrorsByField(result)`、`GetValidationSummary(result)`。它会写回 `ElapsedMilliseconds`；`Form.Validate()` 不写（恒 0），要耗时自己计时。
> `ValidateSingleItem` 的 `FieldName` 取值顺序是 `Name` → `Label`，而 `Form.Validate*` 是 `Label` → `Name` → `FormItem_<hash>`；`FieldName` 是**显示名不是属性名**，所以按属性名 `GetErrorMessage("UserName")` 取不到，要用你设的 `Label`/`x:Name` 去查。

**`ValidationResult`**：`IsValid`、`Errors`（`List<ValidationError>`）、`FirstErrorMessage`、`GetErrorMessage(fieldName)`、`HasError(fieldName)`、`ValidatedItemsCount`、`ValidationTime`、`ElapsedMilliseconds`。
**`ValidationError`**：`FieldName`（显示名）、`ErrorMessage`、`FieldValue`（Form 从 DataContext 属性读，读不到时回退内容控件）、`ErrorCode`、`ErrorTime`。
**`ValidationSummary`**：`TotalFields`/`ValidFields`/`InvalidFields`/`IsValid`/`SuccessRate`（= 通过数/总数）/`ElapsedMilliseconds`。

```csharp
var result = await form.ValidateAsync();                       // 或 form.Validate()
if (!result.IsValid)
    Message = $"{result.Errors.Count} 项未通过：{result.FirstErrorMessage}";

form.ValidationCompleted += (_, e) =>
    Status = e.IsAsyncValidation ? "异步校验完成" : "已校验";
```

## 七、取值 / 赋值 / 重置契约

- **值存在模型上**：`Form` 没有"字段值集合"，`FormItem` 也没有 `Value` 属性；真值始终在 DataContext（你的 VM/模型）的属性里。提交时**直接读模型**即可，别去控件里抠值。
- **绑定写法（推荐）**：内部控件写 `{Binding Xxx, Mode=TwoWay}`，FormItem 写 `BindingPath="Xxx"`。FormItem 检测到控件上已有对应绑定就跳过注入，不会冲突。
- **只写 `BindingPath` 也行**：FormItem 会把 `BindingPath` 作为 `TwoWay` 绑定注入内部控件（Gallery/TextBoxDemo 就是这么写的）。注入发生在 `BindingPath` 变更回调里、要求此刻 `Content` 已经是 `Control`——XAML 属性与内容的赋值先后不保证（源码如此，实测未做），**所以最稳的是"控件显式绑定 + BindingPath"两句都写**。
- **程序赋值不会主动触发校验**：FormItem 不订阅模型的 `PropertyChanged`，校验只由"控件值属性变化（OnInput）"或"控件失焦"驱动。程序里改模型后要校验，请显式调用 `FormItem.TriggerValidation()` / `Form.Validate()`。
- **重置**：没有批量 API。做法是「把模型属性改回初值」+「遍历 `form.GetFormItems()` 逐个 `ClearValidationError()`」；直接 `DataContext = new Model()` 会刷新显示值，但错误消息仍留着，必须手动清。
- **失焦回写**：`OnBlur`（以及 `OnInput`）时 FormItem 会把内容控件的值反射写回 DataContext 属性——但只覆盖 §四 清单里的控件类型；写了 `TwoWay` 绑定就不需要它。

## 八、本地化与两个"服务"（别混淆）

- **`LocalizationService`**（静态门面，`Instance` 默认是 `AdvancedLocalizationService`）：`CurrentCulture`、`SupportedCultures`、`CultureChanged`、`GetString(key[, args])`、`SetCulture(culture)`、`SetService(service)`、`Configure(options)`、`IsCultureSupported(culture)`；另有 `Required`/`Email`/`RegularExpression`… 与 `StringLength(min,max)`/`Range(min,max)`/`ErrorSummary(count)`/`Submit`/`Reset`/`Cancel`/`Loading`/`Submitting`… 一堆现成文案，可复用到自己的按钮上。
- **`LocalizationOptions`** 默认：`SupportedCultures = { en-US, zh-CN }`、`DefaultCulture = en-US`、`EnableAutoCultureDetection = true`、`ResourceBaseName = "Av.FormItem.Resources.Strings"`。自动检测开启时按 `CultureInfo.CurrentUICulture` 做"精确匹配 → 同语言匹配 → 回落 DefaultCulture"，所以**中文系统上默认就是中文文案**。
- **内置校验文案**（资源文件；`{0}` 基本都是字段名，唯一例外是 Email，见下条）：`Validation.Required` = `"{0} 为必填项"`、`Validation.InvalidFormat` = `"{0} 格式不正确"`、`Validation.StringLength`（`{0}` 字段名 / `{1}` `{2}` 长度）、`Validation.MinLength`/`MaxLength`、`Validation.Range`（`{0}` 字段名 / `{1}` `{2}` 上下界）、`Validation.Phone`/`Url`/`CreditCard`（都传 `fieldName, inputValue`，模板只用 `{0}` = 字段名）、`Validation.Compare`（`{0}` 字段名 / `{1}` 另一字段显示名）。特性里显式写 `ErrorMessage` 时优先用特性的。
- **例外：`Validation.Email` 的 `{0}` 是"输入值"，不是字段名**：源码里 `GetEmailMessage` 只把输入值传给 `GetString("Validation.Email", inputValue)`（`Phone`/`Url`/`CreditCard` 传的是 `fieldName, inputValue`）。所以邮箱校验失败时看到的是"`foo@` 不是有效的电子邮件地址"，**没有字段名**；要固定文案就写 `[EmailAddress(ErrorMessage = "邮箱格式不正确")]`。
- **切换语言**：`Av.FormItem.Services.LocalizationService.SetCulture(new CultureInfo("zh-CN"))`；已显示错误消息的 FormItem 会自动重算（没显示错误的项不动）。要换整套实现用 `SetService(ILocalizationService)`，或 `Configure(LocalizationOptions)`（注意它是**替换实例**，会回到默认配置）。
- **`FormItemInitializer`**：`Initialize(application, options)` / `QuickInitialize(application)` / `InitializeForChinese(application)` / `IsInitialized` / `Reset()`，进程内一次性；它做的是 `ThemeService.Initialize` + 可选 `LocalizationService.Configure`（主题资源是空实现）。**用 `AvDesignHost.Configure()` 引导的工程不需要调它**——`AvDesignHost.Configure()` 已经调过 `Av.FormItem.Services.ThemeService.Initialize(app)`；改语言用 `LocalizationService.SetCulture` 即可。
- **`Av.FormItem.Services.ThemeService` ≠ 主题系统**：它只是"跟踪 Avalonia 主题变体"的静态门面（`CurrentTheme` 取自 `Application.ActualThemeVariant`、`IsDarkTheme`/`IsLightTheme`、`SetTheme/ToggleTheme`（改的是 `Application.RequestedThemeVariant`）、`GetThemeResource(key)`、`ThemeChanged` 事件；`ThemeChangedEventArgs` 给 `OldTheme`/`NewTheme`）。**FormItem 的语义画刷由 `Av.Theme` 的 `ThemeManager` 注入，不由它生成**。消费方切换明暗请用 `AvDesignHost.SetThemeVariant(bool isDark)`（会重建主题字典），不要去调这个 `ThemeService.ToggleTheme()`。

## 九、两个可直接照抄的示例

### 9.1 编辑型表单（必填 + 格式校验 + 提交/重置）

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:MyApp.Views.UserEdit"
             x:DataType="vm:UserEditViewModel">
  <StackPanel Margin="16" Spacing="12">

    <!-- 字段就在本 VM 上 → Form 不设 DataContext，所有绑定（含选项集合）都按本 VM 解析 -->
    <av:Form x:Name="EditForm"
             Columns="2"
             LabelWidth="90"
             LayoutMode="Horizontal"
             ValidationTiming="OnInput">

      <av:FormItem Label="用户名" BindingPath="UserName" IsRequired="True">
        <av:AvTextBox Text="{Binding UserName, Mode=TwoWay}"
                      Placeholder="3-20 个字符" MinWidth="200"/>
      </av:FormItem>

      <av:FormItem Label="邮箱" BindingPath="Email" IsRequired="True">
        <av:AvTextBox Text="{Binding Email, Mode=TwoWay}"
                      Placeholder="foo@bar.com" MinWidth="200"/>
      </av:FormItem>

      <av:FormItem Label="年龄" BindingPath="Age">
        <av:AvNumberInput Value="{Binding Age, Mode=TwoWay}" Min="18" Max="100"/>
      </av:FormItem>

      <av:FormItem Label="部门" BindingPath="Department">
        <av:Select ItemsSource="{Binding Departments}"
                   SelectedValue="{Binding Department, Mode=TwoWay}"
                   Placeholder="请选择部门"/>
      </av:FormItem>

      <!-- 跨两列；注意附加属性要写全 FormItemGridExtensions -->
      <av:FormItem Label="备注" BindingPath="Remark"
                   av:FormItemGridExtensions.ColumnSpan="2">
        <av:AvTextBox Text="{Binding Remark, Mode=TwoWay}"
                      AcceptsReturn="True" TextWrapping="Wrap" Height="72"/>
      </av:FormItem>
    </av:Form>

    <StackPanel Orientation="Horizontal" Spacing="10" Margin="90,0,0,0">
      <av:AvButton Content="提交" Variant="Primary"
                   Command="{Binding SubmitCommand}"
                   CommandParameter="{Binding ElementName=EditForm}"/>
      <av:AvButton Content="重置" Variant="Secondary"
                   Command="{Binding ResetCommand}"
                   CommandParameter="{Binding ElementName=EditForm}"/>
    </StackPanel>

    <TextBlock Text="{Binding SubmitMessage}" TextWrapping="Wrap"/>
  </StackPanel>
</UserControl>
```

```csharp
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Av.Form.Controls;                 // Form
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public class UserEditViewModel : ObservableObject
{
    private string _userName = "";
    [Required(ErrorMessage = "用户名不能为空")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "用户名长度为 3-20 个字符")]
    public string UserName { get => _userName; set => SetProperty(ref _userName, value); }

    private string _email = "";
    [Required(ErrorMessage = "邮箱不能为空")]
    [EmailAddress(ErrorMessage = "邮箱格式不正确")]
    public string Email { get => _email; set => SetProperty(ref _email, value); }

    private int _age = 18;
    [Range(18, 100, ErrorMessage = "年龄需在 18-100 之间")]
    public int Age { get => _age; set => SetProperty(ref _age, value); }

    private string _department = "";
    [Required(ErrorMessage = "请选择部门")]
    public string Department { get => _department; set => SetProperty(ref _department, value); }

    private string _remark = "";
    [MaxLength(200, ErrorMessage = "备注最多 200 个字符")]
    public string Remark { get => _remark; set => SetProperty(ref _remark, value); }

    private string _submitMessage = "";
    public string SubmitMessage { get => _submitMessage; set => SetProperty(ref _submitMessage, value); }

    public IReadOnlyList<string> Departments { get; } = new[] { "研发部", "市场部", "财务部" };

    public IAsyncRelayCommand SubmitCommand { get; }
    public IRelayCommand ResetCommand { get; }

    public UserEditViewModel()
    {
        SubmitCommand = new AsyncRelayCommand<object>(SubmitAsync);
        ResetCommand = new RelayCommand<object>(Reset);
    }

    private async Task SubmitAsync(object? parameter)
    {
        if (parameter is not Form form) return;

        // 1) 整表校验：失败项已被写上 ErrorMessage（错误视觉自动出现）
        var result = await form.ValidateAsync();
        if (!result.IsValid)
        {
            SubmitMessage = $"共 {result.Errors.Count} 项未通过：{result.FirstErrorMessage}";
            return;
        }

        // 2) 值就在本 VM 的属性上，直接提交
        await Task.Delay(300);                    // 换成真实保存
        SubmitMessage = $"保存成功：{UserName} / {Email} / {Age} / {Department}";
    }

    private void Reset(object? parameter)
    {
        UserName = ""; Email = ""; Age = 18; Department = ""; Remark = ""; SubmitMessage = "";

        // 值清空 ≠ 错误清空：必须逐个清校验状态
        if (parameter is Form form)
            foreach (var item in form.GetFormItems())
                item.ClearValidationError();
    }
}
```
> `CommunityToolkit.Mvvm` 只用来提供 `INotifyPropertyChanged` 与命令；**Form/FormItem 的组件代码不使用任何 MVVM 框架的 API**（全仓库 `.cs` 里没有 `using ReactiveUI`），换成你自己的 `ICommand`/`INPC` 实现一样可以。但要注意口径区别：`Av.Design` 这个 hub 包的**依赖闭包里含 `ReactiveUI 23.2.28`**（`Av.Design/Av.Design.csproj`、`Av.Animation/Av.Animation.csproj` 各有一条 `PackageReference`），消费方 restore 时会把它一并还原——只是组件代码没用到它的 API，不等于还原时不存在。

### 9.2 只读展示型（详情页 + 断点自适应）

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:MyApp.Views.UserDetail"
             x:DataType="vm:UserDetailViewModel">
  <StackPanel Margin="16" Spacing="12">

    <!-- 只读页：不写 BindingPath、关掉校验；列数按宽度自适应（窄屏 1 列 → 宽屏 3 列） -->
    <av:Form LabelWidth="90" LayoutMode="Horizontal"
             ResponsiveColumns="XS=1,SM=2,MD=2,LG=3,XL=3">

      <av:FormItem Label="用户名" EnableValidation="False">
        <TextBlock Text="{Binding UserName}" VerticalAlignment="Center"/>
      </av:FormItem>

      <av:FormItem Label="邮箱" EnableValidation="False">
        <TextBlock Text="{Binding Email}" TextWrapping="Wrap" VerticalAlignment="Center"/>
      </av:FormItem>

      <av:FormItem Label="手机号" EnableValidation="False">
        <TextBlock Text="{Binding Phone}" VerticalAlignment="Center"/>
        <!-- 需要解释说明就用 Tooltip 附加属性（没有 HelpText 属性） -->
      </av:FormItem>

      <av:FormItem Label="部门" EnableValidation="False">
        <TextBlock Text="{Binding Department}" VerticalAlignment="Center"/>
      </av:FormItem>

      <av:FormItem Label="创建时间" EnableValidation="False">
        <TextBlock Text="{Binding CreatedAtText}" VerticalAlignment="Center"/>
      </av:FormItem>

      <av:FormItem Label="备注" EnableValidation="False"
                   av:FormItemGridExtensions.ColumnSpan="2">
        <TextBlock Text="{Binding Remark}" TextWrapping="Wrap"/>
      </av:FormItem>
    </av:Form>
  </StackPanel>
</UserControl>
```
```csharp
// 只读页的 VM：只需要属性 + INPC；没有 DataAnnotations 也无所谓（这些项不参与校验）
public class UserDetailViewModel : ObservableObject
{
    public string UserName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Department { get; init; } = "";
    public string Remark { get; init; } = "";
    public string CreatedAtText => CreatedAt.ToString("yyyy-MM-dd HH:mm");
    public DateTime CreatedAt { get; init; }
}
```
> 只读展示**不要**用 `IsEnabled="False"`（那是"禁用"语义：主题会灰化标签，输入控件自己走禁用画刷——不整体降透明度）；也不要用输入控件假装只读。要"看起来是表单、实际上不可编辑"的禁用态，才用 `IsEnabled="False"`。

## 十、伪类与样式类清单

| 元素 | 自定义伪类 | 样式类（选择器写法） |
|---|---|---|
| `Form` | 无 | `new-form`（自带）、`compact` / `relaxed` / `vertical`（内置主题提供默认 Setter，`Classes="compact"` 即生效） |
| `FormItem` | 无 | `error`（**控件自动维护**，有 `ErrorMessage` 就加、清空就移除，别手动增删）、`compact`（消费方加：收紧边距、字号 13/11） |

- `FormItem` 只有 Avalonia 内建伪类 `:disabled`（主题用它灰化标签/必填标记、给错误边框换禁用色；**整项不再降 `Opacity`**——再叠一层会让里边的禁用输入框文字与底色一起变淡到看不清）。**没有 `:error`**——定制错误外观请用选择器 `FormItem.error`。
- 错误外观链路：`FormItem.error` → 主题给原生 `TextBox`/`ComboBox`/`NumericUpDown`/`DatePicker`/`TimePicker`/`AutoCompleteBox`/`Slider` 画红框，给 `av:Select` 画 `PART_MainBorder` 红框；`Av` 系列输入控件（`AvTextBox`/`AvNumberInput`/`AvDatePicker`/`AvSwitch`/`AvSlider`/`AvCheckBoxGroup`/`AvRadioGroup`… 共 13 个带 `HasError` 的控件）由 FormItem 把 `HasError=true` 同步进去，走控件自身的错误视觉。**`av:Select` 没有 `HasError`**，只能靠主题规则。

## 十一、坑（按踩中概率排序）

1. **校验完全不触发**：`FormItem` 只写了内容控件、没有 `BindingPath`，也没有 `CustomValidator` → `Validate()` 直接返回"通过"。**要校验就必须有 `BindingPath`（或 `CustomValidator`）**。
2. **`IsRequired="True"` 不是规则**：它只让标签后出现 `*`。必填来自模型属性上的 `[Required]` 或"非可空类型"。反过来，**带 `[Required]` 的非可空 `string` 属性 `ActualIsRequired` 是 `false`（不显示 `*`）** —— 中文表单请把 `[Required]` 和 `IsRequired="True"` 一起写。
3. **DataContext 不是"字段所属模型"**：`BindingPath` 只取路径最后一段并在 `DataContext` 类型上找同名属性，所以 `BindingPath="User.Name"` 这类嵌套路径 `User` 不存在 → 找不到属性 → 静默不校验（源码吞掉异常）。**让 Form/FormItem 的 DataContext 直接指向拥有字段的对象。**
4. **属性名写错 / 写成字段 / 非 public** → 同样静默通过。这类错误不报错，只表现为"校验没反应"。
5. **一次 `DataContext="{Binding SubModel}"` 改变了所有内部绑定**：Form 上设了 DataContext 后，`ItemsSource="{Binding Categories}"` 也是按 SubModel 解析。选项集合要么放到同一个模型上，要么用 `{Binding #Root.((vm:PageViewModel)DataContext).Categories}` 回外层 VM（Gallery 就是这么绕的）。
6. **注入绑定/失焦回写只认固定控件清单**（见 §四）：`AvSlider`/`AvDateRangePicker`/`AvSelectTable`/`AvSelectTree`/`AvRadioGroup` 不在内 → 内部控件没写 `{Binding X}` 时值不会流向模型，失焦也不回写。
7. **程序赋值后校验没变**：FormItem 不监听模型 `PropertyChanged`，`EnableValidation` 与 `ValidationTiming` 都不改变这一点。改完模型要显示错误就显式 `TriggerValidation()` / `Form.Validate()`。
8. **`EnableValidation="False"` 不会清旧错误**：它短路返回通过，但 `ErrorMessage` 仍在（想清要 `ClearValidationError()`）。
9. **`ValidationError.FieldName` 是显示名**（Label → Name → `FormItem_<hash>`），不是属性名；用 `result.GetErrorMessage("UserName")` 取不到，要用 `Label` 或 `x:Name`。
10. **`[Compare]` 形同虚设**：源码用 `attr.IsValid(value)`（无 `ValidationContext`），`CompareAttribute` 单参重载恒返回 true → 密码确认这类校验请用 `CustomValidator`。
11. **`FormItemGridExtensions.Column`/`Row` 在 Form 内无效**：Form 自己顺排并**写**这两个附加属性；只有 `ColumnSpan`/`RowSpan` 会被读（`ColumnSpan` 超过当前列数会被截断，范围 1~24）。
12. **`Columns` 与 `ResponsiveColumns` 互斥**：后者是"非空白字符串"时即响应式模式（判定用 `!string.IsNullOrWhiteSpace`，所以纯空白串仍是固定列数模式），`Columns` 只当兜底；断点配置缺项会**向更小断点回退**，只写 `XS=1` 会让大屏也只有 1 列。
13. **断点/列数通知条件苛刻**：只有"断点 + 列数"双变化才通知 `CurrentBreakpoint`/`CurrentColumns` 与 `LayoutChanged`；只变断点不变列数时不会通知（绑 UI 可能不刷新）。初始值需自己读一次。
14. **`Form` 首帧隐藏容器约 500ms**：`OnApplyTemplate` 会把栅格容器设为不可见、由 500ms 计时器再恢复（实现如此）。后果：**headless 测试里 Form 内部子级的可见性/上树断言会失败**（外观断言请针对 `FormItem` 单独做）；真实应用每个 Form 首次显示有约 500ms 空白窗口。
15. **`Form.GetFormItems()` 只取直接子级**：把 `FormItem` 包在 `StackPanel` 再放进 Form，它不会被摆进栅格、也不被 `Form.Validate()` 聚合。
16. **`Form.Validate()` 的 `ElapsedMilliseconds` 恒为 0**（源码未写回）；需要耗时用 `FormValidationService` 或自己计时。`FormValidationService` 的异步实现跑在线程池且**不写 `ErrorMessage`**（无错误视觉），整表提交请优先 `Form.ValidateAsync()`。
17. **`LabelWidth` 是 `GridLength`**：VM 里用 `double` 属性绑不上去，用 `GridLength`（`new GridLength(100)`）。
18. **`Vertical` 布局的标签容器在模板里硬编码了 `Background=Yellow`**（当前实现如此，实测未做）——垂直表单若出现黄色标签条带，就是它；要压掉需自带样式覆盖，或改用 `Horizontal`。
19. **`FormItem` 的错误消息默认会取 `Label` 做字段名**：消息模板是 `"{0} 为必填项"` 这类，不给 `Label` 也没 `[Display(Name)]` 时会直接显示英文属性名。（唯一例外是邮箱，见 #21。）
20. **语言相关**：默认按系统 UI 文化自动匹配（支持 `en-US`/`zh-CN`），没匹配上回落英语；切换文化后 FormItem 只会重算**已经显示错误**的项。
21. **邮箱错误消息里没有字段名**：`Validation.Email` 的资源串是 `"{0} 不是有效的电子邮件地址"`，而源码 `GetEmailMessage` 只把**输入值**作为 `{0}` 传进去（`Phone`/`Url`/`CreditCard` 传的是 `fieldName, inputValue`，显示的是字段名）。所以 `[EmailAddress]` 不写 `ErrorMessage` 时看到的是"`abc` 不是有效的电子邮件地址"。**要统一文案就显式给 `ErrorMessage`。**

## 十二、来源

- 权威成员表：`Av.Design/documentation/api/Av.Form.md`（17 类型/185 条目）、`Av.Design/documentation/api/Av.FormItem.md`（13 类型/196 条目）
- 类型与命名空间：`.qwen/tmp/av-design-skill/references/00-type-inventory.md`
- 真实用法（写法已按本 skill 规范改写为 `xmlns:av="https://av.design/ui"`）：`Gallery/Views/FormItemDemo/`、`Gallery/Views/NewFormDemo/`、`Design/Views/TextBoxDemo/TextBoxDemoView.axaml`（FormItem 段）
- 随包示例模板：`Av.Design.Templates/content/av-app/Views/FormView.axaml`、`PackagingLoop/SampleApp/Views/FormPageView.axaml`
- 默认值/行为兜底核实：`Av.Form/Controls/Form.cs`、`Av.Form/Services/FormValidationService.cs`、`Av.Form/Services/ResponsiveLayoutService.cs`、`Av.Form/Extensions/FormItemGridExtensions.cs`、`Av.Form/Models/*`、`Av.FormItem/Controls/FormItem.cs`、`Av.FormItem/Services/*`、`Av.FormItem/Themes/Generic.axaml`、`Av.FormItem/Themes/FormItemThemeResources.axaml`、`Av.Form/Themes/Generic.axaml`
- 行为证据（单测）：`Av.FormItem.Tests/FormItemTests.cs`（校验链、`CustomValidator` 收 `DataContext`、`ActualIsRequired` 语义、`Compare` 失效）、`Av.FormItem.Tests/FormItemErrorStateTests.cs`、`Av.Form.Tests/FormTests.cs`、`Av.Form.Tests/FormResponsiveTests.cs`
