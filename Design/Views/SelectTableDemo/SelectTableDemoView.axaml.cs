using Av.Columns;
using Av.SelectTable;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Design.Views.SelectTableDemo;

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

        // 区 6：FormItem 内面板 —— Form 的 DataContext 是校验模型（非 VM），数据源由 code-behind 直注。
        // 列只给「编码/名称/分类」：单位/库存是隐藏列，用来演示提交后整行数据（含隐藏列）回写其它表单项。
        FormPanel.Columns = MakeColumns(
            ("编码", "Code", 110d),
            ("名称", "Name", null),
            ("分类", "Category", 120d));
        FormPanel.ItemsSource = vm.Materials;
        FormPanel.SelectionSubmitted += OnFormPanelSelectionSubmitted;

        // 区 6：表单场景的显示文本（比区 1/区 5 更紧凑）。Form 的 DataContext 是校验模型拿不到 VM，
        // 故与 FormPanel.Columns 同一条 code-behind 装配路径直注外壳 DisplayFormatter。
        FormShell.DisplayFormatter = vm.FormatFormMaterial;

        // 区 5：面板内回车 = 提交筛选表单（v0.8 §18#14）——复用「查询」按钮的同一条路径
        ServerPanel.FilterFormSubmitted += OnServerFilterSubmitted;

        // 区 2：外壳多选变化（勾选列/清除/取消勾选）→ 摘要刷新；集合变化兜底 SelectionChanged 之外的路径
        if (MultiShell?.SelectedItems is { } multiItems)
        {
            multiItems.CollectionChanged += (_, _) => vm.ApplyMultiState(MultiShell!);
        }
        vm.ApplyMultiState(MultiShell!);
    }

    /// <summary>区 6：提交出口（v0.8 §18#13）——参数里是整行对象，隐藏列（Unit/Stock）也在。
    /// 表单值由 FormItem 的 SelectedValue 通道写入；这里补显示值与其他表单项赋值。</summary>
    private void OnFormPanelSelectionSubmitted(object? sender, SelectTableSelectionSubmittedEventArgs e)
    {
        if (DataContext is not SelectTableDemoViewModel vm) return;
        vm.TableFormModel.MaterialDisplay = e.DisplayText;
        if (e.Row is MaterialOption row)
        {
            vm.TableFormModel.MaterialUnitStock = $"{row.Unit}（库存 {row.Stock:0}）";
        }
    }

    /// <summary>区 2：顶部插槽「确定」→ 提交选择（多选：提交并收起弹层，同时抛 SelectionSubmitted）。</summary>
    private void OnMultiCommitClick(object? sender, RoutedEventArgs e)
    {
        MultiPanel.CommitSelection();
        if (DataContext is SelectTableDemoViewModel vm) vm.ApplyMultiState(MultiShell);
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

    // ---------- 区 5：L2 条件筛选表单（自建内容 + FilterFormContent + Conditions/Query 下发） ----------

    /// <summary>已下发的条件快照（判断「查询」按钮是"条件变了"还是"条件没变、重查一次"）。</summary>
    private List<AvSelectTableCondition> _serverConditions = new();

    /// <summary>「查询」按钮（顶部插槽自建，v0.8 §18#13）：条件变化 → 赋 <c>Conditions</c>（引用替换即触发服务端
    /// 重查页 0）；条件没变 → 调 <c>Query()</c> 主动重查。两条路径都保证"点一下 = 查一次"。</summary>
    private void OnServerFilterQuery(object? sender, RoutedEventArgs e) => RunServerQuery();

    /// <summary>面板内回车（v0.8 §18#14）：与「查询」按钮<b>同一条路径</b>——两个入口语义一致，
    /// 使用方不必为回车单独写一套组装逻辑。</summary>
    private void OnServerFilterSubmitted(object? sender, EventArgs e) => RunServerQuery();

    private void RunServerQuery()
    {
        var conditions = BuildServerConditions();
        if (SameConditions(_serverConditions, conditions))
        {
            ServerPanel.Query(); // 条件未变：走主动查询入口
            return;
        }
        _serverConditions = conditions;
        ServerPanel.Conditions = conditions.Count == 0 ? null : conditions;
    }

    private void OnServerFilterReset(object? sender, RoutedEventArgs e)
    {
        FilterCategoryBox.SelectedItem = null;
        FilterStockMin.Value = null;
        FilterStockMax.Value = null;
        bool hadConditions = _serverConditions.Count > 0;
        _serverConditions = new List<AvSelectTableCondition>();
        if (hadConditions)
        {
            ServerPanel.Conditions = null; // 引用替换 → 重查恢复全量
        }
        else
        {
            ServerPanel.Query();
        }
    }

    private List<AvSelectTableCondition> BuildServerConditions()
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
        return conditions;
    }

    private static bool SameConditions(
        List<AvSelectTableCondition> left, List<AvSelectTableCondition> right)
    {
        if (left.Count != right.Count) return false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i].Member != right[i].Member) return false;
            if (left[i].Operator != right[i].Operator) return false;
            if (!Equals(left[i].Value, right[i].Value)) return false;
        }
        return true;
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
