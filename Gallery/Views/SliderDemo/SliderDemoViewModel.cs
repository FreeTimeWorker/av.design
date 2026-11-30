using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;

namespace AvGallery.Views.SliderDemo;

/// <summary>
/// AvSlider / AvRangeSlider 组件演示 ViewModel（11 区演示 + FormItem 集成校验）。
/// <para>覆盖 AvSlider 全部对外属性：Value / Min / Max / Step / IsSnapToTick / TickFrequency /
/// Ticks / TickPlacement / Orientation / Size(XS/SM/MD/LG) / Variant(Outline/Filled/Borderless) /
/// IsReadOnly / Header / IsTooltipVisible / TooltipFormat / HasError / ErrorMessage / 双向绑定 /
/// ValueChanged / DragStarted / DragCompleted 事件 / 键盘交互（←/→/Home/End/PgUp/PgDn）/
/// AvRangeSlider：LowerValue / UpperValue / MinRange / MaxRange / AllowOverlap。</para>
/// </summary>
public partial class SliderDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public SliderDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        FormModel = new SliderFormModel();

        // 区 3 刻度列表：0, 10, 20, ... 100 共 11 个刻度
        var tickList = new List<double>();
        for (var i = 0; i <= 100; i += 10) tickList.Add(i);
        CustomTicks = tickList;

        // 区 5 RangeSlider 默认价格区间 20-80
        PriceLowerValue = 20;
        PriceUpperValue = 80;
    }

    // ===== 区 1：基础用法 =====
    [ObservableProperty] private double _basicValue = 30;

    [ObservableProperty] private double _stepValue = 50;

    [ObservableProperty] private double _headerValue = 60;

    // ===== 区 2：Size 4 档 =====
    [ObservableProperty] private double _sizeXs = 25;

    [ObservableProperty] private double _sizeSm = 50;

    [ObservableProperty] private double _sizeMd = 75;

    [ObservableProperty] private double _sizeLg = 90;

    // ===== 区 3：Tick 渲染（4 种 placement） =====
    [ObservableProperty] private double _tickNone = 30;

    [ObservableProperty] private double _tickTopLeft = 30;

    [ObservableProperty] private double _tickBottomRight = 30;

    [ObservableProperty] private double _tickBoth = 30;

    [ObservableProperty] private double _tickOverlap = 30;

    public IReadOnlyList<double> CustomTicks { get; }

    // ===== 区 4：SnapToTick + Step =====
    [ObservableProperty] private double _freeValue = 47.3;

    [ObservableProperty] private double _snapValue = 50;

    [ObservableProperty] private double _snapStep = 10;

    // ===== 区 5：受控 / 非受控 + 事件 =====
    [ObservableProperty] private double _controlledValue = 40;

    [ObservableProperty] private string _controlledDisplay = "等待事件…";

    [ObservableProperty] private double _uncontrolledValue = 0;

    [ObservableProperty] private string _dragLog = "未开始拖拽";

    // ===== 区 6：键盘交互说明 =====
    [ObservableProperty] private string _keyboardHint =
        "焦点在 Slider 上时：←/→ 单步、Home/End 跳边界、PgUp/PgDn 大步、↑/↓ 同 ←/→。" +
        "焦点在 RangeSlider 上时：←/→ 控制 LowerThumb，Shift+←/→ 控制 UpperThumb。";

    // ===== 区 7：TooltipFormat =====
    [ObservableProperty] private double _tooltipRaw = 50;

    [ObservableProperty] private double _tooltipPercent = 0.5;

    [ObservableProperty] private double _tooltipCurrency = 99.9;

    [ObservableProperty] private string _tooltipRawDisplay = "50";

    [ObservableProperty] private string _tooltipPercentDisplay = "50%";

    [ObservableProperty] private string _tooltipCurrencyDisplay = "¥99.90";

    // ===== 区 8：错误态 =====
    [ObservableProperty] private double _errorValue = 50;

    [ObservableProperty] private bool _hasError;

    [ObservableProperty] private string _errorMessage = "";

    [ObservableProperty] private double _outOfRangeValue = 150;

    // ===== 区 9：禁用 / 只读 =====
    [ObservableProperty] private double _disabledValue = 50;

    [ObservableProperty] private double _readonlyValue = 75;

    // ===== 区 10：垂直 Slider =====
    [ObservableProperty] private double _verticalValue = 40;

    [ObservableProperty] private double _verticalRangeLower = 25;

    [ObservableProperty] private double _verticalRangeUpper = 75;

    // ===== 区 11：RangeSlider（双 Thumb） + MinRange/MaxRange =====
    [ObservableProperty] private double _priceLowerValue;

    [ObservableProperty] private double _priceUpperValue;

    [ObservableProperty] private double _rangeLowerValue = 30;

    [ObservableProperty] private double _rangeUpperValue = 70;

    [ObservableProperty] private double _minRange = 10;

    [ObservableProperty] private double _maxRange = 50;

    [ObservableProperty] private string _rangeEventDisplay = "等待 Range 事件…";

    // ===== FormItem 集成 =====
    [ObservableProperty] private SliderFormModel _formModel;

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
        BasicValue = 75;
        StepValue = 65;
        HeaderValue = 88;

        SizeXs = 50; SizeSm = 60; SizeMd = 70; SizeLg = 80;

        TickNone = 40; TickTopLeft = 50; TickBottomRight = 60; TickBoth = 70; TickOverlap = 80;

        FreeValue = 33.7;
        SnapValue = 60;
        SnapStep = 5;

        ControlledValue = 66;
        UncontrolledValue = 25;

        TooltipRaw = 66;
        TooltipPercent = 0.66;
        TooltipCurrency = 199.5;

        ErrorValue = 30;
        OutOfRangeValue = 50;

        VerticalValue = 60;
        VerticalRangeLower = 35;
        VerticalRangeUpper = 65;

        PriceLowerValue = 30;
        PriceUpperValue = 70;
        RangeLowerValue = 25;
        RangeUpperValue = 75;
        MinRange = 15;
        MaxRange = 60;

        FormModel.Age = 30;
        FormModel.Volume = 60;
        FormModel.Discount = 0.65;
    }

    [RelayCommand]
    private void ClearAll()
    {
        BasicValue = StepValue = HeaderValue = 0;
        SizeXs = SizeSm = SizeMd = SizeLg = 0;
        TickNone = TickTopLeft = TickBottomRight = TickBoth = TickOverlap = 0;
        FreeValue = 0; SnapValue = 0; SnapStep = 10;
        ControlledValue = 0;
        UncontrolledValue = 0;
        ControlledDisplay = "等待事件…";
        DragLog = "未开始拖拽";
        TooltipRaw = TooltipPercent = TooltipCurrency = 0;
        ErrorValue = OutOfRangeValue = 0;
        HasError = false;
        ErrorMessage = "";
        VerticalValue = 0;
        VerticalRangeLower = 0; VerticalRangeUpper = 0;
        PriceLowerValue = 0; PriceUpperValue = 0;
        RangeLowerValue = 0; RangeUpperValue = 0;
        MinRange = 0; MaxRange = 0;
        RangeEventDisplay = "等待 Range 事件…";

        FormModel.Age = 0;
        FormModel.Volume = 0;
        FormModel.Discount = 0;
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();
}

/// <summary>
/// FormItem 集成演示用的表单模型（DataAnnotations 校验规则）。
/// </summary>
public partial class SliderFormModel : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "年龄不能为空")]
    [Range(0, 150, ErrorMessage = "年龄需在 0-150 之间")]
    private double _age;

    [ObservableProperty]
    [Required(ErrorMessage = "音量不能为空")]
    [Range(0, 100, ErrorMessage = "音量需在 0-100 之间")]
    private double _volume = 50;

    [ObservableProperty]
    [Range(0, 1, ErrorMessage = "折扣率需在 0-1 之间")]
    private double _discount;
}
