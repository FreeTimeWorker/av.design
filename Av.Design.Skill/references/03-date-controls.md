# 日期与时间类控件

> 何时看这份：界面里要选日期 / 日期范围 / 日期+时间 / 纯时间时。
> 涉及组件：`AvDatePicker`、`AvDateRangePicker`、`AvDateTimePicker`、`AvTimePicker`（面板 `AvCalendarPanel` / `AvTimePanel` 只在需要把日历或时间列直接嵌进页面时用）。
> 所有元素名都带 `Av` 前缀（`AvDatePicker` 等，不是 `DatePicker`）。四者的 CLR 命名空间都是 `Av.DatePicker.Controls`；枚举在 `Av.DatePicker.Enums`，事件参数在 `Av.DatePicker.Events`，快捷项接口在 `Av.DatePicker.Models` —— 后三者**不在** `av:` 里，code-behind `using` 它们即可。

## 一、怎么选（选型）

| 需求 | 用哪个 | 值属性（类型） | 一句话 |
|---|---|---|---|
| 只要一个日期（业务日期、出生日期、对账日） | `AvDatePicker` | `SelectedDate`（`DateTime?`） | 输入框 + 下拉单月历，最常用 |
| 要起止区间（报表/查询区间） | `AvDateRangePicker` | `StartDate` / `EndDate`（`DateTime?`），便捷属性 `Range`（`(DateTime Start, DateTime End)?`） | 双月历，两次点击成区间，可限最大天数 |
| 日期和时间一起选（预约、计划时间） | `AvDateTimePicker` | `SelectedDateTime`（`DateTime?`） | 左日历 + 右时分秒列，一次选定 |
| 只要时间（上班时间、会议时段） | `AvTimePicker` | `SelectedTime`（`TimeSpan?`） | 三列滚动（时/分/秒）+ 12/24 小时制 |
| 把日历/时间列嵌在页面里（不放下拉） | `AvCalendarPanel` / `AvTimePanel` | 同上 | 独立 TemplatedControl，另有面板级独占属性（见第七节） |

取舍提示：

- 区间**不含时间部分**，需要"从 09:00 到 18:00"就用两个 `AvDateTimePicker` 或 `AvTimePicker` 组合。
- `AvDateRangePicker` **没有** `Size` / `Variant` / `DisplayMode`（也就没有周/月/年视图），也没有 `ShowWeekNumbers` / `IsSundayDisabled` 这类面板级开关。
- 四个控件的值属性都是**受控属性**，绑定必须显式写 `Mode=TwoWay`（属性注册时未声明 `TwoWay` 默认绑定模式），否则面板选完不会回写 VM。

## 二、四个控件共有的规则

**值变更事件 / "确认"事件，以及它们到底什么时候触发（源码实测口径）**

| 控件 | 值变更事件（含程序赋值/绑定） | 带来源字段的"确认"事件 | 确认事件的真实触发面 |
|---|---|---|---|
| `AvDatePicker` | `SelectedDateChanged`（恒 `Unknown`/`false`） | `DateSelected` | 面板自身 `SelectedDate` 变化即派发（恒 `Unknown`/`false`）+ 控件转发 → **程序赋值也会触发**；真来源只有 `ApplyShortcut(...)`（`Shortcut`）与 Delete 键清空（`ClearButton`） |
| `AvDateRangePicker` | `StartDateChanged` / `EndDateChanged` / `RangeChanged` | 无（`RangeChanged` 只有新旧值，没有来源字段） | 用 `RangeChanged` + `DropDownClosed` 组合判断交互 |
| `AvDateTimePicker` | `SelectedDateTimeChanged` | `DateTimeSelected` | 只在公开 `CloseDropDown()` 里派发：点触发按钮关闭 / Esc / F4；点外部 light-dismiss、滚动溢出自动关闭**不触发** |
| `AvTimePicker` | `SelectedTimeChanged`（恒 `Unknown`/`false`） | `TimeSelected` | 只有三处：时间面板内回车（`Keyboard`）、`ApplyShortcut(...)`（`Shortcut`）、Delete 键清空（`ClearButton`）——**点时间项与滚轮不派发** |

- ⚠️ **不要用 `ChangeSource`/`IsUserInitiated` 区分"用户操作"与"程序赋值"**，本组控件做不到：
  - `SelectedDateChanged` / `SelectedTimeChanged` 用不带来源的重载派发，`ChangeSource` 恒 `Unknown`、`IsUserInitiated` 恒 `false`（用户点击路径也一样）。
  - `AvDatePicker.DateSelected` 也不是"仅用户"：`AvCalendarPanel` 在自身 `SelectedDate` **任何**变化时无条件派发 `DateSelected`（固定 `DateChangeSource.Unknown`、`isUserInitiated: false`），控件再原样转发一次；而控件在 `SelectedDate` 变化时又会回写面板 → **VM/绑定赋值同样会触发 `DateSelected`**（模板应用后每次赋值触发一次）。
  - 单元格点击路径的 `OnDayCellClick(DateTime, DateChangeSource = UserClick)` 形参从未被函数体使用，所以"点单元格"得到的是 `Unknown`/`false`；控件级的"今天"按钮（`PART_TodayButton`）与"清空"按钮（`PART_ClearButton`）分支在默认模板里没有对应元素、未接线，因此 `DateChangeSource.TodayButton` / `UserClick` / `Keyboard` / `MinReached` / `MaxReached` / `ParserError` 在默认模板下**都不会产生**。
  - 可用的判据只有：`DropDownOpened` / `DropDownClosed`（只由交互产生）、`DateTimeSelected`（仅那条 `CloseDropDown()` 路径）、以及自己在 VM 里记录赋值的时机。
- 错误态 `HasError`（`bool`，默认 `false`）+ `ErrorMessage`（`string?`）四者都有，由 `FormItem` 校验或 VM 手动设置；`AvDateRangePicker` 只有这两个视觉属性，没有 `Size`/`Variant`。

**清空**：`IsClearable`（`bool`，默认 `false`）会显示内部 `AvTextBox` 的清空按钮，但**两条链路的派发行为不同**：

| 触发方式 | 内部链路 | 结果 |
|---|---|---|
| 点输入框里的 × 按钮 | `AvTextBox.Cleared` → 控件的 `OnTextBoxCleared` | 值置 `null`、清 `HasError`，**不派发**确认事件（`SelectedDateChanged`/`SelectedTimeChanged` 照发） |
| 键盘 Delete（需 `IsClearable` 且当前有值） | 控件键盘处理 → 控件自己的清空分支 | 值置 `null`，并额外派发一次确认事件，带 `ChangeSource = ClearButton`、`IsUserInitiated = true` |

（`AvDatePicker` / `AvTimePicker` 模板里没有 `x:Name="PART_ClearButton"`，控件级"清空按钮 → `ClearButton` 事件"的分支在默认模板下未接线，`ClearButton` 来源实际只从 Delete 键路径产生。）

**关于示例中的 VM 片段**：`[ObservableProperty]` 是 `CommunityToolkit.Mvvm` 源生成器写法（本仓库 Gallery 的用法），换成普通属性 + `INotifyPropertyChanged` 等价；XAML 里 `DateSelected="OnDateSelected"` 这类事件处理器写在**页面的 code-behind**（`UserControl`）里，参数类型要用 `Av.DatePicker.Events.*`。

## 三、`AvDatePicker`

**要点**：单日期选择。组合实现（内部 `AvTextBox` + `AvCalendarPanel`），输入框**始终只读**（`:readonly` 恒真），输入行点击即打开面板；值以 `DateTime?` 存储，面板选中后自动把 `DisplayMonth` 翻到该日期所在月。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `SelectedDate` | `DateTime?` | `null` | 受控值，`Mode=TwoWay` |
| `DisplayMonth` | `DateTime` | `DateTime.Today` | 面板显示月（只用年月部分） |
| `DisplayMode` | `DatePickerMode` | `Date` | 面板视图（日/周/月/年） |
| `Format` | `string` | `"yyyy-MM-dd"` | 显示与解析格式（`DateTime.ToString` / `ParseExact`） |
| `MinDate` / `MaxDate` | `DateTime?` | `null` | 可选范围（**含**边界），`null` 表示无界 |
| `DisabledDates` | `IList<DateTime>` | `null` | 不可选日期（节假日等），**按日期部分比较**，传带时间的值也能命中 |
| `Shortcuts` | `IList<object>` | `null` | 快捷入口：`DatePickerShortcut` 枚举值或 `IDatePickerShortcutItem` |
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | 周首日 |
| `ShowToday` | `bool` | `true` | 显示"今天"按钮 + 今日高亮 |
| `Placeholder` | `string?` | `null` | 代理到内部 `AvTextBox.Placeholder` |
| `IsClearable` | `bool` | `false` | 清空按钮 |
| `IsDropDownOpen` | `bool` | `false` | 弹层开关，可双向绑定做受控弹出 |
| `Size` | `TextBoxSize` | `MD` | 尺寸（`Av.TextBox.Enums`），`XS/SM/MD/LG` |
| `Variant` | `TextBoxVariant` | `Outline` | 视觉变体（`Outline/Filled/Underline`） |
| `HasError` / `ErrorMessage` | `bool` / `string?` | `false` / `null` | 错误态 |
| `TodayHighlightBrush` | `IBrush?` | `null` | 覆盖"今天"高亮色 |

只读派生属性（`get` only，可直接绑定展示）：`IsToday`、`IsAtMinDate`、`IsAtMaxDate`、`IsValid`（`null` 或落在 `[MinDate, MaxDate]` 且不在 `DisabledDates` 内才为 `true`）、`DisplayText`、`CommittedDate`、`EffectiveIsEnabled`。

**枚举 `DatePickerMode`**（`Av.DatePicker.Enums`）

| 值 | 含义 |
|---|---|
| `Date` | 7×6 日网格（默认） |
| `Week` | 周网格（7×6、行高放大；v1.0 实现仍是 42 个日单元格 + 周序号列，点单元格按该日期选中；输入框显示"2026年 第38周"） |
| `Month` | 3×4 月份网格；点某月 → `SelectedDate` = 该月 1 号 |
| `Year` | 3×4 年份网格（按十年前后各 12 年滚动）；点某年 → `SelectedDate` = 该年 1 月 1 日 |

**枚举 `FirstDayOfWeek`**：`Auto`（0，按 `CultureInfo.CurrentCulture` 推断，推荐）/ `Sunday`（美式）/ `Monday`（中式、欧式）/ `Saturday`。

**枚举 `CalendarView`**：`None` / `Days` / `Months` / `Years` / `Decade`（Flags）。**它不是选择器上的可设属性**，v1.0 仅作类型标识（面板内部判断用）——要切换视图请用 `DisplayMode`。

**快捷选项**

`DatePickerShortcut` 枚举逐值（用于 `Shortcuts` 集合，或 `ApplyShortcut(DatePickerShortcut)` 方法）：

| 值 | 含义 |
|---|---|
| `Today` | 今天 |
| `Yesterday` | 昨天 |
| `ThisWeek` | ⚠️ 实际算法是 `today.AddDays(-(int)today.DayOfWeek)`，`DayOfWeek.Sunday = 0` → 得到**以周日起算的那一周的周日**（周三点它 = 上周日，不是本周一）；与文档"本周一"不符 |
| `LastWeek` | 同上再往前 7 天 = 上周日（不是文档写的"上周一"） |
| `ThisMonth` | 本月 1 号 |
| `LastMonth` | 上月 1 号 |
| `Last7Days` | v1.0 **简化为今天**（不是 7 天区间） |
| `Last30Days` | v1.0 **简化为今天** |
| `Custom` | 通过 `IDatePickerShortcutItem` 自定义 |

自定义快捷项：实现 `IDatePickerShortcutItem`（`Label`、`Date`、`IsEnabled` 三个只读成员），放进 `Shortcuts`（`IList<object>`，枚举值与自定义项可混装）：

```csharp
using Av.DatePicker.Models;

public sealed class MonthEndShortcut : IDatePickerShortcutItem
{
    public string Label => "本月最后一天";
    public DateTime Date => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1).AddDays(-1);
    public bool IsEnabled => true;
}
```

```csharp
// VM：CommonShortcuts 为只读属性（public ObservableCollection<object> CommonShortcuts { get; }），在构造函数里填充
CommonShortcuts = new ObservableCollection<object>
{
    DatePickerShortcut.Today,
    DatePickerShortcut.Yesterday,
    DatePickerShortcut.ThisMonth,
    new MonthEndShortcut()
};
```

> ⚠️ 快捷栏渲染：`Shortcuts` 会被转发到面板，但 1.0 的面板/控件模板里**没有** `PART_Shortcuts` 元素（源码实测），即当前版本不会自己画出底部快捷按钮。要在界面里给用户点，请自建一排 `AvButton`，或代码里调 `ApplyShortcut(DatePickerShortcut.Today)`（Gallery 演示页文字声称"打开面板可见底部快捷栏"，与源码不一致）。

**事件**（全部 `Direct` 路由）

| 事件 | 参数类型 | 何时触发 / 参数要点 |
|---|---|---|
| `SelectedDateChanged` | `DateChangedEventArgs` | `SelectedDate` 变化即触发（含程序/绑定赋值）；`ChangeSource=Unknown`、`IsUserInitiated=false` |
| `DateSelected` | `DateChangedEventArgs` | 面板自身 `SelectedDate` 变化即派发 + 控件转发 → **任何值变化都会来一次，包括 VM/绑定赋值**；实际来源恒为 `Unknown`/`false`，只有公开 `ApplyShortcut(...)`（`Shortcut`/true）与 Delete 键清空（`ClearButton`/true）例外 |
| `MonthChanged` | `MonthChangedEventArgs` | `DisplayMonth` 变更：`OldMonth`、`NewMonth`、`MonthDelta`（正=前进） |
| `DisplayModeChanged` | `DisplayModeChangedEventArgs` | `OldMode` → `NewMode` |
| `DropDownOpened` / `DropDownClosed` | `RoutedEventArgs` | 弹层开关；关闭时会把当前值提交为 `CommittedDate` |
| `MinDateReached` / `MaxDateReached` | `RoutedEventArgs` | 选中值**首次落在** `MinDate`/`MaxDate` 那天时触发（`old != 边界 && new.Date == 边界.Date`） |
| `ParseError` | `ParseErrorEventArgs` | 文本解析失败（见下） |

`DateChangedEventArgs`：`OldDate`、`NewDate`（`DateTime?`）、`IsUserInitiated`（`bool`）、`ChangeSource`（`DateChangeSource`）。

**枚举 `DateChangeSource`**（`Av.DatePicker.Events`）：`Unknown`（代码或绑定）/ `UserClick`（鼠标点单元格）/ `Keyboard`（方向键 + Enter）/ `Shortcut`（快捷栏）/ `TodayButton`（"今天"）/ `ClearButton`（清空）/ `MinReached` / `MaxReached`（触界）/ `ParserError`（解析失败，`NewDate = OldDate`）。

⚠️ 枚举值**定义齐全但与实现不齐**：默认模板下实际只会出现 `Unknown`，仅两条例外——公开方法 `ApplyShortcut(...)` 用 `Shortcut`、Delete 键清空用 `ClearButton`。`UserClick` / `Keyboard` / `TodayButton` / `MinReached` / `MaxReached` / `ParserError` 目前没有任何可达派发点（点单元格走的是 `Unknown`，`OnDayCellClick` 的 `source` 形参未被使用）。不要把业务分支建在这些取值上。

**输入解析与 `ParseError`**（这是本组最容易踩的点）

- 内部 `AvTextBox` 的文本变化会立刻解析：先 `DateTime.ParseExact(text, Format, InvariantCulture)`，失败回退 `DateTime.TryParse(text, CurrentCulture)`。
- 解析**成功** → 直接写 `SelectedDate`（**不做 `MinDate`/`MaxDate` 校验**），并自动清掉 `HasError`。
- 解析**失败** → `HasError = true`、`ErrorMessage = "无法按格式 \"{Format}\" 解析 \"{text}\""`，不派发事件、不改值，输入不被打断。
- 文本被清空 → `SelectedDate = null`。
- `ParseError` 事件只在**显式调用** `TryApplyDisplayText(string?)` 解析失败时派发（`DisplayText` 是只读 `DirectProperty`，外部无法赋值，所以常规手输路径不会走这里）。参数：`InputText`、`Format`、`ErrorMessage`、`Exception`。
- 手输非法值后要阻止提交：读 `IsValid` / `HasError`，或在 VM 里用 `Format`+`ParseExact` 自己再校验一次。

**键盘**：Enter/Space 打开、F4 切换、Esc 关闭弹层（保留值；已关闭时第二下 Esc 还原到 `CommittedDate`）、Alt+↓ 开 / Alt+↑ 关、Delete 清空（需 `IsClearable`）。面板内：方向键移动、Enter 选中、PageUp/PageDown 翻月、Shift+PageUp/PageDown 翻年、Ctrl+Home 本月首日、Home 本周首日、Ctrl+End 本月末日。

**伪类**（文档列出 16 个）

`:pointerover` `:pressed` `:focus-within` `:disabled` `:readonly`（恒真）`:error` `:empty` `:has-value` `:today` `:clearable` `:show-today` `:is-open` `:mode-date` `:mode-week` `:mode-month` `:mode-year`

按 `Size` / `Variant` 还会额外设置 `:size-xs|sm|md|lg`、`:variant-outline|filled|underline`（源码实测）。

**示例**

```xml
<StackPanel Spacing="8">
  <!-- 基础：必须显式 Mode=TwoWay，否则选完不回写 VM -->
  <av:AvDatePicker SelectedDate="{Binding OrderDate, Mode=TwoWay}"
                   Placeholder="请选择日期"
                   Format="yyyy-MM-dd"
                   IsClearable="True"
                   MinDate="{Binding MinDate}"
                   MaxDate="{Binding MaxDate}"
                   MinWidth="220"/>

  <!-- 禁用日期 + 周首日 + 月视图 -->
  <av:AvDatePicker SelectedDate="{Binding SettleDate, Mode=TwoWay}"
                   DisplayMode="Month"
                   FirstDayOfWeek="Monday"
                   DisabledDates="{Binding HolidayDates}"
                   DateSelected="OnDateSelected"
                   MinWidth="220"/>
</StackPanel>
```

VM 侧需要的成员：

```csharp
[ObservableProperty] private DateTime? _orderDate = DateTime.Today;
[ObservableProperty] private DateTime? _minDate = new DateTime(2020, 1, 1);
[ObservableProperty] private DateTime? _maxDate = new DateTime(2030, 12, 31);
[ObservableProperty] private DateTime? _settleDate;
public ObservableCollection<DateTime> HolidayDates { get; } = new();   // IList<DateTime>

private void OnDateSelected(object? sender, Av.DatePicker.Events.DateChangedEventArgs e)
    => Status = $"{e.OldDate:yyyy-MM-dd} → {e.NewDate:yyyy-MM-dd}（{e.ChangeSource}）";
```

**坑**

- **`DateSelected` 不能当"用户确认"用**：VM/绑定给 `SelectedDate` 赋值（模板应用后）同样会触发它一次，而 `ChangeSource` 恒为 `Unknown`——"只在用户操作时触发"这个前提不成立。要做"用户确认后再提交"，请用 `DropDownClosed`，或在自己赋值时置一个 `_isProgrammatic` 标志跳过。
- `DatePickerShortcut.ThisWeek` / `LastWeek` 的算法是"周日为一周起点"（`today.AddDays(-(int)today.DayOfWeek)`），与 `FirstDayOfWeek` 无关、也与 `AvDateRangePicker` 的同名快捷项算法（真周一）不一致；需要"本周一"就自己算或改用 `AvDateRangePicker`。
- 只写 `{Binding X}`（不带 `Mode=TwoWay`）→ 面板选了值不回写，VM 永远是旧值。
- `DisplayMode="Month"` / `"Year"` 会改变输入框显示文本：不再是 `Format` 格式，而是 `"2026年9月"` / `"2026年"` / `"2026年 第38周"`；且点击后**不会**自动切回 `Date` 模式，也不做下钻。
- 手输越界日期（如 `MinDate=2020` 却输 `1900-01-01`）会被照收，只表现为 `IsValid == false`；面板里越界日期是禁用的，两条路径行为不一致。
- `MinDate`/`MaxDate` 不设（`null`）时整段日历都可选，用户可以直接跳到任意年份（Year 模式以十年为单位滚动），历史日期业务建议显式设下界。
- 面板级开关（`IsSundayDisabled`、`IsWeekendHighlighted`、`ShowWeekNumbers`、`IsReadOnly`）**只存在于 `AvCalendarPanel`**（`ShowToday` 例外，见第七节）；想在 `AvDatePicker` 上禁用周日，只能自己往 `DisabledDates` 塞周日。
- `Format` 里用 `ddd` / `MMM` 之类区域性占位符时，显示走 `InvariantCulture`（英文缩写），而回退解析走 `CurrentCulture`，可能出现"显示出来了但手输同串解析失败"。

## 四、`AvDateRangePicker`

**要点**：区间选择，双月历面板（左右各一个 `AvCalendarPanel`）。交互是**两次点击**：第一次点 → 只设 `StartDate`（`EndDate` 置 `null`，进入 `:selecting-end`）；第二次点 → 设 `EndDate`，若开始晚于结束会自动交换，最后关闭弹层。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `StartDate` / `EndDate` | `DateTime?` | `null` | 受控区间端点，各自 `Mode=TwoWay` |
| `Range` | `(DateTime Start, DateTime End)?` | — | 便捷属性：get 时自动把 start>end 交换；set 时 `null` 清空，否则写两端 |
| `Format` | `string` | `"yyyy-MM-dd"` | 两端共用 |
| `Separator` | `string` | `" ~ "` | 区间分隔符（`Separator=" 至 "` 即中文写法） |
| `MinDate` / `MaxDate` | `DateTime?` | `null` | 端点范围 |
| `MaxRangeDays` | `int?` | `null` | 最大天数（含首尾）；第二次点击超限时把结束日**截断**为 `start + MaxRangeDays - 1` |
| `DisabledDates` | `IList<DateTime>` | `null` | 不可选日期（按日期部分比较） |
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | 周首日 |
| `ShowToday` | `bool` | `true` | 显示"今天" |
| `Shortcuts` | `IList<IDateRangeShortcutItem>` | `null` | **必须放实现了接口的对象**，不能塞枚举值 |
| `Placeholder` | `string?` | `null` | 占位文字 |
| `IsClearable` | `bool` | `false` | 清空按钮 |
| `HasError` / `ErrorMessage` | `bool` / `string?` | `false` / `null` | 错误态 |
| `IsDropDownOpen` | `bool` | `false` | 弹层开关 |
| `DisplayText` | `string` | 只读 | 格式化后的区间文本；单边有值时只显示那一边 |

只读：`RangeDays`（`int?`，含首尾的天数）。

**方法**：`OpenDropDown()`、`CloseDropDown()`、`Clear()`（清空选择）、`ApplyShortcut(DateRangeShortcut)`。

**枚举 `DateRangeShortcut`**

| 值 | `ApplyShortcut` 产生的区间（源码实测） |
|---|---|
| `Today` | 今天 ~ 今天 |
| `Yesterday` | 昨天 ~ 昨天 |
| `ThisWeek` | 本周一 ~ 今天 |
| `LastWeek` | 上周一 ~ 上周日 |
| `ThisMonth` | 本月 1 日 ~ 今天 |
| `LastMonth` | 上月 1 日 ~ 上月最后一天 |
| `Last7Days` | 今天往前 7 天 ~ 今天（含今天共 7 天） |
| `Last30Days` | 今天往前 30 天 ~ 今天 |
| `Custom` | 自定义（由 `IDateRangeShortcutItem.GetRange()` 返回，返回 `null` 表示让用户自己选） |

⚠️ 这里的 `ThisWeek` / `LastWeek` 用的是**真周一**算法（`today.AddDays(-(int)today.DayOfWeek + (Sunday ? -6 : 1))`），与 `AvDatePicker` 的同名 `DatePickerShortcut.ThisWeek/LastWeek`（周日为一周起点）**结果不一致**，跨控件复用同一份快捷配置时要注意。

自定义快捷项：**库里没有内置实现类**，必须自己实现 `IDateRangeShortcutItem`（`Label`、`Shortcut`、`GetRange()`）：

```csharp
using Av.DatePicker.Enums;
using Av.DatePicker.Models;

public sealed class RangeShortcutItem : IDateRangeShortcutItem
{
    private readonly Func<(DateTime, DateTime)?> _factory;
    public string Label { get; }
    public DateRangeShortcut Shortcut { get; }

    public RangeShortcutItem(string label, DateRangeShortcut shortcut, Func<(DateTime, DateTime)?> factory)
        => (Label, Shortcut, _factory) = (label, shortcut, factory);

    public (DateTime Start, DateTime End)? GetRange() => _factory();
}
```

```csharp
// VM（构造函数里填充）：public ObservableCollection<IDateRangeShortcutItem> Shortcuts { get; }
Shortcuts = new ObservableCollection<IDateRangeShortcutItem>
{
    new RangeShortcutItem("今天", DateRangeShortcut.Today, () => (DateTime.Today, DateTime.Today)),
    new RangeShortcutItem("近7天", DateRangeShortcut.Last7Days, () => (DateTime.Today.AddDays(-6), DateTime.Today)),
    new RangeShortcutItem("本月", DateRangeShortcut.ThisMonth,
        () => (new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1), DateTime.Today))
};
```

（同 `AvDatePicker`：`Shortcuts` 目前不会自己画出快捷栏，需要就自建按钮 + `ApplyShortcut(...)`。）

**事件**

| 事件 | 参数类型 | 说明 |
|---|---|---|
| `StartDateChanged` | `DateChangedEventArgs` | `StartDate` 变化即触发（含程序赋值），`ChangeSource=Unknown` |
| `EndDateChanged` | `DateChangedEventArgs` | 同上 |
| `RangeChanged` | `DateRangeChangedEventArgs` | 端点真正变化时派发；参数 `OldStartDate`/`NewStartDate`/`OldEndDate`/`NewEndDate`（注意事件名是 `RangeChanged`，**不是** `DateRangeChanged`） |
| `DropDownOpened` / `DropDownClosed` | `RoutedEventArgs` | 打开时记录快照并重置选择状态；关闭时提交 |

**伪类**（源码实测，7 个）：`:disabled` `:error` `:is-open` `:empty`（两端都空）`:has-range`（两端都有值）`:selecting-end`（已选起点、等待终点）`:clearable`。

**示例**

```xml
<StackPanel Spacing="8">
  <av:AvDateRangePicker StartDate="{Binding StartDate, Mode=TwoWay}"
                        EndDate="{Binding EndDate, Mode=TwoWay}"
                        Format="yyyy/MM/dd"
                        Separator=" 至 "
                        MaxRangeDays="31"
                        MinDate="{Binding MinDate}"
                        MaxDate="{Binding MaxDate}"
                        IsClearable="True"
                        RangeChanged="OnRangeChanged"
                        MinWidth="280"/>
</StackPanel>
```

VM 侧：

```csharp
[ObservableProperty] private DateTime? _startDate = DateTime.Today.AddDays(-6);
[ObservableProperty] private DateTime? _endDate = DateTime.Today;
[ObservableProperty] private DateTime? _minDate = DateTime.Today.AddDays(-365);
[ObservableProperty] private DateTime? _maxDate = DateTime.Today.AddDays(365);
public ObservableCollection<IDateRangeShortcutItem> Shortcuts { get; }   // 见上面自定义实现

private void OnRangeChanged(object? sender, Av.DatePicker.Events.DateRangeChangedEventArgs e)
    => Status = $"{e.NewStartDate:yyyy-MM-dd} ~ {e.NewEndDate:yyyy-MM-dd}";
```

**坑**

- `Shortcuts` 的元素类型是 `IDateRangeShortcutItem`，直接塞 `DateRangeShortcut.Today` 编译/运行期都不成立（与 `AvDatePicker.Shortcuts` 的 `IList<object>` 不同，不要照抄）。
- 第一次点击后 `EndDate` 会被置为 `null`——如果绑定的查询按钮在这一刻就提交，会拿到半截区间。要么监听 `RangeChanged`（只有两端都变才算完整），要么用 `:selecting-end` 状态禁掉提交按钮。
- `MaxRangeDays` 是**截断**而不是拒绝：超限时结束日被改成 `start + MaxRangeDays - 1`，用户不会收到提示（也没有专门事件），需要自行在 `RangeChanged` 里回显。
- `StartDate` 直接赋值时不会自动交换（只有 `Range` 属性和面板第二次点击会）；`StartDate=今天, EndDate=上个月` 这种组合会原样保留，`Range` 读取时才交换。
- 无 `Size` / `Variant` 属性，与同排的 `AvDatePicker` 并排时高度/变体只能靠外部样式统一。

## 五、`AvDateTimePicker`

**要点**：日期 + 时间一次性选择（左 `AvCalendarPanel` + 右 `AvTimePanel`）。日期相关属性是**代理**到日历面板、时间相关属性代理到时间面板；日期部分变动保留原时间部分，时间部分变动保留原日期部分。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `SelectedDateTime` | `DateTime?` | `null` | 唯一受控值，`Mode=TwoWay` |
| `DateFormat` / `TimeFormat` | `string` | `"yyyy-MM-dd"` / `"HH:mm"` | 显示为"日期 时间"两段拼接；`TimeFormat` 为空则只显示日期；`TimeFormat` 含 `ss` 才会出现秒列 |
| `DisplayMonth` | `DateTime` | `DateTime.Today` | 日历显示月 |
| `DisplayMode` | `DatePickerMode` | `Date` | 日历视图模式 |
| `MinDate` / `MaxDate` | `DateTime?` | `null` | 日期范围 |
| `DisabledDates` | `IList<DateTime>` | `null` | 不可选日期 |
| `FirstDayOfWeek` | `FirstDayOfWeek` | `Auto` | 周首日 |
| `ShowToday` | `bool` | `true` | 日期面板"今天" |
| `DateShortcuts` | `IList<object>` | `null` | 日期快捷（`DatePickerShortcut` 或 `IDatePickerShortcutItem`） |
| `MinuteStep` / `SecondStep` | `int` | `1` / `1` | 分/秒列步长 |
| `Use12Hours` | `bool` | `false` | 12 小时制（多出 AM/PM 列） |
| `MinTime` / `MaxTime` | `TimeSpan?` | `null` | 时间范围 |
| `DisabledTimes` | `IList<TimeSpan>` | `null` | 不可选时间（**精确相等**比较） |
| `TimeShortcuts` | `IList<object>` | `null` | 时间快捷（`TimePickerShortcut` 或 `ITimePickerShortcutItem`） |
| `Placeholder` / `IsClearable` / `Size` / `Variant` / `HasError` / `ErrorMessage` / `IsDropDownOpen` | — | 同 `AvDatePicker`（`Size`=`MD`，`Variant`=`Outline`） | 视觉与错误态 |

只读：`SelectedDate`（`SelectedDateTime` 的日期部分）、`SelectedTime`（时间部分）、`DisplayText`、`CommittedDateTime`、`EffectiveIsEnabled`。

**方法**：只有 `OpenDropDown()` / `CloseDropDown()`（没有 `ApplyShortcut`，也没有 `TryApplyDisplayText` —— 要程序化设值就直接给 `SelectedDateTime` 赋值）。

**事件**：`SelectedDateTimeChanged`（`DateTimeChangedEventArgs`：`OldDateTime`/`NewDateTime`，值变即触发，含程序赋值）、`DateTimeSelected`（`DateTimeChangedEventArgs`）、`DatePartChanged`（`DateChangedEventArgs`）、`TimePartChanged`（`TimeChangedEventArgs`）、`DropDownOpened` / `DropDownClosed`（`RoutedEventArgs`）。

⚠️ `DateTimeSelected` 的唯一派发点是公开方法 `CloseDropDown()`（它内部先置 `IsDropDownOpen=false` 触发 `DropDownClosed`，再派发 `DateTimeSelected`）。因此：

| 关闭方式 | `DropDownClosed` | `DateTimeSelected` |
|---|---|---|
| 点触发按钮收起（走 `CloseDropDown()`） | ✅ | ✅ |
| 键盘 Esc（还原到上次提交值后 `CloseDropDown()`）/ F4 | ✅ | ✅ |
| 点弹层外部 light-dismiss、或父级滚动把控件滚出可视区导致自动收起（只置 `IsDropDownOpen=false`） | ✅ | ❌ **不触发** |

想"用户完成选择后提交"，靠 `DateTimeSelected` 会漏掉点外部关闭这条最常用的路径，建议改用 `DropDownClosed`。

注意：**没有** `ParseError`，也**没有** `MinDateReached` / `MaxDateReached`（这两种触界事件只挂在 `AvDatePicker` / `AvCalendarPanel` 上；时间侧对应的是 `AvTimePicker` / `AvTimePanel` 的 `MinTimeReached` / `MaxTimeReached`）。

**伪类**（源码实测）：`:size-xs|sm|md|lg` `:variant-outline|filled|underline` `:error` `:readonly`（恒真）`:disabled` `:empty` `:has-value` `:clearable` `:is-open` `:use-12-hours` `:show-seconds`。

**示例**

```xml
<StackPanel Spacing="8">
  <av:AvDateTimePicker SelectedDateTime="{Binding PlanTime, Mode=TwoWay}"
                       DateFormat="yyyy-MM-dd"
                       TimeFormat="HH:mm:ss"
                       MinuteStep="15"
                       SecondStep="30"
                       MinTime="09:00:00"
                       MaxTime="18:00:00"
                       MinDate="{Binding Today}"
                       MaxDate="{Binding ThreeMonthsLater}"
                       IsClearable="True"
                       DateTimeSelected="OnPlanTimeSelected"
                       MinWidth="280"/>
</StackPanel>
```

VM 侧：

```csharp
// VM 侧
[ObservableProperty] private DateTime? _planTime = DateTime.Now;
[ObservableProperty] private DateTime? _today = DateTime.Today;
[ObservableProperty] private DateTime? _threeMonthsLater = DateTime.Today.AddMonths(3);
public ObservableCollection<object> DateShortcuts { get; } = new()
{
    DatePickerShortcut.Today, DatePickerShortcut.Yesterday
};
public ObservableCollection<object> TimeShortcuts { get; } = new()
{
    TimePickerShortcut.Now, TimePickerShortcut.Morning9, TimePickerShortcut.Noon
};

private void OnPlanTimeSelected(object? sender, Av.DatePicker.Events.DateTimeChangedEventArgs e)
    => Status = $"{e.NewDateTime:yyyy-MM-dd HH:mm:ss}";
```

**坑**

- 只写 `TimeFormat="HH:mm"` 时秒列隐藏，用户无法选秒；而 `SelectedDateTime` 里仍带着一个"看不见的秒"（保留原值）。
- `SelectedDateTime` 为 `null` 时先点时间列或先点日期列都可以：点时间列会以 `DateTime.Today` 补日期，点日期列会以 `00:00:00` 补时间。
- `DisabledTimes` 用 `TimeSpan` 精确比较，`12:00` 与 `12:00:30` 是两回事；配 `MinuteStep=15` 时禁用项要写在与步长一致的值上（如 `12:15`）才点不到。
- 确认事件 `DateTimeSelected` 只在 `CloseDropDown()`（点触发按钮收起 / Esc / F4）后派发一次；**点弹层外部关闭不会触发它**（只来 `DropDownClosed`）。面板打开期间的点选/滚轮都不进这个事件——"值刚刚变成什么"要看 `SelectedDateTimeChanged`。

## 六、`AvTimePicker`

**要点**：纯时间选择（时/分/秒三列滚动 + 可选 AM/PM 列）。与 `AvDatePicker` 同构（内部 `AvTextBox` + `AvTimePanel`），输入框只读、点输入行即打开面板；**点时间项和滚轮只改值、不关闭弹层**（也不派发 `TimeSelected`，详见下面的"事件"），关闭靠 Esc（已关闭时第二下 Esc 还原到 `CommittedTime`）、Alt+↑、F4 或点击外部。

**关键属性**

| 属性 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `SelectedTime` | `TimeSpan?` | `null` | 受控值，`Mode=TwoWay` |
| `Format` | `string` | `"HH:mm"` | 显示与解析格式；**含 `ss` 才显示秒列** |
| `MinuteStep` / `SecondStep` | `int` | `1` / `1` | 列的步长（大于 1 时该列按步长生成选项） |
| `Use12Hours` | `bool` | `false` | 12 小时制（多出 AM/PM 列） |
| `MinTime` / `MaxTime` | `TimeSpan?` | `null` | 可选时段 |
| `DisabledTimes` | `IList<TimeSpan>` | `null` | 不可选时间（精确相等） |
| `Shortcuts` | `IList<object>` | `null` | `TimePickerShortcut` 枚举值或 `ITimePickerShortcutItem` |
| `Placeholder` / `IsClearable` / `Size` / `Variant` / `HasError` / `ErrorMessage` / `IsDropDownOpen` | — | 同 `AvDatePicker` | 视觉与错误态 |

只读：`IsAtMinTime`、`IsAtMaxTime`、`IsValid`、`DisplayText`、`CommittedTime`、`EffectiveIsEnabled`。

**方法**：`OpenDropDown()`、`CloseDropDown()`、`TryApplyDisplayText(string?)`、`ApplyShortcut(TimePickerShortcut)`。

**枚举 `TimePickerShortcut`**

| 值 | 含义（源码口径） |
|---|---|
| `Now` | 当前时间（`DateTime.Now.TimeOfDay`） |
| `NextHour` | 下一个整点（`(当前小时+1) % 24`，分钟秒归零） |
| `PrevHour` | 当前整点（当前小时 + `:00:00`） |
| `Morning9` | `09:00:00` |
| `Afternoon2` | `14:00:00` |
| `EndOfDay` | `23:59:59` |
| `Midnight` | `00:00:00` |
| `Noon` | `12:00:00` |

自定义快捷项：实现 `ITimePickerShortcutItem`（`Label` + `TimeSpan ComputeTime(TimeSpan? currentTime = null)`）。库里另有内置实现类 `BuiltInTimeShortcut(TimePickerShortcut kind, string label)`，可直接放进 `Shortcuts` 以自定义按钮文字（例如把 `Now` 显示成"此刻"）。

```csharp
using Av.DatePicker.Models;

public sealed class OffsetShortcut : ITimePickerShortcutItem
{
    private readonly int _minutes;
    public string Label { get; }
    public OffsetShortcut(string label, int minutes) => (Label, _minutes) = (label, minutes);
    public TimeSpan ComputeTime(TimeSpan? currentTime = null)
        => (currentTime ?? DateTime.Now.TimeOfDay).Add(TimeSpan.FromMinutes(_minutes));
}
```

**事件**

| 事件 | 参数类型 | 说明 |
|---|---|---|
| `SelectedTimeChanged` | `TimeChangedEventArgs` | 值变即触发（含程序赋值）；`ChangeSource=Unknown`、`IsUserInitiated=false`。**点时间项、滚轮、键盘微调都只走这个事件** |
| `TimeSelected` | `TimeChangedEventArgs` | 只有三处会派发：时间面板内按 Enter（`Keyboard`/true，且 `OldTime` 为 `null`）、`ApplyShortcut(TimePickerShortcut)`（`Shortcut`/true）、Delete 键清空（`ClearButton`/true）。**点时间项与滚轮不派发**；面板内 Enter/面板 ApplyShortcut 不关闭弹层，控件级 `ApplyShortcut(...)` 会关 |
| `DropDownOpened` / `DropDownClosed` | `RoutedEventArgs` | 弹层开关；关闭时把当前值提交为 `CommittedTime` |
| `MinTimeReached` / `MaxTimeReached` | `RoutedEventArgs` | 值首次等于 `MinTime`/`MaxTime` 时触发 |
| `ParseError` | `ParseErrorEventArgs` | 同 `AvDatePicker`：仅显式 `TryApplyDisplayText()` 失败时派发 |

`TimeChangedEventArgs`：`OldTime`、`NewTime`（`TimeSpan?`）、`IsUserInitiated`、`ChangeSource`（`TimeChangeSource`）。

**枚举 `TimeChangeSource`**：`Unknown`（代码/绑定）/ `UserClick`（点时间项）/ `Scroll`（滚轮）/ `Keyboard`（上下键 + Enter）/ `Shortcut`（快捷栏）/ `ClearButton`（清空）/ `MinReached` / `MaxReached`（触界）/ `ParseError`（解析失败，保持原值）。

**输入解析**：与 `AvDatePicker` 同理——先 `DateTime.TryParseExact(text, Format, InvariantCulture)`，失败回退 `TimeSpan.TryParse(text, InvariantCulture)`；失败则置 `HasError`/`ErrorMessage`（不派发事件、不改值）。手输成功会直接写 `SelectedTime`，**不校验** `MinTime`/`MaxTime`。

**伪类**（文档列出）：`:pointerover` `:focus-within` `:disabled` `:readonly`（恒真）`:error` `:empty` `:has-value` `:clearable` `:is-open` `:use-12-hours` `:show-seconds` `:size-*` `:variant-*`。

**示例**

```xml
<StackPanel Spacing="8">
  <!-- 工作时间：09:00 ~ 18:00，分钟按 15 步进 -->
  <av:AvTimePicker SelectedTime="{Binding WorkStart, Mode=TwoWay}"
                   Format="HH:mm"
                   MinuteStep="15"
                   MinTime="09:00:00"
                   MaxTime="18:00:00"
                   Placeholder="请选择时间"
                   IsClearable="True"
                   TimeSelected="OnWorkStartSelected"
                   MinWidth="200"/>

  <!-- 12 小时制 + 带秒 -->
  <av:AvTimePicker SelectedTime="{Binding MeetingTime, Mode=TwoWay}"
                   Format="hh:mm:ss"
                   Use12Hours="True"
                   DisabledTimes="{Binding LunchBreakTimes}"
                   MinWidth="200"/>
</StackPanel>
```

VM 侧：

```csharp
[ObservableProperty] private TimeSpan? _workStart = new TimeSpan(9, 0, 0);
[ObservableProperty] private TimeSpan? _meetingTime;
public ObservableCollection<TimeSpan> LunchBreakTimes { get; } = new()
{
    new TimeSpan(12, 0, 0), new TimeSpan(13, 0, 0)
};

private void OnWorkStartSelected(object? sender, Av.DatePicker.Events.TimeChangedEventArgs e)
    => Status = $"{e.OldTime:hh\\:mm} → {e.NewTime:hh\\:mm}（{e.ChangeSource}）";
```

**坑**

- **打开面板会改值**：若打开时 `SelectedTime == null`，控件会立刻把 `SelectedTime` 设为"当前时间 → 按 `MinuteStep`/`SecondStep` 对齐 → 再用 `MinTime`/`MaxTime` 夹紧"（并触发 `SelectedTimeChanged`）。所以"清空后只是点开看一眼就关掉"也会给 VM 留一个值。
- 面板里点选项会走夹紧 + 步长对齐（`ClampTime`），但**程序赋值不会**：VM 直接给一个超出 `[MinTime, MaxTime]` 的值，控件不会修正，只会 `IsValid == false`（面板项是灰的，但值仍显示）。
- 要显示秒必须写 `Format="HH:mm:ss"`；`AvTimePicker` 没有 `ShowSeconds` 属性（`AvTimePanel.ShowSeconds` 是只读派生）。
- `TimeSelected` **不能用来抓"用户选完了"**：点小时/分钟/秒、滚轮都只发 `SelectedTimeChanged`，`TimeSelected` 只来自面板 Enter、`ApplyShortcut`、Delete 清空。要"用户离开面板后提交"，用 `DropDownClosed`；要实时跟随值变化用 `SelectedTimeChanged`（它会随每次点选/滚动连续触发，注意防抖）。
- `Format="hh:mm"` 配 `Use12Hours=True` 时显示层会自动补 AM/PM（`tt`）占位，但**解析**仍按你写的 `Format`；两者不一致时手输容易失败。
- `DisabledTimes` 精确相等比较，且与 `MinuteStep` 组合时容易"禁不上"（步长生成了 `12:15`，你禁的是 `12:00`）。

## 七、`AvCalendarPanel` / `AvTimePanel`（面板级，按需）

只在这两种情况用：需要把日历/时间列**直接嵌进页面**（不放下拉），或需要 `AvDatePicker` 没有的面板级开关。

- `AvCalendarPanel`：值属性 `SelectedDate`；**面板级独占**属性 `IsSundayDisabled`、`IsWeekendHighlighted`、`ShowWeekNumbers`、`IsReadOnly`（`ShowToday` **不是独占**：三个选择器上都有同名属性，面板只是被模板下发同值）；另有 `RangeStartDate`/`RangeEndDate`/`HoverDate`（区间预览用）、只读 `IsToday`/`IsAtMinDate`/`IsAtMaxDate`/`IsValid`。事件：`DateSelected`、`MonthChanged`、`DisplayModeChanged`、`MinDateReached`、`MaxDateReached`、`HoverDateChanged`。方法：`RebuildDayCells()`、`RefreshDayCellsSelection()`、`OnDayCellClick(DateTime, DateChangeSource)`（`DateChangeSource` 形参在实现里未被使用，见第二节）。伪类：`:mode-*` `:readonly` `:disabled` `:weekend-highlighted` `:show-week-numbers` `:show-today` `:today` `:at-min` `:at-max` `:invalid`。
- `AvTimePanel`：值属性 `SelectedTime`；配置 `Format`/`MinuteStep`/`SecondStep`/`Use12Hours`/`MinTime`/`MaxTime`/`DisabledTimes`/`Shortcuts`；方法 `SelectHour(int)`/`SelectMinute(int)`/`SelectSecond(int)`/`SelectAmPm(bool)`/`ApplyShortcut(TimePickerShortcut)`；事件 `SelectedTimeChanged`（点选/滚轮都走它）/`TimeSelected`（仅面板 Enter 与 `ApplyShortcut`）/`MinTimeReached`/`MaxTimeReached`；伪类 `:has-value` `:use-12-hours` `:show-seconds` `:disabled`。
- 单元格/时间项级伪类（要改单元格外观时用）：`CalendarDayButton` → `:is-selected` `:is-today` `:other-month` `:is-disabled` `:in-range` `:range-start` `:range-end`；`TimeItemButton` → `:selected` `:item-disabled`。

## 八、组合套路

- **`FormItem` + 必填**：`<FormItem Label="业务日期" Required="True"><av:AvDatePicker SelectedDate="{Binding OrderDate, Mode=TwoWay}"/></FormItem>`，校验失败由 FormItem 驱动 `HasError`/`ErrorMessage`。
- **区间 + 快捷按钮**：`AvDateRangePicker` 配一排 `AvButton`，`Command` 里调 `ApplyShortcut(DateRangeShortcut.Last7Days)`（比依赖面板快捷栏可靠）。
- **只读展示**：给选择器加 `x:Name="MyPicker"`，用 `Text="{Binding #MyPicker.DisplayText}"` 直接显示只读的格式化文本（或改绑 VM 里的同名属性），不用自己拼格式。
- **筛选条件区**：`AvDateRangePicker`（时间维度）+ `AvSelect`/`AvSelectTable`（维度）并排，注意 DRP 没有 `Size`/`Variant`，高度用统一样式约束。

## 九、来源

- `Av.Design/documentation/api/Av.DatePicker.md`（4 个控件 + 2 个面板 + 全部枚举与事件参数的权威成员表）
- `.qwen/tmp/av-design-skill/references/00-type-inventory.md`（`Av.DatePicker.md` 33 个类型清单）
- `Gallery/Views/DatePickerDemo/`、`DateRangePickerDemo/`、`DateTimePickerDemo/`、`TimePickerDemo/`（属性用法与绑定形态；其 `clr-namespace` 旧式声明与硬编码颜色未采用）
- 源码兜底核实（默认值、事件派发点、伪类、模板部件缺位）：`Av.DatePicker/Controls/AvDatePicker*.cs`、`AvDateRangePicker*.cs`、`AvDateTimePicker*.cs`、`AvTimePicker*.cs`、`AvCalendarPanel*.cs`、`AvTimePanel*.cs`、`Av.DatePicker/Themes/*.Template.axaml`
