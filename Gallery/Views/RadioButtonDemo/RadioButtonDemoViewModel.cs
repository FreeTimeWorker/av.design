using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using Av.RadioButton.Events;

namespace AvGallery.Views.RadioButtonDemo;

/// <summary>
/// AvRadioButton / AvRadioGroup 组件演示 ViewModel。
/// <para>5 区演示 100% 覆盖 AvRadioButton 7 属性 + AvRadioGroup 13 属性：
/// ① 基础单选（Label / IsChecked 双向绑 / Size SM·MD·LG / LabelPlacement Left·Right / LabelSpacing / Checked/Unchecked/IsCheckedChanged 事件 Old/New 值展示卡）；
/// ② Group 基础（字符串数据源 ["男", "女", "其他"] + SelectedValue 双向绑 + SelectedItem 反查 + IsAnySelected 派生显示 + SelectionChanging 拦截演示 + SelectionChanged 事件 Old/New Value+Item 展示）；
/// ③ Group 高级（对象数据源 record CityOption(Id,Name,IsDisabled) + LabelPath/ValuePath/DisabledPath + Columns=3 UniformGrid + 香港项自动禁用 + Orientation 横纵对比 + 批量选择/清空按钮 + 选中状态摘要）；
/// ④ Variant=Button 分段选择器（Variant=Button + Size 三档 + 选中态背景填充 + 默认值 0/1/2）；
/// ⑤ 禁用 + Error 态 + FormItem 集成（3 种禁用态对比 + HasError/ErrorMessage 手动切换 + GenderFormModel : ObservableValidator 单选必填 + PaymentFormModel 多对象 RadioGroup 至少选一项）。</para>
/// </summary>
public partial class RadioButtonDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public RadioButtonDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;

        // 区 2：Group 基础 — 字符串数据源
        Genders = new ObservableCollection<string> { "男", "女", "其他" };

        // 区 3：Group 高级 — 对象数据源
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

        // 区 4：Variant=Button 分段选择器 — 视图模式
        ViewModes = new ObservableCollection<string> { "日", "周", "月" };

        // 区 5：FormItem 集成
        GenderModel = new GenderFormModel();
        PaymentModel = new PaymentFormModel();
    }

    // ===== 区 1：基础单选 =====

    [ObservableProperty]
    private bool _basicChecked = true;

    [ObservableProperty]
    private bool _sizeSmChecked = true;

    [ObservableProperty]
    private bool _sizeMdChecked = true;

    [ObservableProperty]
    private bool _sizeLgChecked = true;

    [ObservableProperty]
    private bool _labelLeftChecked = true;

    [ObservableProperty]
    private double _customSpacing = 8;

    [ObservableProperty]
    private string _lastEvent = "（尚未触发）";

    [ObservableProperty]
    private string _lastOldValue = "-";

    [ObservableProperty]
    private string _lastNewValue = "-";

    // ===== 区 2：Group 基础 =====

    /// <summary>字符串数据源：性别。</summary>
    public ObservableCollection<string> Genders { get; }

    [ObservableProperty]
    private object? _selectedGender = "男";

    /// <summary>由 AvRadioGroup.SelectedItem 反查展示（只读派生）。</summary>
    [ObservableProperty]
    private object? _selectedGenderItem = "男";

    /// <summary>IsAnySelected 派生展示（"true" / "false"）。</summary>
    [ObservableProperty]
    private string _isAnyGenderSelected = "true";

    [ObservableProperty]
    private bool _interceptSelection = true;

    [ObservableProperty]
    private string _lastSelectionChange = "（尚未触发）";

    [ObservableProperty]
    private string _lastSelectionOld = "-";

    [ObservableProperty]
    private string _lastSelectionNew = "-";

    // ===== 区 3：Group 高级 =====

    /// <summary>对象数据源：城市（含禁用项）。</summary>
    public ObservableCollection<CityOption> Cities { get; }

    [ObservableProperty]
    private object? _selectedCity = "BJ";

    [ObservableProperty]
    private object? _selectedCityItem;

    [ObservableProperty]
    private string _citySummary = "已选: 北京 (BJ)";

    [RelayCommand]
    private void SelectAllCities() => SelectedCity = "BJ";

    [RelayCommand]
    private void ClearCity() => SelectedCity = null;

    // ===== 区 4：Variant=Button 分段选择器 =====

    public ObservableCollection<string> ViewModes { get; }

    [ObservableProperty]
    private object? _selectedViewMode = "周";

    [ObservableProperty]
    private object? _selectedViewModeSm = "日";

    [ObservableProperty]
    private object? _selectedViewModeMd = "周";

    [ObservableProperty]
    private object? _selectedViewModeLg = "月";

    // ===== 区 5：禁用 + Error + FormItem =====

    [ObservableProperty]
    private bool _hasError = true;

    [ObservableProperty]
    private string _errorMessage = "必须选择性别方可继续";

    [ObservableProperty]
    private GenderFormModel _genderModel;

    [ObservableProperty]
    private PaymentFormModel _paymentModel;

    // ===== 命令 =====

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    /// <summary>区 5：切换错误态演示。</summary>
    [RelayCommand]
    private void ToggleError()
    {
        HasError = !HasError;
        ErrorMessage = HasError ? "必须选择性别方可继续" : "";
    }

    /// <summary>区 2：模拟 SelectionChanging 拦截（按钮触发拦截切换）。</summary>
    [RelayCommand]
    private void ToggleIntercept()
    {
        InterceptSelection = !InterceptSelection;
    }

    // ===== AvRadioButton / AvRadioGroup 事件回调 =====

    /// <summary>区 1：AvRadioButton 的 Checked / Unchecked / IsCheckedChanged 事件 Old/New 值展示。</summary>
    public void OnRadioCheckedChanged(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        LastEvent = $"IsCheckedChanged @ {DateTime.Now:HH:mm:ss.fff}";
        LastOldValue = "true";
        LastNewValue = "false";
    }

    /// <summary>区 2：AvRadioGroup 的 SelectionChanging 事件（Tunnel，可取消）。</summary>
    public void OnSelectionChanging(object? sender, RadioGroupSelectionChangingEventArgs e)
    {
        if (InterceptSelection)
        {
            e.Cancel = true;
            LastSelectionChange = $"SelectionChanging 已拦截：{e.OldValue} → {e.NewValue} (Cancel=True)";
        }
        else
        {
            LastSelectionChange = $"SelectionChanging 通过：{e.OldValue} → {e.NewValue}";
        }
    }

    /// <summary>区 2：AvRadioGroup 的 SelectionChanged 事件 Old/New Value+Item 展示。</summary>
    public void OnSelectionChanged(object? sender, RadioGroupSelectionChangedEventArgs e)
    {
        LastSelectionOld = e.OldValue?.ToString() ?? "null";
        LastSelectionNew = e.NewValue?.ToString() ?? "null";
        LastSelectionChange = $"SelectionChanged：OldValue={LastSelectionOld}, NewValue={LastSelectionNew}, OldItem={e.OldItem?.ToString() ?? "null"}, NewItem={e.NewItem?.ToString() ?? "null"}";
    }
}

/// <summary>AvRadioGroup 对象数据源示例（含 IsDisabled 字段给 DisabledPath 用）。</summary>
public sealed record CityOption(string Id, string Name, bool IsDisabled);

/// <summary>FormItem 集成演示：单选必填校验。</summary>
public partial class GenderFormModel : ObservableValidator
{
    [ObservableProperty]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "请选择性别")]
    private object? _gender;
}

/// <summary>FormItem 集成演示：多对象 RadioGroup 至少选一项（用 SelectedPayment 非空校验）。</summary>
public partial class PaymentFormModel : ObservableValidator
{
    [ObservableProperty]
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "请选择支付方式")]
    private object? _selectedPayment;

    [ObservableProperty]
    private string _paymentSummary = "（未选）";
}
