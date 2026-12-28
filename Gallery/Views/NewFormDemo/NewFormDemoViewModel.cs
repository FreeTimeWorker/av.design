using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Av.Form.Enums;
using Av.FormItem.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;

namespace AvGallery.Views.NewFormDemo
{
    /// <summary>
    /// NewForm 演示页面 ViewModel — 100% 属性覆盖
    /// 覆盖：Columns / ResponsiveColumns / LayoutMode / LabelWidth /
    ///       ValidationTiming / 对齐 / Items / 响应式断点 / CurrentBreakpoint / CurrentColumns
    /// </summary>
    public partial class NewFormDemoViewModel : ViewModelBase
    {
        private readonly NavigationService _navigationService;

        [ObservableProperty]
        private UserModel _userModel = new();

        [ObservableProperty]
        private ContactModel _contactModel = new();

        [ObservableProperty]
        private ProductModel _productModel = new();

        // 加载态演示
        [ObservableProperty]
        private LoadingDemoModel _loadingModel = new();

        [ObservableProperty]
        private bool _isLoadingDemo;

        // 栅格表单区
        [ObservableProperty]
        private int _gridColumns = 3;

        // 响应式表单区
        [ObservableProperty]
        private string _responsiveColumnsText = "XS=1,SM=2,MD=3,LG=4,XL=6";

        [ObservableProperty]
        private string _currentBreakpointDisplay = "-";

        [ObservableProperty]
        private int _currentColumnsDisplay = 0;

        // 布局切换区
        [ObservableProperty]
        private FormItemLayoutMode _layoutMode = FormItemLayoutMode.Horizontal;

        // Form.LabelWidth 类型为 GridLength（double→GridLength 无运行期绑定转换，VM 须以 GridLength 表达）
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

        // 结果 & 状态
        [ObservableProperty]
        private bool _isSubmitting;

        [ObservableProperty]
        private string _submitResult = "尚未提交任何表单";

        // 选项数据
        [ObservableProperty]
        private List<string> _countryList = new()
        {
            "中国", "美国", "英国", "日本", "德国", "法国", "韩国", "加拿大", "澳大利亚", "新西兰"
        };

        [ObservableProperty]
        private List<string> _categoryList = new()
        {
            "电子产品", "服装配饰", "家居用品", "图书音像", "运动户外", "美妆护肤", "食品饮料", "母婴用品"
        };

        // 表单内 Select 静态选项（替换内联 ComboBox 项）
        [ObservableProperty]
        private List<string> _genderOptions = new() { "男", "女", "其他" };

        [ObservableProperty]
        private List<string> _priorityOptions = new() { "高", "中", "低" };

        // 供 ComboBox 使用的选项集合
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

        public IReadOnlyList<int> ColumnsOptions { get; } = new[] { 1, 2, 3, 4, 6, 8, 12 };

        public IReadOnlyList<GridLength> LabelWidthOptions { get; } =
            new[] { new GridLength(60), new GridLength(80), new GridLength(100), new GridLength(140), new GridLength(180) };

        public IReadOnlyList<string> ResponsiveColumnsPresets { get; } = new[]
        {
            "XS=1,SM=1,MD=2,LG=2,XL=2",
            "XS=1,SM=2,MD=3,LG=4,XL=6",
            "XS=1,SM=2,MD=4,LG=6,XL=8",
            "XS=2,SM=4,MD=6,LG=8,XL=12",
        };

        public NewFormDemoViewModel(NavigationService navigationService)
        {
            _navigationService = navigationService;
            InitializeData();
        }

        public NewFormDemoViewModel() : this(App.NavigationService) { }

        private void InitializeData()
        {
            UserModel = new UserModel { Username = "", Email = "", Age = 25, Country = "" };
            ContactModel = new ContactModel { Name = "", Email = "", Subject = "", Priority = "中" };
            ProductModel = new ProductModel { Name = "", Category = "电子产品", Price = 0, InStock = true };
        }

        [RelayCommand]
        private void GoBack() => _navigationService.GoBack();

        [RelayCommand]
        private async Task SubmitUserRegistration()
        {
            IsSubmitting = true;
            try
            {
                await Task.Delay(600);
                SubmitResult = $"? 用户注册成功！\n" +
                               $"用户名: {UserModel.Username}\n" +
                               $"邮箱:   {UserModel.Email}\n" +
                               $"年龄:   {UserModel.Age}\n" +
                               $"国家:   {UserModel.Country}\n" +
                               $"提交时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
            }
            catch (Exception ex)
            {
                SubmitResult = $"? 提交失败: {ex.Message}";
            }
            finally
            {
                IsSubmitting = false;
            }
        }

        [RelayCommand]
        private void ResetForms()
        {
            InitializeData();
            SubmitResult = "所有表单已重置";
        }

        [RelayCommand]
        private async Task SimulateLoading()
        {
            if (IsLoadingDemo) return;
            IsLoadingDemo = true;
            try
            {
                await Task.Delay(1500);
            }
            finally
            {
                IsLoadingDemo = false;
            }
        }

        [RelayCommand]
        private void ApplyResponsivePreset(string preset)
        {
            if (!string.IsNullOrWhiteSpace(preset))
                ResponsiveColumnsText = preset;
        }

        [RelayCommand]
        private void SetLayoutHorizontal() => LayoutMode = FormItemLayoutMode.Horizontal;

        [RelayCommand]
        private void SetLayoutVertical() => LayoutMode = FormItemLayoutMode.Vertical;

        /// <summary>由 View 在 LayoutChanged 时回写</summary>
        public void UpdateBreakpointInfo(string display, int columns)
        {
            CurrentBreakpointDisplay = display;
            CurrentColumnsDisplay = columns;
        }
    }

    /// <summary>
    /// 用户模型
    /// </summary>
    public partial class UserModel : ObservableValidator
    {
        [ObservableProperty]
        [Required(ErrorMessage = "用户名不能为空")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "用户名长度必须在3-50个字符之间")]
        private string _username = "";

        [ObservableProperty]
        [Required(ErrorMessage = "邮箱不能为空")]
        [EmailAddress(ErrorMessage = "邮箱格式不正确")]
        private string _email = "";

        [ObservableProperty]
        private string _password = "";

        [ObservableProperty]
        private string _confirmPassword = "";

        [ObservableProperty]
        [Range(18, 100, ErrorMessage = "年龄必须在18-100之间")]
        private int _age = 25;

        [ObservableProperty]
        private string _gender = "";

        [ObservableProperty]
        private string _country = "";

        [ObservableProperty]
        private string _bio = "";
    }

    /// <summary>
    /// 联系模型
    /// </summary>
    public partial class ContactModel : ObservableValidator
    {
        [ObservableProperty]
        [Required(ErrorMessage = "姓名不能为空")]
        private string _name = "";

        [ObservableProperty]
        [Required(ErrorMessage = "邮箱不能为空")]
        [EmailAddress(ErrorMessage = "邮箱格式不正确")]
        private string _email = "";

        [ObservableProperty]
        private string _phone = "";

        [ObservableProperty]
        [Required(ErrorMessage = "主题不能为空")]
        private string _subject = "";

        [ObservableProperty]
        private string _company = "";

        [ObservableProperty]
        [Required(ErrorMessage = "消息内容不能为空")]
        private string _message = "";

        [ObservableProperty]
        private string _priority = "中";

        [ObservableProperty]
        private bool _allowMarketing = false;
    }

    /// <summary>
    /// 产品模型
    /// </summary>
    public partial class ProductModel : ObservableValidator
    {
        [ObservableProperty]
        [Required(ErrorMessage = "产品名称不能为空")]
        [StringLength(100, ErrorMessage = "产品名称不能超过100个字符")]
        private string _name = "";

        [ObservableProperty]
        [Required(ErrorMessage = "请选择产品分类")]
        private string _category = "";

        [ObservableProperty]
        [Range(0.01, 999999.99, ErrorMessage = "价格必须大于0")]
        private decimal _price = 0;

        [ObservableProperty]
        private bool _inStock = true;

        [ObservableProperty]
        [StringLength(500, ErrorMessage = "描述不能超过500个字符")]
        private string _description = "";

        [ObservableProperty]
        private DateTime _releaseDate = DateTime.Now.Date;

        [ObservableProperty]
        [Range(0, 10000, ErrorMessage = "库存数量不能为负数")]
        private int _stockQuantity = 0;
    }

    /// <summary>
    /// 加载态演示模型
    /// </summary>
    public partial class LoadingDemoModel : ObservableValidator
    {
        [ObservableProperty]
        private string _name = "张三";

        [ObservableProperty]
        private string _email = "zhangsan@example.com";

        [ObservableProperty]
        private string _department = "产品部";
    }
}
