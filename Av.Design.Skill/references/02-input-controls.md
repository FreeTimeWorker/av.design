# 输入类控件（按钮 / 输入框 / 数字 / 多选 / 单选 / 开关 / 滑块）

> 何时看这份：界面里要放"用户能点的、能输入的"控件时——先在第一节把"该用哪个"定下来，再跳到对应组件抄示例。
> 涉及组件：`AvButton`、`AvTextBox`、`AvNumberInput`、`AvCheckBox`、`AvCheckBoxGroup`、`AvRadioButton`、`AvRadioGroup`、`AvSwitch`、`AvSlider`、`AvRangeSlider`
> 全部示例假定 XAML 已声明 `xmlns:av="https://av.design/ui"`。枚举值直接在属性上写字符串（`Variant="Filled"`、`TickPlacement="Inside"`）；只有要 `{x:Static}` 引用枚举成员或声明枚举类型资源时，才需自己加 `clr-namespace:Av.X.Enums;assembly=Av.X`（`av:` 只注册 UI 命名空间）。

## 一、怎么选（选型）

| 需求 | 用哪个 | 一句话 |
|---|---|---|
| 触发一次动作（提交 / 保存 / 取消 / 删除） | `AvButton` | 用 `Variant` 表达层级：主操作 `Primary`（一屏一个）、次操作 `Secondary`、破坏性 `Danger`、行内低干扰 `Text`/`Ghost`/`Outline` |
| 纯图标按钮（工具栏 / 行内） | `AvButton` + `IconPlacement="Only"` | 只显示图标、隐藏文字内容；图标走 `GeometryIcon`（不受字体缺失影响） |
| 异步动作，点了要等结果 | `AvButton` + `IsLoading` | 加载态屏蔽指针交互且不触发 `Click`/`Command`，天然防重复提交 |
| 单行 / 多行文本录入 | `AvTextBox` | 变体 `Outline`(默认)/`Filled`/`Underline`，尺寸 `XS/SM/MD/LG` |
| 密码录入 | `AvTextBox` `InputType="Password"` | 掩码显示（主题设 `PasswordChar`）+ 内建眼睛按钮切换可见性 |
| 只允许数字字符的文本（手机号、证件号、编号） | `AvTextBox` + 自己在 `TextInput` 里拦字符 | `InputType="Number"` **当前不做输入过滤**（只映射成伪类），别指望它挡字符；`Text` 仍是 `string` |
| 真正的数值（要范围 / 步进 / 小数位 / 格式化） | `AvNumberInput` | `Value` 是 `double`，带 `Min/Max/Step/Precision/Formatter/Parser` 与触界事件 |
| 单个是 / 否勾选（提交时读取） | `AvCheckBox` | `IsChecked`(`bool?`) 支持三态；表单里"同意条款"用它 |
| 一组多选，选项来自集合数据 | `AvCheckBoxGroup` | `ItemsSource` 生成子项，选中集合汇总到 `SelectedValues`，自带 `SelectAll` 三态 |
| 一组互斥选项，选项来自集合数据 | `AvRadioGroup` | 选中值汇总到 `SelectedValue`（`object`），支持 `LabelPath`/`ValuePath`/`DisabledPath` |
| 2~5 个短文案的紧凑互斥切换 | `AvRadioGroup` `Variant="Button"` | 分段选择器（Segmented）形态 |
| 表单内单个互斥项 / 需要逐项独立布局或绑定 | `AvRadioButton` + 同名 `GroupName` | 手写散装项，互斥靠 `GroupName` |
| 立即生效的配置开关 | `AvSwitch` | 点击即切换、无需"提交"；带 `IsLoading` + 成功 / 失败态细分 |
| 调数值（音量、亮度、比例） | `AvSlider` | 单值 + 刻度 + Tooltip + 键盘微调 |
| 选一个区间（价格区间、时间窗、数值带） | `AvRangeSlider` | 双 Thumb，`LowerValue`/`UpperValue` 各自绑定 |

### 要不要用 Group 版本（`AvCheckBoxGroup` / `AvRadioGroup`）

| 情况 | 选择 |
|---|---|
| 选项是数据（来自接口 / 数量会变） | **用 Group** + `ItemsSource` |
| 需要"已选集合 / 全选"能力 | **用 Group**（`SelectedValues`、`SelectAll`） |
| 需要统一排布（横排间距、固定列数） | **用 Group**（`Orientation`/`ItemSpacing`/`RowSpacing`/`Columns`） |
| 需要组级错误态与表单联动 | **用 Group**（`HasError`/`ErrorMessage`） |
| 只有 1~2 个固定选项、每个要独立绑定 / 独立禁用 / 自定义内容（如协议文本里带超链接） | **不用 Group**，手写 `AvCheckBox`/`AvRadioButton` |
| 表格行内勾选、树节点勾选 | 不用这两类，交给 `DataGrid`/`Tree` 自身的勾选列 |

## 二、`AvButton`（`Av.Button.Controls`）

**要点**：6 视觉变体 × 4 尺寸，三通道图标（矢量 / 位图 / 字形），加载态 + 命令绑定。`Content` 是文字，`GeometryIcon`/`ImageIcon`/`Glyph` 是图标。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Variant` | `ButtonVariant` | `Primary` | 视觉变体 |
| `Size` | `ButtonSize` | `MD` | 尺寸 |
| `IsLoading` | `bool` | `false` | 加载态：显示加载指示并**屏蔽指针交互**，不触发 `Click`、不执行 `Command` |
| `Content` | `object` | — | 按钮文字（继承自 `ContentControl`） |
| `GeometryIcon` | `Geometry` | `null` | 矢量图标（任意几何，含共享图标注册表条目） |
| `ImageIcon` | `IImage` | `null` | 位图图标 |
| `Glyph` | `string` | `null` | 字形图标文本，需配 `GlyphFontFamily` |
| `GlyphFontFamily` | `FontFamily` | `null` | 字形图标所用字体 |
| `GlyphFontSize` | `double` | `14` | 字形图标字号 |
| `IconPlacement` | `IconPlacement` | `Left` | 图标相对文字的位置；`Only` 时**隐藏文字内容** |
| `IconType` | `IconType` | `Auto` | 强制指定生效的图标通道 |
| `Command` | `ICommand` | `null` | 点击执行；**执行前不校验 `CanExecute()`** |
| `CommandParameter` | `object` | `null` | 传给命令的参数 |

**枚举**

| 枚举 | 取值 |
|---|---|
| `ButtonVariant` | `Primary` 实心主操作 / `Secondary` 次级 / `Text` 无底无边行内 / `Danger` 破坏性 / `Outline` 描边 / `Ghost` 透明（悬停才出背景） |
| `ButtonSize` | `XS` / `SM` / `MD`(默认) / `LG` |
| `IconPlacement` | `Left`(默认) / `Right` / `Only`(纯图标) |
| `IconType` | `Auto`(默认，按 Geometry → Image → Glyph 取第一个已设置的) / `Glyph` / `Geometry` / `Bitmap` |

**伪类**（自定义样式用）：`:variant-primary`、`:variant-secondary`、`:variant-text`、`:variant-danger`、`:variant-outline`、`:variant-ghost`、`:size-xs`、`:size-sm`、`:size-md`、`:size-lg`、`:loading`。
图标与文字的间距由主题令牌 `Av.Double.ButtonIconGap.MD` 控制（按钮上没有 IconGap 属性）。

**示例**

```xml
<StackPanel Orientation="Horizontal" Spacing="8">
  <av:AvButton Content="提交" Variant="Primary" Size="LG"
               IsLoading="{Binding IsSubmitting}"
               Command="{Binding SubmitCommand}" />
  <av:AvButton Content="取消" Variant="Secondary" Command="{Binding CancelCommand}" />
  <av:AvButton Content="删除" Variant="Danger"
               IsEnabled="{Binding CanDelete}"
               Command="{Binding DeleteCommand}" />
  <av:AvButton Content="详情" Variant="Text" Size="SM" />
  <av:AvButton Content="设置" Variant="Outline"
               GeometryIcon="{DynamicResource Av.Geometry.Icon.Settings}" />
  <!-- 纯图标按钮：不写 Content -->
  <av:AvButton Variant="Ghost" IconPlacement="Only"
               GeometryIcon="{DynamicResource Av.Geometry.Icon.Add}"
               Command="{Binding AddCommand}" />
</StackPanel>
```

VM 侧需要有：`ICommand SubmitCommand / CancelCommand / DeleteCommand / AddCommand`（`CommunityToolkit.Mvvm` 的 `RelayCommand` 即可）、`bool IsSubmitting`、`bool CanDelete`。

**图标三通道与共享几何图标注册表**

- 三个图标属性可以同时赋值，`IconType` 默认 `Auto`，只取第一个非空的（顺序：`GeometryIcon` → `ImageIcon` → `Glyph`）。想换通道必须显式写 `IconType`（`Glyph` / `Geometry` / `Bitmap`）。
- 主题已注册一批 24×24 画布几何图标，键形如 `Av.Geometry.Icon.{Name}`，可直接当资源引用：`GeometryIcon="{DynamicResource Av.Geometry.Icon.Lock}"`。已注册名字（`Themes/tokens/icons.toml`）：`Check`、`Close`、`File`、`Image`、`Music`、`Package`、`Settings`、`Chart`、`Lock`、`Star`、`Minus`、`Add`、`ChevronDown`、`ChevronUp`、`ChevronLeft`、`ChevronRight`、`ArrowDropDown`、`SortAscending`、`SortDescending`、`Eye`、`EyeOff`、`Clock`、`Calendar`、`CloseFilled`。
- 图标名存在数据里的场景（列表项、菜单项），用 `IconKeyConverter` 把字符串图标名转成几何：数据层只存 `"lock"` 这类名字，与字体完全解耦。

```xml
<UserControl xmlns:av="https://av.design/ui"
             xmlns:icons="clr-namespace:Av.Theme.Icons;assembly=Av.Theme">
  <av:AvButton Content="{Binding MenuTitle}"
               GeometryIcon="{Binding MenuIconName,
                                      Converter={x:Static icons:IconKeyConverter.Instance}}" />
</UserControl>
```

VM 侧：`string MenuTitle`、`string MenuIconName`（取值为注册表里的图标名，如 `"lock"`、`"check"`、`"settings"`）。

**坑**

1. `Click` 的触发条件很窄：**鼠标左键在按钮边界内释放 + 非加载态 + 已启用**才触发。触摸屏点按、键盘（Tab + Space/Enter）触发的交互**不会**引发它——触摸一体机 / 平板 / 无障碍场景一律用 `Command`，别写 `Click` 处理器。
2. `Command` 执行前**不校验** `ICommand.CanExecute()`：`CanExecute=false` 不会让按钮变灰，也不会拦截点击（点了就会执行）。要禁用交互就自己设 `IsEnabled="{Binding CanXxx}"`，或在命令体里先判断。
3. `IsLoading="True"` 不只是"显示转圈"，它会连带禁掉 `Click` 与 `Command`。这正适合做防重复提交；但若在加载态还指望点击能取消，就做不到。
4. 三通道同时赋值时 `Auto` 只认第一个非空者；想用 `Glyph` 就必须写 `IconType="Glyph"`。
5. `IconPlacement="Only"` 会隐藏文字内容，此时可读性完全靠图标表达——务必配提示（`Av.Tooltip` 的附加属性，见对应分册）。
6. 用 `Glyph` 字形图标依赖字体存在；字体缺失环境下字形会裂。要求"任何环境都不裂"时用 `GeometryIcon`。
7. `IconKeyConverter` 只把**首字母**大写，不做连字符 → 驼峰转换：`"lock"` → `Av.Geometry.Icon.Lock` 能取到；`"chevron-down"` → `Av.Geometry.Icon.Chevron-down` **取不到**（注册键是 `ChevronDown`），此时转换器返回 `null`，按钮上就是没图标、不报错。连字符风格的名字请写驼峰（`"chevronDown"`/`"ChevronDown"`）。

## 三、`AvTextBox`（`Av.TextBox.Controls`）

**要点**：基于 `Avalonia.Controls.TextBox`，完整继承键盘输入、IME、剪贴板、选区等能力，另加前后缀、图标、清空按钮、密码切换、字数统计、错误态、防抖。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Text` | `string` | — | 文本（继承自 `TextBox`），双向绑定用 `Mode=TwoWay` |
| `Placeholder` | `string` | `null` | 水印，仅当文本为空时显示 |
| `Variant` | `TextBoxVariant` | `Outline` | 视觉变体 |
| `Size` | `TextBoxSize` | `MD` | 尺寸（26/30/34/42 px） |
| `InputType` | `TextInputType` | `Text` | 输入类型；**当前实现只把它映射成 `:input-*` 伪类（`Password` 另有主题掩码），不做字符过滤与校验**，见"坑" |
| `IsClearable` | `bool` | `false` | 提供清空按钮 |
| `ShowCount` | `bool` | `false` | 显示字数统计 |
| `DebounceDelay` | `int` | `0` | 毫秒；>0 时 `TextChanged` 事件延迟到停止输入后触发 |
| `Prefix` / `Suffix` | `object` | `null` | 前后缀内容槽（可放任意控件，如单位文字） |
| `PrefixIcon` / `SuffixIcon` | `Geometry` | `null` | 前后缀矢量图标 |
| `HasError` | `bool` | `false` | 错误态 |
| `ErrorMessage` | `string` | `null` | 错误提示文本 |
| `CharCount` | `int` | `0` | 只读数：当前字符数 |
| `IsEmpty` | `bool` | `true` | 只读数：文本为空或仅空白 |
| `HasFocus` | `bool` | `false` | 只读数：是否拥有焦点 |
| `IsOverLimit` | `bool` | `false` | 只读数：`MaxLength > 0 && CharCount >= MaxLength`（**达到上限即为 true**） |
| `DisplayCountText` | `string` | — | 只读数：`"n / max"`（有 `MaxLength`）或 `"n"` |
| `MaxLength`、`IsReadOnly`、`AcceptsReturn`、`TextWrapping`、`RevealPassword` | — | — | 继承自 `TextBox`，照常用（多行用 `AcceptsReturn="True"` + `TextWrapping="Wrap"`） |

**枚举**

| 枚举 | 取值 |
|---|---|
| `TextBoxVariant` | `Outline` 透明底 + 边框（默认）/ `Filled` 浅色填充下沉式 / `Underline` 仅下边框 |
| `TextBoxSize` | `XS`(26px) / `SM`(30px) / `MD`(34px，默认) / `LG`(42px) |
| `TextInputType` | `Text` 普通（默认）/ `Number` / `Password`（主题把 `PasswordChar` 设为掩码字符 + 内建眼睛切换）/ `Email` —— 四个值的实际作用只有 `:input-text` `:input-number` `:input-password` `:input-email` 伪类（外加 `Password` 的掩码）；api 文档写的"仅接受 0-9、小数点、负号"、"失焦时进行简单正则校验"**在实现里没有** |

**事件与方法**

| 成员 | 说明 |
|---|---|
| `TextChanged`（`EventHandler<TextChangedEventArgs>`） | 文本变更，**受 `DebounceDelay` 影响**；参数带 `OldText`（外部改动时可能为 null）/ `NewText` |
| `Cleared`（`EventHandler<RoutedEventArgs>`） | 清空（点清空按钮，或调用 `Clear()`） |
| `CharCountChanged`（`EventHandler<CharCountChangedEventArgs>`） | 字数变化，参数带 `OldCount` / `NewCount` |
| `Clear()` | 编程式清空文本并触发 `Cleared` |

**伪类**（api 文档未列，取自源码）：`:size-xs` `:size-sm` `:size-md` `:size-lg`、`:variant-outline` `:variant-filled` `:variant-underline`、`:input-text` `:input-number` `:input-password` `:input-email`、`:error`、`:empty`、`:clearable`、`:show-count`、`:multiline`、`:readonly`、`:over-limit`（Avalonia 内建的 `:pointerover`/`:focus`/`:disabled` 等同样可用）。

**示例**

```xml
<StackPanel Spacing="12" Width="320">
  <av:AvTextBox Text="{Binding UserName, Mode=TwoWay}" Placeholder="请输入用户名"
                IsClearable="True" Size="MD" Variant="Outline"
                PrefixIcon="{DynamicResource Av.Geometry.Icon.Lock}" />

  <av:AvTextBox Text="{Binding Password, Mode=TwoWay}"
                InputType="Password" Placeholder="6~32 位密码" />

  <av:AvTextBox Text="{Binding Phone, Mode=TwoWay}" InputType="Number"
                MaxLength="11" ShowCount="True" Placeholder="手机号"
                TextInput="OnPhoneTextInput" />

  <av:AvTextBox Text="{Binding Bio, Mode=TwoWay}" AcceptsReturn="True" TextWrapping="Wrap"
                MaxLength="100" ShowCount="True" DebounceDelay="500"
                HasError="{Binding BioHasError}" ErrorMessage="{Binding BioError}"
                TextChanged="OnBioTextChanged"
                Placeholder="最多 100 字" MinHeight="80" />

  <av:AvTextBox Text="{Binding Amount, Mode=TwoWay}" Placeholder="金额">
    <av:AvTextBox.Prefix><TextBlock Text="￥" /></av:AvTextBox.Prefix>
    <av:AvTextBox.Suffix><TextBlock Text=" 元" /></av:AvTextBox.Suffix>
  </av:AvTextBox>
</StackPanel>
```

```csharp
using Avalonia.Input;        // TextInputEventArgs
using Av.TextBox.Controls;   // AvTextBox / TextChangedEventArgs / CharCountChangedEventArgs

private void OnBioTextChanged(object? sender, TextChangedEventArgs e)
{
    // DebounceDelay=500 时，这里在"停止输入 500ms 后"才被调用
    Debug.WriteLine($"'{e.OldText}' → '{e.NewText}'");
}

// InputType="Number" 不会替你挡字符，要限制输入只能自己拦
private void OnPhoneTextInput(object? sender, TextInputEventArgs e)
{
    if (!string.IsNullOrEmpty(e.Text) && !e.Text.All(char.IsAsciiDigit))
    {
        e.Handled = true;    // 拦掉这次输入
    }
}
```

VM 侧需要有：`string UserName / Password / Phone / Bio / Amount`、`bool BioHasError`、`string BioError`。

**与 `AvNumberInput` 的分工**

| 场景 | 选谁 |
|---|---|
| 手机号、身份证号、编号、验证码（值是字符串、只需拦字符） | `AvTextBox`（`Text` 是 `string`）+ 自己在 `TextInput` 里拦非法字符 |
| 年龄、重量、金额、比例、折扣率（有范围 / 步进 / 小数位 / 单位） | `AvNumberInput`（值是 `double`，有 `Min/Max/Step/Precision`） |

**坑**

1. **`InputType` 当前不做任何输入过滤/校验**：`Number`、`Email` 只是把控件打成 `:input-number` / `:input-email` 伪类（api 文档里"仅接受 0-9、小数点、负号""失焦时进行简单正则校验"的描述与实现不符）。用户照样能输入任意字符——要限制输入请自己处理 `TextInput` 事件（`e.Handled = true`），或在提交前校验。`Text` 始终是 `string`，要数值语义请换 `AvNumberInput`。
2. `DebounceDelay` 只延迟 `TextChanged` **路由事件**，`Text` 属性本身（双向绑定回写）是即时的。想要"停止输入 500ms 后再查一次"，监听 `TextChanged`，不要在 VM 的 setter 里做防抖。
3. `MaxLength` 超出时是**把文本截断到 `MaxLength`**（而不是拒绝这次输入）；`IsOverLimit` 在 `CharCount == MaxLength` 时就已经是 true，不是"超了才 true"。
4. 清空按钮的显隐由主题状态控制：`:clearable` + 有焦点 + 非空（`:focus-within` + 非 `:empty`），且 `:readonly`/`:disabled` 时隐藏。所以 `IsClearable="True"` 不等于"× 常驻显示"。
5. `Clear()` 在 `IsReadOnly="True"` 或 `IsEnabled="False"` 时直接返回：既不换文本也不触发 `Cleared`。
6. `HasError`/`ErrorMessage` 只驱动外观与提示，既不阻断输入也不会自动复位；错误态要自己清。
7. 多行文本要同时写 `AcceptsReturn="True"` 和 `TextWrapping="Wrap"`，否则回车与换行表现不符合预期。

## 四、`AvNumberInput`（`Av.NumberInput.Controls`）

**要点**：组合式控件（内部是 `AvTextBox`，不继承它），`Value` 是 `double`。取值管道：`Parser → Clamp(Min/Max) → Precision(Round) → Formatter`。复用 `TextBoxSize`/`TextBoxVariant`（没有独立的 `NumberInputSize/Variant`）。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Value` | `double` | `0` | 当前值；双向绑定要显式 `Mode=TwoWay` |
| `Min` / `Max` | `double?` | `null` | 上下界（含），`null` 表示不限；超界自动夹紧 |
| `Step` | `double` | `1` | 步长（方向键 / Stepper / 滚轮） |
| `Precision` | `int` | `-1` | `-1` 不限、`0` 无小数、`N` 保留 N 位（四舍五入） |
| `Formatter` | `Func<double, string>` | `null` | 自定义显示格式化（VM 侧属性） |
| `Parser` | `Func<string, double?>` | `null` | 自定义解析，返回 `null` 表示失败 |
| `ShowStepper` | `bool` | `true` | 是否显示上/下步进按钮组 |
| `IsReadOnly` / `IsClearable` / `Placeholder` / `DebounceDelay` | — | `false`/`false`/`null`/`0` | 与 `AvTextBox` 同义 |
| `Size` / `Variant` | `TextBoxSize` / `TextBoxVariant` | `MD` / `Outline` | 复用 `AvTextBox` 的枚举 |
| `HasError` / `ErrorMessage` / `Prefix` / `Suffix` | — | `false`/`null`/`null`/`null` | 错误态、前后缀 |
| `IsAtMin` / `IsAtMax` / `IsFocused` | `bool` | 只读 | 是否到界 / 有焦点 |
| `DisplayText` | `string` | 只读 | 当前显示文本 |
| `CommittedValue` | `double` | 只读 | 最近一次成功提交的值 |
| `EffectiveIsEnabled` | `bool` | 只读 | 有效可用性（含只读等派生判断） |

**事件**

| 事件 | 参数 | 何时触发 |
|---|---|---|
| `ValueChanged` | `ValueChangedEventArgs`（`OldValue` / `NewValue` / `ChangeSource` / `IsUserInitiated`） | 值变化（Direct 路由） |
| `ValueCommitted` | `ValueChangedEventArgs` | **失焦 / Enter 提交**时（Direct 路由） |
| `MinReached` / `MaxReached` | `RoutedEventArgs` | 触底 / 触顶 |
| `StepperClick` | `StepperClickEventArgs`（`Direction` / `IsLongPress` / `RepeatCount`） | Stepper 单击或长按重复 |

**`ValueChangeSource` 的含义**（决定"这个变化是谁干的"）

| 取值 | 含义 |
|---|---|
| `Unknown` | 兜底值：代码赋值等非交互场景 |
| `Keyboard` | 键盘数字键 / 方向键 / PageUp·PageDown / Home·End |
| `StepperButton` | Stepper 上/下按钮点击或长按重复 |
| `MouseWheel` | 鼠标滚轮 |
| `Paste` | 粘贴板内容贴入 |
| `LostFocusCommit` | 失焦触发的提交 |
| `EnterCommit` | Enter 触发的提交 |
| `ParserError` | 解析失败（输入无法转为有效 `double`） |

**伪类**（api 文档未列，取自源码）：`:size-xs` `:size-sm` `:size-md` `:size-lg`、`:variant-outline` `:variant-filled` `:variant-underline`、`:error`、`:readonly`、`:disabled`、`:clearable`、`:stepper-hidden`、`:at-min`、`:at-max`。

**示例**

```xml
<StackPanel Spacing="12" Width="280">
  <av:AvNumberInput Value="{Binding Age, Mode=TwoWay}" Min="0" Max="150"
                    Step="1" Precision="0" Placeholder="年龄" />

  <av:AvNumberInput Value="{Binding Weight, Mode=TwoWay}" Min="0" Max="300"
                    Step="0.5" Precision="1" Suffix="kg"
                    IsClearable="True" Placeholder="体重" />

  <!-- 只输入不步进：等价于"带约束的文本框" -->
  <av:AvNumberInput Value="{Binding Rate, Mode=TwoWay}" Min="0" Max="1"
                    Step="0.01" Precision="2" ShowStepper="False" Placeholder="0~1" />

  <av:AvNumberInput Value="{Binding Discount, Mode=TwoWay}" Min="0" Max="100" Step="1"
                    ValueChanged="OnValueChanged"
                    ValueCommitted="OnValueCommitted"
                    HasError="{Binding DiscountHasError}"
                    ErrorMessage="{Binding DiscountError}" />
</StackPanel>
```

```csharp
using Av.NumberInput.Enums;   // ValueChangeSource
using Av.NumberInput.Events;  // ValueChangedEventArgs

private void OnValueChanged(object? sender, ValueChangedEventArgs e)
{
    // 实时预览：Stepper / 键盘 / 失焦都会走到这里
    if (e.ChangeSource == ValueChangeSource.ParserError)
    {
        // 输入非法：控件已把文本与 Value 回滚到 CommittedValue，并置了错误态
        return;
    }
    _vm.Preview(e.NewValue, userInitiated: e.IsUserInitiated);
}

private void OnValueCommitted(object? sender, ValueChangedEventArgs e)
{
    // 只在 Enter / 失焦提交路径触发 —— 写库放这里
    _ = _vm.SaveAsync(e.NewValue);
}
```

自定义货币格式（`Formatter`/`Parser` 是 VM 侧 `Func`）：

```csharp
public Func<double, string> CurrencyFormatter { get; } =
    v => v.ToString("C2", CultureInfo.GetCultureInfo("zh-CN"));

public Func<string, double?> CurrencyParser { get; } =
    s => double.TryParse(s, NumberStyles.Currency, CultureInfo.GetCultureInfo("zh-CN"), out var v)
        ? v : null;
```

```xml
<av:AvNumberInput Value="{Binding Price, Mode=TwoWay}" Min="0"
                  Formatter="{Binding CurrencyFormatter}"
                  Parser="{Binding CurrencyParser}"
                  Prefix="￥" Placeholder="金额" />
```

**坑**

1. **键入文本不会实时改 `Value`**：只有 Enter、失焦、Stepper、方向键 / PageUp·PageDown / Home·End、滚轮、或代码赋值才会写 `Value`。别在 VM 的 setter 里做"每次按键都校验/查询"。
2. `ValueCommitted` 只在 Enter / 失焦的**提交路径**触发；Stepper 与方向键改值只发 `ValueChanged`。**"什么时候写回数据库"就靠这个区分**：交互中要实时响应就听 `ValueChanged`，只在用户确认后落库就听 `ValueCommitted`。
3. 提交路径上即使**值没变**也会发一次 `ValueCommitted`（源码里成功分支无条件派发）——用它落库时要自己判重（比较 `e.NewValue != e.OldValue`，或加脏标记）。
4. 提交时解析失败，控件会自行：文本与 `Value` 回滚到 `CommittedValue`、置 `HasError=true`、`ErrorMessage` 为空时自动填 `"无法解析为数字"`，并派发一个 `ChangeSource=ParserError` 的 `ValueChanged`。如果你把 `HasError`/`ErrorMessage` 双向绑到了 VM，**会被控件覆盖**。
5. `Min`/`Max` 只做夹紧（超界静默改成边界值），不报错、不阻止输入；需要提示就监听 `MinReached`/`MaxReached`。
6. 已到界后继续点 Stepper：值不变，**只发 `MinReached`/`MaxReached`，不发 `ValueChanged`**（依赖 `ValueChanged` 判界会失效）。
7. `Formatter`/`Parser` 是 `Func<...>` 类型（VM 侧属性/字段），不能在 XAML 里写格式串；只是想要"固定小数位 + 单位"用 `Precision` + `Prefix`/`Suffix` 就够。
8. `Value` 注册时未声明双向默认绑定模式：**必须显式写 `Mode=TwoWay`**，否则用户改值不会回写到 VM。

## 五、`AvCheckBox` / `AvCheckBoxGroup`（`Av.CheckBox.Controls`）

**要点**：`AvCheckBox` 继承 `ToggleButton`，复用 `IsChecked`(`bool?`) / `IsThreeState` 三态语义；`AvCheckBoxGroup` 是 `ItemsControl`，把子项选中态汇总成 `SelectedValues`。

### 5.1 `AvCheckBox`

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `IsChecked` | `bool?` | `false` | 选中态（继承自 `ToggleButton`）；`null` = 半选 |
| `IsThreeState` | `bool` | `false` | 是否允许三态循环（继承） |
| `Label` | `string` | `null` | 标签文字（等价于 `Content`，语义更清晰） |
| `IsIndeterminate` | `bool` | `false` | 语义快捷通道：`true` ⇔ `IsChecked=null`，双向联动（默认双向绑定） |
| `Size` | `CheckBoxSize` | `MD` | 尺寸 |
| `LabelPlacement` | `CheckBoxLabelPlacement` | `Right` | 标签在勾选框左 / 右 |
| `LabelSpacing` | `double` | `-1` | 勾选框与标签的间距；`-1` = 用尺寸令牌默认值 |
| `HasError` / `ErrorMessage` | `bool` / `string` | `false` / `null` | 错误态与提示（供样式与 `FormItem` 消费） |
| `Value` | `object` | `null` | 组模式下的值键；`AvCheckBoxGroup` 用它匹配 `SelectedValues` |
| `Content` | `object` | — | 自定义标签内容（继承自 `ToggleButton`） |
| `CheckState` | `CheckState` | 只读 | 三态的枚举形式（`Unchecked`/`Checked`/`Indeterminate`） |
| `HasFocus` | `bool` | 只读 | 是否拥有焦点 |

**枚举**：`CheckBoxSize` = `SM`(14px/字号12) / `MD`(16px/字号14，默认) / `LG`(20px/字号15)；`CheckBoxLabelPlacement` = `Right`(默认) / `Left`；`CheckState` = `Unchecked`(0) / `Checked`(1) / `Indeterminate`(2)。

**事件**：`CheckStateChanged`（`CheckStateChangedEventArgs`，带 `OldValue`/`NewValue`，类型是 `bool?`）。

**伪类**：`:size-sm` `:size-md` `:size-lg`、`:label-left` `:label-right`、`:error`、`:three-state`（勾选态本身是 `ToggleButton` 内建的 `:checked`/`:unchecked`/`:indeterminate`）。

```xml
<StackPanel Spacing="12">
  <av:AvCheckBox Label="记住我" IsChecked="{Binding Remember, Mode=TwoWay}" />

  <av:AvCheckBox Label="全选（三态）" IsThreeState="True"
                 IsChecked="{Binding AllChecked, Mode=TwoWay}"
                 IsIndeterminate="{Binding AllIndeterminate, Mode=TwoWay}" />

  <av:AvCheckBox Label="我已阅读并同意用户协议"
                 IsChecked="{Binding Agreed, Mode=TwoWay}"
                 HasError="{Binding AgreedHasError}"
                 ErrorMessage="{Binding AgreedError}" />

  <!-- 需要富文本标签时用 Content 而不是 Label -->
  <av:AvCheckBox IsChecked="{Binding Agreed, Mode=TwoWay}">
    <TextBlock>
      <Run Text="我已阅读并同意 " />
      <Run Text="用户协议" TextDecorations="Underline" Foreground="#0ea5e9" />
    </TextBlock>
  </av:AvCheckBox>
</StackPanel>
```

VM 侧：`bool? Remember / AllChecked / Agreed`，以及 `bool AllIndeterminate`（`IsIndeterminate` 是 `bool`，不是 `bool?`）。

**坑**

1. VM 侧建议用 `bool?`：`IsChecked` 是 `bool?`，绑到 `bool` 属性时半选（`null`）无法回写。
2. 想要半选视觉不必和 `bool?` 较劲：直接绑 `IsIndeterminate="{Binding X}"`（`bool`，默认双向），它就是 `IsChecked=null` 的快捷通道。
3. `CheckStateChanged` 事件的 `OldValue`/`NewValue` 是 `bool?`，**不是** `CheckState` 枚举；要枚举值读只读属性 `CheckState`。
4. `Label` 与 `Content` 等价，二选一：写了 `Label` 就别再写 `Content`，要富文本标签用 `Content` 子元素。
5. 三态循环只在 `IsThreeState="True"` 时可用；两态控件里 `IsChecked=null` 只是一个"看着像未选中"的状态。
6. `HasError`/`ErrorMessage` 只驱动 `:error` 样式与提示，不阻断交互、不自动复位。

### 5.2 `AvCheckBoxGroup`

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | `null` | 数据源（字符串集合或对象集合） |
| `SelectedValues` | `IList` | `null` | 选中值集合，与子项 `Value` 匹配；默认双向绑定 |
| `Orientation` | `Orientation` | `Horizontal` | 排列方向 |
| `Columns` | `int` | `0` | `0` 流式布局；`>0` 切固定列 `UniformGrid` |
| `ItemSpacing` | `double` | `12` | 子项水平间距 |
| `RowSpacing` | `double` | `8` | 子项行间距（换行 / 多列时生效） |
| `Size` | `CheckBoxSize` | `MD` | 统一子项尺寸；子项显式设 `Size` 时以子项为准 |
| `LabelPath` / `ValuePath` / `DisabledPath` | `string` | `null` | 对象数据源时的标签 / 值键 / 禁用判定属性名 |
| `SelectAll` | `bool?` | `null` | 全选三态：`true` 全选 / `false` 全不选 / `null` 部分选中；写 `true`/`false` 可批量切换 |
| `HasError` / `ErrorMessage` | `bool` / `string` | `false` / `null` | 组级错误态 |
| `CheckedCount` / `TotalCount` | `int` | 只读 | 已选 / 总项数 |

**事件**：`SelectionChanged`（`CheckBoxGroupSelectionChangedEventArgs`，带 `AddedItems`/`RemovedItems`/`CurrentValues`）、`SelectAllChanged`。

**伪类**：`:orientation-horizontal` `:orientation-vertical`、`:grid`（`Columns > 0`）、`:error`。

```xml
<StackPanel Spacing="12">
  <!-- 字符串数据源 + 外部三态"全选" -->
  <StackPanel Orientation="Horizontal" Spacing="16">
    <av:AvCheckBox Label="全选" IsThreeState="True"
                   IsChecked="{Binding ElementName=HobbyGroup, Path=SelectAll, Mode=TwoWay}" />
    <TextBlock VerticalAlignment="Center"
               Text="{Binding ElementName=HobbyGroup, Path=CheckedCount}" />
  </StackPanel>
  <av:AvCheckBoxGroup x:Name="HobbyGroup"
                      ItemsSource="{Binding Hobbies}"
                      SelectedValues="{Binding SelectedHobbies, Mode=TwoWay}"
                      Orientation="Horizontal"
                      ItemSpacing="16" />

  <!-- 对象数据源 + 路径映射 + 固定 4 列 -->
  <av:AvCheckBoxGroup ItemsSource="{Binding Cities}"
                      SelectedValues="{Binding SelectedCities, Mode=TwoWay}"
                      LabelPath="Name" ValuePath="Id" DisabledPath="IsDisabled"
                      Columns="4" ItemSpacing="16" RowSpacing="10" />
</StackPanel>
```

VM 侧：`ObservableCollection<string> Hobbies`、`ObservableCollection<object?> SelectedHobbies`（元素与 `ValuePath` 取值同类型，例如 `"BJ"`）、`ObservableCollection<CityOption> Cities`（`CityOption` 含 `Id`/`Name`/`IsDisabled`）。也可直接用内置模型 `CheckBoxOption`（`Value`/`Label`/`IsDisabled`）省掉 Path 映射。

**坑**

1. 子项选中态靠"子项 `Value` 匹配 `SelectedValues` 元素"：对象数据源**必须给 `ValuePath`**，否则匹配不上，表现为"点了没反应"或选中态一刷新就丢。
2. `SelectedValues` 是 `IList`：双向绑定目标要是**可变集合**（`ObservableCollection<object?>`），元素类型要与 `ValuePath` 取值一致。
3. `SelectAll` 是 `bool?`：`null` 是"部分选中"的只读语义，别当普通 `bool` 绑；想批量切换要写 `true`/`false`。
4. `Columns > 0` 才切固定列网格（`:grid`），`Columns="0"` 是流式换行。
5. 单品禁用只能靠数据源的 `DisabledPath`（或手写子项）；组本身没有"禁用第 N 项"的 API。
6. 集合型值不适合直接套 `MinLength` 之类的 DataAnnotations 校验——示例工程的做法是另设一个"Count 镜像属性"作校验源，并在集合变更时手动 `ValidateAllProperties()`；要接 `FormItem` 就照抄这个套路。

## 六、`AvRadioButton` / `AvRadioGroup`（`Av.RadioButton.Controls`）

**要点**：`AvRadioButton` 继承 `RadioButton`（复用 `IsChecked`/`GroupName`/`Checked`/`Unchecked`/`IsCheckedChanged`/`Click`），**仅呈现两态**；`AvRadioGroup` 是 `ItemsControl`，把"组内唯一被选中"汇总成强类型值 `SelectedValue`。

### 6.1 `AvRadioButton`

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `IsChecked` | `bool?` | `false` | 选中态（继承）；本控件只呈现两态，`null` 无半选视觉 |
| `GroupName` | `string` | `null` | 互斥分组名（继承自 `RadioButton`） |
| `Label` | `string` | `null` | 标签文字（等价于 `Content`） |
| `Size` | `RadioButtonSize` | `MD` | 尺寸 |
| `LabelPlacement` | `RadioButtonLabelPlacement` | `Right` | 标签在圆环左 / 右 |
| `LabelSpacing` | `double` | `-1` | 圆环与标签间距；`-1` = 尺寸令牌默认值 |
| `HasError` / `ErrorMessage` | `bool` / `string` | `false` / `null` | 错误态与提示 |
| `Value` | `object` | `null` | 组模式下的值键（对散装单选无互斥作用） |
| `HasFocus` | `bool` | 只读 | 是否拥有焦点 |

**枚举**：`RadioButtonSize` = `SM`/`MD`(默认)/`LG`；`RadioButtonLabelPlacement` = `Right`(默认)/`Left`。

**伪类**：`:size-sm` `:size-md` `:size-lg`、`:label-left` `:label-right`、`:error`（勾选态是内建的 `:checked`/`:unchecked`）。

### 6.2 `AvRadioGroup`

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `ItemsSource` | `IEnumerable` | `null` | 数据源（字符串集合或对象集合） |
| `SelectedValue` | `object?` | `null` | 选中值，与 `ValuePath` 取值匹配；默认双向绑定 |
| `SelectedItem` | `object` | 只读 | 由 `ItemsSource` 反查出的原始数据项 |
| `IsAnySelected` | `bool` | 只读 | 是否已选中（`SelectedValue != null`） |
| `GroupName` | `string` | 自动 GUID | 透传给所有子项，保证容器外互斥隔离 |
| `Variant` | `RadioGroupVariant` | `Line` | `Line` 经典单选 / `Button` 分段选择器 |
| `Orientation` | `Orientation` | **`Vertical`** | 排列方向（单选默认竖排） |
| `Columns` | `int` | `0` | `0` 流式；`>0` 固定列 |
| `ItemSpacing` / `RowSpacing` | `double` | `8` / `8` | 子项间距 |
| `Size` | `RadioButtonSize` | `MD` | 统一子项尺寸；子项显式设 `Size` 时以子项为准 |
| `LabelPath` / `ValuePath` / `DisabledPath` | `string` | `null` | 对象数据源时的标签 / 值键 / 禁用判定属性名 |
| `HasError` / `ErrorMessage` | `bool` / `string` | `false` / `null` | 组级错误态 |

**枚举**：`RadioGroupVariant` = `Line`(默认) / `Button`(分段选择器，适合 2~5 个互斥选项)。

**事件**

| 事件 | 说明 |
|---|---|
| `SelectionChanged`（`RadioGroupSelectionChangedEventArgs`） | 变更后触发（Bubble），带 `OldValue`/`NewValue`/`OldItem`/`NewItem` |
| `SelectionChanging`（`RadioGroupSelectionChangingEventArgs`） | 变更**前**拦截（Tunnel，可 `Cancel=true`）；**只在用户交互切换时触发**，外部赋值 `SelectedValue` 不触发 |

**伪类**：`:variant-line` `:variant-button`、`:orientation-horizontal` `:orientation-vertical`、`:grid`、`:error`。

```xml
<StackPanel Spacing="14">
  <!-- 字符串数据源：数据驱动单选 -->
  <av:AvRadioGroup GroupName="gender"
                   ItemsSource="{Binding Genders}"
                   SelectedValue="{Binding SelectedGender, Mode=TwoWay}"
                   Orientation="Horizontal" ItemSpacing="12"
                   SelectionChanged="OnGenderChanged" />

  <!-- 分段选择器：2~5 个短文案互斥切换 -->
  <av:AvRadioGroup GroupName="view" Variant="Button" Size="MD"
                   ItemsSource="{Binding ViewModes}"
                   SelectedValue="{Binding SelectedViewMode, Mode=TwoWay}"
                   Orientation="Horizontal" />

  <!-- 对象数据源 + 路径映射 + 固定 3 列（香港项 IsDisabled=True 自动禁用） -->
  <av:AvRadioGroup ItemsSource="{Binding Cities}" LabelPath="Name" ValuePath="Id"
                   DisabledPath="IsDisabled" Columns="3" ItemSpacing="16"
                   SelectedValue="{Binding SelectedCity, Mode=TwoWay}" />

  <!-- 手写散装：需要逐项独立绑定 / 独立布局时 -->
  <StackPanel Orientation="Horizontal" Spacing="20">
    <av:AvRadioButton GroupName="pay" Label="微信" Value="wx"
                      IsChecked="{Binding IsPayWx, Mode=TwoWay}" />
    <av:AvRadioButton GroupName="pay" Label="支付宝" Value="ali"
                      IsChecked="{Binding IsPayAli, Mode=TwoWay}" />
  </StackPanel>
</StackPanel>
```

```csharp
using Av.RadioButton.Events;   // RadioGroupSelectionChangedEventArgs / ...ChangingEventArgs

private void OnGenderChanged(object? sender, RadioGroupSelectionChangedEventArgs e)
{
    // e.OldValue / e.NewValue / e.OldItem / e.NewItem
    _vm.OnGenderPicked(e.NewValue?.ToString());
}
```

VM 侧：`ObservableCollection<string> Genders`、`object? SelectedGender`、`string SelectedViewMode`、`object? SelectedCity`、`bool IsPayWx`/`IsPayAli`（或直接绑 `object? SelectedPay`）。

**坑**

1. `SelectedValue` 是 `object?`：字符串数据源直接绑 `string`；对象数据源**必须配 `ValuePath`**，且 VM 属性类型要与 `ValuePath` 取值一致（如 `Id` 是 `string` 就绑 `string`），否则选中态匹配不上。
2. `SelectionChanging`（可取消）**只在用户交互时触发**；程序里 `SelectedValue = xxx` 不会触发它——别拿它当"拦截一切变更"的钩子（文档如此，实测未做）。
3. `AvRadioGroup` 的 `Orientation` 默认是 `Vertical`（与 `AvCheckBoxGroup` 的 `Horizontal` 相反），排横排要显式写 `Orientation="Horizontal"`。
4. `AvRadioButton` 只呈现两态：`IsChecked=null` 不会显示半选视觉（不要指望它做三态）。
5. 手写散装单选必须共享 `GroupName` 才互斥；不写 `GroupName` 时互斥范围取决于容器结构，跨面板的项可能被错误分组或互斥失效。
6. `Value` 只对 Group 有意义；散装 `AvRadioButton` 的 `Value` 不参与互斥判定，别用它当家值（要读选中项就绑各自的 `IsChecked`）。
7. `Variant="Button"` 适合短文案 2~5 项；文案长、项数多时用默认 `Line`。

## 七、`AvSwitch`（`Av.Switch.Controls`）

**要点**：继承 `ToggleButton`，语义是"立即生效的开关"。明确**不重写** `OnChecked`/`OnUnchecked` 虚方法，统一走 `IsCheckedChanged` 事件。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `IsChecked` | `bool?` | `false` | 开关状态（继承自 `ToggleButton`，`null` = 半选） |
| `Size` | `SwitchSize` | `MD` | `SM`(24×14) / `MD`(36×20) / `LG`(48×28) |
| `Label` | `string` | `null` | 标签文字（等价于 `Content`） |
| `LabelPlacement` | `SwitchLabelPlacement` | `Right` | 标签位置 |
| `LabelSpacing` | `double` | `-1` | 开关与标签间距；`-1` = 尺寸令牌默认值 |
| `OnLabel` / `OffLabel` | `string` | `null` | 开关**内部**显示的开 / 关文字 |
| `CheckedContent` / `UncheckedContent` | `object` | `null` | 开 / 关态的内容槽 |
| `IsLoading` | `bool` | `false` | 加载态（强制 `LoadingState=Loading`） |
| `LoadingState` | `SwitchLoadingState` | `None` | 加载态细分 |
| `HasError` / `ErrorMessage` | `bool` / `string` | `false` / `null` | 错误态与提示（提示不在自身内展示，由外层消费） |
| `ToggleCommand` / `ToggleCommandParameter` | `ICommand` / `object` | `null` | 切换命令；**当前实现不会执行它**（源码无调用点），见"坑" 4 |
| `IsOn` | `bool` | 只读 | `IsChecked == true` 的语义访问器 |
| `HasFocus` / `EffectiveIsEnabled` | `bool` | 只读 | 焦点 / 有效可用性 |

**枚举**

| 枚举 | 取值 |
|---|---|
| `SwitchSize` | `SM` / `MD`(默认) / `LG`（没有 `XS`） |
| `SwitchLabelPlacement` | `Right`(默认) / `Left` |
| `SwitchLoadingState` | `None`(默认) / `Loading`(强制：Spinner + Thumb 半透明) / `Success`(✓) / `Error`(✕，可同时 `HasError=true`) —— `Success`/`Error` 的约 1.2s 自动回退**只在 `IsLoading` 由 `true→false` 时启动**，见"坑" 3 |

**事件**：`IsCheckedChanged`（`SwitchIsCheckedChangedEventArgs`，带 `OldValue`/`NewValue`/`Source`/`IsUserInitiated`，Direct 路由；**推荐用它替代重写 `OnChecked`/`OnUnchecked`**）、`IsLoadingChanged`（`SwitchLoadingChangedEventArgs`，带 `OldValue`/`NewValue`/`OldState`/`NewState`）。

**伪类**：`:size-sm` `:size-md` `:size-lg`、`:label-left` `:label-right`、`:error`、`:state-loading`、`:state-success`、`:state-error`（开 / 关态是内建的 `:checked`/`:unchecked`/`:indeterminate`）。

```xml
<StackPanel Spacing="12">
  <av:AvSwitch Label="启用通知" IsChecked="{Binding NotifyEnabled, Mode=TwoWay}"
               IsLoading="{Binding IsSaving}"
               IsCheckedChanged="OnNotifyChanged" />

  <av:AvSwitch Label="自动同步" LabelPlacement="Left" Size="SM"
               OnLabel="开" OffLabel="关"
               IsChecked="{Binding AutoSync, Mode=TwoWay}" />

  <!-- "成功/失败闪一下"必须走 IsLoading 路径：先 IsLoading=true → 再把 LoadingState 置为
       Success/Error → 最后 IsLoading=false（这时才启动 1.2s 回退计时器） -->
  <av:AvSwitch Label="数据校验"
               IsChecked="{Binding Validated, Mode=TwoWay}"
               IsLoading="{Binding IsSaving}"
               LoadingState="{Binding SaveState}"
               HasError="{Binding SyncHasError}" ErrorMessage="{Binding SyncError}" />
</StackPanel>
```

```csharp
using Av.Switch.Enums;    // SwitchLoadingState
using Av.Switch.Events;   // SwitchIsCheckedChangedEventArgs

private void OnNotifyChanged(object? sender, SwitchIsCheckedChangedEventArgs e)
{
    if (!e.IsUserInitiated) return;           // 只处理用户操作，忽略绑定/代码赋值
    _ = _vm.ApplyAsync(e.NewValue == true);
}

// VM 侧：驱动"成功/失败闪一下"的正确顺序
private async Task SaveAsync()
{
    IsSaving = true;                                    // 1. 置 true（会强制 LoadingState=Loading）
    SaveState = SwitchLoadingState.Success;             // 2. 在加载期间改成 Success/Error
    await Task.Delay(300);
    IsSaving = false;                                   // 3. 置 false → 启动 1.2s 回退计时器
}
```

VM 侧：`bool NotifyEnabled / AutoSync / Validated`、`bool IsSaving`、`SwitchLoadingState SaveState`、`bool SyncHasError`、`string SyncError`。

**坑**

1. 语义是"立即生效"：`IsChecked` 一变就该落库 / 生效，不要再套一层"保存"按钮（要"勾选后统一提交"请用 `AvCheckBox`）。
2. 不要重写 `OnChecked`/`OnUnchecked`：本控件明确不重写这些虚方法，统一用 `IsCheckedChanged`（文档明示）。
3. `Success`/`Error` 的 1.2s 自动回退**有前提**：计时器只在 `IsLoading` 属性由 `true→false` 的那一次变更里启动（且此刻 `LoadingState` 已是 `Success`/`Error`）。所以**静态写 `LoadingState="Success"` 不会自动回退**，会一直停在成功态。要看到回退必须走 `IsLoading` 路径：先 `IsLoading=true` → 在加载期间把 `LoadingState` 设为 `Success`/`Error` → 再 `IsLoading=false`。注意 `IsLoading=true` 会把 `LoadingState` 强制覆盖成 `Loading`，因此状态要在 `IsLoading=true` **之后**设。
4. **`ToggleCommand` 当前版本不会被执行**：源码只声明了这个依赖属性（`AvSwitch.cs` 的属性注册与访问器）和一段注释，全库没有任何 `ToggleCommand.Execute(...)` 调用点——api 文档与组件文档里"仅在用户主动点击 / 键盘时执行"的描述与实现不符。要响应开关变化请用 `IsChecked` 双向绑定 + `IsCheckedChanged` 事件（包括"代码改值也要执行"的场景，在事件里统一处理，用 `IsUserInitiated` 区分来源）；需要命令就把它挂在别的控件上（如 `AvButton.Command`）。
5. 用 `IsCheckedChangedEventArgs.IsUserInitiated` 区分"用户操作"与"绑定 / 代码赋值"，这是最省事的判据（`false` 表示后者）。
6. 尺寸只有 `SM/MD/LG`；`LabelSpacing="-1"` 是"用令牌默认值"的哨兵值，不是 0。

## 八、`AvSlider` / `AvRangeSlider`（`Av.Slider.Controls`）

**要点**：两者都基于 `TemplatedControl`（不继承 `RangeBase`，`AvRangeSlider` 也不继承 `AvSlider`）。取值管道 `Clamp(Min/Max) → Step 对齐 → Snap-to-Tick`；**提交管道** `DragCompleted / LostFocus / Enter / Escape`。这是判断"什么时候写回数据库"的关键。
（顺序以源码实现为准：`SnapToAllowed` 是**先按 `Step` 对齐、再按 `TickFrequency`/`Ticks` 吸附**，而 api 文档的类描述写的是"Snap-to-Tick → Step 对齐"，顺序相反、结果不同。）

### 8.1 `AvSlider`（单值）

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `Value` | `double` | `0` | 当前值；双向绑定要显式 `Mode=TwoWay` |
| `Min` / `Max` | `double` | `0` / `100` | 取值范围（Clamp 到 `[Min, Max]`） |
| `Step` | `double` | `1` | 步长（方向键 / 点击轨道）；必须 **> 0** |
| `IsSnapToTick` | `bool` | `false` | 是否把 `Value` 吸附到 `TickFrequency`/`Ticks` |
| `TickFrequency` | `double` | `0` | 刻度间隔；`0` = 不生成自动刻度；与 `Ticks` 互斥（`Ticks` 优先） |
| `Ticks` | `IEnumerable<double>` | `null` | 自定义刻度位置集合 |
| `TickPlacement` | `SliderTickPlacement` | `BottomRight` | 刻度相对轨道的显示位置（只影响视觉） |
| `Orientation` | `SliderOrientation` | `Horizontal` | 水平 / 垂直 |
| `Size` | `SliderSize` | `MD` | `SM`(Thumb14/Track3/Tick6) / `MD`(18/4/8) / `LG`(22/6/10) |
| `Variant` | `SliderVariant` | `Solid` | `Solid` 实心已选段 / `Outline` 描边 / `Soft` 10% 透明主色 |
| `IsReadOnly` | `bool` | `false` | 只读（`:readonly`）；`IsEnabled=false` 才是整体禁用 |
| `Header` | `string` | `null` | 轨道上方的标题文字 |
| `IsTooltipVisible` / `TooltipFormat` | `bool` / `string` | `true` / `null` | 拖动时气泡显隐与格式：**单个数值格式串**（`"F0"`、`"P0"`、`"G"`），不支持复合格式 |
| `HasError` / `ErrorMessage` | `bool` / `string` | `false` / `null` | 错误态与提示 |
| `IsAtMin` / `IsAtMax` / `IsDragging` | `bool` | 只读 | 是否触底 / 触顶 / 拖拽中 |
| `CommittedValue` | `double` | 只读 | 最近一次提交的值 |

**枚举**

| 枚举 | 取值 |
|---|---|
| `SliderTickPlacement` | `None` / `TopLeft`(垂直=线左侧) / `BottomRight`(水平=线下方，默认) / `Outside`(两侧都画) / `Inside`(从轨道向内延伸) |
| `SliderOrientation` | `Horizontal`(默认) / `Vertical` |
| `SliderSize` | `SM` / `MD`(默认) / `LG` |
| `SliderVariant` | `Solid`(默认) / `Outline` / `Soft` |
| `SliderValueChangeSource` | `Unknown`(代码/绑定) / `Pointer`(拖拽) / `Keyboard` / `TrackClick`(点轨道跳转) / `Snap` / `Clamp` —— **事件里实际只会出现前四个**：源码中 `Snap`、`Clamp` 两个枚举值没有任何赋值点（文档称的"吸附/夹紧二次修正会报这两个源"在实现里没有） |
| `SliderValueCommitSource` | `Unknown` / `DragCompleted` / `LostFocus` / `Enter` / `Escape`(值回滚到 `CommittedValue`) |

**事件**

| 事件 | 参数 | 何时触发 |
|---|---|---|
| `ValueChanged` | `SliderValueChangeEventArgs`（`OldValue`/`NewValue`/`ChangeSource`/`IsUserInitiated`） | 值变化（**拖动中会高频触发**） |
| `ValueCommitted` | `SliderValueCommitEventArgs`（`Value`/`CommitSource`/`IsUserInitiated`） | 拖拽结束 / 失焦 / Enter / Escape |
| `MinReached` / `MaxReached` | `RoutedEventArgs` | 触底 / 触顶 |
| `DragStarted` / `DragCompleted` | `RoutedEventArgs` | Thumb 按下 / 释放（Bubbling） |

**伪类**：`:size-sm` `:size-md` `:size-lg`、`:variant-solid` `:variant-outline` `:variant-soft`、`:orientation-horizontal` `:orientation-vertical`、`:tick-none` `:tick-top-left` `:tick-bottom-right` `:tick-outside` `:tick-inside`、`:error`、`:readonly`、`:disabled`、`:at-min`、`:at-max`、`:dragging`、`:tooltip-visible`、`:snap-to-tick`（`:snap-to-tick` 为源码确认，文档 14 项里未列），另可用内建的 `:focus`/`:hover`/`:pressed`。
键盘：获得焦点后 ←/→（或 ↑/↓）单步、PgUp/PgDn 走 `10 × Step`、Home/End 直达 `Min`/`Max`。

**示例**

```xml
<StackPanel Spacing="16" Width="380">
  <av:AvSlider Header="音量" Value="{Binding Volume, Mode=TwoWay}"
               Min="0" Max="100" Step="1"
               TickPlacement="BottomRight" TickFrequency="10"
               TooltipFormat="F0"
               ValueChanged="OnVolumeChanged"
               ValueCommitted="OnVolumeCommitted" />

  <av:AvSlider Header="折扣率" Value="{Binding Discount, Mode=TwoWay}"
               Min="0" Max="1" Step="0.01"
               IsSnapToTick="True" TickFrequency="0.1" TooltipFormat="P0" />
</StackPanel>
```

```csharp
using Av.Slider.Enums;    // SliderValueCommitSource
using Av.Slider.Events;   // SliderValueChangeEventArgs / SliderValueCommitEventArgs

private void OnVolumeChanged(object? sender, SliderValueChangeEventArgs e)
    => _vm.Preview(e.NewValue, userInitiated: e.IsUserInitiated);   // 拖动中实时预览

private void OnVolumeCommitted(object? sender, SliderValueCommitEventArgs e)
{
    // 拖拽结束 / 失焦 / Enter（Escape 时 e.Value 是回滚后的 CommittedValue）
    if (e.CommitSource == SliderValueCommitSource.Escape) return;
    _ = _vm.SaveVolumeAsync(e.Value);     // 写库放这里
}
```

VM 侧：`double Volume / Discount`。

**坑**

1. **`Value` 必须显式 `Mode=TwoWay`**：注册时未声明双向默认绑定模式，省略只写不读回（拖完 VM 里还是旧值）。
2. 拖动过程中 `ValueChanged` 会高频触发（`ChangeSource=Pointer`）。**写数据库 / 发请求放 `ValueCommitted`**（拖拽结束 / 失焦 / Enter）；实时预览才用 `ValueChanged`。注意：吸附与夹紧的二次修正**不会**再单独发一条事件，所以 `ChangeSource` 只可能是 `Pointer`/`Keyboard`/`TrackClick`/`Unknown`（`Snap`/`Clamp` 枚举值存在但没有赋值点）。
3. `ValueCommitted` 即使值没变也会发（源码的提交函数无条件派发）——落库前自己判重（`e.Value != CommittedValue` 或加脏标记）。
4. `Escape` 也是提交源（`SliderValueCommitSource.Escape`）：此时 `Value` 已回滚到 `CommittedValue`，如果不加判断就会把"回滚值"当成用户输入落库。
5. `Step` 必须 > 0（源码在属性注册时带 `validate`）：写 `Step="0"` 会抛 `ArgumentException`。api 文档方法说明里那句"Step=0 表示连续模式"与源码校验冲突，**以源码为准**。
6. `IsSnapToTick="True"` 后 `Value` 会被吸附到刻度，但**吸附本身不会再发一条 `ChangeSource=Snap` 的事件**：你收到的那一条事件的 `NewValue` 就已经是吸附后的值；`Ticks` 与 `TickFrequency` 互斥，`Ticks` 优先。对齐顺序是**先 Step、后 Snap 吸附**。
7. `Size` 只有 `SM/MD/LG`（Gallery 页面文案里写的 `XS` 不存在），`Variant` 是 `Solid/Outline/Soft`（不是 Fill/Borderless）——以 api 文档为准。
8. `IsReadOnly="True"` 只挡拖拽 / 键盘改值；要整体禁用（变灰、不接收交互）用 `IsEnabled="False"`。
9. `TooltipFormat` 走的是 `Value.ToString(TooltipFormat)`，**只吃单个数值格式串**（`"F2"` / `"P0"` / `"N0"` / `"G"`）：传 `"¥{0:F2}"` 这种复合格式不会做占位替换，`{0}` 不会变成数值，显示出来不是你要的带单位金额——想带单位请自己在气泡文本之外拼（或别用 `TooltipFormat`）。

### 8.2 `AvRangeSlider`（双值区间）

**要点**：`LowerValue`/`UpperValue` 各自独立；`AllowOverlap=false`（默认）时由控件强制 `Upper - Lower ≥ MinRange`，并受 `MaxRange` 上限约束。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `LowerValue` / `UpperValue` | `double` | `0` / `1` | 区间两端；各自都要 `Mode=TwoWay` |
| `Min` / `Max` | `double` | `0` / `100` | 总取值范围 |
| `Step` | `double` | `1` | 步长（必须 > 0） |
| `MinRange` / `MaxRange` | `double?` | `null` | 区间宽度下限 / 上限 |
| `AllowOverlap` | `bool` | `false` | 是否允许两端重叠 |
| `IsSnapToTick` / `TickFrequency` / `Ticks` | — | `false`/`0`/`null` | 与 `AvSlider` 同义 |
| `TickPlacement` / `Orientation` / `Size` / `Variant` | — | `BottomRight`/`Horizontal`/`MD`/`Solid` | 与 `AvSlider` 同名同值（独立定义，不继承） |
| `IsReadOnly` / `Header` / `IsTooltipVisible` / `TooltipFormat` | — | `false`/`null`/`true`/`null` | 与 `AvSlider` 同义 |
| `HasError` / `ErrorMessage` | — | `false`/`null` | 错误态与提示 |
| `IsAtMin` / `IsAtMax` / `IsAtMinRange` / `IsAtMaxRange` / `IsOverlap` | `bool` | 只读 | 触界 / 区间宽度触限 / 重叠 |
| `CommittedLowerValue` / `CommittedUpperValue` | `double` | 只读 | 最近一次提交的区间 |
| `EffectiveRange` | `double` | 只读 | 当前区间宽度 |
| `IsLowerDragging` / `IsUpperDragging` | `bool` | 只读 | 哪一侧在拖拽中 |

**事件**：`RangeChanged`、`RangeCommitted`（参数均为 `RangeValueChangeEventArgs`，带 `OldLowerValue`/`NewLowerValue`/`OldUpperValue`/`NewUpperValue`/`ChangedThumb`/`ChangeSource`/`SourceControl`）、`LowerDragStarted`/`LowerDragCompleted`、`UpperDragStarted`/`UpperDragCompleted`、`MinRangeReached`/`MaxRangeReached`、`MinReached`/`MaxReached`、`RangeOverlap`。
注意：`RangeCommitted` 的参数里 `ChangedThumb` 恒为 `Lower`、`ChangeSource` 恒为 `Unknown`，且 `RangeValueChangeEventArgs` 没有"提交源"字段——**提交事件里拿不到"是谁提交的、哪一侧动的"**（源码如此）。

**枚举**：`RangeThumb` = `Lower`(0) / `Upper`(1)；其余同 `AvSlider`。

**伪类**：`:size-sm|md|lg`、`:variant-solid|outline|soft`、`:orientation-horizontal|vertical`、`:tick-none|top-left|bottom-right|outside|inside`、`:error`、`:readonly`、`:disabled`、`:at-min`、`:at-max`、`:at-min-range`、`:at-max-range`、`:overlap`、`:lower-dragging`、`:upper-dragging`、`:tooltip-visible`、`:snap-to-tick`。
（api 文档把它们记作 `:lower-focused`/`:upper-focused`，源码实际设置的是 `:lower-dragging`/`:upper-dragging`——写选择器时以源码为准，文档待修。）

**示例**

```xml
<av:AvRangeSlider Min="0" Max="1000" Step="10" MinRange="50"
                  LowerValue="{Binding PriceMin, Mode=TwoWay}"
                  UpperValue="{Binding PriceMax, Mode=TwoWay}"
                  Header="价格区间" TooltipFormat="F0"
                  RangeChanged="OnRangeChanged"
                  RangeCommitted="OnRangeCommitted" />
```

```csharp
using Av.Slider.Events;   // RangeValueChangeEventArgs

private void OnRangeChanged(object? sender, RangeValueChangeEventArgs e)
    => _vm.PreviewRange(e.NewLowerValue, e.NewUpperValue, e.ChangedThumb);  // 拖动中

private void OnRangeCommitted(object? sender, RangeValueChangeEventArgs e)
    => _ = _vm.SaveFilterAsync(e.NewLowerValue, e.NewUpperValue);           // 提交才写库
```

VM 侧：`double PriceMin / PriceMax`。

**坑**

1. `LowerValue`/`UpperValue` **两个都要 `Mode=TwoWay`**（同样没有双向默认绑定模式），漏一个就会出现"拖完只回写一半"。
2. `AllowOverlap=false`（默认）+ `MinRange` 非空时，控件会把另一侧"推着走"以满足最小宽度；`MaxRange` 会限制区间宽度上限——拖动时值被改写是设计行为，不是 bug。
3. `RangeChanged` 在拖动中高频触发，落库请用 `RangeCommitted`；`ChangedThumb` 只在 `RangeChanged` 里可信（`RangeCommitted` 里恒为 `Lower`）。落库前要判重：`RangeCommitted` 即使区间没变也会发一次。
4. 垂直方向要自己给高度（`Orientation="Vertical"` + `Height="180"`），否则高度塌到 Header 尺寸。
5. 它与 `AvSlider` 是两套独立类型：不能把 `AvSlider` 的 `Value`/`CommittedValue`/`IsDragging` 名照搬到 `RangeSlider`（后者的对应成员是 `LowerValue`/`UpperValue`/`CommittedLowerValue`/`IsLowerDragging` 等）。

## 九、组合套路

**表单提交（推荐主线）**

```xml
<av:FormItem Label="体重（kg）" BindingPath="Weight" LabelWidth="100">
  <av:AvNumberInput Min="0" Max="300" Step="0.1" Precision="1" />
</av:FormItem>

<StackPanel Orientation="Horizontal" Spacing="8" HorizontalAlignment="Right">
  <av:AvButton Content="取消" Variant="Secondary" Command="{Binding CancelCommand}" />
  <av:AvButton Content="保存" Variant="Primary"
               IsLoading="{Binding IsSaving}"
               IsEnabled="{Binding CanSave}"
               Command="{Binding SaveCommand}" />
</StackPanel>
```

- 输入控件放进 `FormItem` 时，不要在输入控件上再写 `Text`/`Value` 绑定——由 `FormItem.BindingPath` 负责（见表单分册）。
- `AvButton` 不校验 `CanExecute`，所以"条件不满足就不给点"要用 `IsEnabled="{Binding CanSave}"`（或命令内判断）。
- "保存中"用 `IsLoading`：既给反馈，又天然屏蔽重复提交。

**选择项的层级选择**

| 项数 / 场景 | 用哪个 |
|---|---|
| 2~5 个短文案互斥 | `AvRadioGroup Variant="Button"`（分段选择器） |
| 6 个以上互斥 | `Select` / `AvSelectTable`（选择器分册） |
| 多选 | `AvCheckBoxGroup` |
| 单个是/否且要"提交时生效" | `AvCheckBox` |
| 单个是/否且"立即生效" | `AvSwitch` |

**数值 + 回显**：`AvNumberInput.Value` / `AvSlider.Value` 都是 `double`，旁边直接 `Text="{Binding Weight, StringFormat='{}{0:F1} kg'}"` 回显即可，不需要额外转换器。

## 十、来源

- api：`Av.Button.md`、`Av.TextBox.md`、`Av.NumberInput.md`、`Av.CheckBox.md`、`Av.RadioButton.md`、`Av.Switch.md`、`Av.Slider.md`、`Av.Theme.md`（`IconKeyConverter` 一节）
- 示例工程：`Gallery/Views/ButtonDemo/`、`TextBoxDemo/`、`NumberInputDemo/`、`CheckBoxDemo/`、`RadioButtonDemo/`、`SwitchDemo/`、`SliderDemo/`（写法已按本分册规范改写为 `av:` 命名空间，未沿用其中的 `clr-namespace` 声明与硬编码颜色；其中 Slider 页的尺寸 / 变体文案有误，以 api 文档为准）
- 兜底核实（api 文档未列伪类 / 默认值 / 交互语义时使用）：`Av.TextBox/Controls/AvTextBox.cs`（+ `AvTextBox.Properties.cs`）、`Av.NumberInput/Controls/AvNumberInput.Properties.cs`、`AvNumberInput.Interaction.cs`、`Av.Slider/Controls/AvSlider.Properties.cs`、`AvRangeSlider.Properties.cs`、`AvSlider.cs`、`AvSlider.Interaction.cs`、`AvRangeSlider.Interaction.cs`、`Av.CheckBox/Controls/AvCheckBox.cs`、`AvCheckBoxGroup.cs`、`Av.RadioButton/Controls/AvRadioButton.cs`、`AvRadioGroup.cs`、`Av.Switch/Controls/AvSwitch.cs`、`Av.Theme/Icons/IconKeyConverter.cs`、`Themes/tokens/icons.toml`、`Av.TextBox/Themes/TextBox.States.axaml`
- **文档与实现不一致时，本分册一律以源码为准**，已在正文逐条标注的冲突共 7 处：`AvTextBox.InputType` 不做输入过滤/校验、`AvSwitch.ToggleCommand` 无执行点、`AvSwitch` 的 `Success`/`Error` 自动回退有前提、`AvSlider.Step=0` 会被 `validate` 拒绝、`AvSlider` 取值管道顺序（先 Step 后 Snap，与类描述相反）、`SliderValueChangeSource.Snap`/`Clamp` 无赋值点、`AvRangeSlider` 的 `:lower-dragging`/`:upper-dragging` 与文档记的 `:lower-focused`/`:upper-focused` 不符。向组件作者反馈时可逐条对照。
