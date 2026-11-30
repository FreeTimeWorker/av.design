using Av.Columns;
using Av.SelectTable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AvGallery.Views.SelectTableDemo;

/// <summary>
/// SelectTable Demo 视图（契约 Av.SelectTable.md §17，G1.4，7 区）。
/// 职责：装配显式列 / 白名单（面板属性无法用 XAML 集合字面量直写）+ 外壳事件驱动的摘要刷新 + FormItem 校验触发。
/// </summary>
public partial class SelectTableDemoView : UserControl
{
    public SelectTableDemoView()
    {
        InitializeComponent();
        WireColumnsAndSummaries();
    }

    private void WireColumnsAndSummaries()
    {
        var vm = DataContext as SelectTableDemoViewModel;
        if (vm == null) return;

        // 区 2/3/6：多列展示列（各面板独立实例——DataGrid 多选策略会在所属面板集合上原位托管插入
        // SelectionColumn，共用实例会互相污染）；多选勾选列由此策略自动插入
        MultiPanel.Columns = MakeColumns(
            ("编码", "Code", 110d),
            ("名称", "Name", null),
            ("分类", "Category", 120d));
        FilterAllPanel.Columns = MakeColumns(
            ("编码", "Code", 110d),
            ("名称", "Name", null),
            ("分类", "Category", 120d));
        FilterNamePanel.Columns = MakeColumns(
            ("编码", "Code", 110d),
            ("名称", "Name", null),
            ("分类", "Category", 120d));
        // 区 3：右面板演示 FilterColumns 白名单（仅名称列参与本地跨列过滤）
        FilterNamePanel.FilterColumns = new ObservableCollection<string> { "Name" };

        // 区 4：大表列（编码固定宽 + 名称弹性 + 库存右对齐）
        BigPanel.Columns = MakeColumns(
            ("编码", "Code", 140d),
            ("名称", "Name", null),
            ("分类", "Category", 130d),
            ("单位", "Unit", 70d),
            ("库存", "Stock", 90d));

        // 区 5：服务端面板列（含库存——L2 区间筛选结果可见）
        ServerPanel.Columns = MakeColumns(
            ("编码", "Code", 110d),
            ("名称", "Name", null),
            ("分类", "Category", 130d),
            ("库存", "Stock", 80d));

        // 区 6：FormItem 内面板 —— Form 的 DataContext 是校验模型（非 VM），数据源由 code-behind 直注
        FormPanel.Columns = MakeColumns(
            ("编码", "Code", 110d),
            ("名称", "Name", null),
            ("分类", "Category", 120d));
        FormPanel.ItemsSource = vm.Materials;

        // 区 2：外壳多选变化（勾选列/清除/取消勾选）→ 摘要刷新；集合变化兜底 SelectionChanged 之外的路径
        if (MultiShell?.SelectedItems is { } multiItems)
        {
            multiItems.CollectionChanged += (_, _) => vm.ApplyMultiState(MultiShell!);
        }
        vm.ApplyMultiState(MultiShell!);
    }

    // ---------- 外壳选中事件 → VM 摘要 ----------

    private void OnMultiSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is SelectTableDemoViewModel vm && sender is Av.Select.Select shell)
            vm.ApplyMultiState(shell);
    }

    private void OnServerSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is SelectTableDemoViewModel vm && sender is Av.Select.Select shell)
            vm.ApplyServerState(shell);
    }

    // ---------- 区 5：L2 条件筛选表单（自建内容 + FilterFormContent + Conditions 下发） ----------

    private void OnServerFilterApply(object? sender, RoutedEventArgs e)
    {
        var conditions = new List<AvSelectTableCondition>();
        if ((FilterCategoryBox.SelectedItem as ComboBoxItem)?.Content is string category)
        {
            conditions.Add(new AvSelectTableCondition
            {
                Member = "Category",
                Operator = AvSelectTableFilterOperator.Equals,
                Value = category,
            });
        }
        double? lo = FilterStockMin.Value is decimal d1 ? (double)d1 : null;
        double? hi = FilterStockMax.Value is decimal d2 ? (double)d2 : null;
        if (lo.HasValue || hi.HasValue)
        {
            conditions.Add(new AvSelectTableCondition
            {
                Member = "Stock",
                Operator = AvSelectTableFilterOperator.Between,
                Value = new AvSelectTableRangeValue(lo, hi),
            });
        }
        ServerPanel.Conditions = conditions.Count == 0 ? null : conditions;
    }

    private void OnServerFilterReset(object? sender, RoutedEventArgs e)
    {
        FilterCategoryBox.SelectedItem = null;
        FilterStockMin.Value = null;
        FilterStockMax.Value = null;
        ServerPanel.Conditions = null;
    }

    // ---------- 区 6：FormItem 必选校验触发 ----------

    private async void OnSubmitTableFormClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SelectTableDemoViewModel vm) return;
        var (ok, msg) = await TableFormItem.TriggerValidationAsync();
        FormResultText.Text = ok
            ? $"校验通过 ✓（已选编码：{vm.TableFormModel.MaterialCode}）"
            : $"校验失败：{msg}";
    }

    // ---------- 工具：Av.Columns POCO 列构建 ----------

    private static ObservableCollection<BaseColumn> MakeColumns(params (string Header, string Binding, double? Width)[] defs)
    {
        var columns = new ObservableCollection<BaseColumn>();
        foreach (var (header, binding, width) in defs)
        {
            columns.Add(new Column
            {
                Header = header,
                Binding = binding,
                Width = width is double w ? new GridLength(w, GridUnitType.Pixel) : null,
                HorizontalAlignment = binding == "Stock" ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            });
        }
        return columns;
    }
}
