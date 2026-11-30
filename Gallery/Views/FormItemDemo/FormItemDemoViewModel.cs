using Av.FormItem.Enums;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.Tools;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace AvGallery.Views.FormItemDemo
{
    /// <summary>
    /// FormItem 演示页面 ViewModel — 100% 属性覆盖
    /// 覆盖：Label / LabelWidth / IsRequired / ErrorMessage / LayoutMode /
    ///       ValidationTiming / EnableValidation / CustomValidator / 对齐方式
    /// </summary>
    public partial class FormItemDemoViewModel : ObservableObject
    {
        private readonly NavigationService _navigationService;

        [ObservableProperty]
        private UserFormModel _userModel;

        // 全局布局控制（Form.LabelWidth 为 GridLength，double 无法运行期转换到 GridLength）
        [ObservableProperty]
        private FormItemLayoutMode _layoutMode = FormItemLayoutMode.Horizontal;

        [ObservableProperty]
        private GridLength _labelWidth = new(100);

        [ObservableProperty]
        private ValidationTiming _validationTiming = ValidationTiming.OnInput;

        [ObservableProperty]
        private HorizontalAlignment _labelHorizontalAlignment = HorizontalAlignment.Right;

        [ObservableProperty]
        private VerticalAlignment _labelVerticalAlignment = VerticalAlignment.Center;

        [ObservableProperty]
        private HorizontalAlignment _contentHorizontalAlignment = HorizontalAlignment.Stretch;

        [ObservableProperty]
        private VerticalAlignment _contentVerticalAlignment = VerticalAlignment.Center;

        [ObservableProperty]
        private string _submitResult = "等待操作...";

        [ObservableProperty]
        private bool _isSubmitting;

        // CustomValidator 输入
        [ObservableProperty]
        private string _customValidatorInput = "";

        [ObservableProperty]
        private string _customValidatorError = "";

        // 供 UI 选择的选项集合
        public IReadOnlyList<FormItemLayoutMode> LayoutModeOptions { get; } =
            new[] { FormItemLayoutMode.Horizontal, FormItemLayoutMode.Vertical };

        public IReadOnlyList<ValidationTiming> ValidationTimingOptions { get; } =
            new[] { ValidationTiming.OnInput, ValidationTiming.OnBlur };

        public IReadOnlyList<HorizontalAlignment> HorizontalAlignments { get; } = new[]
        {
            HorizontalAlignment.Left,
            HorizontalAlignment.Center,
            HorizontalAlignment.Right,
            HorizontalAlignment.Stretch,
        };

        public IReadOnlyList<VerticalAlignment> VerticalAlignments { get; } = new[]
        {
            VerticalAlignment.Top,
            VerticalAlignment.Center,
            VerticalAlignment.Bottom,
            VerticalAlignment.Stretch,
        };

        public IReadOnlyList<GridLength> LabelWidthOptions { get; } =
            new[] { new GridLength(60), new GridLength(80), new GridLength(100), new GridLength(140), new GridLength(180) };

        /// <summary>
        /// 自定义校验器：输入必须以 "AV-" 开头且总长度 6-20
        /// </summary>
        public Func<object, string> ProductCodeValidator { get; }

        public FormItemDemoViewModel(NavigationService navigationService)
        {
            _navigationService = navigationService;
            UserModel = new UserFormModel();
            UserModel.SetOwner(this);

            ProductCodeValidator = value =>
            {
                var text = value as string ?? string.Empty;
                if (string.IsNullOrWhiteSpace(text)) return "编码不能为空";
                if (!text.StartsWith("AV-", StringComparison.OrdinalIgnoreCase))
                    return "编码必须以 AV- 开头";
                if (text.Length < 6 || text.Length > 20)
                    return "编码长度需在 6-20 之间";
                return string.Empty;
            };
        }

        public FormItemDemoViewModel() : this(App.NavigationService) { }

        [RelayCommand]
        private void GoBack() => _navigationService.GoBack();

        [RelayCommand]
        private void ResetForm()
        {
            UserModel = new UserFormModel();
            UserModel.SetOwner(this);
            CustomValidatorInput = "";
            CustomValidatorError = "";
            SubmitResult = "已重置";
        }

        [RelayCommand]
        private void ValidateForm(object parameter)
        {
            if (parameter is not Av.Form.Controls.Form form)
            {
                SubmitResult = "未找到 Form 实例";
                return;
            }

            IsSubmitting = true;
            try
            {
                var result = form.Validate();
                if (result.IsValid)
                {
                    SubmitResult = "✅ 校验通过";
                }
                else
                {
                    var errors = string.Join("\n", result.Errors.Select(e => $"• {e.FieldName}: {e.ErrorMessage}"));
                    SubmitResult = $"❌ 校验失败（{result.Errors.Count} 个错误）\n{errors}";
                }
            }
            catch (Exception ex)
            {
                SubmitResult = $"⚠ 校验异常: {ex.Message}";
            }
            finally
            {
                IsSubmitting = false;
            }
        }

        [RelayCommand]
        private void SetLayoutHorizontal() => LayoutMode = FormItemLayoutMode.Horizontal;

        [RelayCommand]
        private void SetLayoutVertical() => LayoutMode = FormItemLayoutMode.Vertical;

        [RelayCommand]
        private void ToggleTheme() => Av.FormItem.Services.ThemeService.ToggleTheme();
    }

    /// <summary>
    /// 用户表单模型：覆盖多种 DataAnnotations 校验
    /// </summary>
    public partial class UserFormModel : ObservableValidator, IOwoner<FormItemDemoViewModel>
    {
        [ObservableProperty]
        [Required(ErrorMessage = "姓名必填")]
        private string _name = "";

        [ObservableProperty]
        [StringLength(50, MinimumLength = 5, ErrorMessage = "描述长度 5-50")]
        private string _description = "";

        [ObservableProperty]
        [Range(18, 120, ErrorMessage = "年龄需在 18-120")]
        private int _age = 18;

        [ObservableProperty]
        [RegularExpression(@"^1[3-9]\d{9}$", ErrorMessage = "手机号格式不正确")]
        private string _phone = "";

        [ObservableProperty]
        [EmailAddress(ErrorMessage = "邮箱格式不正确")]
        private string _email = "";

        [ObservableProperty]
        [Url(ErrorMessage = "URL 格式不正确")]
        private string _website = "";

        [ObservableProperty]
        [MinLength(3, ErrorMessage = "最少 3 个字符")]
        private string _minLengthField = "";

        [ObservableProperty]
        [MaxLength(20, ErrorMessage = "最多 20 个字符")]
        private string _maxLengthField = "";

        [ObservableProperty]
        [CreditCard(ErrorMessage = "信用卡号无效")]
        private string _creditCard = "";

        // 用于对齐方式演示：内容较短
        [ObservableProperty]
        private string _shortText = "";

        // 用于禁用校验演示（即使给了 Required 也应被忽略）
        [ObservableProperty]
        [Required(ErrorMessage = "本字段不应被校验")]
        private string _skipValidateField = "";

        // 用于自定义校验（在 FormItem 上设置 CustomValidator）
        [ObservableProperty]
        private string _productCode = "";

        // 用于静态 ErrorMessage 演示
        [ObservableProperty]
        private string _staticErrorField = "";

        public FormItemDemoViewModel? Owner { get; set; }
    }
}
