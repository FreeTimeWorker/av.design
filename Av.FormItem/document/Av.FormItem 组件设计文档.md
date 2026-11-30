# Av.FormItem 组件设计文档

## 一、组件概述

Av.FormItem 是基于 Avalonia 框架开发的表单项组件，旨在提供标准化的表单布局能力、灵活的数据校验功能及主题自适应能力。该组件可快速集成于各类表单场景，通过配置化方式实现 Label 与输入控件的布局控制，支持基于 DataAnnotations 的校验及多语言本地化提示，同时能无缝适配应用的主题系统，确保视觉风格一致性。

## 二、核心功能设计

### 2.1 数据校验功能

#### 2.1.1 校验基础：基于 DataAnnotations

组件默认集成 .NET 标准的 `System.ComponentModel.DataAnnotations` 校验特性，支持主流内置校验规则，无需额外开发即可使用，包括但不限于：



*   **必填校验**：`[Required]`（验证字段是否为空）

*   **字符串校验**：`[StringLength]`（控制字符串长度范围）、`[MaxLength]`/`[MinLength]`（最大 / 最小长度）

*   **数值校验**：`[Range]`（数值范围限制）、`[RegularExpression]`（正则表达式匹配，如手机号、邮箱）

*   **类型校验**：`[DataType]`（指定数据类型，如日期、邮箱、URL）

#### 2.1.2 自定义验证特性扩展

支持用户通过继承 `ValidationAttribute` 实现自定义校验逻辑，组件会自动识别并执行自定义特性的校验规则。

**示例场景**：实现 “密码强度校验”（需包含大小写、数字、特殊字符）的自定义特性 `[PasswordStrength]`，组件可直接集成该特性进行校验。

#### 2.1.3 校验提示优先级与本地化

校验失败时的提示文本遵循以下优先级规则，同时支持中文（默认）和英文双语言本地化：



1.  **自定义错误信息优先**：若校验特性中显式设置 `ErrorMessage`（如 `[Required(ErrorMessage = "姓名不能为空")]`），则直接显示该文本；

2.  **本地化提示兜底**：若未设置 `ErrorMessage`，组件自动根据当前语言环境（中文 / 英文）加载内置本地化校验提示。



| 校验特性                | 中文本地化提示示例          | 英文本地化提示示例                               |
| ------------------- | ------------------ | --------------------------------------- |
| \[Required]         | "此字段为必填项"          | "This field is required"                |
| \[StringLength(10)] | "字段长度不能超过 10 个字符"  | "The field cannot exceed 10 characters" |
| \[Range(18, 60)]    | "数值必须在 18 到 60 之间" | "The value must be between 18 and 60"   |

### 2.2 布局控制功能

通过 **Label 布局配置** 和 **整体布局模式（LayoutModel）** 实现灵活的表单项排版，满足不同 UI 设计需求。

#### 2.2.1 Label 布局配置

Label 所在容器的布局可通过以下属性精确控制，覆盖 “宽度”“垂直对齐”“水平对齐” 三大维度：



| 属性名                      | 类型                  | 默认值    | 说明                                                      |
| ------------------------ | ------------------- | ------ | ------------------------------------------------------- |
| LabelWidth               | GridLength          | Auto   | Label 所在容器的宽度，支持 `Auto`（自适应文本）、`Pixel`（固定像素）、`Star`（占比） |
| LabelVerticalAlignment   | VerticalAlignment   | Center | Label 在其容器内的垂直对齐方式，可选：`Top`/`Center`/`Bottom`/`Stretch` |
| LabelHorizontalAlignment | HorizontalAlignment | Left   | Label 在其容器内的水平对齐方式，可选：`Left`/`Center`/`Right`/`Stretch` |

#### 2.2.2 整体布局模式（LayoutModel）

通过 `LayoutModel` 属性控制 Label 与输入控件的整体排列方式，默认采用 “同一行” 布局：



| 布局模式值      | 说明                                                        |
| ---------- | --------------------------------------------------------- |
| Inline（默认） | Label 与输入控件在**同一行**排列，Label 宽度由 `LabelWidth` 控制，输入控件占剩余空间 |
| Vertical   | Label 与输入控件**上下排列**，Label 在上、输入控件在下，两者均占满父容器宽度            |

### 2.3 主题系统自适应

组件遵循 Avalonia 主题系统规范，支持自动适配应用的浅色 / 深色主题及自定义主题，确保视觉风格与应用整体保持一致。

#### 2.3.1 主题适配核心原则



1.  **依赖主题资源**：组件所有视觉样式（颜色、边框、间距等）均依赖 Avalonia 主题的全局资源字典，不硬编码固定值；

2.  **支持主题切换**：当应用切换主题（如从浅色切换到深色）时，组件样式自动同步更新，无需额外处理；

3.  **预留自定义入口**：允许通过覆盖主题资源或组件专属样式，自定义主题下的视觉表现。

#### 2.3.2 主题相关样式变量

组件依赖的核心主题资源变量如下，这些变量通常定义在应用的 `Theme.xaml` 或 Avalonia 内置主题中：



| 资源键名                                | 说明               | 浅色主题默认值示例 | 深色主题默认值示例 |
| ----------------------------------- | ---------------- | --------- | --------- |
| `FormItem.Background`               | 组件背景色            | #FFFFFF   | #1E1E1E   |
| `FormItem.Label.Foreground`         | Label 文本颜色       | #333333   | #E0E0E0   |
| `FormItem.Label.FontSize`           | Label 字体大小       | 14px      | 14px      |
| `FormItem.Input.BorderColor`        | 输入控件边框颜色         | #CCCCCC   | #444444   |
| `FormItem.Input.FocusedBorderColor` | 输入控件获焦时边框颜色      | #2196F3   | #42A5F5   |
| `FormItem.ErrorMessage.Foreground`  | 校验错误提示文本颜色       | #F44336   | #EF5350   |
| `FormItem.Spacing`                  | Label 与输入控件之间的间距 | 8px       | 8px       |
| `FormItem.Margin`                   | 组件外部边距           | 0 8px 0 0 | 0 8px 0 0 |

#### 2.3.3 主题切换实现逻辑



1.  **资源字典集成**：组件样式文件（如 `FormItem.xaml`）通过 `ResourceDictionary.MergedDictionaries` 引入应用的主题资源字典；

2.  **动态资源绑定**：组件内部元素的样式属性（如 `Background`、`Foreground`）使用 `{DynamicResource}` 绑定主题资源，确保资源更新时样式实时刷新；

3.  **主题变更监听**：通过监听 Avalonia 的 `ThemeVariantChanged` 事件，在主题变更时触发组件样式重绘（可选，Avalonia 通常会自动处理）。

**示例：组件样式中的主题资源绑定**



```
\<!-- FormItem.xaml 中的样式定义 -->

\<Style TargetType="av:FormItem">

&#x20;   \<Setter Property="Background" Value="{DynamicResource FormItem.Background}" />

&#x20;   \<Setter Property="Margin" Value="{DynamicResource FormItem.Margin}" />

&#x20;   \<Setter Property="Template">

&#x20;       \<ControlTemplate TargetType="av:FormItem">

&#x20;           \<Grid Background="{TemplateBinding Background}" Spacing="{DynamicResource FormItem.Spacing}">

&#x20;               \<!-- Label 元素 -->

&#x20;               \<TextBlock&#x20;

&#x20;                   Text="{TemplateBinding Label}"

&#x20;                   Foreground="{DynamicResource FormItem.Label.Foreground}"

&#x20;                   FontSize="{DynamicResource FormItem.Label.FontSize}"

&#x20;                   Width="{TemplateBinding LabelWidth}"

&#x20;                   VerticalAlignment="{TemplateBinding LabelVerticalAlignment}"

&#x20;                   HorizontalAlignment="{TemplateBinding LabelHorizontalAlignment}" />

&#x20;               \<!-- 输入控件容器 -->

&#x20;               \<ContentPresenter&#x20;

&#x20;                   Grid.Column="1"

&#x20;                   Content="{TemplateBinding Content}" />

&#x20;               \<!-- 错误提示 -->

&#x20;               \<TextBlock&#x20;

&#x20;                   Grid.Row="1"

&#x20;                   Grid.ColumnSpan="2"

&#x20;                   Text="{TemplateBinding ValidationMessage}"

&#x20;                   Foreground="{DynamicResource FormItem.ErrorMessage.Foreground}"

&#x20;                   FontSize="12px" />

&#x20;           \</Grid>

&#x20;       \</ControlTemplate>

&#x20;   \</Setter>

\</Style>
```

## 三、组件属性定义



| 分类       | 属性名                      | 类型                  | 默认值                          | 功能描述                                                      |
| -------- | ------------------------ | ------------------- | ---------------------------- | --------------------------------------------------------- |
| **数据绑定** | Value                    | object              | null                         | 绑定的表单字段值，校验逻辑基于该值触发                                       |
|          | For                      | Expression\<Func>   | -                            | 绑定模型字段（支持 Lambda 表达式，如 `For="() => Model.Name"`），自动关联校验特性 |
| **校验相关** | ValidationMessage        | string              | null                         | 外部传入的自定义校验提示（优先级高于组件内部校验提示）                               |
|          | EnableValidation         | bool                | true                         | 是否启用数据校验功能                                                |
|          | Culture                  | CultureInfo         | CultureInfo.CurrentUICulture | 当前语言环境（控制本地化提示语言，默认跟随系统）                                  |
| **布局相关** | Label                    | string              | null                         | Label 显示文本                                                |
|          | LabelWidth               | GridLength          | Auto                         | Label 所在容器宽度                                              |
|          | LabelVerticalAlignment   | VerticalAlignment   | Center                       | Label 垂直对齐方式                                              |
|          | LabelHorizontalAlignment | HorizontalAlignment | Left                         | Label 水平对齐方式                                              |
|          | LayoutModel              | FormItemLayoutModel | Inline                       | 整体布局模式（Inline/Vertical）                                   |
| **样式相关** | LabelStyle               | Style               | null                         | Label 文本的自定义样式（如字体、颜色），优先级高于主题样式                          |
|          | InputContainerStyle      | Style               | null                         | 输入控件容器的自定义样式                                              |
|          | ErrorMessageStyle        | Style               | null                         | 校验错误提示的自定义样式                                              |
| **主题相关** | UseThemeResources        | bool                | true                         | 是否启用主题资源适配（设置为 false 时可手动指定固定样式）                          |

## 四、使用示例

### 4.1 基础使用（默认布局 + 内置校验 + 主题适配）



```
\<av:FormItem&#x20;

&#x20;   Label="姓名"&#x20;

&#x20;   For="() => ViewModel.Name"

&#x20;   LabelWidth="100">

&#x20;   \<!-- 输入控件自动适配主题 -->

&#x20;   \<TextBox Text="{Binding Name, Mode=TwoWay}" />

\</av:FormItem>

\<av:FormItem&#x20;

&#x20;   Label="年龄"&#x20;

&#x20;   For="() => ViewModel.Age"

&#x20;   LayoutModel="Vertical"> \<!-- 上下布局 -->

&#x20;   \<NumericUpDown Value="{Binding Age, Mode=TwoWay}" />

\</av:FormItem>
```

### 4.2 自定义主题样式示例

若需覆盖默认主题样式，可通过修改全局资源或组件专属样式实现：

#### 4.2.1 修改全局主题资源



```
\<!-- 应用的 App.xaml 中重定义主题资源 -->

\<Application.Resources>

&#x20;   \<ResourceDictionary>

&#x20;       \<!-- 引入默认主题 -->

&#x20;       \<ResourceDictionary.MergedDictionaries>

&#x20;           \<ResourceDictionary Source="avares://Avalonia.Themes.Fluent/FluentLight.xaml" />

&#x20;       \</ResourceDictionary.MergedDictionaries>

&#x20;      &#x20;

&#x20;       \<!-- 重定义 FormItem 主题资源 -->

&#x20;       \<SolidColorBrush x:Key="FormItem.Label.Foreground" Color="#212121" />

&#x20;       \<SolidColorBrush x:Key="FormItem.ErrorMessage.Foreground" Color="#D32F2F" />

&#x20;       \<Thickness x:Key="FormItem.Spacing" Value="12px" />

&#x20;   \</ResourceDictionary>

\</Application.Resources>
```

#### 4.2.2 组件专属自定义样式



```
\<Style x:Key="CustomFormItemStyle" TargetType="av:FormItem">

&#x20;   \<Setter Property="Background" Value="#F5F5F5" />

&#x20;   \<Setter Property="LabelStyle">

&#x20;       \<Style TargetType="TextBlock">

&#x20;           \<Setter Property="FontWeight" Value="Bold" />

&#x20;           \<Setter Property="Foreground" Value="#1976D2" />

&#x20;       \</Style>

&#x20;   \</Setter>

\</Style>

\<!-- 使用自定义样式 -->

\<av:FormItem&#x20;

&#x20;   Label="密码"&#x20;

&#x20;   For="() => ViewModel.Password"

&#x20;   Style="{StaticResource CustomFormItemStyle}">

&#x20;   \<PasswordBox Password="{Binding Password, Mode=TwoWay}" />

\</av:FormItem>
```

### 4.3 自定义验证特性示例

#### 1. 定义自定义校验特性



```
public class PasswordStrengthAttribute : ValidationAttribute

{

&#x20;   protected override ValidationResult IsValid(object value, ValidationContext validationContext)

&#x20;   {

&#x20;       var password = value as string;

&#x20;       if (string.IsNullOrEmpty(password))

&#x20;           return ValidationResult.Success; // 非必填，由\[Required]控制

&#x20;      &#x20;

&#x20;       // 校验规则：至少8位，包含大小写、数字、特殊字符

&#x20;       var regex = new Regex(@"^(?=.\*\[a-z])(?=.\*\[A-Z])(?=.\*\d)(?=.\*\[^\da-zA-Z]).{8,}\$");

&#x20;       if (!regex.IsMatch(password))

&#x20;       {

&#x20;           // 若未设置ErrorMessage，返回本地化提示

&#x20;           return new ValidationResult(ErrorMessage ?? GetLocalizedMessage(validationContext.Culture));

&#x20;       }

&#x20;       return ValidationResult.Success;

&#x20;   }

&#x20;   private string GetLocalizedMessage(CultureInfo culture)

&#x20;   {

&#x20;       return culture.Name == "en-US"&#x20;

&#x20;           ? "Password must be at least 8 characters and include uppercase, lowercase, number and special character."

&#x20;           : "密码至少8位，需包含大小写字母、数字及特殊字符";

&#x20;   }

}
```

#### 2. 在模型中使用



```
public class UserViewModel

{

&#x20;   \[Required(ErrorMessage = "请输入姓名")]

&#x20;   public string Name { get; set; }

&#x20;   \[Range(18, 60, ErrorMessage = "年龄需在18-60岁之间")]

&#x20;   public int Age { get; set; }

&#x20;   \[PasswordStrength] // 使用自定义校验，无ErrorMessage则返回本地化提示

&#x20;   public string Password { get; set; }

}
```

#### 3. 组件中集成



```
\<av:FormItem&#x20;

&#x20;   Label="密码"&#x20;

&#x20;   For="() => ViewModel.Password"

&#x20;   LabelWidth="100">

&#x20;   \<PasswordBox Password="{Binding Password, Mode=TwoWay}" />

\</av:FormItem>
```

## 五、本地化实现说明

### 5.1 本地化资源存储

组件内置中文（zh-CN）和英文（en-US）的校验提示资源，采用 Avalonia 推荐的 `IStringLocalizer` 实现，资源文件结构如下：



```
Av.FormItem/

├── Resources/

│   ├── ValidationMessages.zh-CN.resx  // 中文校验提示

│   └── ValidationMessages.en-US.resx  // 英文校验提示
```

### 5.2 本地化切换逻辑



*   默认语言：跟随当前应用的 `CultureInfo.CurrentUICulture`；

*   手动切换：通过设置组件的 `Culture` 属性指定语言（如 `Culture="en-US"`），会覆盖默认语言。

## 六、扩展与兼容性

### 6.1 输入控件兼容性

支持 Avalonia 所有输入控件作为子元素，包括但不限于：



*   TextBox、PasswordBox、NumericUpDown

*   ComboBox、DatePicker、TimePicker

*   CheckBox、RadioButton

### 6.2 主题扩展兼容性



*   **Avalonia 内置主题**：完美适配 Fluent 浅色 / 深色主题、Simple 主题；

*   **自定义主题**：只要遵循 Avalonia 资源字典规范，即可无缝适配；

*   **主题切换框架**：支持与 `Avalonia.ThemeManager` 等主题切换框架集成。

### 6.3 性能优化



*   **样式复用**：主题资源全局共享，避免重复创建样式实例；

*   **延迟加载**：组件模板在首次渲染时加载，减少初始化性能开销；

*   **资源缓存**：Avalonia 自动缓存主题资源，提升样式渲染效率。

> （注：文档部分内容可能由 AI 生成）