using Av.Select;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Controls.Templates;

namespace AvGallery.Views.SelectDemo;

public partial class SelectDemoViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<SampleDataItem> items;

    [ObservableProperty]
    private bool isMultiSelect;

    // 默认样式
    [ObservableProperty]
    private SampleDataItem? selectedItem1;

    [ObservableProperty]
    private ObservableCollection<object> selectedItems1;

    // 紧凑样式
    [ObservableProperty]
    private SampleDataItem? selectedItem2;

    [ObservableProperty]
    private ObservableCollection<object> selectedItems2;

    // 宽松样式
    [ObservableProperty]
    private SampleDataItem? selectedItem3;

    [ObservableProperty]
    private ObservableCollection<object> selectedItems3;

    // 自定义颜色样式
    [ObservableProperty]
    private SampleDataItem? selectedItem4;

    [ObservableProperty]
    private ObservableCollection<object> selectedItems4;

    // 字体样式
    [ObservableProperty]
    private SampleDataItem? selectedItem5;

    [ObservableProperty]
    private ObservableCollection<object> selectedItems5;

    // 自定义模板示例
    [ObservableProperty]
    private SampleDataItem? selectedItemTemplate1;

    [ObservableProperty]
    private ObservableCollection<object> selectedItemsTemplate1;

    [ObservableProperty]
    private SampleDataItem? selectedItemTemplate2;

    [ObservableProperty]
    private ObservableCollection<object> selectedItemsTemplate2;

    [ObservableProperty]
    private SampleDataItem? selectedItemTemplate3;

    [ObservableProperty]
    private ObservableCollection<object> selectedItemsTemplate3;

    [ObservableProperty]
    private string? defaultSelectedValue;

    // 当前选择的模板类型
    [ObservableProperty]
    private string currentTemplateType = "默认";

    // ---- 新增：覆盖缺失属性 ----

    // IsClearEnabled / ClearIconBrush 演示
    [ObservableProperty]
    private bool isClearEnabled = true;

    // DropDown 定位演示
    [ObservableProperty]
    private double dropDownHorizontalOffset;

    [ObservableProperty]
    private double dropDownVerticalOffset;

    // Tag 样式演示（多选）
    [ObservableProperty]
    private ObservableCollection<object> tagStyleSelectedItems = new();

    [ObservableProperty]
    private string tagBorderBrush = "#FFCCCCCC";

    [ObservableProperty]
    private string tagBackgroundBrush = "#FFF5F5F5";

    [ObservableProperty]
    private string tagForegroundBrush = "#FF333333";

    // SelectionChangedCommand 日志
    [ObservableProperty]
    private string selectionLog = "(无事件)";

    // SelectedValues 演示（多选）
    [ObservableProperty]
    private ObservableCollection<object> selectedValues = new();

    [ObservableProperty]
    private string selectedValuesText = "(无)";

    // ItemSeparator 演示
    [ObservableProperty]
    private double itemSeparatorThickness = 0;

    // FilterText 双向绑定演示
    [ObservableProperty]
    private string? filterText;

    public SelectDemoViewModel()
    {
        Items = SelectHelper.CreateSampleData();
        SelectedItems1 = new ObservableCollection<object>();
        SelectedItems2 = new ObservableCollection<object>();
        SelectedItems3 = new ObservableCollection<object>();
        SelectedItems4 = new ObservableCollection<object>();
        SelectedItems5 = new ObservableCollection<object>();
        SelectedItemsTemplate1 = new ObservableCollection<object>();
        SelectedItemsTemplate2 = new ObservableCollection<object>();
        SelectedItemsTemplate3 = new ObservableCollection<object>();
        IsMultiSelect = false;

        if (Items != null && Items.Count > 0)
        {
            DefaultSelectedValue = Items[0].Value;
        }
    }

    /// <summary>
    /// 选择改变命令 - MVVM 推荐方式
    /// </summary>
    [RelayCommand]
    public void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        var added = string.Join(", ", e.AddedItems.Cast<SampleDataItem>().Select(i => i.Name));
        var removed = string.Join(", ", e.RemovedItems.Cast<SampleDataItem>().Select(i => i.Name));
        SelectionLog = $"+[{added}] -[{removed}]";

        // 更新 SelectedValues 文本
        UpdateSelectedValuesText();
    }

    partial void OnSelectedValuesChanged(ObservableCollection<object> value)
    {
        UpdateSelectedValuesText();
    }

    private void UpdateSelectedValuesText()
    {
        SelectedValuesText = SelectedValues.Count > 0
            ? string.Join(", ", SelectedValues)
            : "(无)";
    }
}
