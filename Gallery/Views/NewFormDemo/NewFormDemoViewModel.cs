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
    /// NewForm ��ʾҳ�� ViewModel �� 100% ���Ը���
    /// ���ǣ�Columns / ResponsiveColumns / LayoutMode / LabelWidth /
    ///       ValidationTiming / ���� / Items / ��Ӧʽ�ϵ� / CurrentBreakpoint / CurrentColumns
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

        // դ������
        [ObservableProperty]
        private int _gridColumns = 3;

        // ��Ӧʽ�����
        [ObservableProperty]
        private string _responsiveColumnsText = "XS=1,SM=2,MD=3,LG=4,XL=6";

        [ObservableProperty]
        private string _currentBreakpointDisplay = "-";

        [ObservableProperty]
        private int _currentColumnsDisplay = 0;

        // �����л���
        [ObservableProperty]
        private FormItemLayoutMode _layoutMode = FormItemLayoutMode.Horizontal;

        // Form.LabelWidth ����Ϊ GridLength��double��GridLength �������ڰ�ת����VM ���� GridLength ��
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

        // ��� & ״̬
        [ObservableProperty]
        private bool _isSubmitting;

        [ObservableProperty]
        private string _submitResult = "��δ�ύ�κα��";

        // ѡ������
        [ObservableProperty]
        private List<string> _countryList = new()
        {
            "�й�", "����", "Ӣ��", "�ձ�", "�¹�", "����", "����", "���ô�", "�Ĵ�����", "������"
        };

        [ObservableProperty]
        private List<string> _categoryList = new()
        {
            "���Ӳ�Ʒ", "��װ����", "�Ҿ���Ʒ", "ͼ������", "�˶�����", "��ױ����", "ʳƷ����", "ĸӤ��Ʒ"
        };

        // ����� Select ��̬ѡ��滻���� ComboBox �
        [ObservableProperty]
        private List<string> _genderOptions = new() { "��", "Ů", "����" };

        [ObservableProperty]
        private List<string> _priorityOptions = new() { "��", "��", "��" };

        // �� ComboBox ʹ�õ�ѡ���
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
            ContactModel = new ContactModel { Name = "", Email = "", Subject = "", Priority = "��" };
            ProductModel = new ProductModel { Name = "", Category = "���Ӳ�Ʒ", Price = 0, InStock = true };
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
                SubmitResult = $"? �û�ע��ɹ���\n" +
                               $"�û���: {UserModel.Username}\n" +
                               $"����:   {UserModel.Email}\n" +
                               $"����:   {UserModel.Age}\n" +
                               $"����:   {UserModel.Country}\n" +
                               $"�ύʱ��: {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
            }
            catch (Exception ex)
            {
                SubmitResult = $"? �ύʧ��: {ex.Message}";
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
            SubmitResult = "���б��������";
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

        /// <summary>�� View �� LayoutChanged ʱ��д</summary>
        public void UpdateBreakpointInfo(string display, int columns)
        {
            CurrentBreakpointDisplay = display;
            CurrentColumnsDisplay = columns;
        }
    }

    /// <summary>
    /// �û�ģ��
    /// </summary>
    public partial class UserModel : ObservableValidator
    {
        [ObservableProperty]
        [Required(ErrorMessage = "�û�������Ϊ��")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "�û������ȱ�����3-50���ַ�֮��")]
        private string _username = "";

        [ObservableProperty]
        [Required(ErrorMessage = "���䲻��Ϊ��")]
        [EmailAddress(ErrorMessage = "�����ʽ����ȷ")]
        private string _email = "";

        [ObservableProperty]
        private string _password = "";

        [ObservableProperty]
        private string _confirmPassword = "";

        [ObservableProperty]
        [Range(18, 100, ErrorMessage = "���������18-100֮��")]
        private int _age = 25;

        [ObservableProperty]
        private string _gender = "";

        [ObservableProperty]
        private string _country = "";

        [ObservableProperty]
        private string _bio = "";
    }

    /// <summary>
    /// ��ϵģ��
    /// </summary>
    public partial class ContactModel : ObservableValidator
    {
        [ObservableProperty]
        [Required(ErrorMessage = "��������Ϊ��")]
        private string _name = "";

        [ObservableProperty]
        [Required(ErrorMessage = "���䲻��Ϊ��")]
        [EmailAddress(ErrorMessage = "�����ʽ����ȷ")]
        private string _email = "";

        [ObservableProperty]
        private string _phone = "";

        [ObservableProperty]
        [Required(ErrorMessage = "���ⲻ��Ϊ��")]
        private string _subject = "";

        [ObservableProperty]
        private string _company = "";

        [ObservableProperty]
        [Required(ErrorMessage = "��Ϣ���ݲ���Ϊ��")]
        private string _message = "";

        [ObservableProperty]
        private string _priority = "��";

        [ObservableProperty]
        private bool _allowMarketing = false;
    }

    /// <summary>
    /// ��Ʒģ��
    /// </summary>
    public partial class ProductModel : ObservableValidator
    {
        [ObservableProperty]
        [Required(ErrorMessage = "��Ʒ���Ʋ���Ϊ��")]
        [StringLength(100, ErrorMessage = "��Ʒ���Ʋ��ܳ���100���ַ�")]
        private string _name = "";

        [ObservableProperty]
        [Required(ErrorMessage = "��ѡ���Ʒ����")]
        private string _category = "";

        [ObservableProperty]
        [Range(0.01, 999999.99, ErrorMessage = "�۸�������0")]
        private decimal _price = 0;

        [ObservableProperty]
        private bool _inStock = true;

        [ObservableProperty]
        [StringLength(500, ErrorMessage = "�������ܳ���500���ַ�")]
        private string _description = "";

        [ObservableProperty]
        private DateTime _releaseDate = DateTime.Now.Date;

        [ObservableProperty]
        [Range(0, 10000, ErrorMessage = "�����������Ϊ����")]
        private int _stockQuantity = 0;
    }
}
