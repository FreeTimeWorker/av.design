using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.Tools;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace AvGallery.Views.DataGridDemo;

public enum JobType
{
    [Description("开发")]
    Developer = 1,
    [Description("产品")]
    Product = 2,
    [Description("设计")]
    Design = 3,
    [Description("测试")]
    Test = 4,
    [Description("管理")]
    Manager = 5
}

[System.Flags]
public enum JobFlag
{
    None = 0,
    [Description("远程")]
    Remote = 1,
    [Description("全职")]
    FullTime = 2,
    [Description("兼职")]
    PartTime = 4,
    [Description("实习")]
    Intern = 8
}

public class DepartmentInfo
{
    public int DepId { get; set; }
    public string DepName { get; set; } = string.Empty;
}

public partial class DataGridDemoViewModel : ObservableObject
{
    private readonly NavigationService _navigationService;

    #region 数据源

    public ObservableCollection<Person> People { get; } = new()
    {
        new Person { Name = "张三", Age = 18, DepId = 1, DepName = "研发部", JobType = JobType.Developer, JobFlag = JobFlag.FullTime | JobFlag.Remote },
        new Person { Name = "李四", Age = 20, DepId = 2, DepName = "产品部", JobType = JobType.Product, JobFlag = JobFlag.PartTime },
        new Person { Name = "王五", Age = 22, DepId = 3, DepName = "设计部", JobType = JobType.Design, JobFlag = JobFlag.Intern | JobFlag.Remote },
        new Person { Name = "赵六", Age = 25, DepId = 1, DepName = "研发部", JobType = JobType.Developer, JobFlag = JobFlag.FullTime },
        new Person { Name = "孙七", Age = 28, DepId = 4, DepName = "测试部", JobType = JobType.Test, JobFlag = JobFlag.Remote | JobFlag.PartTime },
        new Person { Name = "周八", Age = 30, DepId = 5, DepName = "项目部", JobType = JobType.Manager, JobFlag = JobFlag.FullTime }
    };

    public List<DepartmentInfo> Departments { get; } = new()
    {
        new DepartmentInfo { DepId = 1, DepName = "研发部" },
        new DepartmentInfo { DepId = 2, DepName = "产品部" },
        new DepartmentInfo { DepId = 3, DepName = "设计部" },
        new DepartmentInfo { DepId = 4, DepName = "测试部" },
        new DepartmentInfo { DepId = 5, DepName = "项目部" }
    };

    public List<EnumOption<JobType>> JobTypeOptions { get; } = EnumFlagExtensions.ToOptionList<JobType>();
    public List<EnumOption<JobFlag>> JobFlagOptions { get; } = EnumFlagExtensions.ToOptionList<JobFlag>();

    #endregion

    #region 多选/选择

    [ObservableProperty]
    private bool _isMultiple;

    [ObservableProperty]
    private ObservableCollection<object> _selectedItems = new();

    [ObservableProperty]
    private string _selectionInfo = "未选中";

    #endregion

    #region 列拖拽重排

    [ObservableProperty]
    private bool _canUserReorderColumns = true;

    #endregion

    #region 可编辑

    [ObservableProperty]
    private bool _editable = true;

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

    #region 表头字体颜色

    [ObservableProperty]
    private SolidColorBrush _headerForeground = new(Color.Parse("#333333"));

    [ObservableProperty]
    private SolidColorBrush _headerBackground = new(Color.Parse("#F5F5F5"));

    [ObservableProperty]
    private double _headerFontSize = 14;

    [ObservableProperty]
    private string _headerForegroundText = "#333333";

    [ObservableProperty]
    private string _headerBackgroundText = "#F5F5F5";

    partial void OnHeaderForegroundTextChanged(string value)
    {
        if (Color.TryParse(value, out var c))
            HeaderForeground = new SolidColorBrush(c);
    }

    partial void OnHeaderBackgroundTextChanged(string value)
    {
        if (Color.TryParse(value, out var c))
            HeaderBackground = new SolidColorBrush(c);
    }

    #endregion

    #region 表体字体颜色

    [ObservableProperty]
    private SolidColorBrush _bodyForeground = new(Color.Parse("#333333"));

    [ObservableProperty]
    private SolidColorBrush _bodyBackground = new(Colors.White);

    [ObservableProperty]
    private double _bodyFontSize = 14;

    [ObservableProperty]
    private string _bodyForegroundText = "#333333";

    [ObservableProperty]
    private string _bodyBackgroundText = "#FFFFFF";

    partial void OnBodyForegroundTextChanged(string value)
    {
        if (Color.TryParse(value, out var c))
            BodyForeground = new SolidColorBrush(c);
    }

    partial void OnBodyBackgroundTextChanged(string value)
    {
        if (Color.TryParse(value, out var c))
            BodyBackground = new SolidColorBrush(c);
    }

    #endregion

    #region 选中行背景

    [ObservableProperty]
    private SolidColorBrush _selectedRowBackground = new(Color.Parse("#E6F7FF"));

    [ObservableProperty]
    private string _selectedRowBackgroundText = "#E6F7FF";

    partial void OnSelectedRowBackgroundTextChanged(string value)
    {
        if (Color.TryParse(value, out var c))
            SelectedRowBackground = new SolidColorBrush(c);
    }

    #endregion

    #region 交互日志

    [ObservableProperty]
    private string _interactionLog = "等待交互...";

    #endregion

    public DataGridDemoViewModel()
    {
        People.SetOwner(this);
        _navigationService = App.NavigationService;
    }

    public DataGridDemoViewModel(NavigationService navigationService)
    {
        People.SetOwner(this);
        _navigationService = navigationService;
    }

    #region 命令

    [RelayCommand]
    public void DepSelectionChangedCommand(object? parameter)
    {
        if (parameter is Person person)
        {
            var dep = Departments.FirstOrDefault(d => d.DepId == person.DepId);
            if (dep != null)
                person.DepName = dep.DepName;
        }
    }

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
            var name = rowData is Person p ? p.Name : rowData?.ToString() ?? "?";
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
        var checkedPeople = People.Where(p => p.IsSelected).Select(p => p.Name).ToList();
        SelectionInfo = checkedPeople.Count > 0
            ? $"已选中 {checkedPeople.Count} 项: {string.Join(", ", checkedPeople)}"
            : "未选中";
    }

    #endregion
}

public class Person : IOwoner<DataGridDemoViewModel>
{
    public string Name { get; set; } = string.Empty;
    public double Age { get; set; }
    public int DepId { get; set; }
    public string DepName { get; set; } = string.Empty;
    public JobType JobType { get; set; }
    public JobFlag JobFlag { get; set; }
    public DataGridDemoViewModel? Owner { get; set; }

    // 多选绑定
    public bool IsSelected { get; set; }
}
