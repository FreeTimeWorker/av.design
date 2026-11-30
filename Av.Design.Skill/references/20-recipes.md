# 业务页面配方（把组件拼成真实页面）

> 何时看这份：要写一个"能用的业务页面"（列表页、增删改弹窗、主壳、选择器），需要直接照抄的 XAML + VM 形状时。
> 涉及组件：`Form` / `FormItem` / `DataGrid` / `Column` / `SelectionColumn` / `AvPagination` / `AvLoading` / `AvEmpty` / `AvAlert` / `AvDialog` / `AvMessageBox` / `AvDrawer` / `AvSelectTable`(`Select`) / `AvTopMenu` / `AvNavMenu` / `AvTabs` / `AvSwitch` / `ToastService`（服务）/ `NotificationService`（服务）/ `AvSkeleton` / `AvButton` / `AvTextBox` / `AvNumberInput` / `AvDatePicker`

所有示例的 `xmlns` 一律为：

```xml
xmlns="https://github.com/avaloniaui"
xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
xmlns:av="https://av.design/ui"
xmlns:vm="clr-namespace:YourApp.Views.Xxx"
```

引导只做一次（`App.axaml.cs`）：`AvDesignHost.Configure();`，**在 base(...) 之前**。不需要 `<StyleInclude>`、不需要项目内 `.toml`。

## 一、配方速查

| 你要做的 | 用哪个配方 | 一句话 |
|---|---|---|
| 查询 + 表格 + 分页 + 增删改查入口 | 1. 标准列表页 | `Form`（查询区）+ `DataGrid`（`Column` 声明式列）+ `AvPagination` + `AvLoading`/`AvEmpty`/`AvAlert` |
| 点"新增/编辑"弹出表单 | 2. 新增/编辑弹窗 | `DialogService.ShowAsync(DialogOptions)` + `Form` 校验；确认类用 `ConfirmAsync`（内部是 `AvMessageBox`） |
| 右侧详情/编辑面板 | 3. 详情/编辑抽屉 | `DrawerService.ShowAsync(DrawerOptions)`，内容里自建按钮 + `DrawerService.Close()` |
| 下拉里选一行的多列表格 | 4. 下拉表格选数据 | `Select.DropDownContent` = `AvSelectTable`（Client 全量 / Server `ItemsLoader`） |
| 顶栏 + 侧导航 + 内容区 | 5. 应用主壳 | `AvTopMenu` + `AvNavMenu` + `ContentControl`（可选 `AvTabs` 多页签） |
| 成功/失败提示、后台结果、危险操作确认 | 6. 反馈三件套 | `ToastService` / `NotificationService` / `DialogService.ConfirmAsync` |
| 加载中 / 有数据 / 无数据 三态切换 | 7. 加载与占位 | `AvSkeleton` + `AvEmpty` + `AvLoading.IsLoading` 附加属性 |
| 明暗切换 + 换主色 | 8. 主题接入 | `AvDesignHost.SetThemeVariant` / `ThemeBuilder` + `ThemeManager` |

---

## 1. 标准列表页

**适用**：最常见的"查询条件 + 表格 + 分页 + 行内操作"的数据管理页。

**用到的组件**：`Form`、`FormItem`、`AvTextBox`、`Select`、`AvDatePicker`、`AvButton`、`DataGrid`、`SelectionColumn`、`Column`、`AvPagination`、`AvLoading`、`AvEmpty`、`AvAlert`

**XAML**（可直接照抄）：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:YourApp.Views.Orders"
             x:DataType="vm:OrderListViewModel">

  <Grid RowDefinitions="Auto,Auto,*,Auto" Margin="16">

    <!-- ① 查询区：Form 的 DataContext 是"查询模型"，不是页面 VM -->
    <Border Grid.Row="0"
            CornerRadius="6" Padding="12"
            Background="{DynamicResource Av.Brush.Surface.Container}"
            Margin="0,0,0,12">
      <Grid ColumnDefinitions="*,Auto">
        <av:Form Grid.Column="0"
                 DataContext="{Binding Query}"
                 Columns="3"
                 LabelWidth="70"
                 LayoutMode="Horizontal"
                 LabelHorizontalAlignment="Right">
          <av:FormItem Label="订单号" BindingPath="OrderNo">
            <av:AvTextBox Placeholder="请输入订单号" IsClearable="True"/>
          </av:FormItem>
          <av:FormItem Label="客户" BindingPath="CustomerId">
            <av:Select ItemsSource="{Binding $parent[UserControl].DataContext.Customers}"
                       DisplayMember="Name"
                       ValueMember="Id"
                       Placeholder="全部"/>
          </av:FormItem>
          <av:FormItem Label="下单日期" BindingPath="OrderDate">
            <av:AvDatePicker Format="yyyy-MM-dd" Placeholder="选择日期" IsClearable="True"/>
          </av:FormItem>
        </av:Form>

        <!-- 按钮放在 Form 外：Form 内 DataContext 已被改成查询模型 -->
        <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="8"
                    VerticalAlignment="Center" Margin="12,0,0,0">
          <av:AvButton Content="查询" Variant="Primary" Command="{Binding SearchCommand}"/>
          <av:AvButton Content="重置" Variant="Secondary" Command="{Binding ResetCommand}"/>
          <av:AvButton Content="新增" Variant="Outline" Command="{Binding CreateCommand}"/>
        </StackPanel>
      </Grid>
    </Border>

    <!-- ② 错误提示（页面内联，不占位时不显示） -->
    <av:AvAlert Grid.Row="1"
                Type="Error"
                Title="加载失败"
                Description="{Binding ErrorMessage}"
                Closable="True"
                IsVisible="{Binding HasError}"
                Margin="0,0,0,8"/>

    <!-- ③ 表体：AvLoading 附加属性挂在 Grid 上；AvEmpty 与表格互斥显示 -->
    <Grid Grid.Row="2"
          av:AvLoading.IsLoading="{Binding IsLoading}"
          av:AvLoading.Tip="正在查询…">
      <av:DataGrid ItemsSource="{Binding Rows}"
                   IsMultiple="True"
                   Editable="False"
                   SelectedItems="{Binding SelectedRows}"
                   BodyRowHeight="38"
                   HeaderRowHeight="40"
                   RowClickCommand="{Binding RowClickCommand}"
                   AllItemCheckStatusChangedCommand="{Binding AllCheckChangedCommand}"
                   MinHeight="240">
        <av:DataGrid.Columns>
          <av:SelectionColumn Width="40"/>
          <av:Column Header="订单号" Binding="OrderNo" Width="160"/>
          <av:Column Header="客户" Binding="CustomerName" Width="*"/>
          <av:Column Header="金额" Binding="Amount" Width="120" HorizontalAlignment="Right"/>
          <av:Column Header="状态" Binding="StatusText" Width="110" HorizontalAlignment="Center"/>
          <av:Column Header="操作" Width="150" IsReadOnly="True">
            <av:Column.ReadOnlyTemplate>
              <DataTemplate x:DataType="vm:OrderRow">
                <StackPanel Orientation="Horizontal" Spacing="4">
                  <av:AvButton Content="编辑" Variant="Text" Size="XS"
                               Command="{Binding $parent[UserControl].DataContext.EditCommand}"
                               CommandParameter="{Binding}"/>
                  <av:AvButton Content="删除" Variant="Text" Size="XS"
                               Command="{Binding $parent[UserControl].DataContext.DeleteCommand}"
                               CommandParameter="{Binding}"/>
                </StackPanel>
              </DataTemplate>
            </av:Column.ReadOnlyTemplate>
          </av:Column>
        </av:DataGrid.Columns>
      </av:DataGrid>

      <av:AvEmpty Description="暂无订单数据" IsVisible="{Binding IsEmpty}">
        <av:AvEmpty.Icon>
          <TextBlock Text="📭" FontSize="48" HorizontalAlignment="Center"/>
        </av:AvEmpty.Icon>
      </av:AvEmpty>
    </Grid>

    <!-- ④ 分页：PageIndex / PageSize 双向；PageChangedCommand 是唯一入口 -->
    <av:AvPagination Grid.Row="3"
                     Margin="0,12,0,0"
                     HorizontalAlignment="Right"
                     TotalCount="{Binding TotalCount}"
                     PageIndex="{Binding PageIndex, Mode=TwoWay}"
                     PageSize="{Binding PageSize, Mode=TwoWay}"
                     PageSizeOptions="{Binding PageSizeOptions}"
                     ShowQuickJumper="True"
                     IsDisabled="{Binding IsLoading}"
                     PageChangedCommand="{Binding PageChangedCommand}"/>
  </Grid>
</UserControl>
```

**VM 侧**：

```csharp
/// <summary>查询模型（Form.DataContext）：必须能通知属性变化，否则"重置"清不空已填的输入框。</summary>
public sealed class OrderQuery : ObservableObject
{
    private string? _orderNo;
    private int? _customerId;
    private DateTime? _orderDate;

    public string? OrderNo { get => _orderNo; set => SetProperty(ref _orderNo, value); }        // 可选筛选项一律用可空引用类型（见坑 2）
    public int? CustomerId { get => _customerId; set => SetProperty(ref _customerId, value); }
    public DateTime? OrderDate { get => _orderDate; set => SetProperty(ref _orderDate, value); }
}

public sealed class OrderRow              // 行模型：必须有可写的 IsSelected（SelectionColumn 写回路径）
{
    public int Id { get; set; }
    public string OrderNo { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public decimal Amount { get; set; }
    public string StatusText { get; set; } = "";
    public bool IsSelected { get; set; }
}

public partial class OrderListViewModel : ObservableObject
{
    public OrderQuery Query { get; } = new();

    public ObservableCollection<CustomerOption> Customers { get; } = new();
    public ObservableCollection<OrderRow> Rows { get; } = new();

    /// <summary>与 DataGrid.SelectedItems 双向：元素就是 Rows 里的原始行对象。</summary>
    public ObservableCollection<object> SelectedRows { get; } = new();

    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;

    [ObservableProperty] private int _totalCount;      // 总"条数"，不是总页数
    [ObservableProperty] private int _pageIndex = 1;   // 1 基
    [ObservableProperty] private int _pageSize = 20;

    public IList<int> PageSizeOptions { get; } = new List<int> { 10, 20, 50, 100 };
    public bool IsEmpty => !IsLoading && Rows.Count == 0;

    /// <summary>当前选中行（单选语义）：取 SelectedItems 第一项。</summary>
    public OrderRow? SelectedRow => SelectedRows.Count > 0 ? SelectedRows[0] as OrderRow : null;

    [RelayCommand]
    private Task Search() { PageIndex = 1; return LoadAsync(); }

    [RelayCommand]
    private void Reset()
    {
        Query.OrderNo = null; Query.CustomerId = null; Query.OrderDate = null;
        PageIndex = 1;
        _ = LoadAsync();
    }

    /// <summary>翻页 / 改每页条数 / 跳页 都只走这一个命令；参数携带原因。</summary>
    [RelayCommand]
    private Task PageChanged(PaginationChangedEventArgs e)
    {
        PageIndex = e.NewPageIndex;   // 组件已按 PageCount 钳制过
        PageSize = e.NewPageSize;
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        IsLoading = true;
        HasError = false;
        try
        {
            var page = await _service.QueryAsync(Query, PageIndex, PageSize);
            Rows.Clear();
            foreach (var r in page.Items) Rows.Add(r);
            TotalCount = page.Total;
            OnPropertyChanged(nameof(IsEmpty));
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
        }
        finally { IsLoading = false; }
    }
}
```

关键方法体动机：

- `Search` 里把 `PageIndex` 归 1 再加载（查询条件变了还停在第 10 页是典型的错）。
- `LoadAsync` 统一处理"查询/翻页/刷新"三条入口，`IsLoading` 只在这里翻转一次 —— 页面只有一个加载态来源。
- `SelectedRows` 直接给 `DataGrid.SelectedItems` 用，不做拷贝；要感知选中变化就订阅它的 `CollectionChanged`。
- `AllCheckChangedCommand` 的参数是 **`bool`**（源码 `AllItemCheckStatusChangedCommand?.Execute(isChecked)`），不是事件参数对象：

```csharp
[RelayCommand]
private void AllCheckChanged(bool isChecked)
{
    // 全选/取消全选：已由 DataGrid.SetAllChecked 内部批量写完 SelectedItems 与行 IsSelected
}
```

**要点/坑**：

1. `DataGrid.Editable` **默认 `true`** —— 只读列表页必须显式 `Editable="False"`，否则点单元格会进编辑态。只读单元格文本默认可选中复制（`IsTextSelectable` 默认 `true`）。
2. `FormItem` 的必填判定：**没有 `[Required]` 时，若属性声明为不可空引用类型（`string`）且值为 `null` 或空串，就算"必填未填"**（源码：`IsValueNull` 把空串也当空、`IsPropertyNullable` 通过 `NullabilityInfo` 判定）。查询表单里可选的文本项一律写 `string?`；或者对该 `FormItem` 关校验：`EnableValidation="False"`。
   注意 `FormItem.IsRequired="True"` **只是画必填星号**（`ActualIsRequired`），`Validate()` 里并不读它 —— 真要在编辑表单里强制必填，得在模型属性上打 `[Required]`（见配方 2）。
3. 查询模型要实现 `INotifyPropertyChanged`（上例 `OrderQuery : ObservableObject` + `SetProperty`）：`FormItem` 给内容控件的绑定是双向的，模型不通知属性变化时，"重置"把 `OrderNo = null` 写进去，界面上的输入框不会变。
4. `Form` 的 `DataContext` 必须是**数据模型**（`FormItem.BindingPath` 相对它解析），因此 `Form` 内部的按钮绑不到页面 VM 的命令 —— 按钮放 `Form` 外，或写 `{Binding $parent[UserControl].DataContext.YourCommand}`。
5. `FormItem` 会自动把内容控件的主属性按 `BindingPath` 双向绑定（`AvTextBox.Text` / `Select.SelectedValue` / `AvDatePicker.SelectedDate` / `AvNumberInput.Value` / `AvCheckBox.IsChecked` 等）；所以内容控件**不要再自己写同一个绑定**。若内容控件已有绑定，`FormItem` 会跳过自己的绑定（`HasExistingBinding`）。
6. 单选（`IsMultiple=false`）时点任意单元格 = 该行进入 `SelectedItems`（先 `Clear` 再 `Add`）；多选时**点行只移动高亮（`CurrentEditingRow`）不改选择**，只有点勾选列才改 `SelectedItems`。
7. `RowClickCommand` 的参数是**匿名对象** `{ RowData, Column }`（源码 `var param = new { RowData = rowData2, Column = column };`）。匿名类型是 internal，跨程序集 `dynamic` 取不到，只能反射取 —— 需要强类型参数就改用 `ItemCheckStatusChangedCommand`（参数 = 行数据对象）。Gallery 的 `RowClick` 就是用反射读 `RowData` / `Column` 的。
8. `AvPagination` **不持数据、不理解查询**：`TotalCount` 是总条数，`PageCount` 是只读派生；切片/请求全由使用方做。`PageIndex` 默认双向绑定，越界写入会被钳制到 `[1, max(PageCount,1)]`；`TotalCount = 0` 时 `PageCount = 0`，页号区只剩 1。
9. `AvLoading.IsLoading` 遮罩由 `AdornerLayer` 承载，挂在"目标控件"上（通常挂包住表格的 `Grid`）；目标未挂入可视树或无 `AdornerLayer` 时会挂起，等挂树后自动补挂。
10. `AvAlert.Closable` **默认 `false`**（不渲染关闭按钮）；`Close()` 只把自身 `IsVisible=false`，外部直接改 `IsVisible` 不会触发 `Closed`。

**来源**：api/Av.Form.md、api/Av.FormItem.md、api/Av.Columns.md、api/Av.DataGrid.md、api/Av.Pagination.md、api/Av.Loading.md、api/Av.Empty.md、api/Av.Alert.md、api/Av.DatePicker.md、api/Av.Select.md、Av.FormItem/Controls/FormItem.cs（校验与绑定分派）、Av.DataGrid/DataGrid.cs（`RowClickCommand` 参数、全选命令参数）、Av.Pagination/Controls/AvPagination.cs（默认值）、Gallery/Views/NewFormDemo/、Gallery/Views/PaginationDemo/、Gallery/Views/DataGridDemo/、Gallery/Views/EmptyDemo/、Gallery/Views/AlertDemo/

---

## 2. 新增/编辑弹窗

**适用**：点"新增/编辑"弹出表单窗；以及删除类操作前的确认框。

**用到的组件**：`AvDialog` 系列（`DialogService`）、`AvMessageBox`（`ConfirmAsync` 内部使用）、`Form`、`FormItem`、`AvTextBox`、`Select`、`AvNumberInput`、`AvButton`、`AvAlert`、`ToastService`（服务）、`NotificationService`（服务）

**XAML**（可直接照抄，弹窗内容单独做成一个 UserControl）：

```xml
<!-- OrderEditView.axaml：弹窗内容（DataContext 由调用方 new 时注入） -->
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:YourApp.Views.Orders"
             x:DataType="vm:OrderEditViewModel">

  <StackPanel Spacing="16" Width="420">

    <av:Form x:Name="EditForm"
             DataContext="{Binding Model}"
             Columns="1"
             LabelWidth="80"
             LayoutMode="Horizontal"
             LabelHorizontalAlignment="Right"
             ValidationTiming="OnBlur">
      <av:FormItem Label="订单号" BindingPath="OrderNo" IsRequired="True">
        <av:AvTextBox Placeholder="请输入订单号" IsClearable="True"/>
      </av:FormItem>
      <av:FormItem Label="客户" BindingPath="CustomerId" IsRequired="True">
        <av:Select ItemsSource="{Binding $parent[UserControl].DataContext.Customers}"
                   DisplayMember="Name" ValueMember="Id" Placeholder="请选择客户"/>
      </av:FormItem>
      <av:FormItem Label="金额" BindingPath="Amount">
        <av:AvNumberInput Min="0" Max="999999" Step="0.01" Precision="2"/>
      </av:FormItem>
      <av:FormItem Label="备注" BindingPath="Remark">
        <av:AvTextBox TextWrapping="Wrap" AcceptsReturn="True" Height="72"/>
      </av:FormItem>
    </av:Form>

    <!-- 校验/提交失败就地提示，不关窗 -->
    <av:AvAlert Type="Error"
                Title="保存失败"
                Description="{Binding ErrorMessage}"
                Closable="True"
                IsVisible="{Binding HasError}"/>
  </StackPanel>
</UserControl>
```

配套的 code-behind（把 `Form` 的校验暴露成一个方法，供调用方在关窗后调用）：

```csharp
using Av.Form.Models;   // ValidationResult

public partial class OrderEditView : UserControl
{
    public OrderEditView() => InitializeComponent();

    /// <summary>整表校验（委托给 x:Name="EditForm" 的 Form.ValidateAsync）。</summary>
    public Task<ValidationResult> ValidateAsync() => EditForm.ValidateAsync();
}
```

调用方（列表页 VM）——弹窗的按钮由 `DialogOptions.Buttons` 声明：

```csharp
[RelayCommand]
private async Task CreateOrder()
{
    var editVm = new OrderEditViewModel(_service) { Customers = Customers };
    editVm.Model = new OrderEditModel();

    var content = new OrderEditView { DataContext = editVm };   // 只在 new 时设 DataContext

    var result = await DialogService.ShowAsync(new DialogOptions
    {
        Title = "新增订单",
        Size = DialogSize.MD,
        Content = content,
        Buttons = new List<DialogButton>
        {
            new("取消", DialogResult.Cancel),
            new("保存", DialogResult.OK) { IsPrimary = true },
        },
        DefaultButton = DialogResult.OK,
        CancelButton = DialogResult.Cancel,
    });

    if (result != DialogResult.OK) return;    // 取消 / 遮罩 / ESC / 右上角 X 都走这里

    // 校验：内容实例还在手里，关窗后仍可校验（内容视图把 Form 暴露成一个方法即可）
    var validation = await content.ValidateAsync();
    if (!validation.IsValid)
    {
        NotificationService.Warning("校验未通过", validation.FirstErrorMessage ?? "请检查表单");
        return;
    }

    IsSaving = true;                          // 页面工具栏按钮的 loading：<av:AvButton IsLoading="{Binding IsSaving}"/>
    try
    {
        await _service.SaveAsync(editVm.Model);
        ToastService.Success("保存成功");
        await LoadAsync();
    }
    catch (Exception ex)
    {
        NotificationService.Error("保存失败", ex.Message);
    }
    finally { IsSaving = false; }
}

/// <summary>编辑与新增复用：只换标题 + 预填 Model。</summary>
[RelayCommand]
private async Task EditOrder(OrderRow? row)
{
    if (row is null) return;
    var editVm = new OrderEditViewModel(_service) { Customers = Customers };
    editVm.Model = await _service.GetForEditAsync(row.Id);
    // 其余与新增一致：同一份 OrderEditView + 同一组 DialogButton，只把 Title 换成"编辑订单"
}
```

确认框（危险操作）：

```csharp
[RelayCommand]
private async Task DeleteOrder(OrderRow? row)
{
    if (row is null) return;
    var ok = await DialogService.ConfirmAsync($"确定删除订单 {row.OrderNo}？此操作不可撤销。", "删除确认");
    if (!ok) return;
    await _service.DeleteAsync(row.Id);
    ToastService.Success("已删除");
    await LoadAsync();
}
```

**VM 侧**：`OrderEditViewModel` 需要 `Model`、`ObservableCollection<CustomerOption>` `Customers`、`bool HasError`、`string? ErrorMessage`；调用方需要 `ICommand CreateOrderCommand` / `EditOrderCommand(OrderRow)` / `DeleteOrderCommand(OrderRow)`、`bool IsSaving`。

编辑模型（表单数据模型）——**必填/范围/长度/邮箱这些规则全部写在模型属性上**（`FormItem` 用反射读 DataAnnotations）：

```csharp
public sealed class OrderEditModel : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "订单号不能为空")]
    [StringLength(32, MinimumLength = 4, ErrorMessage = "订单号长度应为 4-32 个字符")]
    private string _orderNo = "";

    [ObservableProperty]
    [Required(ErrorMessage = "请选择客户")]
    private int? _customerId;          // 可空：0/未选 才有"未选择"状态可校验

    [ObservableProperty]
    [Range(0.01, 999999.99, ErrorMessage = "金额必须大于 0")]
    private decimal _amount;

    [ObservableProperty]
    private string? _remark;
}
```

`OrderEditViewModel`：

```csharp
public partial class OrderEditViewModel : ObservableObject
{
    public OrderEditViewModel(IOrderService service) => _service = service;

    [ObservableProperty] private OrderEditModel _model = new();
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string? _errorMessage;

    public ObservableCollection<CustomerOption> Customers { get; } = new();
    private readonly IOrderService _service;
}
```

**要点/坑**：

1. `DialogService` / `ToastService` / `NotificationService` / `DrawerService` 都是静态服务，用前必须 `Initialize(TopLevel)`。Gallery 在 `MainWindow` 的 `Opened` 里做：
```csharp
public MainWindow() { InitializeComponent(); Opened += OnOpened; }
private void OnOpened(object? sender, EventArgs e)
{
    ToastService.Initialize(this);
    DialogService.Initialize(this);
    DrawerService.Initialize(this);
    NotificationService.Initialize(this);
}
```
   未初始化就调用 `ShowAsync` 会抛 `InvalidOperationException`。
2. `DialogOptions.Buttons` 的 `DialogButton` **先执行 `Command`（fire-and-forget）再无条件关闭**（源码：`btn.Command?.Execute(...)` 之后紧跟 `Close(btn.Result, Button)`）。所以"校验不过就不关窗""按钮上转圈"都做不到 —— 校验/提交放调用方（如上面 `CreateOrder`），loading 落在页面按钮上。
3. 关闭结果的取值：点按钮 → 该按钮的 `Result`；遮罩 / ESC → `CancelButton ?? DialogResult.Cancel`；右上角 X → **`DialogResult.Close`（16，不是 Cancel）**。判定统一写 `if (result != DialogResult.OK) return;`。
4. `DialogOptions.Content` 传的是**对象实例**（`new OrderEditView { DataContext = editVm }`），不要在内容 XAML 里再声明 `DataContext`。
5. `<av:AvMessageBox>` 元素存在，但**不要手写在 XAML 里** —— 它由 `DialogService.ShowMessageAsync(MessageBoxOptions)` / `AlertAsync` / `WarnAsync` / `ErrorAsync` / `ConfirmAsync` 创建与管理。`ConfirmAsync` 返回 `bool`（Yes/No 按钮）。
6. `DialogOptions.DefaultButton`（回车触发）与 `CancelButton`（ESC 触发）都是 `DialogResult?`；`ShowCloseButton = false` 可去掉右上角 X，但遮罩/ESC 仍按各自开关生效。
7. 用 `ValidationTiming="OnBlur"` 时校验发生在失焦，`OnInput`（默认）是输入即校验；两者都只影响**实时**反馈，`ValidateAsync()` 是主动整表校验入口（返回 `ValidationResult`：`IsValid` / `Errors` / `ValidatedItemsCount` / `FirstErrorMessage`；单项校验用 `FormItem.TriggerValidationAsync()`）。
8. 校验规则只认模型属性上的 DataAnnotations 与属性的可空性（见配方 1 坑 2）：`XAML 里的 IsRequired="True"` 只画星号。所以模型上该打的 `[Required]` / `[Range]` / `[StringLength]` / `[EmailAddress]` 一个都不能省；`[Required]` 打在不可空值类型上永远通过（`0` 不为空），"未选"语义要留给可空类型（`int?`）。
9. `ValidateAsync()` 只返回聚合结果并触发 `ValidationCompleted` 事件（`ValidationCompletedEventArgs.Result` / `IsAsyncValidation`）—— 想"跳到第一个错误"就自己读 `ValidationResult.Errors[0].FieldName` 去定位并设焦点。

**来源**：api/Av.Dialog.md、api/Av.Form.md、api/Av.FormItem.md、api/Av.Button.md、Av.Dialog/Controls/AvDialog.cs（按钮执行与关闭语义）、Av.Dialog/Controls/DialogOverlay.cs（遮罩/ESC 结果）、Av.Dialog/Services/DialogService.cs、Av.FormItem/Controls/FormItem.cs（校验规则来源）、Gallery/Views/DialogDemo/、Gallery/Views/NewFormDemo/（`ValidateAsync` / `TriggerValidationAsync` 用法）、Gallery/Views/Main/MainWindow.axaml.cs（服务初始化）

---

## 3. 详情/编辑抽屉

**适用**：从右侧滑出的详情/编辑面板，比弹窗更适合长表单与"边看列表边改"。

**用到的组件**：`AvDrawer`（`DrawerService`）、`Form`、`FormItem`、`AvButton`、`AvAlert`、`ToastService`

**XAML**（抽屉内容，只读/可编辑用 `IsEnabled` 切换；纯只读不改字也可用 `AvTextBox.IsReadOnly`）：

```xml
<!-- OrderDetailView.axaml -->
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:YourApp.Views.Orders"
             x:DataType="vm:OrderDetailViewModel">

  <Grid RowDefinitions="*,Auto,Auto" Margin="16">
    <av:Form Grid.Row="0"
             DataContext="{Binding Model}"
             Columns="1"
             LabelWidth="80"
             LayoutMode="Horizontal"
             LabelHorizontalAlignment="Right">
      <av:FormItem Label="订单号" BindingPath="OrderNo" IsRequired="True">
        <av:AvTextBox Placeholder="请输入订单号" IsEnabled="{Binding $parent[UserControl].DataContext.IsEditable}"/>
      </av:FormItem>
      <av:FormItem Label="客户" BindingPath="CustomerName">
        <av:AvTextBox IsEnabled="{Binding $parent[UserControl].DataContext.IsEditable}"/>
      </av:FormItem>
      <av:FormItem Label="备注" BindingPath="Remark">
        <av:AvTextBox TextWrapping="Wrap" AcceptsReturn="True" Height="96"
                      IsEnabled="{Binding $parent[UserControl].DataContext.IsEditable}"/>
      </av:FormItem>
    </av:Form>

    <!-- 保存失败就地提示（抽屉不关，用户可改完再存） -->
    <av:AvAlert Grid.Row="1"
                Type="Error"
                Title="保存失败"
                Description="{Binding ErrorMessage}"
                Closable="True"
                IsVisible="{Binding HasError}"
                Margin="0,12,0,0"/>

    <StackPanel Grid.Row="2" Orientation="Horizontal" Spacing="8"
                HorizontalAlignment="Right" Margin="0,16,0,0">
      <av:AvButton Content="关闭" Variant="Secondary" Command="{Binding CloseCommand}"/>
      <av:AvButton Content="保存" Variant="Primary"
                   IsVisible="{Binding IsEditable}"
                   IsLoading="{Binding IsSaving}"
                   Command="{Binding SaveCommand}"/>
    </StackPanel>
  </Grid>
</UserControl>
```

调用方（打开 + 传参 + 关闭后处理）：

```csharp
[RelayCommand]
private async Task OpenDetail(OrderRow? row)
{
    if (row is null) return;

    var detailVm = new OrderDetailViewModel(_service)
    {
        IsEditable = false,
        Model = await _service.GetDetailAsync(row.Id),   // 传参：打开前把数据取好，内容控件只负责呈现
    };
    var view = new OrderDetailView { DataContext = detailVm };

    var task = DrawerService.ShowAsync(new DrawerOptions
    {
        Content = view,
        Title = $"订单详情 · {row.OrderNo}",
        Placement = DrawerPlacement.Right,   // 默认就是 Right
        Size = 460,                          // 默认 378
        CloseOnMask = true,
        HasMask = true,
    });

    await task;        // 抽屉"已关闭"后回来（无论是点保存、点遮罩还是 ESC）

    if (detailVm.Saved)   // 关闭原因：服务不告诉调用方，自己用标志位区分
    {
        ToastService.Success("已保存");
        await LoadAsync();
    }
}
```

内容里的按钮（抽屉内提交）：

```csharp
// OrderDetailViewModel.Save —— 先做事，再关抽屉
[RelayCommand]
private async Task Save()
{
    IsSaving = true;
    HasError = false;
    try
    {
        await _service.SaveAsync(Model);
        Saved = true;
        DrawerService.Close();      // 关闭当前抽屉（reason = Manual）
    }
    catch (Exception ex)
    {
        HasError = true;            // 失败就留在抽屉里，ErrorMessage 走 AvAlert 显示
        ErrorMessage = ex.Message;
    }
    finally { IsSaving = false; }
}

[RelayCommand]
private void Close() => DrawerService.Close();
```

**VM 侧**：`OrderDetailViewModel` 需要 `Model`、`bool IsEditable`、`bool IsSaving`、`bool Saved`、`bool HasError`、`string? ErrorMessage`、`ICommand SaveCommand`/`CloseCommand`；调用方只需一个 `OpenDetailCommand(OrderRow)`。

**要点/坑**：

1. `DrawerService.ShowAsync(...)` 返回的 `Task` 只是"抽屉已关闭"，**不带关闭原因**（`DrawerRef` 不暴露给内容与调用方）。要按"保存关的"还是"点遮罩关的"分支，就在内容 VM 里放标志位（如 `Saved`）。
2. 关闭抽屉只有两个可用通道：`DrawerService.Close()`（关当前抽屉）与用户操作（关闭按钮 / 遮罩 / ESC）。内容里的按钮**必须**用 `DrawerService.Close()`；直接写 `AvDrawer.IsOpen = false`（即使拿得到实例）不会走 `Closed`，服务 `Task` 会一直挂着。
3. `AvDrawer.Size` 语义随方位变：`Left`/`Right` 是宽度，`Top`/`Bottom` 是高度（默认 378）。
4. `IsPush = true` 是"推挤主内容"，默认 `false`（覆盖式）；`HasMask = false` 可去掉遮罩（此时靠关闭按钮/ESC 收场）。
5. 传参方式：**打开前把数据装进内容 VM**（`Model`），不要指望抽屉帮你按 id 拉数据 —— 抽屉是纯呈现容器，`DrawerOptions` 里没有业务参数位。
6. 需要"未保存就关窗提醒"时，`AvDrawer.Closing` 事件的 `DrawerClosingEventArgs.Cancel` 可取消关闭 —— 但那是 XAML 声明式抽屉的路子，服务创建的抽屉拿不到实例。

**来源**：api/Av.Drawer.md、api/Av.Form.md、api/Av.Button.md、Av.Drawer/Services/DrawerService.cs（`ShowAsync` 返回 Task、无 Ref 外泄、`Close()`）、Gallery/Views/DrawerDemo/

---

## 4. 下拉表格选数据

**适用**：下拉里要"多列浏览 + 搜索 + 分页"才能选准的目标（选物料、选客户、选人员）。

**用到的组件**：`AvSelectTable`（外壳是 `Select`）、`Select`、`Column`、`AvButton`、`AvAlert`（失败提示可用 Toast/Notification 代替）

> **先把提交语义记住**（v0.8 起）：**单选 = 单击行即选中**（写外壳 + 收起弹层，与 `Select` 同语义）；**多选 = 勾选即时写 Tag，但要自己放「确定」按钮调 `CommitSelection()`** 才收起弹层（这样筛选中的弹层不会被第一次勾选打断）。要接住**整行数据（含隐藏列）**，订阅 `SelectionSubmitted`（单选单击与多选确定都会抛）。面板**不内置任何按钮**，筛选字段和「查询/确定」都放顶部插槽 `FilterFormContent`。

**XAML**（单选 · 客户端全量 · 自定义显示文本）：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:YourApp.Views.Materials"
             x:DataType="vm:MaterialPickViewModel">

  <StackPanel Spacing="12" Margin="16">
    <!-- 外壳 Select 管：选中状态机 / 值映射 / 回显 / 弹层开关 -->
    <av:Select x:Name="MaterialShell"
               Width="360"
               HorizontalAlignment="Left"
               Placeholder="下拉选择物料（单击选中）…"
               DisplayMember="Name"
               DisplayFormatter="{Binding FormatMaterialRow}"
               ValueMember="Code"
               SelectedValue="{Binding SelectedCode, Mode=TwoWay}"
               DropDownWidth="640"
               MaxDropDownHeight="320">
      <av:Select.DropDownContent>
        <!-- 面板只管"展示 + 上报"；AutoGenerateColumns 默认 false，不写就没列 -->
        <av:AvSelectTable x:Name="MaterialPanel"
                          ItemsSource="{Binding Materials}"
                          AutoGenerateColumns="True"
                          EmptyText="没有匹配的物料"
                          SelectionSubmitted="OnMaterialPicked"/>
      </av:Select.DropDownContent>
    </av:Select>

    <TextBlock Text="{Binding Summary}" FontSize="13"/>
  </StackPanel>
</UserControl>
```

XAML（多选 + 服务端查询 + 条件筛选表单）：

```xml
<av:Select Width="400"
           HorizontalAlignment="Left"
           IsMultiSelect="True"
           Placeholder="多选物料…"
           DisplayMember="Name"
           ValueMember="Code"
           DropDownWidth="460"
           SelectionChanged="OnSelectionChanged">
  <av:Select.DropDownContent>
    <av:AvSelectTable x:Name="ServerPanel"
                      IsMultiple="True"
                      FilterMode="Server"
                      DebounceMilliseconds="150"
                      EmptyText="没有匹配的物料"
                      ItemsLoader="{Binding ServerLoader}"
                      LoadFailed="OnPanelLoadFailed">
      <av:AvSelectTable.FilterFormContent>
        <!-- L2 条件表单：所有权归使用方，面板只提供常驻表单区与条件下发通道。
             查询类按钮固定贴弹层右上角（插槽根 Grid(*,Auto)，右列放按钮）；面板不内置按钮 -->
        <Grid ColumnDefinitions="*,Auto" Margin="8,4">
          <StackPanel Grid.Column="0" Orientation="Horizontal" Spacing="6">
            <TextBlock Text="分类" VerticalAlignment="Center" FontSize="12"/>
            <ComboBox x:Name="FilterCategoryBox" Width="110" FontSize="12" PlaceholderText="全部">
              <ComboBoxItem Content="氮肥"/>
              <ComboBoxItem Content="钾肥"/>
              <ComboBoxItem Content="磷肥"/>
            </ComboBox>
          </StackPanel>
          <StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="8" VerticalAlignment="Top">
            <av:AvButton Content="查询" Size="XS" Click="OnFilterApply"/>
            <av:AvButton Content="重置" Size="XS" Variant="Text" Click="OnFilterReset"/>
            <av:AvButton Content="确定" Size="XS" Click="OnCommitSelection"/>
          </StackPanel>
        </Grid>
      </av:AvSelectTable.FilterFormContent>
    </av:AvSelectTable>
  </av:Select.DropDownContent>
</av:Select>
```

**VM 侧**：

```csharp
public partial class MaterialPickViewModel : ObservableObject
{
    public ObservableCollection<MaterialOption> Materials { get; } = new();

    [ObservableProperty] private string? _selectedCode;     // 回显入口：外壳把选中项的 ValueMember 值放这里
    [ObservableProperty] private string _summary = "未选择";

    /// <summary>服务端加载委托：查询入参 = FilterText + Conditions + PageIndex/PageSize。</summary>
    public Func<AvSelectTableQuery, CancellationToken, Task<AvSelectTableResult>> ServerLoader
        => SearchAsync;

    private async Task<AvSelectTableResult> SearchAsync(AvSelectTableQuery query, CancellationToken ct)
    {
        // query.PageIndex 是 0 基；关键字与 Conditions 是 AND 关系，都由使用方拼进自己的查询
        var (items, total) = await _api.SearchMaterialsAsync(
            keyword: query.FilterText,
            conditions: query.Conditions,     // 直接透传给服务端求值
            pageIndex: query.PageIndex,
            pageSize: query.PageSize,
            ct: ct);

        return new AvSelectTableResult { Items = items.Cast<object>().ToList(), TotalCount = total };
    }
}
```

conditions 的组装（`FilterFormContent` 里的"应用条件"按钮）：

```csharp
private void OnFilterApply(object? sender, RoutedEventArgs e)
{
    var conditions = new List<AvSelectTableCondition>();
    if ((FilterCategoryBox.SelectedItem as ComboBoxItem)?.Content is string category)
        conditions.Add(new AvSelectTableCondition
        {
            Member = "Category",                              // 对齐列的 Binding
            Operator = AvSelectTableFilterOperator.Equals,
            Value = category,
        });
    if (FilterStockMin.Value is decimal lo || FilterStockMax.Value is decimal hi)
        conditions.Add(new AvSelectTableCondition
        {
            Member = "Stock",
            Operator = AvSelectTableFilterOperator.Between,
            Value = new AvSelectTableRangeValue(lo, hi),      // Between 的值必须是 RangeValue
        });

    // 引用替换即触发服务端重查（页 0）；null/空 = 无条件
    ServerPanel.Conditions = conditions.Count == 0 ? null : conditions;
}

private void OnFilterReset(object? sender, RoutedEventArgs e)
{
    FilterCategoryBox.SelectedItem = null;
    FilterStockMin.Value = null;
    FilterStockMax.Value = null;
    ServerPanel.Conditions = null;
}

// 「确定」按钮：提交选择并收起弹层（多选 = 提交已勾选行；单选下单击行已经提交，"确定"只是不换行保持原值的出口）
private void OnCommitSelection(object? sender, RoutedEventArgs e)
{
    if (!ServerPanel.CommitSelection())
    {
        // false 只在单选模式下出现（没有高亮行、外壳也没有当前值），可以在这里给个提示
    }
}

// 页面构造里挂一次：面板内回车 = 提交筛选表单。
// 与「查询」按钮共用同一条路径——把上面的查询逻辑抽成一个 RunQuery()，按钮和这里都调它
ServerPanel.FilterFormSubmitted += (_, _) => RunQuery();
```

提交出口：整行数据（含表格里没显示的列）到手，用来回写表单值 / 显示值 / 其它表单项：

```csharp
// 订阅（XAML SelectionSubmitted="OnMaterialPicked" 或代码 MaterialPanel.SelectionSubmitted += ...）
private void OnMaterialPicked(object? sender, SelectTableSelectionSubmittedEventArgs e)
{
    // e.Rows  = 整行对象集合（多选清空时为空）；e.Row = 单选便捷读（恰好 1 行）
    // e.Value / e.Values = 按外壳 ValueMember 提取的值；e.DisplayText = 外壳同口径显示文本
    if (e.Row is MaterialOption row)
    {
        FormModel.MaterialCode = row.Code;                 // 表单值（FormItem 绑 SelectedValue 时其实已自动写）
        FormModel.MaterialDisplay = e.DisplayText;         // 显示值（格式：名称（编码·分类））
        FormModel.SpecText = $"{row.Unit} / {row.Stock}";  // 给其它表单项赋值：隐藏列也在行对象上
    }
}

// 显示文本 formatter（外壳属性，优先级高于 DisplayMember）
public Func<object?, string?> FormatMaterialRow =>
    item => item is MaterialOption m ? $"{m.Name}（{m.Code}·{m.Category}）" : null;
```

失败重试：

```csharp
private void OnPanelLoadFailed(object? sender, SelectTableLoadFailedEventArgs e)
{
    // e.Message / e.Exception；面板同时把 "加载失败：{Message}" 写进 LoadError 并显示错误覆盖层
    NotificationService.Error("加载失败", e.Message);
    // 重试路径：改关键字（触发防抖重查）或关闭再打开面板（OnDropDownOpening 会重查页 0）
}
```

多选摘要刷新（View 的 code-behind 收外壳选择事件，转给 VM；Gallery 也是这个路子）：

```csharp
// MaterialPickView.axaml.cs
private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
{
    if (sender is not Av.Select.Select shell) return;
    if (DataContext is MaterialPickViewModel vm) vm.ApplySelection(shell);
}

// MaterialPickViewModel
public void ApplySelection(Av.Select.Select shell)
{
    var items = shell.SelectedItems?.Cast<MaterialOption>().ToList() ?? new();
    Summary = items.Count == 0
        ? "未选择"
        : $"已选 {items.Count} 项：{string.Join("、", items.Select(m => m.Name))}";
}
```

**VM 侧还需要**：`ObservableCollection<object> SelectedItems`（多选时把外壳 `Select.SelectedItems` 转成结果模型，并在 `SelectionChanged` 后刷新摘要）。

**要点/坑**：

1. 夹心结构记住分工：**外壳 `Select` 管选中状态机/值映射/回显/弹层**，`AvSelectTable` 只做展示与上报；选中动作通过 `Select.SelectSingleItem` / `ToggleItemSelection` 由面板回调外壳。
2. **提交语义分两种**（v0.8）：**单选单击行即选中**（写外壳 + 收起弹层，不需要双击、也不需要「确定」）；**多选**勾选即时写 Tag，但要自己放「确定」按钮（`CommitSelection()`）才提交并收起。两种模式提交时都会抛 `SelectionSubmitted`（参数带整行对象，隐藏列可读）——要"选了就立刻拿数据"就订阅它，别只盯 `SelectedValue`。
    - **有查询表单的面板**（服务端/条件筛选用得多）：查询类按钮**贴弹层右上角**（插槽根 `Grid ColumnDefinitions="*,Auto"`）；面板内**回车 = 提交筛选表单**（订阅 `FilterFormSubmitted` 复用「查询」逻辑，没订阅时面板自己 `Query()` 一次）；插槽里的下拉等控件**操作不会关弹层**（含"选完一项"）。选择逻辑不受影响：单选单击行选中并收起，多选点「确定」收起。
3. `IsMultiple`（面板）与 `IsMultiSelect`（外壳）**要一起设**；两者不一致时以外壳为准并告警。
4. 单选回显：`Select.SelectedValue` 由 `ValueMember` 从选中项解析而来；显示文本优先用外壳 `DisplayFormatter`（`Func<object?, string?>`，返回 null 回退 `DisplayMember`）——下拉表格里显示"名称（编码）"最常用。打开面板时会定位并高亮"当前值所在行"（`SelectedRowVisual` **默认就是 `true`**，走 DataGrid 的 `CurrentEditingRow`）。多选回显：`Select.SelectedItems` / `SelectedValues` 以 Tag 形式呈现。
5. `FilterMode="Server"` 必须提供 `ItemsLoader`，否则操作时报错态（`LoadError`）。服务端模式做了：打开即查页 0、关键字防抖重查（`DebounceMilliseconds` 默认 `250`）、滚动触底累积追加、`TotalCount` 停载；`TotalCount = -1` 表示尚未成功加载过。`CaseSensitive`（默认 `false`）只作用于客户端本地过滤。需要"手动点查询才查"就用顶部插槽的「查询」按钮调 `ServerPanel.Query()`。
6. L1 关键字与 L2 `Conditions` 是 **AND** 合并下发；`Conditions` 只在 `Server` 模式生效，`Client` 模式忽略 L2（本地模式没有求值器）。`Conditions` 是**引用替换**触发重查，就地改集合不触发。
7. **`AutoGenerateColumns` 默认 `false`** —— 既不写它也不给 `Columns`，面板就是一个空表格。快路径是 `AutoGenerateColumns="True"`（自动生成只读文本列，自动排除 `IsSelected`、集合与索引器）。
8. `AvSelectTable.Columns` 是 `ObservableCollection<BaseColumn>`。要显式列就照 Gallery 在 **code-behind 里 new `Column` 后赋值**（Gallery 的视图注释明确说面板属性不走 XAML 集合字面量）：

```csharp
ServerPanel.Columns = new ObservableCollection<BaseColumn>
{
    new Column { Header = "编码", Binding = "Code", Width = new GridLength(110, GridUnitType.Pixel) },
    new Column { Header = "名称", Binding = "Name" },                       // Width 默认 1*
    new Column { Header = "库存", Binding = "Stock", HorizontalAlignment = HorizontalAlignment.Right },
};
```

   注意多选时 DataGrid 的托管策略会**在原位给该面板的列集合插入 `SelectionColumn`** —— 每个面板用**独立**的列集合实例，共用会被互相污染。
9. 面板有显式尺寸约束（默认限宽 560、MaxHeight 300）。要放宽必须两边同设：面板 `MaxWidth="720"` **且**外壳 `DropDownWidth="720"`（`DropDownWidth` 默认 `NaN` = 跟随控件自身宽度）。`EmptyText` 默认 `"无匹配数据"`，空数据/过滤无结果共用它。
10. 客户端过滤：`FilterColumns` 为 `null`/空 → 所有非 Selection 列参与跨列 `Contains`；给白名单则只在白名单列里搜。要彻底关掉搜索框通道用外壳 `IsFilterEnabled="False"`（默认 `true`）。
11. 多选勾选框"点不动 / 勾任意行都连带切换首行"这类问题已于 **2026-09-19 在 DataGrid 内修复**（命中解析只认单元格 Border；命中勾选框时不再重复切换）——遇到就升级包版本，别在业务层绕。

**来源**：api/Av.SelectTable.md、api/Av.Select.md、api/Av.Columns.md、Gallery/Views/SelectTableDemo/（View + ViewModel + code-behind 三份都看了）

---

## 5. 应用主壳

**适用**：一套"顶栏 + 侧导航 + 内容区"的应用骨架，导航项来自代码（不是硬编码页面）。

**用到的组件**：`AvTopMenu`、`AvNavMenu`、`AvTabs`（可选多页签）、`AvSwitch`、`AvButton`、`ContentControl`（Avalonia 原生）

**XAML**（可直接照抄）：

```xml
<!-- AppShellView.axaml -->
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:YourApp.Views.Shell"
             xmlns:views="clr-namespace:YourApp.Views.Orders"
             x:DataType="vm:AppShellViewModel">
  <Grid RowDefinitions="Auto,*">

    <!-- ① 顶栏 -->
    <Border Grid.Row="0" Padding="12,8"
            BorderThickness="0,0,0,1"
            BorderBrush="{DynamicResource Av.Brush.Neutral.200}">
      <Grid ColumnDefinitions="Auto,*,Auto">
        <TextBlock Grid.Column="0" Text="我的应用" FontSize="16" FontWeight="Bold"
                   VerticalAlignment="Center" Margin="0,0,24,0"/>

        <av:AvTopMenu Grid.Column="1"
                      HorizontalAlignment="Left"
                      ItemsSource="{Binding TopMenus}"
                      SelectedKey="{Binding TopSelectedKey, Mode=TwoWay}"
                      Trigger="Hover"/>

        <StackPanel Grid.Column="2" Orientation="Horizontal" Spacing="12" VerticalAlignment="Center">
          <av:AvButton Content="换主色" Variant="Text" Size="SM"
                       Command="{Binding CyclePrimaryColorCommand}"/>
          <TextBlock Text="深色" FontSize="13" VerticalAlignment="Center"/>
          <av:AvSwitch IsChecked="{Binding IsDark, Mode=TwoWay}"/>
        </StackPanel>
      </Grid>
    </Border>

    <!-- ② 侧导航 + 内容区 -->
    <!-- 侧栏列宽随折叠态联动（Auto 列 + Border.Width 绑定），折叠后内容区自动撑满；
         AvNavMenu 模板内置纵向 ScrollViewer，不要再外套 ScrollViewer（会裁切 + 双滚动条） -->
    <Grid Grid.Row="1" ColumnDefinitions="Auto,*">
      <Border Grid.Column="0"
              Width="{Binding SidebarWidth}"
              Padding="8,10"
              BorderThickness="0,0,1,0"
              BorderBrush="{DynamicResource Av.Brush.Neutral.200}">
        <av:AvNavMenu ItemsSource="{Binding Menus}"
                      SelectedKey="{Binding SelectedKey, Mode=TwoWay}"
                      OpenKeys="{Binding OpenKeys}"
                      IsCollapsed="{Binding IsNavCollapsed, Mode=TwoWay}"
                      Mode="Inline"/>
      </Border>

      <!-- ③ 内容区：按当前页面 VM 切视图 -->
      <ContentControl Grid.Column="1" Content="{Binding CurrentPage}" Margin="16,14">
        <ContentControl.DataTemplates>
          <DataTemplate DataType="vm:OrderListViewModel">
            <views:OrderListView/>
          </DataTemplate>
          <DataTemplate DataType="vm:CustomerListViewModel">
            <views:CustomerListView/>
          </DataTemplate>
        </ContentControl.DataTemplates>
      </ContentControl>
    </Grid>
  </Grid>
</UserControl>
```

可选：内容区改成多页签（`AvTabs`）。固定几个页签就用声明式，内容与视图一一对应：

```xml
<av:AvTabs SelectedIndex="{Binding ActivePageIndex, Mode=TwoWay}"
           Closable="True"
           IsScrollable="True"
           LazyLoad="True">
  <av:AvTabItem Header="订单" IsClosable="False">
    <views:OrderListView/>
  </av:AvTabItem>
  <av:AvTabItem Header="客户">
    <views:CustomerListView/>
  </av:AvTabItem>
</av:AvTabs>
```

页签数量动态（登录后才知道有几个页签）时用 `ItemsSource` + `HeaderPath` 提供页签头，页签内容由 `AvTabs.ItemTemplate` 呈现（`AvTabItem.ContentTemplate ?? ItemTemplate`，源码如此；api 文档的属性表里没列 `ItemTemplate`，它是 `ItemsControl` 继承来的）：

```xml
<av:AvTabs ItemsSource="{Binding OpenPages}"
           HeaderPath="Title"
           SelectedIndex="{Binding ActivePageIndex, Mode=TwoWay}"
           Closable="True"
           LazyLoad="True"
           TabClosed="OnTabClosed"
           AddRequested="OnAddRequested">
  <av:AvTabs.ItemTemplate>
    <DataTemplate DataType="vm:PageViewModelBase">
      <ContentControl Content="{Binding Content}">
        <ContentControl.DataTemplates>
          <DataTemplate DataType="vm:OrderListViewModel"><views:OrderListView/></DataTemplate>
        </ContentControl.DataTemplates>
      </ContentControl>
    </DataTemplate>
  </av:AvTabs.ItemTemplate>
</av:AvTabs>
```

**VM 侧**：

```csharp
public partial class AppShellViewModel : ObservableObject
{
    /// <summary>导航数据：AvNavMenu / AvTopMenu 复用同一个模型接口（含 Key/Title/Icon/Children/Command/Tag）。</summary>
    public IReadOnlyList<IHierarchicalMenuItem> Menus { get; }
    public IReadOnlyList<IHierarchicalMenuItem> TopMenus { get; }

    /// <summary>初始展开的父级 Key 集合（Key 必须全树唯一）。</summary>
    public IReadOnlySet<string> OpenKeys { get; }

    [ObservableProperty] private string? _selectedKey;      // 与 AvNavMenu.SelectedKey 双向
    [ObservableProperty] private string? _topSelectedKey;   // 与 AvTopMenu.SelectedKey 双向
    [ObservableProperty] private object? _currentPage;      // 内容区数据源
    [ObservableProperty] private bool _isNavCollapsed;

    /// <summary>折叠时列宽收窄，内容区自动撑满（64 = AvNavMenu.CollapsedWidth 默认值）。</summary>
    public double SidebarWidth => (IsNavCollapsed ? 64 : 240) + 16;
    partial void OnIsNavCollapsedChanged(bool value) => OnPropertyChanged(nameof(SidebarWidth));

    /// <summary>选中项 → 切页面；页面 → 反查选中项（Demo 内互相跳转时用）。</summary>
    partial void OnSelectedKeyChanged(string? value)
    {
        if (string.IsNullOrEmpty(value)) return;
        CurrentPage = _pages.GetOrCreate(value);      // 叶子 Key 就是路由/页面标识
    }

    public AppShellViewModel()
    {
        Menus = BuildMenus();     // 见下
        TopMenus = Menus;         // 顶栏与侧栏可以共用同一棵树（也可以各建一棵）
        OpenKeys = new HashSet<string> { "biz", "sys" };
    }

    /// <summary>树形导航：父项带 Children，叶子 Key = 页面标识。</summary>
    private static IReadOnlyList<IHierarchicalMenuItem> BuildMenus()
    {
        var orders = new NavMenuItem("orders", "订单管理");
        var customers = new NavMenuItem("customers", "客户管理");

        return new List<IHierarchicalMenuItem>
        {
            new NavMenuItem("biz", "业务", new List<IHierarchicalMenuItem> { orders, customers })
                { Icon = "◉" },        // string = 字体图标字形；也可给 Geometry / IImage
            new NavMenuItem("sys", "系统", new List<IHierarchicalMenuItem>
                { new NavMenuItem("settings", "参数设置") })
                { Icon = "⚙" },
        };
    }
}
```

**要点/坑**：

1. 导航项数据形状是 `IHierarchicalMenuItem`：`Key`（**菜单内唯一，重复 Key 会被当作环丢弃**）、`Title`、`Icon`（`Geometry` → Path、`string` → 字体图标字形、`IImage` → Image，其他类型不渲染）、`Children`、`IsDisabled`、`IsVisible`、`Command`/`CommandParameter`、`Tag`（路由字符串随便放）。默认实现 `NavMenuItem(string key, string title)` / `(key, title, children)`。
2. `AvNavMenu.SelectedKey` 与 `IsCollapsed` 的默认绑定模式就是 **TwoWay**；`Mode` 默认 `Inline`（点击父项内联展开，父项有子级时**只切换展开、不执行命令**），`Vertical` 是悬停弹出子菜单。`AutoExpandParent` 默认 `true`（选中时自动展开祖先链）。
3. 折叠开关由 `ShowCollapseToggle`（默认 `true`）提供，`CollapsedWidth` 默认 `64`，`IndentWidth` 默认 `20`；折叠态下标题整体隐藏，只剩图标条。
4. `AvTopMenu.Trigger` 默认 `Hover`（悬停展开、移出延迟关闭），改 `Click` 是点击展开 + Light Dismiss。`AvTopMenu` 的 `SelectedKey` 也是 TwoWay。
5. 想自定义菜单项外观：`AvNavMenu` 有 `ItemTemplate` / `IconTemplate`（api 文档列出）；`AvTopMenu` 的属性表里**没有** `ItemTemplate`，别照抄 NavMenu 的属性 —— 用哪些先回 api/Av.TopMenu.md 核对。
6. 内容区两种接法：`ContentControl` + `DataTemplate DataType=`（上面这种，零服务、编译期可查）或 `ContentControl.ContentTemplate` 挂一个实现 `IDataTemplate` 的 `ViewLocator`（Gallery 的写法，适合"VM 类型 → View 类型"约定式映射）。
7. 导航双向同步：`SelectedKey` 只能单向驱动页面；示例页内部自己跳转（返回/详情）时，要在"当前页面发生变化"的回调里反查属于哪个 Key 再写回 `SelectedKey`，否则侧栏高亮会跟内容不一致。
8. `AvTabs` 默认**不懒加载**（`LazyLoad` 默认 `false`，所有页内容都会实例化），多页签场景建议显式打开；`Closable` 默认 `false`，`TabClosed` 可 `e.Cancel = true` 保留页签；`AddRequested` 只发事件，组件不会自己加页签。

**来源**：api/Av.NavMenu.md、api/Av.TopMenu.md、api/Av.Tabs.md、api/Av.Switch.md、Av.NavMenu/Controls/AvNavMenu.cs（默认值）、Av.TopMenu/Controls/AvTopMenu.cs（默认值）、Av.Tabs/Controls/AvTabs.cs（默认值）、Gallery/Views/Shared/AppShellView.axaml + AppShellViewModel.cs、Gallery/Views/Main/MainWindow.axaml

---

## 6. 反馈三件套

**适用**：任何写操作后的"成功/失败/后台结果/危险确认"。

**用到的组件**：`ToastService`、`NotificationService`、`AvDialog`/`AvMessageBox`（`DialogService`）

**XAML**：不需要写任何宿主 —— `AvToastHost` / 通知容器 / 遮罩层都由服务在 `Initialize(TopLevel)` 时自动注入到窗口（`AvToastHost` 也支持手动放进 XAML，但服务模式不用管）。页面里唯一要留的是"就地失败提示"容器：

```xml
<!-- 表单区顶部：提交失败就地显示，比 Toast 更持久 -->
<av:AvAlert Type="Error"
            Title="提交失败"
            Description="{Binding ErrorMessage}"
            Closable="True"
            IsVisible="{Binding HasError}"/>
```

**VM 侧**（三类反馈的典型调用点）：

```csharp
// ① 轻提示 Toast：页面内的即时反馈，默认 3000ms 自动关闭、默认 Top、默认可关闭
[RelayCommand]
private async Task Save()
{
    try
    {
        await _service.SaveAsync(Model);
        ToastService.Success("保存成功");
    }
    catch (Exception ex)
    {
        ToastService.Error($"保存失败：{ex.Message}", duration: 5000);
    }
}

// Toast 需要"还能改主意"时用返回的 ToastRef
private async Task SaveWithUndoAsync()
{
    var toast = ToastService.Show(new ToastOptions
    {
        Message = "已提交，正在同步…",
        Type = ToastType.Info,
        Duration = 0,          // 0 = 不自动关闭
        ShowProgress = true,
        Closable = true,
    });
    await Task.Delay(800);
    toast.Close(ToastCloseReason.Manual);
    // 也可以 await toast.OnClose 拿到关闭原因（超时 / 手动 / 超出 MaxCount / Clear）
}

// ② 后台结果 Notification：标题 + 正文 + 方位，可从后台线程调用（内部切 UI 线程）
private async Task SyncInBackgroundAsync()
{
    try
    {
        await _sync.RunAsync();
        NotificationService.Success("同步完成", "本次共更新 128 条记录");
    }
    catch (Exception ex)
    {
        NotificationService.Show(new NotificationOptions
        {
            Title = "同步失败",
            Message = ex.Message,
            Type = NotificationType.Error,
            Placement = NotificationPlacement.BottomRight,
            Duration = 0,      // ≤ 0 = 不自动关闭，等用户点关闭
        });
    }
}

// ③ 危险操作确认：ConfirmAsync 内部是 AvMessageBox（Yes/No），返回 bool
[RelayCommand]
private async Task DeleteAsync(OrderRow? row)
{
    if (row is null) return;
    var ok = await DialogService.ConfirmAsync(
        $"删除订单 {row.OrderNo} 后不可恢复，确定继续？", "删除确认");
    if (!ok) return;

    await _service.DeleteAsync(row.Id);       // 危险样式按钮用 Variant="Danger"
    ToastService.Success("已删除");
}
```

**要点/坑**：

1. 四个服务都是静态门面，**必须在窗口就绪后 `Initialize(TopLevel)` 一次**（Gallery 放在 `MainWindow.Opened`）。`NotificationService` 未初始化就 `Show` 会抛 `InvalidOperationException`；它的容器挂在 `OverlayLayer` 上，窗口尚未就绪时会延迟到 `TopLevel.Opened` 再建。
2. `ToastService` 全局默认：`DefaultDuration = 3000`、`DefaultPosition = Top`、`MaxCount = 5`（超出被挤出，原因 `ToastCloseReason.Overflow`）、`DefaultShowIcon = true`、`DefaultShowProgress = false`。`Duration = 0` 表示不自动关闭。鼠标悬停会暂停倒计时。
3. 危险操作要"红按钮"用 `AvButton Variant="Danger"`；确认文案要说清后果 —— `ConfirmAsync` 只有是/否两个按钮，别让用户猜。
4. `NotificationOptions` 的 `Content` / `Closable` / `OnClose` / `OnClick` **当前未接入 Show 链路**（设了没效果，`AvNotification` 也没有对应属性）；需要自定义内容或点击行为就直接 `new AvNotification` 自行放置并处理（记得自己在 `Closed` 里移除，`Close()` 不会把自身移出父容器）。
5. `AvNotification.Duration` 只作记录/绑定用途，**实际关闭排定由 `NotificationService` 负责**。
6. 成功/失败用哪个：页面内即时、一次性 → Toast；后台任务、需要留痕/可读长文本 → Notification；表单字段级错误 → `FormItem` 自身错误 + `AvAlert` 汇总。

**来源**：api/Av.Toast.md、api/Av.Notification.md、api/Av.Dialog.md、api/Av.Alert.md、Gallery/Views/ToastDemo/、Gallery/Views/NotificationDemo/、Gallery/Views/Main/MainWindow.axaml.cs

---

## 7. 加载与占位（三态切换）

**适用**：任何"要等数据"的区块 —— 加载中 / 有数据 / 无数据。

**用到的组件**：`AvLoading`（含附加属性）、`AvSkeleton`、`AvEmpty`、`AvAlert`（错误态）

**XAML**（可直接照抄）：

```xml
<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:av="https://av.design/ui"
             xmlns:vm="clr-namespace:YourApp.Views.Orders"
             x:DataType="vm:OrderListViewModel">

  <Grid>
    <!-- ===== 状态 1：加载中（骨架屏）===== -->
    <StackPanel IsVisible="{Binding IsLoading}" Spacing="12">
      <av:AvSkeleton Rows="3"/>
      <av:AvSkeleton Rows="3"/>
      <StackPanel Orientation="Horizontal" Spacing="12">
        <av:AvSkeleton IsCircle="True" Width="40" Height="40"/>
        <av:AvSkeleton Width="180" Height="14" VerticalAlignment="Center"/>
      </StackPanel>
    </StackPanel>

    <!-- ===== 状态 2：有数据（真实内容）===== -->
    <ItemsControl IsVisible="{Binding HasData}" ItemsSource="{Binding Rows}">
      <ItemsControl.ItemTemplate>
        <DataTemplate x:DataType="vm:OrderRow">
          <TextBlock Text="{Binding OrderNo}"/>
        </DataTemplate>
      </ItemsControl.ItemTemplate>
    </ItemsControl>

    <!-- ===== 状态 3：无数据（空态；可带一个引导操作）===== -->
    <av:AvEmpty Description="暂无订单数据" IsVisible="{Binding IsEmpty}">
      <av:AvEmpty.Icon>
        <TextBlock Text="📭" FontSize="48" HorizontalAlignment="Center"/>
      </av:AvEmpty.Icon>
      <av:AvButton Content="新建第一个订单" Variant="Primary" Command="{Binding CreateCommand}"/>
    </av:AvEmpty>
  </Grid>
</UserControl>
```

更常见的做法是让遮罩直接盖在真实内容上（保留旧数据 + 转圈，避免闪烁）：

```xml
<Grid av:AvLoading.IsLoading="{Binding IsRefreshing}" av:AvLoading.Tip="正在刷新…">
  <av:DataGrid ItemsSource="{Binding Rows}" Editable="False"/>
</Grid>

<!-- 独立转圈（行内加载、按钮旁） -->
<StackPanel Orientation="Horizontal" Spacing="10">
  <av:AvLoading Size="16" StrokeWidth="2" VerticalAlignment="Center"/>
  <TextBlock Text="正在加载数据…" VerticalAlignment="Center"/>
</StackPanel>
```

**VM 侧**：

```csharp
[ObservableProperty] private bool _isLoading;       // 首次加载（走骨架屏）
[ObservableProperty] private bool _isRefreshing;    // 局部刷新（走遮罩）
public bool HasData => !IsLoading && Rows.Count > 0;
public bool IsEmpty => !IsLoading && Rows.Count == 0;

partial void OnIsLoadingChanged(bool value)
{
    OnPropertyChanged(nameof(HasData));   // 三个可见性标志必须一起刷新，否则会出现"骨架屏和空态同屏"
    OnPropertyChanged(nameof(IsEmpty));
}

// Rows 自身变化（清空/追加）也要刷新上面两个标志：Rows 用 ObservableCollection 时订阅它的
// CollectionChanged，在回调里 OnPropertyChanged(nameof(HasData)) / nameof(IsEmpty)。

// LoadAsync 里数据回来后
Rows.Clear();
foreach (var r in page.Items) Rows.Add(r);
IsLoading = false;                      // 由 false 触发上面两个通知
```

**要点/坑**：

1. 三态用**互斥的 `IsVisible` 开关**实现，不要用 `Opacity`/`ZIndex` 叠 —— `AvSkeleton`、`AvEmpty` 都是实占位，同屏会出现"骨架屏里飘着空态文案"。
2. `AvSkeleton` 是 `TemplatedControl`（**不是 `ContentControl`**），**不能包内容**。文档示例写的"与真实内容互换"指的是用 `IsVisible` 切换，不是把内容塞进骨架里。
3. `AvSkeleton` 的属性：`Rows`（默认 1）、`IsCircle`（默认 `false`，头像位设 `true`）、`IsAnimated`（默认 `true`）、`IsLoading`（默认 `true`，绑业务标志）。伪类 `:loading` / `:circle` / `:animated`。
4. `AvLoading` 作为**独立控件**用时：`Size`（默认 32，决定 `:size-sm|md|lg` 档：≤24 / ≤32 / >32）、`StrokeWidth`（默认 3）、`StrokeBrush`（`null` = 主题默认色）、`IsSpinning`（默认 `true`；置 `false` 停止动画并保留当前角度）。伪类 `:size-*` / `:active`。
5. `AvLoading.IsLoading` 是**附加属性**（写在目标控件上），遮罩经 `AdornerLayer` 挂载，不改目标模板、不参与布局。目标未挂入可视树或缺 `AdornerLayer` 时会挂起，等挂树后自动补挂；目标离开可视树自动卸载。`AvLoading.Tip` 是遮罩上的提示文案（空 = 只显示转圈）。
6. 局部刷新优先用"遮罩盖旧内容"而不是"清空 + 骨架屏"：清空会让滚动位置与列宽跳变。骨架屏留给首次加载（`IsLoading`）。
7. 错误是第 4 态：`AvAlert Type="Error"` 就地显示，`Closable="True"` 让用户能关掉；`AvAlert` 默认不可关闭。
8. 单列表"没有更多"不要在空态里混：`AvEmpty` 只用于"真的没有数据"（含过滤后为空），滚到底的"没有更多"用一行文字。

**来源**：api/Av.Loading.md、api/Av.Skeleton.md、api/Av.Empty.md、api/Av.Alert.md、Gallery/Views/LoadingDemo/（含 View 与 code-behind 的附加属性用法）、Gallery/Views/EmptyDemo/、Gallery/Views/SkeletonDemo/

---

## 8. 主题接入（最短路径）

**适用**：应用要有明暗切换按钮，以及"把主色换成自家品牌色"。

**用到的组件**：`AvDesignHost`（Av.Design）、`AvSwitch`/`AvButton`（切换按钮）、`ThemeBuilder` + `ThemeManager`（Av.Theme.Runtime）

**XAML**（切换按钮）：

```xml
<StackPanel Orientation="Horizontal" Spacing="12">
  <TextBlock Text="深色模式" FontSize="13" VerticalAlignment="Center"/>
  <av:AvSwitch IsChecked="{Binding IsDark, Mode=TwoWay}"/>

  <av:AvButton Content="换主色" Variant="Text" Size="SM"
               Command="{Binding CyclePrimaryColorCommand}"/>
</StackPanel>
```

**VM / 服务侧**（放一个薄壳服务，别让 VM 直接静态调库）：

```csharp
using Av.Design;
using Av.Theme.Runtime;
using Avalonia;
using Avalonia.Styling;

public static class AppTheme
{
    /// <summary>明暗切换：库的公开入口（重建主题字典 + 设置请求变体 + 重同步动画）。</summary>
    public static void SetDark(bool isDark) => AvDesignHost.SetThemeVariant(isDark);

    /// <summary>换主色（最短路径）：以包内置主题为基底重建整棵主题。</summary>
    public static void SetPrimary(string hex, bool isDark)
    {
        var result = ThemeBuilder.Build(new ThemeBuilder.Options
        {
            Name = "AppTheme",
            IsDark = isDark,
            PrimaryBase = ThemeBuilder.FromHex(hex),   // #RRGGBB → OklchColor
            KeysTomlPath = AvDesignHost.ThemeKeysPath, // 包内置 keys.toml 的物化路径（含 #include 已可解析）
        });

        ThemeManager.Instance.Apply(result.Theme);
        Application.Current!.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }
}

// VM
[ObservableProperty] private bool _isDark;
partial void OnIsDarkChanged(bool value) => AppTheme.SetDark(value);

private int _primaryIndex = -1;
private static readonly string[] _palette = { "#3B82F6", "#10B981", "#8B5CF6", "#F59E0B" };

[RelayCommand]
private void CyclePrimaryColor()
{
    _primaryIndex = (_primaryIndex + 1) % _palette.Length;
    AppTheme.SetPrimary(_palette[_primaryIndex], IsDark);
}
```

启动引导（`App.axaml.cs`，只写一次）：

```csharp
public override void OnFrameworkInitializationCompleted()
{
    AvDesignHost.Configure();       // 必须在 base(...) 之前
    // ... MainWindow / MainView
    base.OnFrameworkInitializationCompleted();
}
```

页面里取主题色一律走 `DynamicResource` 令牌，不要写死颜色：

```xml
<Border Background="{DynamicResource Av.Brush.Surface.Container}"
        BorderBrush="{DynamicResource Av.Brush.Neutral.200}"
        BorderThickness="1" CornerRadius="6"/>
<av:AvLoading Size="40" StrokeBrush="{DynamicResource Av.Brush.Primary.500}"/>
```

**要点/坑**：

1. 明暗切换只需 `AvDesignHost.SetThemeVariant(bool isDark)` —— 不用重建 keys、不用碰 `Application.RequestedThemeVariant`（库内部会设）。初始变体跟随 `App.axaml` 的 `RequestedThemeVariant`。
2. **一旦自定义过主色，之后的明暗切换也要自己重建**（`ThemeBuilder.Build(...IsDark) + ThemeManager.Instance.Apply`）；库的 `SetThemeVariant` 只认内置默认主色。所以把"当前主色"记在主题服务里，明暗变化统一走 `SetPrimary(currentHex, isDark)` 分支。
3. 换主色的基底是 `AvDesignHost.ThemeKeysPath`（包内置主题的 `keys.toml` 物化路径）；**不要**去改这个文件（那是包的缓存目录，换版本会被重建丢弃），要改就复制一份到自己的可写目录再传 `KeysTomlPath`。
4. `ThemeBuilder.Options` 里除 `PrimaryBase` 还有 `SecondaryBase` / `NeutralBase` / `InfoBase` / `SuccessBase` / `WarningBase` / `ErrorBase`（不给就按默认 Hue 派生）；`KeysToml`（原文）与 `KeysTomlPath`（文件，优先）二选一。
5. `ThemeManager.Instance.Apply(result.Theme)` 之后再设 `Application.Current.RequestedThemeVariant`（顺序反了会让 `DynamicResource` 在一个已切变体、字典还是旧的窗口里重解析）。
6. 颜色/间距不要写死（`Background="White"`、`Foreground="#333"`）—— 暗色主题下会直接不可读；用 `Av.Brush.*` / `Av.Double.*` 令牌，或在应用风格里自己定义令牌再引用。更细的主题定制见 `10-theme.md`。

**来源**：api/Av.Design.md、api/Av.Theme.md（`ThemeBuilder` / `ThemeBuilder.Options` / `ThemeManager` / `OklchColor`）、Av.Design/documentation/index.md、Gallery/App.axaml.cs、Gallery/Services/ThemeService.cs（明暗与主色的重建分支）、Gallery/Views/Shared/AppShellView.axaml（开关与色板写法）

---

## 九、来源汇总

- api 文档（成员名唯一权威）：Av.Form.md、Av.FormItem.md、Av.Columns.md、Av.DataGrid.md、Av.Select.md、Av.SelectTable.md、Av.Dialog.md、Av.Drawer.md、Av.Toast.md、Av.Notification.md、Av.Loading.md、Av.Pagination.md、Av.Tabs.md、Av.NavMenu.md、Av.TopMenu.md、Av.Alert.md、Av.Empty.md、Av.Skeleton.md、Av.Button.md、Av.TextBox.md、Av.DatePicker.md、Av.Design.md、Av.Theme.md
- Gallery 页面（真实组合方式，xmlns 与颜色已按规范改写）：Views/Shared/AppShellView.axaml、Views/Shared/AppShellViewModel.cs、Views/Main/MainWindow.axaml(.cs)、Views/NewFormDemo/、Views/DataGridDemo/、Views/PaginationDemo/、Views/SelectTableDemo/（View/VM/code-behind）、Views/DialogDemo/、Views/DrawerDemo/、Views/LoadingDemo/、Views/EmptyDemo/、Views/AlertDemo/、Views/TabsDemo/、Views/ToastDemo/、Views/SkeletonDemo/
- 组件源码（仅用于核实文档未给的默认值/参数形状，未写入内部实现细节）：Av.FormItem/Controls/FormItem.cs、Av.DataGrid/DataGrid.cs 与 DataGrid.Properties.cs、Av.Pagination/Controls/AvPagination.cs、Av.Form/Controls/Form.cs、Av.NavMenu/Controls/AvNavMenu.cs、Av.TopMenu/Controls/AvTopMenu.cs、Av.Tabs/Controls/AvTabs.cs、Av.Dialog/Controls/AvDialog.cs 与 DialogOverlay.cs、Av.Dialog/Services/DialogService.cs、Av.Drawer/Services/DrawerService.cs

### 本分册中"文档没写、由源码/示例证实"的点（引用时按此口径）

- `DataGrid.RowClickCommand` 参数 = 匿名对象 `{ RowData, Column }`；`AllItemCheckStatusChangedCommand` 参数 = `bool`；`ItemCheckStatusChangedCommand` 参数 = 行数据对象。
- `DialogButton.Command` 先执行、随后无条件关闭对话框；右上角 X 的结果是 `DialogResult.Close`（遮罩/ESC 用 `CancelButton ?? Cancel`）。
- `DrawerService.ShowAsync` 返回的 `Task` 不含关闭原因，`DrawerRef` 不外泄。
- `Form` 默认值：`Columns = 1`、`LabelWidth = Auto`、`LayoutMode = Horizontal`、`ValidationTiming = OnInput`、`LabelHorizontalAlignment = Left`、`ContentHorizontalAlignment = Stretch`。
- `FormItem` 必填判定：无 `[Required]` 时按属性可空性；字符串空串也算"空"。`FormItem.IsRequired` **不参与 `Validate()`**（只影响 `ActualIsRequired` 的星号显示）。
- `AvPagination` 默认值：`PageSize = 10`、`PageIndex = 1`（TwoWay）、`PageSizeOptions = {10,20,50,100}`、`ShowTotal = true`、`ShowSizeChanger = true`、`ShowQuickJumper = false`、`Size = MD`。
- `AvNavMenu` 默认值：`Mode = Inline`、`ThemeMode = Auto`、`CollapsedWidth = 64`、`IndentWidth = 20`、`AutoExpandParent = true`、`ShowCollapseToggle = true`。`AvTopMenu.Trigger` 默认 `Hover`。
- `AvTabs` 默认值：`SelectedIndex = -1`（TwoWay）、`Position = Top`、`Variant = Line`、`Size = MD`、`Closable/AddButton/LazyLoad/IsScrollable` 默认 `false`。
- `AvSelectTable.Columns` 在 Gallery 里是 code-behind 赋值（未用 XAML 集合字面量）；多选时 DataGrid 会往该集合原位插入 `SelectionColumn`，故各面板需独立列集合实例。`AutoGenerateColumns` 默认 `false`、`SelectedRowVisual` 默认 `true`、`FilterMode` 默认 `Client`、`CaseSensitive` 默认 `false`、`DebounceMilliseconds` 默认 `250`、`EmptyText` 默认 `"无匹配数据"`；面板尺寸约束（Min 240 / Max 560 / MinH 96 / MaxH 300）出自 Gallery 区 7 的说明文字（对应 `Av.Double.SelectTable.Panel.*` 令牌），**未在 api 文档中列出**。
- `Avalonia.Controls.Control.DataTemplates`（`<ContentControl.DataTemplates>`）已对本机 `Avalonia.Controls 12.0.5` 的 XML 文档核实存在（`P:Avalonia.Controls.Control.DataTemplates`）。
