using Avalonia.Controls;
using Avalonia.Media;
using Av.Tree;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.Tools;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace AvGallery.Views.TreeDemo;

public partial class TreeDemoViewModel : ObservableObject
{
    private readonly NavigationService _navigationService;

    #region 数据源

    public ObservableCollection<TreeDataItem> TreeData { get; }

    // 下拉选项
    public List<EnumOption<TreeSelectionMode>> SelectionModeOptions { get; } = EnumFlagExtensions.ToOptionList<TreeSelectionMode>();
    public List<EnumOption<ConstrainedSelectionType>> ConstrainedTypeOptions { get; } = EnumFlagExtensions.ToOptionList<ConstrainedSelectionType>();

    #endregion

    #region 选择模式

    [ObservableProperty]
    private TreeSelectionMode _selectionMode = TreeSelectionMode.Independent;

    [ObservableProperty]
    private ConstrainedSelectionType _constrainedSelectionType = ConstrainedSelectionType.MaxCount;

    [ObservableProperty]
    private int _maxSelectionCount = 3;

    [ObservableProperty]
    private int _selectableSpecificLevel = 1;

    [ObservableProperty]
    private bool _isMultiple = true;

    [ObservableProperty]
    private ObservableCollection<object> _selectedItems = new();

    [ObservableProperty]
    private string _selectionInfo = "未选中";

    #endregion

    #region 树形结构

    [ObservableProperty]
    private bool _expandAll = true;

    [ObservableProperty]
    private double _indentWidth = 10;

    [ObservableProperty]
    private string _treeCellBinding = "Name";

    #endregion

    #region 显示控制

    [ObservableProperty]
    private bool _renderHeader = true;

    [ObservableProperty]
    private bool _editable = true;

    [ObservableProperty]
    private bool _canUserReorderColumns;

    #endregion

    #region 行高

    [ObservableProperty]
    private GridLength _bodyRowHeight = new(36, GridUnitType.Pixel);

    [ObservableProperty]
    private GridLength _headerRowHeight = new(40, GridUnitType.Pixel);

    [ObservableProperty]
    private double _bodyRowHeightValue = 36;

    [ObservableProperty]
    private double _headerRowHeightValue = 40;

    partial void OnBodyRowHeightValueChanged(double value)
    {
        BodyRowHeight = new GridLength(value, GridUnitType.Pixel);
    }

    partial void OnHeaderRowHeightValueChanged(double value)
    {
        HeaderRowHeight = new GridLength(value, GridUnitType.Pixel);
    }

    #endregion

    #region 字体

    [ObservableProperty]
    private double _headerFontSize = 14;

    [ObservableProperty]
    private double _bodyFontSize = 14;

    #endregion

    #region 交互日志

    [ObservableProperty]
    private string _interactionLog = "等待交互...";

    #endregion

    public TreeDemoViewModel()
    {
        _navigationService = App.NavigationService;
        TreeData = TreeSelectionHelper.CreateSampleTreeData();
    }

    public TreeDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        TreeData = TreeSelectionHelper.CreateSampleTreeData();
    }

    #region 命令

    [RelayCommand]
    public void GoBack()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    public void RowClick(object? parameter)
    {
        if (parameter != null)
        {
            var type = parameter.GetType();
            var rowDataProp = type.GetProperty("RowData");
            var columnProp = type.GetProperty("Column");
            var rowData = rowDataProp?.GetValue(parameter);
            var column = columnProp?.GetValue(parameter);
            var name = rowData is TreeDataItem item ? item.Name : rowData?.ToString() ?? "?";
            var header = column?.GetType().GetProperty("Header")?.GetValue(column)?.ToString() ?? "?";
            InteractionLog = $"行点击: {name}, 列: {header}";
        }
    }

    [RelayCommand]
    public void ItemCheckStatusChanged(object? parameter)
    {
        UpdateSelectionInfo();
    }

    [RelayCommand]
    public void AllItemCheckStatusChanged(object? parameter)
    {
        UpdateSelectionInfo();
    }

    private void UpdateSelectionInfo()
    {
        var checkedItems = TreeData.Where(i => i.IsSelected).Select(i => i.Name).ToList();
        SelectionInfo = checkedItems.Count > 0
            ? $"已选中 {checkedItems.Count} 项: {string.Join(", ", checkedItems)}"
            : "未选中";
    }

    #endregion
}
