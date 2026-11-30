using System;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;

namespace AvGallery.Views.NumberInputDemo;

/// <summary>
/// AvNumberInput 组件演示 ViewModel（11 区演示 + FormItem 集成校验）。
/// <para>覆盖 AvNumberInput 全部对外属性：Value / Min / Max / Step / Precision /
/// Formatter / Parser / ShowStepper / Size(XS/SM/MD/LG) / Variant(Outline/Filled/Underline) /
/// IsReadOnly / IsClearable / Placeholder / HasError / ErrorMessage / DebounceDelay /
/// ValueChanged 事件 / 键盘交互（↑↓/Home/End/PgUp/PgDn/Wheel）。</para>
/// </summary>
public partial class NumberInputDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public NumberInputDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        FormModel = new NumberFormModel();

        // Formatter/Parser 示例：
        // 现在 Prefix/Suffix 用于显示前缀/后缀，Formatter 只格式化数字本身
        // 货币：千分位格式，Prefix="¥" 显示货币符号
        CurrencyFormatter = v => $"{v:N2}";
        CurrencyParser = s =>
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            // 移除千分位逗号后解析
            s = s.Replace(",", "").Trim();
            return double.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
        };

        // 百分比：Formatter 乘以 100，Suffix="%" 显示百分号
        PercentFormatter = v => $"{v * 100:F1}";
        PercentParser = s =>
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            return double.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d / 100d : null;
        };

        // kg：Formatter 格式化数字，Suffix="kg" 显示单位
        KgFormatter = v => $"{v:F1}";
        KgParser = s =>
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            return double.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : null;
        };
    }

    // ===== 区 1：基础用法 =====
    [ObservableProperty] private double _basicValue;
    [ObservableProperty] private double _stepValue = 25;
    [ObservableProperty] private double _placeholderValue;

    // ===== 区 2：Size（XS / SM / MD / LG） =====
    [ObservableProperty] private double _sizeXs = 1;
    [ObservableProperty] private double _sizeSm = 10;
    [ObservableProperty] private double _sizeMd = 100;
    [ObservableProperty] private double _sizeLg = 1000;

    // ===== 区 3：Variant（Outline / Filled / Underline） =====
    [ObservableProperty] private double _outlineValue = 1;
    [ObservableProperty] private double _filledValue = 2;
    [ObservableProperty] private double _underlineValue = 3;

    // ===== 区 4：Min / Max 边界 =====
    [ObservableProperty] private double _rangeValue = 50;
    [ObservableProperty] private double _symmetricValue;
    [ObservableProperty] private double _outOfRange = 5;

    // ===== 区 5：Precision =====
    [ObservableProperty] private double _precision2 = 3.14159;
    [ObservableProperty] private double _precision0 = 12345;
    [ObservableProperty] private double _precision4 = 0.00012345;

    // ===== 区 6：Formatter / Parser =====
    [ObservableProperty] private double _currencyValue = 1234.56;
    [ObservableProperty] private double _percentValue = 0.5;
    [ObservableProperty] private double _kgValue = 12.5;

    public Func<double, string> CurrencyFormatter { get; }
    public Func<string, double?> CurrencyParser { get; }
    public Func<double, string> PercentFormatter { get; }
    public Func<string, double?> PercentParser { get; }
    public Func<double, string> KgFormatter { get; }
    public Func<string, double?> KgParser { get; }

    // ===== 区 7：ShowStepper =====
    [ObservableProperty] private double _withStepper = 42;
    [ObservableProperty] private double _withoutStepper = 100;

    // ===== 区 8：受控/非受控 + 事件 =====
    [ObservableProperty] private double _controlledValue = 50;
    [ObservableProperty] private string _controlledDisplay = "等待事件…";

    // ===== 区 9：错误态 =====
    [ObservableProperty] private double _errorValue;
    [ObservableProperty] private bool _hasError;
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private double _invalidInput;

    // ===== 区 10：禁用 / 只读 / 可清空 =====
    [ObservableProperty] private double _clearableValue = 88;

    // ===== 区 11：FormItem 集成 =====
    [ObservableProperty] private NumberFormModel _formModel;

    // ===== 命令 =====
    [RelayCommand]
    private void ToggleError()
    {
        HasError = !HasError;
        ErrorMessage = HasError ? "通过 ErrorMessage 手动设置的错误提示" : "";
    }

    [RelayCommand]
    private void FillSample()
    {
        BasicValue = 123;
        StepValue = 50;
        PlaceholderValue = 999;
        SizeXs = 11; SizeSm = 22; SizeMd = 33; SizeLg = 44;
        OutlineValue = 11; FilledValue = 22; UnderlineValue = 33;
        RangeValue = 75;
        SymmetricValue = 25;
        OutOfRange = 5;
        Precision2 = 2.71828;
        Precision0 = 99999;
        Precision4 = 0.12345;
        CurrencyValue = 9876.54;
        PercentValue = 0.85;
        KgValue = 75.5;
        WithStepper = 99;
        WithoutStepper = 200;
        ControlledValue = 66;
        ErrorValue = 7;
        InvalidInput = 5;
        ClearableValue = 123;

        FormModel.Age = 25;
        FormModel.Height = 175.5;
        FormModel.Weight = 70.0;
        FormModel.Salary = 15.5;
        FormModel.Discount = 0.85;
    }

    [RelayCommand]
    private void ClearAll()
    {
        BasicValue = StepValue = PlaceholderValue = 0;
        SizeXs = SizeSm = SizeMd = SizeLg = 0;
        OutlineValue = FilledValue = UnderlineValue = 0;
        RangeValue = SymmetricValue = OutOfRange = 0;
        Precision2 = Precision0 = Precision4 = 0;
        CurrencyValue = PercentValue = KgValue = 0;
        WithStepper = WithoutStepper = 0;
        ControlledValue = 0;
        ControlledDisplay = "等待事件…";
        ErrorValue = InvalidInput = ClearableValue = 0;
        HasError = false;
        ErrorMessage = "";

        FormModel.Age = 0;
        FormModel.Height = 0;
        FormModel.Weight = 0;
        FormModel.Salary = 0;
        FormModel.Discount = 0;
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();
}

/// <summary>
/// FormItem 集成演示用的表单模型（DataAnnotations 校验规则）。
/// <para>继承 <see cref="ObservableValidator"/> 以触发 CommunityToolkit 校验特性。</para>
/// </summary>
public partial class NumberFormModel : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "年龄不能为空")]
    [Range(0, 150, ErrorMessage = "年龄需在 0-150 之间")]
    private double _age;

    [ObservableProperty]
    [Required(ErrorMessage = "身高不能为空")]
    [Range(50, 250, ErrorMessage = "身高需在 50-250 cm 之间")]
    private double _height;

    [ObservableProperty]
    [Range(0, 300, ErrorMessage = "体重需在 0-300 kg 之间")]
    private double _weight;

    [ObservableProperty]
    [Range(0, 10000, ErrorMessage = "月薪需在 0-10000 K 之间")]
    private double _salary;

    [ObservableProperty]
    [Range(0, 1, ErrorMessage = "折扣率需在 0-1 之间")]
    private double _discount;
}
