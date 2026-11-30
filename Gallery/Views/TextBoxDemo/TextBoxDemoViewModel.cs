using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;
using AvGallery.ViewModels;
using System;
using System.ComponentModel.DataAnnotations;

namespace AvGallery.Views.TextBoxDemo;

/// <summary>
/// AvTextBox �����ʾ ViewModel��5 ����ʾ + FormItem ����У�飩��
/// ���� AvTextBox ȫ���������ԣ�Text/Placeholder/IsReadOnly/IsClearable/MaxLength/InputType/
/// ShowCount/Prefix/Suffix/PrefixIcon/SuffixIcon/HasError/ErrorMessage/Size/Variant/DebounceDelay/AcceptsReturn��
/// </summary>
public partial class TextBoxDemoViewModel : ViewModelBase
{
    private readonly NavigationService _navigationService;

    public TextBoxDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        FormModel = new UserFormModel();
    }

    // ===== �� 1���������� =====
    [ObservableProperty]
    private string _basicText = "";

    [ObservableProperty]
    private string _placeholderText = "";

    [ObservableProperty]
    private string _readOnlyText = "����ֻ���ı����޷��༭";

    [ObservableProperty]
    private string _clearableText = "���Ҳ� �� �����";

    [ObservableProperty]
    private string _multilineText = "����һ�������ı���\n֧�ֻ������롣\n�����ɱ༭��";

    [ObservableProperty]
    private string _passwordText = "";

    [ObservableProperty]
    private string _numberText = "";

    [ObservableProperty]
    private string _emailText = "";

    // ===== �� 2��Variant�������Ӿ����壩 =====
    [ObservableProperty]
    private string _outlineText = "";

    [ObservableProperty]
    private string _filledText = "";

    [ObservableProperty]
    private string _underlineText = "";

    // ===== �� 3��Size��XS / SM / MD / LG�� =====
    [ObservableProperty]
    private string _sizeXsText = "";

    [ObservableProperty]
    private string _sizeSmText = "";

    [ObservableProperty]
    private string _sizeMdText = "";

    [ObservableProperty]
    private string _sizeLgText = "";

    // ===== �� 4��ǰ��׺ + ���� + ���� =====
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
    private string _debounceOutput = "����� 500ms ��ʾ�ڴ�";

    // ===== �� 5��У����󣨺� FormItem ���ɣ� =====
    [ObservableProperty]
    private string _manualErrorText = "";

    [ObservableProperty]
    private bool _manualHasError;

    [ObservableProperty]
    private string _manualErrorMessage = "";

    /// <summary>
    /// FormItem ���ɳ���ʹ�õ�ģ�ͣ��� DataAnnotations����
    /// </summary>
    [ObservableProperty]
    private UserFormModel _formModel;

    // ===== ���� =====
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
        BasicText = "ʾ���ı�";
        PlaceholderText = "";
        ClearableText = "���������";
        PasswordText = "P@ssw0rd";
        NumberText = "12345";
        EmailText = "user@example.com";
        OutlineText = "Outline ����";
        FilledText = "Filled ����";
        UnderlineText = "Underline ����";
        SizeXsText = "XS";
        SizeSmText = "SM";
        SizeMdText = "MD";
        SizeLgText = "LG";
        PrefixText = "abc";
        SuffixText = "100";
        IconAffixText = "keyword";
        CountText = "�ַ�������ʾ";
    }

    [RelayCommand]
    private void ToggleManualError()
    {
        ManualHasError = !ManualHasError;
        ManualErrorMessage = ManualHasError ? "����ͨ�� ErrorMessage �ֶ����õĴ�����ʾ" : "";
    }

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();

    // ������ʾ��DebounceText �仯ʱ��AvTextBox �ڲ��������ӳٴ��� TextProperty ֪ͨ��
    // ����ֱ�ӹ۲�����ֵ���ɣ�ģ��"����ֹͣ��Ŵ���"����
    partial void OnDebounceTextChanged(string value)
    {
        DebounceOutput = string.IsNullOrEmpty(value)
            ? "����� 500ms ��ʾ�ڴ�"
            : $"[{DateTime.Now:HH:mm:ss.fff}] �Ѳ���{value}";
    }
}

/// <summary>
/// FormItem ������ʾ�õı��ģ�ͣ��� DataAnnotations У����򣩡�
/// �̳� ObservableValidator ��֧�� CommunityToolkit У�������Զ����ɡ�
/// </summary>
public partial class UserFormModel : ObservableValidator
{
    [ObservableProperty]
    [Required(ErrorMessage = "�û�������Ϊ��")]
    [StringLength(20, MinimumLength = 3, ErrorMessage = "�û���������Ϊ 3-20 �ַ�")]
    private string _userName = "";

    [ObservableProperty]
    [Required(ErrorMessage = "���䲻��Ϊ��")]
    [EmailAddress(ErrorMessage = "������Ϸ��������ַ")]
    private string _email = "";

    [ObservableProperty]
    [Required(ErrorMessage = "���벻��Ϊ��")]
    [StringLength(32, MinimumLength = 6, ErrorMessage = "���볤����Ϊ 6-32 �ַ�")]
    private string _password = "";

    [ObservableProperty]
    [RegularExpression(@"^1[3-9]\d{9}$", ErrorMessage = "������Ϸ����ֻ���")]
    private string _phone = "";

    [ObservableProperty]
    [Url(ErrorMessage = "������Ϸ��� URL")]
    private string _website = "";

    [ObservableProperty]
    private string _bio = "";
}
