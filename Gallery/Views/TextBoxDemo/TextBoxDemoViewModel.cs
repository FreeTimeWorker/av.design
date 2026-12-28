using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using System;
using System.ComponentModel.DataAnnotations;

namespace AvGallery.Views.TextBoxDemo;

/// <summary>
/// AvTextBox 组件演示 ViewModel（5 区演示 + FormItem 集成校验）。
/// 覆盖 AvTextBox 全部对外属性：Text/Placeholder/IsReadOnly/IsClearable/MaxLength/InputType/
/// ShowCount/Prefix/Suffix/PrefixIcon/SuffixIcon/HasError/ErrorMessage/Size/Variant/DebounceDelay/AcceptsReturn。
/// </summary>
public partial class TextBoxDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public TextBoxDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        FormModel = new UserFormModel();
    }

    // ===== 区 1：基础功能 =====
    [ObservableProperty]
    private string _basicText = "";

    [ObservableProperty]
    private string _placeholderText = "";

    [ObservableProperty]
    private string _readOnlyText = "这是只读文本，无法编辑";

    [ObservableProperty]
    private string _clearableText = "点右侧 × 清空我";

    [ObservableProperty]
    private string _multilineText = "这是一个多行文本框。\n支持换行输入。\n可自由编辑。";

    [ObservableProperty]
    private string _passwordText = "";

    [ObservableProperty]
    private string _numberText = "";

    [ObservableProperty]
    private string _emailText = "";

    // ===== 区 2：Variant（三种视觉变体） =====
    [ObservableProperty]
    private string _outlineText = "";

    [ObservableProperty]
    private string _filledText = "";

    [ObservableProperty]
    private string _underlineText = "";

    // ===== 区 3：Size（XS / SM / MD / LG） =====
    [ObservableProperty]
    private string _sizeXsText = "";

    [ObservableProperty]
    private string _sizeSmText = "";

    [ObservableProperty]
    private string _sizeMdText = "";

    [ObservableProperty]
    private string _sizeLgText = "";

    // ===== 区 4：前后缀 + 计数 + 防抖 =====
    [ObservableProperty]
    private string _prefixText = "";

    [ObservableProperty]
    private string _suffixText = "";

    [ObservableProperty]
    private string _iconAffixText = "";

    [ObservableProperty]
    private string _countText = "";

    [ObservableProperty]
    private string _debounceText = "";

    [ObservableProperty]
    private string _debounceOutput = "输入后 500ms 显示于此";

    // ===== 区 5：校验错误（含 FormItem 集成） =====
    [ObservableProperty]
    private string _manualErrorText = "";

    [ObservableProperty]
    private bool _manualHasError;

    [ObservableProperty]
    private string _manualErrorMessage = "";

    /// <summary>
    /// FormItem 集成场景使用的模型（含 DataAnnotations）。
    /// </summary>
    [ObservableProperty]
    private UserFormModel _formModel;

    // ===== 命令 =====
    [RelayCommand]
    private void ClearAll()
    {
        BasicText = PlaceholderText = ClearableText = MultilineText = PasswordText = NumberText = EmailText = "";
        OutlineText = FilledText = UnderlineText = "";
        SizeXsText = SizeSmText = SizeMdText = SizeLgText = "";
        PrefixText = SuffixText = IconAffixText = CountText = DebounceText = "";
        ManualErrorText = "";
        ManualHasError = false;
        ManualErrorMessage = "";
    }

    [RelayCommand]
    private void FillSample()
    {
        BasicText = "示例文本";
        PlaceholderText = "";
        ClearableText = "可清空内容";
        PasswordText = "P@ssw0rd";
        NumberText = "12345";
        EmailText = "user@example.com";
        OutlineText = "Outline 变体";
        FilledText = "Filled 变体";
        UnderlineText = "Underline 变体";
        SizeXsText = "XS";
        SizeSmText = "SM";
        SizeMdText = "MD";
        SizeLgText = "LG";
        PrefixText = "abc";
        SuffixText = "100";
        IconAffixText = "keyword";
        CountText = "字符计数演示";
    }

    [RelayCommand]
    private void ToggleManualError()
    {
        ManualHasError = !ManualHasError;
        ManualErrorMessage = ManualHasError ? "这是通过 ErrorMessage 手动设置的错误提示" : "";
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    // 防抖演示：DebounceText 变化时（AvTextBox 内部防抖会延迟触发 TextProperty 通知，
    // 这里直接观察最终值即可，模拟"输入停止后才处理"）。
    partial void OnDebounceTextChanged(string value)
    {
        DebounceOutput = string.IsNullOrEmpty(value)
            ? "输入后 500ms 显示于此"
            : $"[{DateTime.Now:HH:mm:ss.fff}] 已捕获：{value}";
    }
}

/// <summary>
/// FormItem 集成演示用的表单模型（带 DataAnnotations 校验规则）。
/// 继承 ObservableValidator 以支持 CommunityToolkit 校验特性自动生成。
/// </summary>
public partial class UserFormModel : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "用户名不能为空")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "用户名长度须为 3-20 字符")]
    private string _userName = "";

    [ObservableProperty]
    [Required(ErrorMessage = "邮箱不能为空")]
    [EmailAddress(ErrorMessage = "请输入合法的邮箱地址")]
    private string _email = "";

    [ObservableProperty]
    [Required(ErrorMessage = "密码不能为空")]
    [StringLength(32, MinimumLength = 6, ErrorMessage = "密码长度须为 6-32 字符")]
    private string _password = "";

    [ObservableProperty]
    [RegularExpression(@"^1[3-9]\d{9}$", ErrorMessage = "请输入合法的手机号")]
    private string _phone = "";

    [ObservableProperty]
    [Url(ErrorMessage = "请输入合法的 URL")]
    private string _website = "";

    [ObservableProperty]
    private string _bio = "";
}
