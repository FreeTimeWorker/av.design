using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;

namespace AvGallery.Views.CheckBoxDemo;

/// <summary>
/// AvCheckBox / AvCheckBoxGroup 组件演示 ViewModel。
/// <para>5 区演示 100% 覆盖 AvCheckBox 22 属性 + AvCheckBoxGroup 14 属性：
/// ① 基础二态（Label / IsChecked / Size / LabelPlacement / LabelSpacing）；
/// ② 三态（IsThreeState / IsIndeterminate / 状态事件 / Content 自定义标签）；
/// ③ 组多选（ItemsSource 字符串 / 对象 + LabelPath + ValuePath + DisabledPath / SelectedValues / Columns / Orientation / ItemSpacing / RowSpacing / SelectAll 三态联动）；
/// ④ 禁用与 Error 态（IsEnabled / HasError / ErrorMessage）；
/// ⑤ FormItem 集成（AvFormItem 包裹单 CheckBox + CheckBoxGroup 联动 DataAnnotations 校验）。</para>
/// </summary>
public partial class CheckBoxDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public CheckBoxDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;

        // 区 3：组多选 — 字符串数据源（爱好）
        Hobbies = new ObservableCollection<string>
        {
            "阅读", "音乐", "运动", "游戏", "旅行", "摄影", "美食", "编程"
        };

        // 区 3：组多选 — 对象数据源（城市，用于 LabelPath / ValuePath / DisabledPath 演示）
        Cities = new ObservableCollection<CityOption>
        {
            new("BJ", "北京", false),
            new("SH", "上海", false),
            new("GZ", "广州", false),
            new("SZ", "深圳", false),
            new("HK", "香港", true),   // 模拟禁用
            new("CD", "成都", false),
            new("HZ", "杭州", false),
            new("XA", "西安", false)
        };

        // 区 5：FormItem 集成 — 单 CheckBox + DataAnnotations
        AgreementModel = new AgreementFormModel();

        // 区 5：FormItem 集成 — CheckBoxGroup + DataAnnotations
        HobbyModel = new HobbyFormModel
        {
            AvailableHobbies = new[] { "阅读", "音乐", "运动", "游戏", "旅行", "摄影", "美食", "编程" }
        };
    }

    // ===== 区 1：基础二态 =====

    [ObservableProperty]
    private bool? _basicChecked = true;

    [ObservableProperty]
    private bool? _uncheckedState = false;

    [ObservableProperty]
    private bool? _indeterminateState = null;

    // 三种尺寸便于演示 Size 属性
    [ObservableProperty]
    private bool? _sizeSmChecked = true;

    [ObservableProperty]
    private bool? _sizeMdChecked = true;

    [ObservableProperty]
    private bool? _sizeLgChecked = true;

    // LabelPlacement = Left 的对比
    [ObservableProperty]
    private bool? _labelLeftChecked = true;

    // 自定义 LabelSpacing（覆盖令牌默认值）
    [ObservableProperty]
    private bool? _customSpacingChecked = true;

    // 派生只读：当前 CheckState（仅作展示用）
    [ObservableProperty]
    private string _currentCheckState = "Checked";

    // ===== 区 2：三态 + IsIndeterminate =====

    [ObservableProperty]
    private bool? _threeStateChecked = null;   // 半选起始

    [ObservableProperty]
    private bool? _indeterminateShortcut = null;  // 双向联动 ThreeStateChecked

    [ObservableProperty]
    private string _lastEvent = "（尚未触发）";

    [ObservableProperty]
    private string _lastOldValue = "-";

    [ObservableProperty]
    private string _lastNewValue = "-";

    // ===== 区 3：组多选 =====

    /// <summary>字符串数据源：爱好。</summary>
    public ObservableCollection<string> Hobbies { get; }

    /// <summary>对象数据源：城市（含禁用项）。</summary>
    public ObservableCollection<CityOption> Cities { get; }

    [ObservableProperty]
    private ObservableCollection<object?> _selectedHobbies = new() { "阅读", "编程" };

    [ObservableProperty]
    private ObservableCollection<object?> _selectedCities = new() { "BJ", "SH" };

    // SelectAll 三态联动展示
    [ObservableProperty]
    private bool? _selectAll = null;

    [ObservableProperty]
    private int _checkedCount;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private string _lastSelectionChange = "（尚未触发）";

    // ===== 区 4：禁用 + Error =====

    [ObservableProperty]
    private bool? _disabledChecked = true;

    [ObservableProperty]
    private bool _hasError = true;

    [ObservableProperty]
    private string _errorMessage = "必须同意服务条款方可继续";

    // ===== 区 5：FormItem 集成 =====

    [ObservableProperty]
    private AgreementFormModel _agreementModel;

    [ObservableProperty]
    private HobbyFormModel _hobbyModel;
    // ===== 命令 =====

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    /// <summary>切换区 4 的 HasError 演示。</summary>
    [RelayCommand]
    private void ToggleError()
    {
        HasError = !HasError;
        ErrorMessage = HasError ? "必须同意服务条款方可继续" : "";
    }

    /// <summary>区 3：把全部 Hobbies 写入 SelectedHobbies（演示 SelectAll=true）。</summary>
    [RelayCommand]
    private void SelectAllHobbies()
    {
        SelectedHobbies = new ObservableCollection<object?>(Hobbies);
    }

    /// <summary>区 3：清空 SelectedHobbies（演示 SelectAll=false）。</summary>
    [RelayCommand]
    private void ClearHobbies()
    {
        SelectedHobbies = new ObservableCollection<object?>();
    }

    /// <summary>区 2：三态循环 Unchecked→Checked→Indeterminate→Unchecked（手动重置）。</summary>
    [RelayCommand]
    private void ResetThreeState()
    {
        ThreeStateChecked = null;
        IndeterminateShortcut = null;
    }
}

/// <summary>AvCheckBoxGroup 对象数据源示例（含 IsDisabled 字段给 DisabledPath 用）。</summary>
public sealed record CityOption(string Id, string Name, bool IsDisabled);

/// <summary>FormItem 集成演示：单 CheckBox 必填校验。</summary>
public partial class AgreementFormModel : ObservableValidator
{
    [ObservableProperty]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "必须同意服务条款")]
    [System.ComponentModel.DataAnnotations.Range(typeof(bool?), "true", "true", ErrorMessage = "必须同意服务条款")]
    private bool? _agreed = false;
}

/// <summary>FormItem 集成演示：CheckBoxGroup 必选校验。
/// <para>注：<see cref="System.ComponentModel.DataAnnotations.MinLengthAttribute"/> 仅校验
/// <c>string</c> / <c>Array</c> 长度，不支持 <see cref="ObservableCollection{T}"/>；
/// 此处通过在 <c>CheckStateChanged</c> 时手动调用 <c>ValidateAllProperties</c> 触发校验，
/// 并以额外属性 <see cref="SelectedHobbiesCount"/> 作为校验源。</para>
/// </summary>
public partial class HobbyFormModel : ObservableValidator
{
    /// <summary>由外层 VM 注入的可选列表（演示用）。</summary>
    public IReadOnlyList<string> AvailableHobbies { get; set; } = Array.Empty<string>();

    [ObservableProperty]
    private ObservableCollection<object?> _selectedHobbies = new();

    /// <summary>供 DataAnnotations.MinLength 校验的镜像属性（string 形式）。</summary>
    [ObservableProperty]
    [System.ComponentModel.DataAnnotations.MinLength(2, ErrorMessage = "至少选择 2 项爱好")]
    private string _selectedHobbiesCount = string.Empty;

    /// <summary>SelectedHobbies 变更时同步 Count 字符串并触发校验。</summary>
    partial void OnSelectedHobbiesChanged(ObservableCollection<object?> value)
    {
        SelectedHobbiesCount = value is null ? string.Empty : new string('a', value.Count);
        ValidateAllProperties();
    }
}
